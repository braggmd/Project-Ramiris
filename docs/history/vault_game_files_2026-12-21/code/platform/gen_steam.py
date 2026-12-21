#!/usr/bin/env python3
"""Build data/platform/achievements.json from the story thread's Claude/scripts/text/achievements.json (DRAFT, systems).

Usage: python3 gen_steam.py <story achievements.json> <repo root>

The story file says *when* in words; this turns each "when" into a rule the game can check:
  {"any": [...]} / {"all": [...]} of terms; a term is a flag, a flag with one * for one id part ("labyrinth.*.trial"),
  "talk:<id>" (a talk that ended this session), or a nested rule. {"achievements": [...]} = other unlocks (Steam keeps them
  across New Game+). "progress": the list Steam shows as n / N.
Steam API names are ACH_<ID>. Names and descriptions stay the story thread's; Luna polishes them there.
"""
import json, re, sys

POWERS = ["pyre", "hoarfrost", "volt", "aqua", "thrum", "dawnlight", "draw"]
ENDINGS = {"ascension": "ascension", "final_king": "the_final_king", "redemption": "redemption", "parting": "the_parting",
           "watch": "the_watch", "iron": "iron_seal", "unmaking": "the_unmaking", "damnation": "damnation", "saiya": "saiyas_ascension"}
RAIDS = ["ash_hounds", "grey_choir", "tallow_men", "redcaps", "last_tithe"]
COMPANIONS = ["kaelin", "lirael", "rhen", "saiya", "wade"]
PRIESTS = ["shepherd", "reader", "chandler", "almoner", "mender"]


def cs(cid):
    return f"cutscene.{cid}.seen"


def rule_for(a):
    i, w = a["id"], a["when"].strip()
    if i.startswith("en_") and i[3:] in ENDINGS:
        e = ENDINGS[i[3:]]
        return {"any": [cs("cs_end_" + i[3:]), "campaign.ending." + e, "ngplus.seen." + e]}, None
    special = {
        "en_all": ({"achievements": ["en_" + k for k in ENDINGS]}, ["en_" + k for k in ENDINGS]),
        "en_reborn": ({"any": [cs("ng_wake"), "talk:ng_wake"]}, None),
        "lb_seven": ({"all": ["power." + p for p in POWERS]}, ["power." + p for p in POWERS]),
        "lb_trial_first": ({"any": ["labyrinth.*.trial"]}, None),
        "lb_trial_all": ({"all": [f"labyrinth.{p}.trial" for p in POWERS]}, [f"labyrinth.{p}.trial" for p in POWERS]),
        "lb_own_step": ({"any": ["labyrinth.*.own_step"]}, None),
        "lb_echo_all": ({"all": [f"labyrinth.{p}.echo" for p in POWERS]}, [f"labyrinth.{p}.echo" for p in POWERS]),
        "pw_brim": ({"any": ["emb.*.depth=brim", "ws.emb.*.depth=brim"]}, None),
        "pw_two": ({"any": ["talk:emb_two_at_once", cs("emb_two_at_once"), "achievement.veiled_edge"]}, None),
        "pw_ward": ({"any": ["achievement.ward_answered", "achievement.ward_broken"]}, None),
        "pw_finisher": ({"any": ["achievement.finisher"]}, None),
        "cu_spared": ({"any": ["campaign.priest.spared.*"]}, None),
        "cu_raid_one": ({"any": ["raid.*.ended"]}, None),
        "cu_raid_all": ({"all": [f"raid.{r}.ended" for r in RAIDS]}, [f"raid.{r}.ended" for r in RAIDS]),
        # chain ends are value flags (chain.<id>.end=<how>, story 12/03): any ending counts
        "ci_lender": ({"any": ["chain.lender.end=*"]}, None),
        "ci_stacks": ({"any": ["chain.stacks.end=*"]}, None),
        "ci_king": ({"any": ["chain.king.end=*"]}, None),
        "ci_home": ({"any": ["home.owned.*"]}, None),
        "ci_cards": ({"any": ["achievement.tavern_win"]}, None),
        "ex_regions": ({"any": ["achievement.regions.all"]}, None),
        "ex_storm": ({"any": ["edge.storm.survived"]}, None),
        "co_oath": ({"any": ["companion.*.oath"]}, None),
        "co_all_loyal": ({"all": [f"companion.{c}.loyal" for c in COMPANIONS] + [{"any": ["campaign.ending.*"]}]}, None),
        "cp_join": ({"any": ["achievement.coop_join"]}, None),
        "cp_revive": ({"any": ["achievement.coop_revive"]}, None),
        "cp_lab": ({"any": ["achievement.coop_labyrinth"]}, None),
        "cp_keeper": ({"any": ["achievement.coop_keeper"]}, None),
        "cp_tether": ({"any": ["achievement.coop_tether"]}, None),
    }
    if i in special:
        return special[i]
    m = re.fullmatch(r"(\S+) played", w)
    if m:
        return {"any": [cs(m.group(1))]}, None
    if " or " in w:
        return {"any": [t.strip() for t in w.split(" or ")]}, None
    if re.fullmatch(r"[a-z0-9_.=]+", w):
        return {"any": [w]}, None
    raise SystemExit(f"no rule for {i}: {w}")


def main():
    src, repo = sys.argv[1], sys.argv[2]
    d = json.loads(re.sub(r"^\s*//.*$", "", open(src).read(), flags=re.M))
    out = []
    for a in d["achievements"]:
        rule, prog = rule_for(a)
        row = {"id": a["id"], "api": "ACH_" + a["id"].upper(), "group": a["group"], "name": a["name"], "desc": a["desc"],
               "hidden": bool(a["hidden"]), "when": a["when"], "rule": rule,
               "icon": f"achievements/{a['id']}.jpg", "iconLocked": f"achievements/{a['id']}_locked.jpg"}
        if prog:
            row["progress"] = prog
        if a["group"].lower().startswith("co-op") or a["id"].startswith("cp_"):
            row["bothSeats"] = True
        out.append(row)
    doc = {"schemaVersion": 1, "status": "DRAFT", "source": "systems thread gen_steam.py from story Claude/scripts/text/achievements.json",
           "note": "Steam API names ACH_<ID>; icons are placeholders (256x256 jpg, locked = grey), uploaded in Steamworks, never committed",
           "count": len(out), "achievements": out}
    with open(f"{repo}/data/platform/achievements.json", "w") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print("wrote", len(out))


if __name__ == "__main__":
    main()
