#!/usr/bin/env python3
"""Balance simulation harness v1 (systems thread 12/03, DRAFT).

Runs N simulated playthroughs for every difficulty x origin x Heart path and reports time to complete, the money
curve by act and the death rate per boss, so tuning has numbers to argue with.

  python3 tools/balance_sim.py                      # 400 runs per cell, report in $TMPDIR/remiris-balance/
  python3 tools/balance_sim.py -n 2000 --seed 7 --out out/   --ngplus 0..7   --coop

What is read from the game data (so a data change moves the report):
  data/bosses/*.json               health, tier, reformMax, rewardMarks, retry.hintAfter / assistAfter
  data/progression/king_fingers.json   the King's guard (evil path)
  data/difficulty/difficulty.json  parryWindow, damageTakenAdult, attackTokens, wardReformSeconds, bossStaggerSeconds,
                                   coopHealthMult, New Game+ per-run steps and caps
  data/economy/loot.json           bossMarksByAct, upkeep, targets (printed beside the results)
  data/economy/prices.json         services (meal, lodging), deathCost, act4Sinks (rebuild pledges, businesses)
  data/items/items.json            healing consumable prices
  data/tests/routes/*.json         quest counts per route (time on the story)
  data/economy/upgrades.json, work_orders.json: weapon costs, armour multiplier, repair share, work-order income by
                                   act (Acts 1-5), salvage per Cult fight
Everything below marked GUESS is a model number with no data behind it yet (no boss damage exists in data: KI-30).
The model is deliberately simple and readable; it is for comparing cells and spotting outliers, not for absolute truth.
"""
import argparse, csv, glob, json, math, os, random, re, statistics, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
V9 = "/mnt/project-files/v9-data/data/economy"


def load(path):
    text = open(path, encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.M))


def data(rel):
    return load(os.path.join(ROOT, rel))


def econ(name):
    p = os.path.join(ROOT, "data/economy", name)
    if not os.path.exists(p): p = os.path.join(V9, name)
    return load(p)


# ---------------------------------------------------------------- data
BOSSES = {os.path.basename(f)[:-5]: load(f) for f in glob.glob(os.path.join(ROOT, "data/bosses/*.json"))}
FINGERS = {f["id"]: f for f in data("data/progression/king_fingers.json")["fingers"]}
DIFF = data("data/difficulty/difficulty.json")
LOOT = data("data/economy/loot.json")
PRICES = data("data/economy/prices.json")
SINKS = PRICES.get("act4Sinks", {})
UPG = econ("upgrades.json")
WORK = econ("work_orders.json")
ITEMS = {i["id"]: i for i in data("data/items/items.json")["items"]}
ROUTES = {os.path.basename(f)[:-5]: load(f) for f in glob.glob(os.path.join(ROOT, "data/tests/routes/*.json"))}

# ---------------------------------------------------------------- model numbers (GUESS unless noted)
M = {
    "playerHealth": 100, "healthPerArmourLevel": 12,           # GUESS (Health.MaxHealth = 100 is built)
    "bladeDamage": 40,                                         # built: Constants.BladeDamage
    "weaponLevelDamage": 0.25,                                 # GUESS: +25% per weapon level above 1
    "swingsPerSecond": 0.8,                                    # GUESS
    "bossDps": {2: 2.4, 3: 3.2, "archon": 4.0},                # GUESS, calibrated so a median Harsh player loses the first try at the first Keeper about half the time
    "learnPerAttempt": 0.04, "assistAvoid": 0.10,              # GUESS: a retry teaches; the assist after N deaths
    "healsPerAct": [2, 3, 4, 5, 5], "healAmount": 40, "healItem": "herbal_salve",
    "retryWalkSeconds": 90, "minutesPerQuest": 9.0,            # GUESS: story time per quest step, travel included
    "fightsPerAct": [8, 15, 20, 15, 4],                         # Cult fights (economy doc)
    "daysPerAct": [5, 8, 10, 7, 2],                             # economy doc
    "livingPerDay": 16, "livingPerDayHome": 6,                  # meal + lodging (prices.json services), at home: meal only
    "startMarks": {"family": 60, "orphan": 15, "escaped": 0},  # GUESS: no start purse in data yet (KI-31)
    "originSkill": {"family": 0.0, "orphan": 0.0, "escaped": 0.03},  # GUESS: Escaped starts with fight training
    "skillMean": 0.5, "skillSd": 0.15,                          # player skill 0..1
    "sideWork": {"good": 1.0, "neutral": 1.0, "evil": 0.7},    # GUESS: evil players lose some work orders (standing)
    "evilTake": 0.15,                                           # GUESS: evil path robs: +15% income from crime
}
ACT_OF = {"pyre": 1, "hoarfrost": 2, "volt": 2, "aqua": 3, "thrum": 3, "dawnlight": 4, "draw": 4}
KEEPER = {"pyre": "keeper_cinder_warden", "hoarfrost": "keeper_rime_bride", "volt": "keeper_linesman",
          "aqua": "keeper_drowned_mercy", "thrum": "keeper_bellwright", "dawnlight": "keeper_kings_shadow"}
