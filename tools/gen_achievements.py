#!/usr/bin/env python3
"""Rebuild data/platform/achievements.json from the story thread's list (vault Claude/scripts/text/achievements.json).

Usage: python3 tools/gen_achievements.py <vault achievements.json>   (or data/text/achievements.json, its copy)

Rows already in the platform file keep their rule, api and icons; new rows take their rule from NEW_RULES below
(the story list's "when" is prose). Combat and elements events unlock through achievement.<name> flags that the
owning code sets. Also copies the story list to data/text/achievements.json.
"""
import json, os, re, sys, shutil

POWERS = ["pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight"]
NEW_RULES = {
    "cb_yard": {"any": ["ob.yard.done"]},
    "cb_deflect": {"any": ["achievement.deflect"]},
    "cb_deflect_ten": {"any": ["achievement.deflect_ten"]},
    "cb_perilous": {"any": ["achievement.perilous"]},
    "cb_guard_break": {"any": ["achievement.guard_break"]},
    "cb_weave": {"any": ["achievement.weave.*"]},
    "cb_weave_all": {"all": [f"achievement.weave.{p}" for p in POWERS]},
    "cb_finisher_weave": {"any": ["achievement.finisher_weave"]},
    "cb_warden": {"any": ["achievement.warden_clean"]},
    "cb_linesman": {"any": ["achievement.linesman"]},
    "cb_bride": {"any": ["labyrinth.hoarfrost.keeper", "achievement.bride"]},
    "cb_hands": {"any": ["achievement.cross_hands"]},
    "cb_twin": {"any": ["achievement.twin_cast"]},
    "cb_smith": {"any": ["achievement.smith"]},
    "cb_storied": {"any": ["achievement.storied"]},
    "el_steam": {"any": ["achievement.steam"]},
    "el_conduct": {"any": ["achievement.conduct"]},
    "el_metal": {"any": ["achievement.metal"]},
    "el_shatter": {"any": ["achievement.shatter"]},
    "el_brittle": {"any": ["achievement.brittle"]},
    "el_wildfire": {"any": ["achievement.wildfire"]},
    "el_black_ice": {"any": ["achievement.black_ice"]},
    "el_sludge": {"any": ["achievement.sludge"]},
    "el_flash": {"any": ["achievement.flash"]},
    "el_glyphs": {"any": ["achievement.glyphs"]},
    "el_grammar_ten": {"any": ["achievement.grammar_ten"]},
    "el_rain": {"any": ["achievement.rain_chain"]},
    "wd_forage": {"any": ["achievement.forage"]},
    "wd_trophy": {"any": ["achievement.trophy_shelved"]},
    "wd_drake": {"any": ["found.trophy_azure_drake"]},
    "wd_thunderhoof": {"any": ["found.trophy_thunderhoof"]},
}

