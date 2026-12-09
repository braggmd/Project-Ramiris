#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. A full-run balance sim: every scripted fight and Keeper, both modes, solo and
co-op, New Game+ lives 0-7, and the money of each life. It flags spikes: fights far harder than the rest of their act,
acts that jump, later lives that come out harder than the first (Oriid 12/02: later runs should feel quicker), and the
money line against the 100,000-mark target.

It is a model, not a playtest. What it reads from the game's data:
  foes      hp from AI/StealthTuning.cs EnemyDefs; blows from Constants (thrall 14, Hulk 45), the combat thread's
            Warden elite strike (16, x1.35 raging) and EnemyDefs attack damage; Keepers' health from data/bosses
  fights    data/encounters/enc_*.json (waves, counts, boss flags, act)
  scaling   data/difficulty/difficulty.json (mode rows, coopHealthMult) and data/progression/ngplus.json (per-run steps)
  player    data/progression/growth.json (soul level by act, smith grades by act, damage per point, guard cap),
            data/economy/smith.json (damage and guard per grade), smith_work.json, loot_items.json (armour by act)
  money     data/economy/drop_tables.json pacing (fight income by act), growth.json money rows, NG+ marks multiplier
What it assumes ([GUESS], tune with playtests): 1.2 landed hits a second, one foe swings at a time every 2.2 s, the
player avoids 65% of swings on Harsh and 75% on Easier (wider parry window), a boss-flagged foe has x2.5 health
(the combat thread's EncounterStage),
one Steady Heart rank an act (+25 health), and the player takes a Keeper's weapon (base 25) after the first Keeper.

Run: python3 tools/sim_balance.py [--json out.json]
"""
import glob, json, os, re, statistics, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(p):
    t = open(os.path.join(ROOT, p) if not os.path.isabs(p) else p, encoding="utf-8").read()
    return json.loads("\n".join(l for l in t.split("\n") if not l.strip().startswith("//")))


# ------------------------------------------------------------------ inputs
def thralls_scaled():
    """True once Campaign's thrall blows go through DifficultyRows.FoeDamageMult (fixed 12/04 with this sim)."""
    src = open(os.path.join(ROOT, "scripts/Remiris/Story/Campaign.cs"), encoding="utf-8").read()
    return "CampaignThrallHit)" in src and "FoeDamageMult(!_kid.ChildMode)" in src


THRALLS_SCALED = None


def foe_table():
    src = ""
    for f in glob.glob(os.path.join(ROOT, "scripts/Remiris/**/*.cs"), recursive=True): src += open(f, encoding="utf-8").read()
    hp = {m.group(1): float(m.group(2)) for m in re.finditer(r'\["([a-z_]+)"\] = new\("[a-z_]+", "[^"]+", (?:true|false), ([0-9.]+)f', src)}
    const = lambda n, d: float(m.group(1)) if (m := re.search(n + r"\s*=\s*([0-9.]+)f", src)) else d
    thrall_hit, hulk_hit = const("CampaignThrallHit", 14), const("CampaignHulkHit", 45)
    blows = {"thrall": thrall_hit, "thrall_pack": thrall_hit, "thrall_hulk": hulk_hit, "thrall_warden": 16 * 1.15,   # elite strike, raging a third of the time
             "cultist": 12, "beast": 16, "skirler": 6, "binder": 8 + 4, "handler": 0}   # binder: sting + venom tick
    return hp, blows, thrall_hit


HP, BLOW, _ = foe_table()
THRALLS_SCALED = thralls_scaled()
FALLBACK = {"cult_adept": ("cultist", 1.3), "retainer": ("cultist", 1.4), "raider": ("cultist", 1.0), "herald": ("cultist", 1.6),
            "paviser": ("cultist", 1.8), "sparring_partner": ("cultist", 1.0), "wl_grey_wolf": ("beast", 0.8), "wl_bear": ("beast", 1.8)}


def foe(kind):
    """(health, blow, scaled-by-mode-and-NG+) for a foe kind."""
    k = kind
    if k.startswith("thrall_hulk"): k = "thrall_hulk"
    mult = 1.0
    if k not in HP:
        base, mult = FALLBACK.get(k, ("beast" if k.startswith("beast") else "cultist", 1.0))
        k = base
    thrall = k.startswith("thrall")
    return HP[k] * mult, BLOW.get(k, 12) * (1 + 0.5 * (mult - 1)), not thrall or THRALLS_SCALED


def fights():
    out = []
    for f in sorted(glob.glob(os.path.join(ROOT, "data/encounters/enc_*.json"))):
        d = load(f)
        a = d.get("act", "1")
        act = int(a) if str(a).isdigit() else 5 if a == "epilogue" else 1
        foes, waves = [], []
        for w in d.get("waves", []):
            wave = []
            for fo in w.get("foes", []):
                for _ in range(fo.get("count", 1)): wave.append((fo["kind"], bool(fo.get("boss"))))
            if wave: waves.append(wave); foes += wave
        if foes: out.append({"id": d["id"], "title": d.get("title", ""), "act": act, "foes": foes, "waves": waves})
    return out


DIFF = load("data/difficulty/difficulty.json")
MODES = DIFF["rows"]
COOP_HEALTH = DIFF.get("coopHealthMult", 1.6)
NG = load("data/progression/ngplus.json")["scaling"]["runs"]
GROWTH = load("data/progression/growth.json")
SMITH = load("data/economy/smith.json")
WORK = load("data/economy/smith_work.json")
LOOT = load("data/items/loot_items.json")
DROPS = load("data/economy/drop_tables.json")
PLAN = load("data/labyrinths/plan.json")


def ng_step(run):
    if run <= 0: return 0, 0
    row = NG[min(run, len(NG)) - 1]
    return row["enemyHealthPct"] / 100, row["enemyDamagePct"] / 100


# ------------------------------------------------------------------ the player
LEVEL_END = [r["level"] for r in GROWTH["model"]["soulAtActEnd"]]
MONEY = GROWTH["model"]["money"]
DMG_PT = GROWTH["attributes"]["damagePerPoint"]
DMG_GRADE = SMITH["weapon"]["damagePerGrade"]
GUARD_GRADE = SMITH["armor"]["guardPerGrade"]
GUARD_CAP = GROWTH["armor"]["guardCap"]
WORKS = {w["id"]: w for w in WORK["works"]}
ARMOUR = [(x["act"], x["guard"], x["id"]) for x in LOOT["items"] if x.get("slot") == "body"]


def player(act, run, levels_per_life=LEVEL_END[-1]):
    """Damage per landed hit, health and guard for a life (run) at the end of an act."""
    lvl = LEVEL_END[act - 1] if run == 0 else min(99, levels_per_life + LEVEL_END[act - 1] // 2 + (run - 1) * 4)   # the soul carries; later lives level slower
    might = min(90, 10 + (lvl - 1) * GROWTH["soul"]["pointsPerLevel"] * 1.0)   # Physical (12/09 fold): a median build puts its point a level there
    grade = MONEY[act - 1]["weaponGrade"] if run == 0 else 5   # gear keeps its grade
    base = 22.5 if act == 1 and run == 0 else 25.0              # a Keeper's weapon from the first Keeper on
    work = WORKS["queen_stinger"] if act >= 4 else WORKS["shard_edge"] if act >= 2 else WORKS["sludge_quench"]
    dmg = base * (1 + DMG_GRADE * grade) * (1 + DMG_PT * (might - 10)) * (1 + work["effects"].get("damage", 0))
    heart = (act - 1) if run == 0 else 4
    health = 100 + 25 * heart
    arm = max((g for a, g, _ in ARMOUR if a <= act), default=0)
    agrade = MONEY[act - 1]["armorGrade"] if run == 0 else 5
    awork = WORKS["slab_backed"]["effects"]["guard"] if act >= 3 else WORKS["shell_plate"]["effects"]["guard"]
    guard = min(GUARD_CAP, arm + GUARD_GRADE * agrade + awork)
    return dmg, health, guard


# ------------------------------------------------------------------ one fight
HITS_PER_S, SWING_EVERY = 1.2, 2.2
BOSS_HP = 2.5   # the combat thread's EncounterStage (v9-combat 0034): a boss-flagged plain body stands at x2.5 health
AVOID = {"Harsh": 0.65, "Easier": 0.75}


def worst_wave(f, mode, run, players=1, intended=False):
    """The share of health the hardest single wave costs (a breather between waves lets the player heal)."""
    return max(fight({**f, "foes": w}, mode, run, players, intended)[1] for w in f["waves"])


def fight(f, mode, run, players=1, intended=False):
    """Seconds to clear it and the share of the player's health it costs (no heals)."""
    hp_mult, dmg_mult = ng_step(run)
    row = MODES[mode]
    dmg, health, guard = player(f["act"], run)
    total_hp, weighted = 0.0, 0.0
    for kind, boss in f["foes"]:
        h, b, scaled = foe(kind)
        h *= (BOSS_HP if boss else 1) * (1 + hp_mult) * (COOP_HEALTH if players >= 2 else 1)
        if scaled or intended: b *= (1 + dmg_mult) * row["damageTakenAdult"]
        total_hp += h; weighted += h * b
    blow = weighted / total_hp
    secs = total_hp / (dmg * HITS_PER_S * players)
    taken = secs / SWING_EVERY * (1 - AVOID[mode]) * blow * (1 - guard)
    return secs, taken / health / (1 if players == 1 else 1)   # co-op: one foe swings at a time at either player


def keepers(run, mode):
    out = []
    hp_mult, _ = ng_step(run)
    for l in PLAN["labyrinths"]:
        b = l["keeper"]["boss"]
        try: h = load(f"data/bosses/{b}.json").get("health", 0) or 2000
        except FileNotFoundError: h = 2000
        dmg, _, _ = player(l["act"], run)
        # postureDealt shortens a Keeper on Easier: breaks come sooner and each break is a free window
        secs = h * (1 + hp_mult) / (dmg * HITS_PER_S * (1 + 0.25 * (MODES[mode]["postureDealt"] - 1)))
        out.append((l["id"], l["act"], round(secs)))
    return out


# ------------------------------------------------------------------ the run
def main():
    fs = fights()
    lives = range(0, 8)
    report = {"assumptions": {"hitsPerSecond": HITS_PER_S, "swingEvery": SWING_EVERY, "avoid": AVOID}, "acts": {}, "flags": []}
    flags = report["flags"]
    med = {}
    for mode in MODES:
        for players in (1, 2):
            for run in lives:
                for act in range(1, 6):
                    rows = [fight(f, mode, run, players) for f in fs if f["act"] == act]
                    if not rows: continue
                    med[(mode, players, run, act)] = (statistics.median(r[1] for r in rows), statistics.median(r[0] for r in rows))
    # spikes inside life 0, Harsh, solo
    for act in range(1, 6):
        act_fs = [f for f in fs if f["act"] == act]
        m, s = med[("Harsh", 1, 0, act)]
        report["acts"][act] = {"fights": len(act_fs), "medianHealthUsed": round(m, 2), "medianSeconds": round(s), "player": [round(x, 2) for x in player(act, 0)]}
        for f in act_fs:
            secs, used = fight(f, "Harsh", 0)
            wave = worst_wave(f, "Harsh", 0)
            if wave > 0.8 or used > max(1.0, 3 * m):
                flags.append(f"SPIKE act {act}: {f['id']} '{f['title']}' costs {used:.0%} of health on Harsh over {len(f['waves'])} waves, "
                             f"its worst wave {wave:.0%} (act median fight {m:.0%}), {secs:.0f} s")
            elif secs > 3 * s and secs > 120: flags.append(f"LONG act {act}: {f['id']} '{f['title']}' takes {secs:.0f} s (act median {s:.0f} s)")
            e_wave = worst_wave(f, "Easier", 0)
            if e_wave > 0.6: flags.append(f"EASIER WALL act {act}: {f['id']}'s worst wave still costs {e_wave:.0%} of health on Easier")
        if act > 1:
            prev = med[("Harsh", 1, 0, act - 1)][0]
            if m > 1.6 * prev and m > 0.25: flags.append(f"ACT JUMP: act {act} median fight costs {m:.0%} of health, act {act - 1} {prev:.0%}")
    # NG+: a later life should come out easier than the first at the same act
    for mode in MODES:
        for act in range(1, 6):
            first = med[(mode, 1, 0, act)][0]
            # Oriid 12/02: "difficulty rises slightly each playthrough" and "late runs are fast": a little more is the design,
            # half again more is a spike
            worse = [r for r in lives if r > 0 and med[(mode, 1, r, act)][0] > first * 1.5]
            if worse: flags.append(f"NG+ {mode} act {act}: lives {worse} cost half again the health of the first life ({first:.0%} -> {max(med[(mode, 1, r, act)][0] for r in worse):.0%})")
            report.setdefault("ngplusLateActs", {})[f"{mode} act {act}"] = [round(med[(mode, 1, r, act)][0], 2) for r in lives]
    # co-op against solo
    for act in range(1, 6):
        solo, duo = med[("Harsh", 1, 0, act)], med[("Harsh", 2, 0, act)]
        if duo[1] > solo[1] * 1.0: flags.append(f"CO-OP act {act}: two players clear slower than one ({duo[1]:.0f} s vs {solo[1]:.0f} s)")
    # thralls hit through Campaign constants: as built they skip the mode and NG+ damage scaling
    for mode in MODES:
        for run in (0, 5):
            th = [f for f in fs if f["act"] == 2 and any(k.startswith("thrall") for k, _ in f["foes"])]
            a = statistics.mean(fight(f, mode, run)[1] for f in th)
            b = statistics.mean(fight(f, mode, run, intended=True)[1] for f in th)
            if abs(a - b) / b > 0.05: flags.append(f"SCALING GAP {mode} life {run}: thrall blows skip the mode and NG+ (act 2 thrall fights cost {a:.0%} of health as built, {b:.0%} if they scaled)")
    # what if a heavy body (Hulk, Warden) standing as a fight's boss took x1.5 health, not the plain bodies' x2.5
    global BOSS_HP
    spikes = [f for f in fs if worst_wave(f, "Harsh", 0) > 0.8]
    keep, BOSS_HP = BOSS_HP, 1.5
    report["whatIfHeavyBoss1_5"] = {f["id"]: round(worst_wave(f, "Harsh", 0), 2) for f in spikes}
    BOSS_HP = keep
    # Keepers
    k0 = keepers(0, "Harsh")
    report["keepers"] = {mode: {r: keepers(r, mode) for r in (0, 1, 3, 5)} for mode in MODES}
    for lid, act, secs in k0:
        if secs > 180: flags.append(f"KEEPER LONG: {lid} (act {act}) takes about {secs} s of landed hits on Harsh, first life")
    for i in range(1, len(k0)):
        if k0[i][2] > 1.8 * k0[i - 1][2]: flags.append(f"KEEPER JUMP: {k0[i][0]} ({k0[i][2]} s) after {k0[i - 1][0]} ({k0[i - 1][2]} s)")
    # money: each life's banked fight income (drops + keen bounties, NG+ marks x1.08 a run) plus the smith line's bank
    pacing = DROPS.get("pacing", [])
    per_life = pacing[-1]["fightIncomeBanked"] if pacing else 0   # banked by the end of act 5 (drops + keen bounties)
    report["money"] = {}
    bank = 0
    for run in lives:
        mult = 1 + 0.08 * min(run, 5)
        carry = min(1000, bank)
        bank = carry + per_life * mult
        report["money"][run] = round(bank)
    hit = next((r for r in lives if report["money"][r] >= 100000), None)
    report["money"]["firstLifeReaching100k"] = hit
    if hit is None: report["money"]["note"] = (f"no single life banks 100,000 marks from fights (best {max(v for k, v in report['money'].items() if isinstance(k, int)):,}); the 100,000 target stays aspirational: it needs trade, the merchant line or many lives")
    report["medians"] = {f"{m}|{p}p|life{r}|act{a}": [round(v[0], 2), round(v[1])] for (m, p, r, a), v in med.items() if r in (0, 1, 3, 5, 7)}
    # print
    print("act  fights  median health used (Harsh solo, life 0)  median seconds  player dmg/health/guard")
    for a, r in report["acts"].items(): print(f"  {a}   {r['fights']:3d}     {r['medianHealthUsed']:.0%}                                 {r['medianSeconds']:4d}          {r['player']}")
    print("life by act, Harsh solo, median health used:")
    for run in lives: print(f"  life {run}: " + "  ".join(f"{med[('Harsh', 1, run, a)][0]:.0%}" for a in range(1, 6)))
    print("life by act, Easier solo, median health used:")
    for run in (0, 3, 7): print(f"  life {run}: " + "  ".join(f"{med[('Easier', 1, run, a)][0]:.0%}" for a in range(1, 6)))
    print("Keepers, Harsh, first life (s of landed hits):", k0)
    print("money banked from fights by life:", {k: v for k, v in report["money"].items()})
    print("what if a boss Hulk took x1.5 health (worst wave, Harsh):", report["whatIfHeavyBoss1_5"])
    print(f"\n{len(flags)} flags:")
    for f in flags: print("  " + f)
    if "--json" in sys.argv:
        out = sys.argv[sys.argv.index("--json") + 1]
        with open(out, "w", encoding="utf-8") as fh: json.dump(report, fh, indent=2, default=str); fh.write("\n")
        print("wrote", out)


if __name__ == "__main__":
    main()