PRIESTS = ["hunt_shepherd", "hunt_almoner", "hunt_reader", "hunt_chandler", "hunt_mender"]

# Heart paths -> the boss list in play order (act, id). From the route "about" lines: good = main (every labyrinth both
# sides, every priest), neutral = the Watch shape plus Draw, evil = the Iron road (story labyrinths, two Trials, the
# priests spared at their Stand, the King's guard fought instead).
def boss_plan(path):
    plan = []
    labs = {"good": list(ACT_OF), "neutral": ["pyre", "hoarfrost", "volt", "aqua", "thrum", "dawnlight", "draw"],
            "evil": ["pyre", "hoarfrost", "volt", "aqua", "dawnlight"]}[path]
    trials = {"good": labs, "neutral": [], "evil": ["pyre", "volt"]}[path]
    for lab in labs:
        if lab in KEEPER: plan.append((ACT_OF[lab], KEEPER[lab]))
        if lab in trials: plan.append((ACT_OF[lab], "trial_" + lab))
    plan.append((2, "hunt_thunderhoof"))
    if path != "evil":
        for i, p in enumerate(PRIESTS): plan.append((3 if i < 3 else 4, p))
        plan.append((4, "army_wade")); plan.append((4, "archon_cassius"))
    else:
        alive = [f for f in FINGERS if not FINGERS[f].get("diesInPrologue") and f.split("_")[-1] not in ("rook", "arden", "fane")]
        for i, f in enumerate(alive): plan.append((3 if i < 4 else 4, f))
        plan.append((4, "hunt_azure_drake"))
    return sorted(plan, key=lambda x: x[0])


def boss(id_):
    if id_ in BOSSES: return BOSSES[id_]
    f = FINGERS[id_]
    return {"id": id_, "health": f["health"], "tier": f["tier"], "reformMax": 2 if f["tier"] == 3 else 0,
            "rewardMarks": f.get("rewardMarks", 150), "retry": {"hintAfter": 2, "assistAfter": 4}, "kind": "king_finger"}


ROUTE_FOR = {"good": "main", "neutral": "watch", "evil": "evil"}
TARGET_WEAPON = [2, 3, 4, 5, 5]   # loot.json targets
TARGET_ARMOUR = [1, 2, 3, 4, 4]


def ng_mult(run, kind):
    pr = DIFF["ngplus"]["perRun"]
    if run <= 0: return 1.0
    if kind == "health": return 1 + min(pr["healthCapPct"], pr["enemyHealthPct"] * run) / 100
    return 1 + min(pr["damageCapPct"], pr["enemyDamagePct"] * run) / 100


