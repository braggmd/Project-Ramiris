#!/usr/bin/env python3
"""Rebuild data/platform/achievements.json from the story thread's list (vault Claude/scripts/text/achievements.json).

Usage: python3 tools/gen_achievements.py <vault achievements.json>

Rows already in the platform file keep their rule, api and icons; new rows take their rule from NEW_RULES below
(the story list's "when" is prose). Combat and elements events unlock through achievement.<name> flags that the
owning code sets. Also copies the story list to data/text/achievements.json.
"""
import json, re, sys, shutil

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
    if missing:
        sys.exit("no rule for: " + ", ".join(missing))
    plat["count"] = len(out)
    plat["source"] = "tools/gen_achievements.py from story Claude/scripts/text/achievements.json"
    plat["achievements"] = out
    with open(plat_path, "w", encoding="utf-8") as f:
        json.dump(plat, f, indent=1, ensure_ascii=False); f.write("\n")
    shutil.copyfile(src, "data/text/achievements.json")
    print(f"{len(out)} achievements ({len(out) - len(have)} new)")


if __name__ == "__main__":
    main()
