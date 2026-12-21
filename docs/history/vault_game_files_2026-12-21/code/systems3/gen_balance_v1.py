"""Balance pass v1 (systems 12/03, DRAFT): applies the balance harness findings to the game data. Idempotent.
Usage: python3 gen_balance_v1.py REPO_ROOT [PYRE PRIEST CASSIUS W1 W2 W3 W4 W5]"""
import json, os, sys
R = sys.argv[1]
a = [int(x) for x in sys.argv[2:]] or [1600, 3000, 4800, 400, 1100, 2600, 3500, 900]
PYRE, PRIEST, CASSIUS, W = a[0], a[1], a[2], a[3:8]
NOTE = "balance pass v1 (systems 12/03, tools/balance_sim.py; doc Balance_pass_v1)"
def edit(rel, fn):
    p = os.path.join(R, rel); d = json.load(open(p)); fn(d)
    with open(p, "w") as f: json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")
def boss(id_, **kv):
    def f(d):
        for k, v in kv.items(): d[k] = v
        d["balance"] = NOTE
    edit(f"data/bosses/{id_}.json", f)
boss("trial_pyre", health=PYRE)
for p in ["hunt_shepherd", "hunt_almoner", "hunt_reader", "hunt_chandler", "hunt_mender"]: boss(p, health=PRIEST)
boss("archon_cassius", health=CASSIUS)
def tiers(d):
    for t in d["tiers"]:
        if t["id"] == "priest_finger": t["health"] = [PRIEST, PRIEST + 4 * 150]; t["balance"] = NOTE
        if t["id"] == "archon": t["health"] = CASSIUS; t["balance"] = NOTE + ": stays the hardest fight; no longer 1.6x the strongest finger"
edit("data/progression/boss_tiers.json", tiers)
def work(d):
    d["expectedTotalByAct"] = W
    d["payByAct"] = {k: (v + [v[-1]])[:5] for k, v in d["payByAct"].items()}
    d["salvagePerCultFight"] = (d["salvagePerCultFight"] + [d["salvagePerCultFight"][-1]])[:5]
    d["balance"] = NOTE + ": Acts 1-5; Act 3 and 4 trimmed so spare money lands near the economy targets, Act 5 paid explicitly"
edit("data/economy/work_orders.json", work)
def prices(d):
    d["act4Sinks"] = {
        "note": NOTE + ": Act 4 breaks the city; money now has somewhere to go. Pledges rebuild a district's lamps, market and "
                "gate (supply back to normal a day sooner, the district's standing +1 step, its Act 5 street life returns). "
                "Businesses pay back in Act 5. All prices DRAFT",
        "reserve": 1000,
        "items": [
            {"id": "rebuild_pledge", "cost": 600, "count": 7, "takeShare": 0.8, "what": "one broken district rebuilt (seven districts)"},
            {"id": "weapon_resonance_flawless", "cost": 200, "count": 3, "takeShare": 0.6, "what": "flawless shard set at the Resonant bench (upgrades.json)"},
            {"id": "tavern", "cost": 5000, "count": 1, "takeShare": 0.35, "what": "property.json business"},
            {"id": "workshop", "cost": 2500, "count": 1, "takeShare": 0.35, "what": "property.json business"},
            {"id": "estate", "cost": 10000, "count": 1, "takeShare": 0.2, "what": "property.json home"},
        ]}
edit("data/economy/prices.json", prices)
print("balance v1:", PYRE, PRIEST, CASSIUS, W)