# [DRAFT - Claude] quests thread 12/04: feats from the run's fight record (Systems/RunStats sets the flags), the
# Provings, and New Game+. Not in the story list; appended after it. Names say nothing of which ending is which.
EXTRA = [
    {"id": "cb_parry_hundred", "group": "Combat", "name": "A Hundred Turned Aside", "desc": "Deflect a hundred blows in one life.",
     "when": "stats.deflects >= 100", "rule": {"any": ["achievement.parry_100"]}},
    {"id": "cb_finisher_fifty", "group": "Combat", "name": "Closing Words", "desc": "Land fifty finishers in one life.",
     "when": "stats.finishers >= 50", "rule": {"any": ["achievement.finisher_50"]}},
    {"id": "cb_duel", "group": "Combat", "name": "Honour Answered", "desc": "Win a duel against a Warden captain.",
     "when": "a captain duel won", "rule": {"any": ["achievement.duel_won"]}},
    {"id": "cb_hulk_hands", "group": "Combat", "name": "Every Hand Read", "desc": "Bring down a bare-handed, a clawed and a shielded Hulk.",
     "when": "each Hulk hand down", "rule": {"all": ["achievement.hulk.empty", "achievement.hulk.claw", "achievement.hulk.shield"]},
     "progress": ["achievement.hulk.empty", "achievement.hulk.claw", "achievement.hulk.shield"]},
    {"id": "cb_bounty", "group": "Combat", "name": "Paid Work", "desc": "Collect a bounty from the work board.",
     "when": "work.first_paid", "rule": {"any": ["work.first_paid"]}},
    {"id": "lb_proving", "group": "Labyrinths", "name": "Proven", "desc": "Win a Proving in a cleared labyrinth.",
     "when": "labyrinth.*.proving", "rule": {"any": ["labyrinth.*.proving"]}},
    {"id": "lb_proving_all", "group": "Labyrinths", "name": "Seven Times Proven", "desc": "Win the Proving in all seven labyrinths.", "hidden": True,
     "when": "every labyrinth.<id>.proving", "rule": {"all": [f"labyrinth.{p}.proving" for p in POWERS]},
     "progress": [f"labyrinth.{p}.proving" for p in POWERS]},
    {"id": "en_three", "group": "Endings", "name": "Three Roads", "desc": "See three different endings.", "hidden": True,
     "when": "three endings seen", "rule": {"any": ["achievement.endings_three"]}},
    {"id": "ng_carry", "group": "Endings", "name": "What the Body Remembers", "desc": "Begin a new life carrying a power from the last.", "hidden": True,
     "when": "carried.* after a rebirth", "rule": {"any": ["carried.*"]}},
    {"id": "ng_third", "group": "Endings", "name": "Third Life", "desc": "Begin a third life (New Game+ twice).", "hidden": True,
     "when": "ngplus.run >= 2", "rule": {"any": ["achievement.ng_third_life"]}},
]


def load(path):
    t = open(path, encoding="utf-8").read()
    t = re.sub(r"^\s*//.*$", "", t, flags=re.M)
    return json.loads(t)


def main():
    src = sys.argv[1]
    story = load(src)
    plat_path = "data/platform/achievements.json"
    plat = load(plat_path)
    have = {a["id"]: a for a in plat["achievements"]}
    out, missing = [], []
    for a in story["achievements"]:
        old = have.get(a["id"])
        row = {
            "id": a["id"], "api": "ACH_" + a["id"].upper(), "group": a["group"], "name": a["name"], "desc": a["desc"],
            "hidden": a.get("hidden", False), "when": a["when"],
        }
        if old:
            row["api"] = old["api"]
            for k in ("rule", "progress"):
                if k in old: row[k] = old[k]
        elif a["id"] in NEW_RULES:
            row["rule"] = NEW_RULES[a["id"]]
        else:
            missing.append(a["id"])
            continue
        row["icon"] = f"achievements/{a['id']}.jpg"
        row["iconLocked"] = f"achievements/{a['id']}_locked.jpg"
        out.append(row)
    for a in EXTRA:
        row = {k: a[k] for k in ("id", "group", "name", "desc", "when")}
        row = {"id": a["id"], "api": "ACH_" + a["id"].upper(), **{k: row[k] for k in ("group", "name", "desc")}, "hidden": a.get("hidden", False), "when": a["when"], "rule": a["rule"]}
        if "progress" in a: row["progress"] = a["progress"]
        row["icon"] = f"achievements/{a['id']}.jpg"
        row["iconLocked"] = f"achievements/{a['id']}_locked.jpg"
        out.append(row)
    if missing:
        sys.exit("no rule for: " + ", ".join(missing))
    plat["count"] = len(out)
    plat["source"] = "tools/gen_achievements.py from story Claude/scripts/text/achievements.json"
    plat["achievements"] = out
    with open(plat_path, "w", encoding="utf-8") as f:
        json.dump(plat, f, indent=1, ensure_ascii=False); f.write("\n")
    if os.path.abspath(src) != os.path.abspath("data/text/achievements.json"):
        shutil.copyfile(src, "data/text/achievements.json")
    print(f"{len(out)} achievements ({len(out) - len(have)} new)")


if __name__ == "__main__":
    main()