# ---------------------------------------------------------------- one playthrough
def play(rng, diff, origin, path, ngplus=0, coop=False):
    row = DIFF["rows"][diff]
    skill = min(0.95, max(0.05, rng.gauss(M["skillMean"], M["skillSd"]) + M["originSkill"][origin]))
    marks = M["startMarks"][origin]; weapon = 1; armour = 0; home = None
    heal_price = ITEMS.get(M["healItem"], {"price": 15})["price"]
    route = ROUTES.get(ROUTE_FOR[path], {})
    quests = len(route.get("quests", [])) or 100
    minutes = quests * M["minutesPerQuest"] * rng.uniform(0.85, 1.2)
    curve = []; deaths = {}; attempts = {}; fight_minutes = 0.0; sinks_bought = {}
    plan = boss_plan(path)
    for act in range(1, 6):
        # --- income for the act
        a = act - 1
        byAct = WORK["expectedTotalByAct"]
        work = (byAct[a] if a < len(byAct) else byAct[-1] * 0.3) * M["sideWork"][path]
        lo, hi = (WORK["salvagePerCultFight"] + [WORK["salvagePerCultFight"][-1]])[a]
        salvage = sum(rng.uniform(lo, hi) for _ in range(M["fightsPerAct"][a]))
        income = (work + salvage) * (1 + (M["evilTake"] if path == "evil" else 0)) * rng.uniform(0.8, 1.15)
        marks += income
        # --- living
        days = M["daysPerAct"][a]
        marks -= days * (M["livingPerDayHome"] if home else M["livingPerDay"])
        if home: marks -= days / 7 * LOOT["upkeep"].get(home, 0)
        # --- spending toward the act's targets (greedy, keep 50 spare): once when the act's money is in, once after its bosses
        def shop():
            nonlocal marks, weapon, armour, home
            wl = {r["level"]: r["cost"] for r in UPG["weapon"]}
            while weapon < TARGET_WEAPON[a] and marks - wl[weapon + 1] >= 50: weapon += 1; marks -= wl[weapon]
            while armour < TARGET_ARMOUR[a] and marks - wl[armour + 1] * UPG["armourCostMult"] >= 50:
                armour += 1; marks -= wl[armour] * UPG["armourCostMult"]
            if act == 2 and not home and marks >= 800 + 200: home = "flat"; marks -= 800
            if act == 3 and home != "townhouse" and marks >= 3000 + 300: home = "townhouse"; marks -= 3000
            # Act 4 sinks (prices.json act4Sinks): pledges to rebuild the broken districts, then a business; keep a reserve
            if act == 4:
                for sink in SINKS.get("items", []):
                    if rng.random() > sink.get("takeShare", 1.0): continue
                    cost = sink["cost"]
                    while marks - cost >= SINKS.get("reserve", 1000) and sinks_bought.get(sink["id"], 0) < sink.get("count", 1):
                        marks -= cost; sinks_bought[sink["id"]] = sinks_bought.get(sink["id"], 0) + 1
        shop()
        # --- bosses of this act
        for act_of, bid in plan:
            if act_of != act: continue
            b = boss(bid)
            if not b.get("health"): continue
            n, won = 0, False
            hint, assist = b.get("retry", {}).get("hintAfter", 2), b.get("retry", {}).get("assistAfter", 4)
            hp_boss = b["health"] * ng_mult(ngplus, "health") * (DIFF["coopHealthMult"] if coop else 1)
            dps_in = M["bossDps"]["archon" if b.get("kind") == "archon" else min(3, max(2, b.get("tier", 3)))]
            dps_in *= row["damageTakenAdult"] * ng_mult(ngplus, "damage") * (0.6 if coop else 1.0)
            while not won and n < 40:
                n += 1
                learn = min(0.25, M["learnPerAttempt"] * (n - 1))
                avoid = 0.40 + 0.6 * (skill - 0.5) + (row["parryWindow"] - 0.2) * 1.5 + learn + (M["assistAvoid"] if n > assist else 0)
                avoid = min(0.92, max(0.05, avoid))
                dps_out = M["bladeDamage"] * (1 + M["weaponLevelDamage"] * (weapon - 1)) * M["swingsPerSecond"] * (0.35 + 0.4 * skill) * (2 if coop else 1)
                reforms = b.get("reformMax", 0)
                t = hp_boss / dps_out + reforms * row["wardReformSeconds"] * 0.5 - b.get("staggerSeconds", 4) * (row["bossStaggerSeconds"] - 4) * 0.5
                taken = dps_in * (1 - avoid) * t * math.exp(rng.gauss(0, 0.25))
                pool = M["playerHealth"] + M["healthPerArmourLevel"] * armour + M["healsPerAct"][a] * M["healAmount"]
                fight_minutes += (min(t, t * pool / max(taken, 1)) + (0 if taken <= pool else M["retryWalkSeconds"])) / 60
                heals_used = min(M["healsPerAct"][a], max(0, math.ceil((taken - M["playerHealth"]) / M["healAmount"])))
                marks -= heals_used * heal_price
                if taken <= pool: won = True
                else: deaths[bid] = deaths.get(bid, 0) + 1
            attempts[bid] = n
            marks += b.get("rewardMarks", 0)
        shop()
        marks -= UPG["repairShareOfLast"] * {r["level"]: r["cost"] for r in UPG["weapon"]}[weapon] * days / 3
        curve.append(round(marks))
    hours = (minutes + fight_minutes) / 60
    return {"hours": hours, "curve": curve, "deaths": deaths, "attempts": attempts, "weapon": weapon, "armour": armour,
            "home": home or "", "broke": any(c < 0 for c in curve), "sinks": sinks_bought}


