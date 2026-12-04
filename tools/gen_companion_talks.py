#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04, companion quest pass. Writes data/companions/talk_rules.json: when each
companion talk plays (Systems/CompanionTalks.cs reads it), and imports the story thread's companion files the game did
not have yet: the five personal quests (q_comp_*), their fight talks (qd_enc_pq_*) and the 20 trust-gated pair
conversations for camp and road (cb_<a>_<b>_1/2).

The audit found (vault Claude/systems/Companion_quest_pass_v1_OPTION.md): camp talks, personal-quest openers, the
romance track and the pair conversations were written but nothing played them; the queued reactions (CompanionRules)
were never handed out at a rest; the personal quests' place scenes had no trigger; and the personal quests were Act 3
only, so a late opener (Kaelin's needs her oath) fell outside its act. Rules here, from the story thread's PLAY_WHEN:

  rest   at a rest ("rest.*" flag) with the companion in the party; one talk a rest, in the priority order below
  walk   on the road, both in the party, 20 s with no fight; one a walk gap
  at     the player reaches a map place or district while the quest step is current
  after  straight after a fight is won (or a talk ends)
Bond tier = the trust word (Wary 1, Steady 2, Close 3, Sworn 4). Romance talks also need AgeStage.RomanceAllowed and
never gate anything; the night cuts to black (fade-to-black, Oriid 12/02). Run: python3 tools/gen_companion_talks.py
"""
import json, os, re, shutil

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STORY = "/mnt/project-files/v9-plan/scripts"
COMPS = ["saiya", "rhen", "kaelin", "lirael", "wade"]
PAIRS = [("saiya", "rhen"), ("saiya", "kaelin"), ("saiya", "lirael"), ("saiya", "wade"), ("rhen", "kaelin"), ("rhen", "lirael"),
         ("rhen", "wade"), ("kaelin", "lirael"), ("kaelin", "wade"), ("lirael", "wade")]
PQ = {"saiya": "q_comp_saiya_hummer", "rhen": "q_comp_rhen_riders_road", "kaelin": "q_comp_kaelin_mothers_day",
      "lirael": "q_comp_lirael_four", "wade": "q_comp_wade_name_spared"}
# where each personal quest's second scene plays (a map place or district); two places added to the map for it
PQ_PLACE = {"saiya": "inkward", "rhen": "w_riders_camp", "kaelin": "gr_post", "lirael": "w_menders_lab", "wade": "w_old_castle"}
# what opens each personal quest (PLAY_WHEN): the camp talk heard, plus the Test or the oath
PQ_OPEN = {"saiya": ["scene.ct_saiya_2", "companion.saiya.test"], "rhen": ["scene.ct_rhen_3"], "kaelin": ["scene.ct_kaelin_4", "companion.kaelin.oath"],
           "lirael": ["scene.ct_lirael_3"], "wade": ["companion.wade.oath"]}
PQ_FIGHT = {"saiya": "enc_pq_saiya", "rhen": "enc_pq_rhen", "lirael": "enc_pq_lirael"}
PQ_ACTS = {"saiya": ["3", "4", "5"], "rhen": ["3", "4", "5"], "kaelin": ["3", "4", "5"], "lirael": ["3", "4", "5"], "wade": ["4", "5"]}

PRIORITY = {"fw": 0, "rm": 1, "rx": 2, "pq": 3, "ct": 4, "cb": 5}


def R(id, when, who, need=(), tier=0, acts=(1, 5), at="", after="", romance=False, prio=None):
    return {"id": id, "when": when, "who": list(who), "need": list(need), "tier": tier, "acts": list(acts), "at": at, "after": after,
            "romance": romance, "prio": PRIORITY[id.split("_")[0]] if prio is None else prio}


def rules():
    out = []
    for c in COMPS:
        # camp talks: one tier at a time, each after the last; the fourth after the oath
        for n in range(1, 5):
            need = [f"!scene.ct_{c}_{n}"] + ([f"scene.ct_{c}_{n - 1}"] if n > 1 else []) + ([f"companion.{c}.oath"] if n == 4 else [])
            out.append(R(f"ct_{c}_{n}", "rest", [c], need, tier=n))
        # the personal quest: opener at rest, the place scene, the close after the fight (or after the place scene)
        out.append(R(f"pq_{c}_1", "rest", [c], ["!scene.pq_%s_1" % c] + PQ_OPEN[c], acts=(int(PQ_ACTS[c][0]), 5)))
        out.append(R(f"pq_{c}_2", "at", [c], [f"scene.pq_{c}_1", f"!scene.pq_{c}_2"], at=PQ_PLACE[c]))
        after = PQ_FIGHT.get(c, f"pq_{c}_2")
        out.append(R(f"pq_{c}_3", "after", [c], [f"scene.pq_{c}_2", f"!scene.pq_{c}_3"], after=after))
        # romance: spark after the Test at Steady, commit after the oath and the fourth camp talk, one night in Act 4
        out.append(R(f"rm_{c}_spark", "rest", [c], [f"companion.{c}.test", f"!romance.{c}.spark", f"!romance.{c}.closed"], tier=2, romance=True))
        out.append(R(f"rm_{c}_commit", "rest", [c], [f"companion.{c}.oath", f"scene.ct_{c}_4" if c != "wade" else f"scene.pq_{c}_3",
                                                     f"romance.{c}.spark", f"!romance.{c}", f"!romance.{c}.closed"], romance=True))
        out.append(R(f"rm_{c}_night", "rest", [c], [f"romance.{c}", f"!romance.{c}.night"], acts=(4, 4), romance=True))
    for a, b in PAIRS:
        for n, tier in ((1, 2), (2, 3)):
            out.append(R(f"cb_{a}_{b}_{n}", "walk", [a, b], [f"!scene.cb_{a}_{b}_{n}"] + ([f"scene.cb_{a}_{b}_1"] if n == 2 else []), tier=tier))
    return out


def load(p):
    s = open(p, encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", s, flags=re.M))


def main():
    dlg = os.path.join(ROOT, "data/dialogue")
    # imports from the story thread (its files win; the acts are widened here: a late opener must still find its quest)
    for c, qid in PQ.items():
        src = os.path.join(STORY, "quests", qid + ".json")
        q = load(src)
        q["acts"] = PQ_ACTS[c]
        q["where"] = PQ_PLACE[c]   # 12/04 audit: the personal quests had no where, so no map pin
        with open(os.path.join(ROOT, "data/quests", qid + ".json"), "w", encoding="utf-8") as fh:
            fh.write("// [DRAFT - Claude] story thread's personal quest (quests.py); acts widened by tools/gen_companion_talks.py (quests thread 12/04).\n")
            fh.write(json.dumps(q, indent=2, ensure_ascii=False) + "\n")
        for t in q.get("talk", []):
            for folder in ("quest_talk", "companions"):
                p = os.path.join(STORY, folder, t + ".json")
                if os.path.exists(p) and not os.path.exists(os.path.join(dlg, t + ".json")): shutil.copy(p, dlg)
    for a, b in PAIRS:
        for n in (1, 2):
            shutil.copy(os.path.join(STORY, "companion_banter2", f"cb_{a}_{b}_{n}.json"), dlg)
    rs = rules()
    missing = [r["id"] for r in rs if not os.path.exists(os.path.join(dlg, r["id"] + ".json"))]
    assert not missing, missing
    data = {"_comment": "[DRAFT - Claude] generated by tools/gen_companion_talks.py (quests thread 12/04). Edit the tool.",
            "schemaVersion": 1, "status": "DRAFT",
            "rules": {"tiers": {"Wary": 1, "Steady": 2, "Close": 3, "Sworn": 4}, "walkSeconds": 20, "walkGapSeconds": 240, "placeReach": 60,
                      "oneRestTalk": True, "priority": "fw, rm, rx (queued), pq, ct, cb"},
            "talks": rs}
    with open(os.path.join(ROOT, "data/companions/talk_rules.json"), "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1); fh.write("\n")
    print(f"{len(rs)} companion talk rules; imported {len(PQ)} personal quests and {len(PAIRS) * 2} pair conversations")


if __name__ == "__main__":
    main()
