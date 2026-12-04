#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. Writes the Azure Expanse's charged-fauna quests and their fights:
data/quests/q_az_*.json and data/encounters/enc_az_*.json.

  The warden of the reef break  (Act 2+)  A reef warden has gone wild over a reef break; the fishers can't get out.
                                          Calm it with Aqua (or put it down: the coral is good, the fishers remember),
                                          then clear the Cult's sludge-dumpers that drove it mad. A fight.
  The song under the hulls      (Act 3+)  Salvagers walk into the water when the singing starts. Find the abyssal
                                          siren in the drowned fleet and break its song. A fight; bring back its lure.
  What the lures call           (Act 4+)  After the siren: the trench behemoth under the Graveyard, one set piece.
                                          Learn the bite's beat, strike the lures after each bite. A fight.
  The whale road                (Act 2+)  Quiet on purpose: see a sky whale pass on a clear day. Nobody hunts them.

Steps read the fauna flags (Systems/Fauna.cs): fauna.seen.<c>, fauna.calmed.<c>, fauna.killed.<c>. Three in four carry
a fight (Oriid 12/04: about 3 in 5 side quests). The story thread owns the wording; these goals are DRAFT.
Run: python3 tools/gen_azure_quests.py
"""
import json, os

# 12/04 story thread talk (vault 49edbea, quest_talk/index_batch5_azure.json): a first step on quest.az_<q>.met and a
# last on quest.az_<q>.told; the talk files ship in data/dialogue/qd_az_*.json and qd_enc_az_*.json.
TALK = {
    "q_az_reef_warden": ["qd_az_reef_warden_open", "qd_az_reef_warden_sick", "qd_az_reef_warden_calmed", "qd_az_reef_warden_killed",
                         "qd_enc_az_reef_sludge_in", "qd_enc_az_reef_sludge_after", "qd_az_reef_warden_turn"],
    "q_az_siren": ["qd_az_siren_open", "qd_enc_az_siren_in", "qd_enc_az_siren_after", "qd_az_siren_turn"],
    "q_az_behemoth": ["qd_az_behemoth_open", "qd_enc_az_behemoth_in", "qd_enc_az_behemoth_after", "qd_az_behemoth_turn"],
    "q_az_sky_whale": ["qd_az_sky_whale_open", "qd_az_sky_whale_seen"],
}
MET = {"q_az_reef_warden": "Odo at the Reefborn stilt landing says the reef boats stay in.",
       "q_az_siren": "Hesper Coyle, Saltmouth's salvage master, has lost men to a singing in the drowned fleet.",
       "q_az_behemoth": "Hesper Coyle has watched the siren's lure pulse toward the trench, slow as a heartbeat.",
       "q_az_sky_whale": "Nell, a Reefborn child, keeps the windwatch and swears the sky whales still pass."}
TOLD = {"q_az_reef_warden": "Tell Odo the reef break is open.", "q_az_siren": "Give Hesper Coyle the siren's lure.",
        "q_az_behemoth": "Tell Hesper Coyle the trench is quiet.", "q_az_sky_whale": "Tell Nell what you saw."}

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HEAD = "// [DRAFT - Claude] Azure Expanse charged fauna (quests thread 12/04). Built by tools/gen_azure_quests.py; edit there.\n"


def F(kind, n=1, boss=False, note=None):
    return {"kind": kind, "count": n, **({"boss": True} if boss else {}), **({"note": note} if note else {})}


QUESTS = [
    {
        "id": "q_az_reef_warden", "title": "The Warden of the Reef Break", "acts": ["2", "3", "4", "5"],
        "steps": [
            ("s1", "The reef boats stay in: something huge holds the reef break. Go out and see it.", ["fauna.seen.reef_warden"]),
            ("s2", "A reef warden, wild with sludge in its tide lines. Calm it with Aqua, or put it down.", ["fauna.calmed.reef_warden|fauna.killed.reef_warden"]),
            ("s3", "Someone has been dumping thrall sludge on the reef. Find them.", ["fight:enc_az_reef_sludge"]),
        ],
        "reward": {"xp": "M", "marks": "M"}, "fight": {
            "id": "enc_az_reef_sludge", "title": "The sludge-dumpers", "act": "2", "win": "all_down",
            "goal": "Stop the cult crew dumping sludge on the reef.",
            "waves": [[F("cultist", 3), F("handler", 1)], [F("thrall_pack", 3)]],
        },
    },
    {
        "id": "q_az_siren", "title": "The Song under the Hulls", "acts": ["3", "4", "5"],
        "steps": [
            ("s1", "Salvagers walk into the water when the singing starts. Go out to the drowned fleet at night and listen.", ["fauna.seen.abyssal_siren"]),
            ("s2", "Break the song: hit it while it sings.", ["fight:enc_az_siren"]),
            ("s3", "Bring back the siren's lure.", ["has:siren_lure"]),
        ],
        "reward": {"xp": "M", "marks": "L"}, "fight": {
            "id": "enc_az_siren", "title": "The singer in the hulls", "act": "3", "win": "boss_down",
            "goal": "Break the siren's song.",
            "waves": [[F("wl_veil_phantom", 2)], [F("wl_abyssal_siren", 1, boss=True, note="the singer; its lure always drops for the quest")]],
        },
        "gives": "siren_lure",
    },
    {
        "id": "q_az_behemoth", "title": "What the Lures Call", "acts": ["4", "5"], "start": ["quest:q_az_siren"],
        "steps": [
            ("s1", "The siren's lure pulses on a slow beat, toward the trench under the Graveyard. Follow it down.", ["fauna.seen.trench_behemoth"]),
            ("s2", "The trench behemoth. Learn the beat of its bite, strike the lures after each one.", ["fight:enc_az_behemoth"]),
        ],
        "reward": {"xp": "L", "marks": "L"}, "fight": {
            "id": "enc_az_behemoth", "title": "The trench behemoth", "act": "4", "win": "boss_down",
            "goal": "Bring down the trench behemoth.",
            "waves": [[F("wl_veil_phantom", 2)], [F("wl_trench_behemoth", 1, boss=True, note="one, a set piece; never a spawn")]],
        },
    },
    {
        "id": "q_az_sky_whale", "title": "The Whale Road", "acts": ["2", "3", "4", "5"],
        "steps": [
            ("s1", "The old windwatchers say sky whales pass over the Expanse on clear, calm days. Watch the sky there.", ["fauna.seen.sky_whale"]),
        ],
        "reward": {"xp": "S"}, "quiet": True,
    },
]


def main():
    qdir, edir = os.path.join(ROOT, "data/quests"), os.path.join(ROOT, "data/encounters")
    fights = 0
    for q in QUESTS:
        d = {"id": q["id"], "draft": True, "kind": "district", "title": q["title"], "acts": q["acts"], "where": "azure_expanse",
             "heard": [], "start": q.get("start", []), "talk": TALK.get(q["id"], []),
             "steps": [{"id": "met", "goal": MET[q["id"]], "done": [f"quest.{q['id'][2:]}.met"]}]
                      + [{"id": i, "goal": g, "done": done} for i, g, done in q["steps"]]
                      + [{"id": "told", "goal": TOLD[q["id"]], "done": [f"quest.{q['id'][2:]}.told"]}],
             "done_sets": [f"quest.{q['id'][2:]}.done"], "reward": q["reward"], "bot": {"main": "do", "evil": "do"}}
        with open(os.path.join(qdir, q["id"] + ".json"), "w", encoding="utf-8") as fh: fh.write(HEAD + json.dumps(d, indent=2) + "\n")
        if "fight" in q:
            fights += 1
            f = q["fight"]
            e = {"id": f["id"], "draft": True, "title": f["title"], "act": f["act"], "quest": q["id"], "order": "before",
                 "goal": f["goal"], "win": f["win"], "ends_on": f["goal"], "waves": [{"foes": w} for w in f["waves"]]}
            with open(os.path.join(edir, f["id"] + ".json"), "w", encoding="utf-8") as fh: fh.write(HEAD + json.dumps(e, indent=2) + "\n")
    print(f"{len(QUESTS)} quests, {fights} with a fight ({fights / len(QUESTS):.0%})")


if __name__ == "__main__":
    main()