# ---------------------------------------------------------------- driver
def pct(xs, p):
    xs = sorted(xs); return xs[min(len(xs) - 1, int(p * len(xs)))] if xs else 0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("-n", type=int, default=400); ap.add_argument("--seed", type=int, default=12032026)
    ap.add_argument("--out", default=os.path.join(os.environ.get("TMPDIR", "/tmp"), "remiris-balance"))
    ap.add_argument("--ngplus", type=int, default=0); ap.add_argument("--coop", action="store_true")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    rng = random.Random(a.seed)
    cells = []; boss_rows = {}
    for diff in DIFF["rows"]:
        for origin in M["startMarks"]:
            for path in ("good", "neutral", "evil"):
                runs = [play(rng, diff, origin, path, a.ngplus, a.coop) for _ in range(a.n)]
                hours = [r["hours"] for r in runs]
                curve = [round(statistics.median(r["curve"][i] for r in runs)) for i in range(5)]
                cell = {"difficulty": diff, "origin": origin, "path": path, "runs": a.n,
                        "hoursMedian": round(statistics.median(hours), 1), "hoursP10": round(pct(hours, 0.1), 1), "hoursP90": round(pct(hours, 0.9), 1),
                        "marksByAct": curve, "brokeShare": round(sum(r["broke"] for r in runs) / a.n, 3),
                        "weaponEnd": round(statistics.mean(r["weapon"] for r in runs), 2),
                        "townhouseShare": round(sum(r["home"] == "townhouse" for r in runs) / a.n, 3),
                        "deathsPerRun": round(statistics.mean(sum(r["deaths"].values()) for r in runs), 1)}
                cells.append(cell)
                for r in runs:
                    for bid, n in r["attempts"].items():
                        k = (diff, bid); s = boss_rows.setdefault(k, [0, 0, 0])
                        s[0] += 1; s[1] += n - 1; s[2] += (n > 1)
    with open(os.path.join(a.out, "cells.csv"), "w", newline="") as f:
        w = csv.writer(f); w.writerow(["difficulty", "origin", "path", "runs", "hours_p10", "hours_median", "hours_p90", "marks_act1", "marks_act2", "marks_act3", "marks_act4", "marks_act5", "broke_share", "weapon_end", "townhouse_share", "deaths_per_run"])
        for c in cells: w.writerow([c["difficulty"], c["origin"], c["path"], c["runs"], c["hoursP10"], c["hoursMedian"], c["hoursP90"], *c["marksByAct"], c["brokeShare"], c["weaponEnd"], c["townhouseShare"], c["deathsPerRun"]])
    bosses = []
    for (diff, bid), (fought, deaths, died_once) in sorted(boss_rows.items()):
        bosses.append({"difficulty": diff, "boss": bid, "fights": fought, "deathsPerFight": round(deaths / fought, 2), "diedAtLeastOnce": round(died_once / fought, 3)})
    with open(os.path.join(a.out, "bosses.csv"), "w", newline="") as f:
        w = csv.writer(f); w.writerow(["difficulty", "boss", "fights", "deaths_per_fight", "died_at_least_once"])
        for b in bosses: w.writerow([b["difficulty"], b["boss"], b["fights"], b["deathsPerFight"], b["diedAtLeastOnce"]])
    summary = {"seed": a.seed, "runsPerCell": a.n, "ngplus": a.ngplus, "coop": a.coop, "model": M, "cells": cells, "bosses": bosses,
               "targets": LOOT.get("targets", [])}
    json.dump(summary, open(os.path.join(a.out, "summary.json"), "w"), indent=1)
    # console
    print(f"[balance] {len(cells)} cells x {a.n} runs, seed {a.seed}, ngplus {a.ngplus}, coop {a.coop} -> {a.out}")
    print(f"{'difficulty':8} {'origin':8} {'path':8} {'hours p10/med/p90':>18} {'marks by act (median)':>34} {'broke':>6} {'deaths':>6}")
    for c in cells:
        print(f"{c['difficulty']:8} {c['origin']:8} {c['path']:8} {c['hoursP10']:>5}/{c['hoursMedian']:>5}/{c['hoursP90']:>5}  {str(c['marksByAct']):>34} {c['brokeShare']:>6} {c['deathsPerRun']:>6}")
    worst = sorted((b for b in bosses), key=lambda b: -b["diedAtLeastOnce"])[:8]
    print("hardest bosses (share of fights with at least one death):")
    for b in worst: print(f"  {b['difficulty']:7} {b['boss']:24} {b['diedAtLeastOnce']:.0%}  ({b['deathsPerFight']} deaths/fight)")


if __name__ == "__main__":
    sys.exit(main())
