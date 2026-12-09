#!/usr/bin/env python3
"""[DRAFT - Claude] progression and loot thread 12/04. Models one median run and writes data/progression/growth.json.

What it tunes together:
  * the Soul Level curve: how much Soul XP each level needs, fitted so a median run reaches the act targets
    (Progression_gear_law_v1: L10 end of Act 1, L20 Act 2, L32 Act 3, L45 end of Act 5)
  * the share of use XP that feeds the soul (use XP is large; quests should still be about 40% of a level-up)
  * money: what a median run earns per act against what the smith, reforge, respec and homes cost, so the bank
    stays small (Act 4 used to glut, tools/balance_sim.py)

Every model number below is a GUESS until Oriid's first playtest; edit them here, run, and commit the json.
Run: python3 tools/gen_progression.py [--report]
"""
import glob, json, math, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "data/progression/growth.json")


def load(p):
    t = open(p, encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", t, flags=re.M))


QR = load(os.path.join(ROOT, "data/economy/quest_rewards.json"))
WORK = load(os.path.join(ROOT, "data/economy/work_orders.json"))
SMITH = load(os.path.join(ROOT, "data/economy/smith.json"))

# ---------------------------------------------------------------- model (GUESS)
ACTS = ["1", "2", "3", "4", "5"]
HOURS = [3.6, 5.2, 4.8, 3.6, 1.4]          # median hours per act incl. side work (prologue folded into Act 1)
HITS_PER_HOUR = 540                        # landed hits and power uses on foes per played hour (45% of time fighting)
XP_PER_USE, HAND = 10.0, 1.15              # Constants.XpPerUse; dominant-hand share
STAT_BONUS, STAT_CAP = 0.02, 2.0           # Constants.XpStatBonusPerPoint / XpStatBonusCap
MAIN_SHARE = 1.0                           # 12/09 fold: with three sides a median build puts its one point a level into its main side (same main-stat pace as 2 points, half in main, with seven)
LEVEL_TARGET = {0: 1, 1: 10, 2: 20, 3: 32, 4: 40, 5: 45}   # act -> Soul Level at its end (0 = the start)
QUEST_SHARE_WANTED = 0.40                  # quests should be about 40% of the soul's XP

# three stats plus fruit (Design C, Oriid 12/05; seven attributes folded 12/09, RAM-11), 0-100 scale, start 10
POINTS_PER_LEVEL = 1                       # one point a level into Physical, Magical or Intelligence
FRUIT_PER_LEVEL = 1                        # and one fruit for a perk on Oriid's tree (relic sets pay one more each)
DAMAGE_AT_45 = 0.79                        # Oriid's "A lot" (12/03): about +80% weapon damage at L45 on a median build
ATTR_START, ATTR_SOFT, ATTR_CAP = 10, 75, 90   # above 75 a point costs 2

# money
WORK_BY_ACT = WORK["expectedTotalByAct"]
SALVAGE = WORK["salvagePerCultFight"]
FIGHTS = [8, 15, 20, 15, 4]
DAYS = [5, 8, 10, 7, 2]
LIVING, LIVING_HOME = 16, 6
HOMES = {2: ("flat", 800), 3: ("townhouse", 3000)}
RESPEC_FEE = [60, 120, 200, 300, 300]
REFORGE = [  # quality step: marks, act it is first offered; "alt" = the same step paid in foe parts instead (12/04 smith work)
    {"from": "common", "to": "fine", "act": 3, "marks": 450, "materials": {"ore_fine": 1}, "alt": {"warden_blade_shard": 2}},
    {"from": "fine", "to": "master", "act": 4, "marks": 1400, "materials": {"ore_fine": 2, "veilshard": 1},
     "alt": {"warden_honour_cord": 1, "hulk_core": 1, "ore_fine": 1}},
]
# 12/04 loot: the Keepers' weapons and Ysgar's cleaver are relics (every smith grade open, no reforge)
RELICS = ["cinder_brand", "rime_needle", "linesman_hook_pike", "mercy_oar_blade", "bell_clapper", "listener_staff",
          "shadow_kings_blade", "ysgar_cleaver"]
QUALITY_CAP = {"common": 3, "fine": 4, "master": 5, "relic": 5}   # highest smith grade (0 Plain .. 5 Storied)


def quest_income():
    """Quest XP and marks by act, from the quest files and quest_rewards.json (the same rules QuestRewards.cs uses)."""
    xp_size = QR["xp"]; mk = QR["marksByKindDefault"]; fb = QR["fightBonus"]; pay = WORK["payByAct"]
    key = {"S": "small", "M": "medium", "L": "large"}
    xp = [0.0] * 5; marks = [0.0] * 5
    for f in glob.glob(os.path.join(ROOT, "data/quests/*.json")):
        q = load(f)
        acts = q.get("acts") or ["1"]
        a = {"prologue": 0, "epilogue": 4}.get(acts[-1], None)
        a = a if a is not None else max(0, min(4, int(acts[-1]) - 1)) if acts[-1].isdigit() else 0
        r = q.get("reward", {})
        x = r.get("xp", "")
        xp[a] += xp_size.get(x, 0) if isinstance(x, str) else x
        m = r.get("marks", mk.get(q.get("kind"), ""))
        v = m if isinstance(m, (int, float)) else pay[key[m]][a] if m in key else 0
        fight = any(any(p.strip().startswith("fight:") for c in s.get("done", []) for p in c.split("|")) for s in q.get("steps", []))
        v *= QR.get("payScaleByAct", [1] * 5)[a]
        marks[a] += round(v * (1 + fb)) if v and fight else v
    return xp, marks


def use_xp_per_hour(level):
    pts = (level - 1) * POINTS_PER_LEVEL * MAIN_SHARE
    stat = min(STAT_CAP, 1 + STAT_BONUS * pts)
    return HITS_PER_HOUR * XP_PER_USE * HAND * stat


def fit_curve(q_xp):
    """Pick the use share so quests are ~40% of the soul, then place the act targets on the cumulative XP."""
    best = None
    for share in [x / 1000 for x in range(5, 80)]:
        cum, lvl_at, total_use = 0.0, [], 0.0
        level = 1
        for a in range(5):
            for _ in range(int(HOURS[a] * 10)):
                u = use_xp_per_hour(level) * share / 10
                cum += u; total_use += u
                level = LEVEL_TARGET[a] + (LEVEL_TARGET[a + 1] - LEVEL_TARGET[a]) * _ / (HOURS[a] * 10)
            cum += q_xp[a]; lvl_at.append(cum)
        qs = sum(q_xp) / cum
        if best is None or abs(qs - QUEST_SHARE_WANTED) < abs(best[1] - QUEST_SHARE_WANTED): best = (share, qs, lvl_at)
    share = best[0]
    # second pass with the level-driven stat bonus, using the anchors from the first pass
    anchors = {1: 0.0}
    for a in range(5): anchors[LEVEL_TARGET[a + 1]] = best[2][a] * 0.96   # a little under, so the median run lands on the target
    table = levels_from_anchors(anchors)
    cum, level, at_end, use_total = 0.0, 1, [], 0.0
    for a in range(5):
        for _ in range(int(HOURS[a] * 10)):
            u = use_xp_per_hour(level) * share / 10; cum += u; use_total += u
            level = level_for(table, cum)
        cum += q_xp[a]; level = level_for(table, cum); at_end.append((cum, level))
    return round(share, 3), table, at_end, sum(q_xp) / cum


def levels_from_anchors(anchors):
    """Cumulative XP to reach each level 1..60. Between anchors the per-level cost rises evenly; past 45 by 6% a level."""
    pts = sorted(anchors.items())
    table = [0.0] * 61
    for (l0, x0), (l1, x1) in zip(pts, pts[1:]):
        n = l1 - l0
        # cost per level grows linearly across the span: c, c+d, ..., summing to x1 - x0, with the last 1.5x the first
        c = 2 * (x1 - x0) / (n * 2.5); d = (0.5 * c) / max(1, n - 1)
        x = x0
        for i in range(n):
            x += c + d * i; table[l0 + i + 1] = x
    table[45] = anchors[45]
    step = table[45] - table[44]
    for l in range(46, 61): step *= 1.06; table[l] = table[l - 1] + step
    return [int(round(v)) for v in table[1:]]   # index 0 = level 1


def level_for(table, xp):
    l = 1
    for i, need in enumerate(table): l = i + 1 if xp >= need else l
    return l


def smith_costs():
    return [s["marks"] for s in SMITH["weapon"]["steps"]], [s["marks"] for s in SMITH["armor"]["steps"]]


def money(q_marks):
    """A greedy median spender: smith the main weapon and body armour to the cap their quality allows, reforge in
    Acts 3 and 4, buy the homes, respec once, live. Returns per-act rows."""
    wcost, acost = smith_costs()
    w2, w2q = 0, "common"   # a second weapon (the other hand, or a second class), smithed from Act 3 to grade 3
    bank, wg, ag, quality, home, rows = 50.0, 0, 0, "common", None, []
    cap_by_act = ["common", "common", "fine", "master", "master"]
    for a in range(5):
        lo, hi = SALVAGE[min(a, len(SALVAGE) - 1)]
        income = WORK_BY_ACT[a] + FIGHTS[a] * (lo + hi) / 2 + q_marks[a]
        bank += income
        spend = DAYS[a] * (LIVING_HOME if home else LIVING)
        if a + 1 in HOMES and bank - spend > HOMES[a + 1][1] + 300: home = HOMES[a + 1][0]; spend += HOMES[a + 1][1]
        if a in (1, 3): spend += RESPEC_FEE[a]
        bank -= spend
        # reforge first when the act offers the next quality and the weapon is at its cap
        for r in REFORGE:
            if quality == r["from"] and cap_by_act[a] != "common" and ["common", "fine", "master"].index(cap_by_act[a]) > ["common", "fine", "master"].index(quality) and bank >= r["marks"] + 100:
                bank -= r["marks"]; spend += r["marks"]; quality = r["to"]
        while wg < QUALITY_CAP[quality] and bank >= wcost[wg] + 50: bank -= wcost[wg]; spend += wcost[wg]; wg += 1
        while ag < min(5, a + 1) and bank >= acost[ag] + 50: bank -= acost[ag]; spend += acost[ag]; ag += 1
        if a == 3 and w2q == "common" and bank >= REFORGE[0]["marks"] + 100: bank -= REFORGE[0]["marks"]; spend += REFORGE[0]["marks"]; w2q = "fine"
        while a >= 2 and w2 < min(QUALITY_CAP[w2q], a + 1) and bank >= wcost[w2] + 50: bank -= wcost[w2]; spend += wcost[w2]; w2 += 1
        rows.append({"act": ACTS[a], "income": int(income), "spent": int(spend), "bank": int(bank), "weaponGrade": wg, "quality": quality, "armorGrade": ag, "secondWeaponGrade": w2, "home": home or "rented room"})
    return rows


MERCHANT_DAYS = {"keen (+8 days an act)": [0, 8, 8, 8, 4], "devoted (+20 days an act)": [0, 20, 20, 20, 8]}
PROP = load(os.path.join(ROOT, "data/home/property.json"))
PRICES = load(os.path.join(ROOT, "data/economy/prices.json"))


def merchant(median_rows, extra_days):
    """Oriid's scale (12/03 8:44 PM ET): rich 20,000, the king about 100,000. A money-minded player on top of the median run:
    keeps 60% of the median's income, runs city goods to the Verge every second day from Act 2 (about 25% a run net of risk,
    capped by the cart), buys carts and businesses when the bank is 1.3x the price, and plays extra_days[a] more days per act.
    Returns (act, days, bank, net worth, businesses, cart) rows. Net worth counts property at its 60% sell value."""
    bus = [(b["id"], b["price"], sum(b["incomeWeek"]) / 2, b.get("upkeepWeek", 0)) for b in PROP["businesses"]]
    carts = [(c["price"], c["carries"]) for c in PRICES["verge"]["carts"]]
    margin = 0.25
    bank, owned, cart, day, rows = 50.0, [], 0, 0, []
    for a in range(5):
        days = DAYS[a] + extra_days[a]
        per_day = median_rows[a]["income"] / DAYS[a] * 0.6 - LIVING
        for d in range(days):
            day += 1
            bank += per_day
            if a >= 1 and d % 2 == 1: bank += min(bank * 0.8, carts[cart][1]) * margin
            if day % 7 == 0: bank += sum(inc - up for i, p, inc, up in bus if i in owned)
            if a >= 1:
                while cart + 1 < len(carts) and bank > carts[cart + 1][0] * 1.5: bank -= carts[cart + 1][0]; cart += 1
                for i, p, inc, up in bus:
                    if i not in owned and bank > p * 1.3 and (i != "counting_house" or a >= 3): bank -= p; owned.append(i)
        worth = bank + sum(p * 0.6 for i, p, inc, up in bus if i in owned)
        rows.append({"act": ACTS[a], "days": days, "bank": int(bank), "netWorth": int(worth), "businesses": list(owned), "cart": PRICES["verge"]["carts"][cart]["id"]})
    return rows


def main():
    q_xp, q_marks = quest_income()
    share, table, at_end, qshare = fit_curve(q_xp)
    rows = money(q_marks)
    out = {
        "_comment": "[DRAFT - Claude] generated by tools/gen_progression.py (progression and loot thread 12/04). Edit the model there, not here.",
        "schemaVersion": 1,
        "status": "DRAFT",
        "soul": {
            "useShare": share,
            "levels": table,
            "pointsPerLevel": POINTS_PER_LEVEL,
            "fruitPerLevel": FRUIT_PER_LEVEL,
            "attrStart": ATTR_START, "attrSoftCap": ATTR_SOFT, "attrCap": ATTR_CAP,
            "respecFeeByAct": RESPEC_FEE,
            "respecsPerAct": 1,
        },
        # Oriid chose "A lot" on the card (12/03 8:46 PM ET): about +80% at L45 (0.018 a point with seven attributes).
        # 12/09 fold to three stats: Physical drives every weapon; the rate keeps +80% at L45 for a median build.
        "attributes": {
            "damagePerPoint": round(DAMAGE_AT_45 / (44 * POINTS_PER_LEVEL * MAIN_SHARE), 3),
            "weaponStat": {"Slash": "Physical", "Blunt": "Physical", "Pierce": "Physical", "Jab": "Physical", "None": "Physical"},
            "intelligenceDiscountPerPoint": 0.004, "intelligenceDiscountCap": 0.15,
            # 12/09 plan job 8 [DRAFT - Claude], Design C "health, power pool, XP speed": Physical +2 health a point
            # (100 -> ~190 if every point goes there), Magical +1% Ramiri pool a point, Intelligence +1% skill XP a point
            # (to +50%) beside the discount. Fruit perks (fruit_tree.json) add on top.
            "healthPerPhysical": 2, "poolPerMagical": 0.01, "xpPerIntelligence": 0.01, "xpCap": 0.5,
        },
        "strings": {"extraHitAtGrade": 2, "finisherLinkAtGrade": 4, "extraHitDamage": 0.9, "linkDamage": 1.15},
        "quality": {
            "caps": QUALITY_CAP,
            "default": "common",
            "weapons": {
                "street_cleaver": "common", "quarterstaff": "common", "masons_mallet": "common", "knuckle_spikes": "common",
                "hunters_javelin": "common", "rondel_dagger": "common", "guard_pike": "common",
                "knights_sword": "fine", "guard_flechette": "fine", "iron_maul": "fine", "lamplighters_hookblade": "fine",
                "clan_sickle_sword": "fine", "thalor_boarding_spear": "fine", "shadow_needle": "fine", "twin_stilettos": "fine",
                "solari_sunsabre": "master", "shock_baton": "master", "veyra_ore_hammer": "master",
                **{r: "relic" for r in RELICS},
            },
            "reforge": REFORGE,
        },
        "armor": {"slot": "body", "baseGuard": {"plate_vest": 0.10, "warden_hide_coat": 0.12}, "guardCap": 0.5},
        "trust": {
            "thresholds": [30, 60, 85],
            "payoffs": {
                "30": {"perk": "assist", "text": "Steps in when you are down: one free stagger on the foe that dropped you, once a fight."},
                "60": {"perk": "oath_weave", "text": "Sworn: a tandem weave with you (the 0.8 s window stays the same)."},
                "85": {"perk": "keepsake", "text": "Gives you their keepsake (vanity), and the smith raises one grade for free."},
            },
            # keepsakes named by the story thread (vault Claude/story/Companion_keepsakes_v1_OPTION.md, 12/04)
            "gifts": {"saiya": "keepsake_saiya_coin", "rhen": "keepsake_rhen_bead", "kaelin": "keepsake_kaelin_shard", "lirael": "keepsake_lirael_seed", "wade": "keepsake_wade_whetstone"},
        },
        "model": {
            "hoursByAct": HOURS, "hitsPerHour": HITS_PER_HOUR, "questXpByAct": [round(x) for x in q_xp],
            "questMarksByAct": [round(x) for x in q_marks], "soulAtActEnd": [{"xp": int(x), "level": l} for x, l in at_end],
            "questShareOfSoul": round(qshare, 2), "money": rows,
            "wealthScale": "rich 20,000, kingly 100,000 [Oriid Direct - 20:44 - 12/03/2026]",
            "merchant": {k: merchant(rows, v) for k, v in MERCHANT_DAYS.items()},
        },
    }
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as f: json.dump(out, f, indent=2); f.write("\n")
    if "--report" in sys.argv or True:
        print(f"use share {share}  quest share of soul {qshare:.0%}")
        for a, (x, l) in enumerate(at_end): print(f"  act {ACTS[a]}: soul xp {int(x):6d}  level {l:2d} (target {LEVEL_TARGET[a + 1]})")
        for r in rows: print("  ", r)
        for k, v in MERCHANT_DAYS.items():
            print(f"  merchant {k}:", [(r['act'], r['netWorth']) for r in merchant(rows, v)])


if __name__ == "__main__":
    main()
