#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04 quest-flow audit. Writes the map pin ("where") into quests that had none, and
per-step "where" for steps that happen somewhere other than the quest's home. QuestTracker.Pin reads the current step's
where first, then the place an at: step waits on, then the quest's where. Only places, districts, waystones or regions
on data/world/map.json. Quests not listed here still have no pin: the main story's (story thread to place), Hessa's
reprisal, the Syndicates, the Verdant Kin and the Chandler (asked of the story thread).
Run: python3 tools/gen_quest_pins.py
"""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# quest id: (quest where, {step id: step where})
PINS = {
    "q_faction_grove_wardens": ("whispering_groves", {"door": "gr_blight"}),
    "q_faction_guard": ("lumen_ring", {}),
    "q_faction_houses": ("civic_heart", {}),
    "q_faction_scholars": ("inkward", {}),
    "q_faction_sea_groups": ("azure_expanse", {"door": "w_saltmouth"}),
    "q_faction_veiled_flame": ("w_old_castle", {"errand": "warrenrow"}),
    "q_faction_windborne": ("endless_reach", {"errand": "w_riders_camp"}),
    "q_hunt_almoner": ("warrenrow", {}),
    "q_hunt_reader": ("inkward", {}),
    "q_hunt_mender": ("w_menders_lab", {"seed": "w_lab_aqua"}),
    "q_hunt_shepherd": ("citadel_spine", {"seed": "endless_reach"}),
}


def main():
    m = json.load(open(os.path.join(ROOT, "data/world/map.json"), encoding="utf-8"))
    known = {p["id"] for p in m["places"]} | {d["id"] for d in m["districts"]} | {w["id"] for w in m["waystones"]} | {r["id"] for r in m["regions"]} | set(m["where"])
    n = 0
    for qid, (where, steps) in PINS.items():
        p = os.path.join(ROOT, "data/quests", qid + ".json")
        raw = open(p, encoding="utf-8").read()
        head = "".join(l.strip() + "\n" for l in raw.splitlines() if l.lstrip().startswith("//"))   # keep every comment, above the object
        q = json.loads(re.sub(r"^\s*//.*$", "", raw, flags=re.M))
        assert where in known, (qid, where)
        q["where"] = where
        for s in q["steps"]:
            if s["id"] in steps:
                assert steps[s["id"]] in known, (qid, s["id"])
                s["where"] = steps[s["id"]]
        assert all(any(s["id"] == k for s in q["steps"]) for k in steps), qid
        with open(p, "w", encoding="utf-8") as fh: fh.write(head + json.dumps(q, indent=2, ensure_ascii=False) + "\n")
        n += 1
    print(f"pins written into {n} quests")


if __name__ == "__main__":
    main()
