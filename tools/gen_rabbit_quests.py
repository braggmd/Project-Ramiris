#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. Writes the Rabbit Folk side quests out in the Verge (the Warrenkin of the
Frostshatter Peaks): data/quests/q_rf_sq_*.json and data/encounters/enc_rf_sq_*.json.

Canon they stand on ([Oriid Direct - 06:30 - 11/17/2026], via Luna; his earlier words win, 12/03): the Rabbit Folk were
normal humans, made in desperation by the First King to fight the army of the Unknown. It worked, and many lost parts of
their humanity. Inside the tribe they are smart and well put together; their hierarchy rests on the more human folk. They
distrust humans, and the discrimination runs both ways. So these quests are about the cost of being made: hunger
shared out by how human you look, the old losing words, hunters who see ears as curios, the ones who left and can't
come back, and the young who steal because the stores are empty.

  Winter Stores         (Act 3+)  The less-human eat last. Bring meat up to the Warren.            no fight
  Long Ears for Sale    (Act 3+)  Snare-men from the city have taken a Warrenkin youth. Get him.    fight
  The One Who Forgets   (Act 3+)  An old Warrenkin loses a word a season. Hear his story first.     no fight
  Those Who Left        (Act 4+)  Warrenkin who went down for work, held at a Cult camp.            fight
  What the Hungry Do    (Act 3+)  Young Warrenkin rob a caravan; Pack Hunters smell the blood.      fight

Three in five carry a fight (Oriid 12/04). Gate: any way into the Warren (labyrinth.rabbit_way, Systems/RabbitFolk).
Each quest opens on quest.rf_sq_<q>.met and closes on quest.rf_sq_<q>.told: the story thread owns the talk.
Run: python3 tools/gen_rabbit_quests.py
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HEAD = "// [DRAFT - Claude] Rabbit Folk side quests (quests thread 12/04). Built by tools/gen_rabbit_quests.py; edit there.\n"
GATE = "labyrinth.rabbit_way"
# 12/04 story thread talk (vault a2afad3, quest_talk/index_batch6_rabbit.json); files ship in data/dialogue/.
TALK = {"q_rf_sq_stores": ["qd_rf_sq_stores_open", "qd_rf_sq_stores_turn"], "q_rf_sq_snares": ["qd_rf_sq_snares_open", "qd_enc_rf_sq_snares_in", "qd_enc_rf_sq_snares_after", "qd_rf_sq_snares_turn"], "q_rf_sq_forgets": ["qd_rf_sq_forgets_open", "qd_rf_sq_forgets_tale", "qd_rf_sq_forgets_turn"], "q_rf_sq_left": ["qd_rf_sq_left_open", "qd_enc_rf_sq_left_in", "qd_enc_rf_sq_left_after", "qd_rf_sq_left_gate"], "q_rf_sq_hungry": ["qd_rf_sq_hungry_open", "qd_enc_rf_sq_hungry_in", "qd_enc_rf_sq_hungry_after", "qd_rf_sq_hungry_turn"]}


def F(kind, n=1, boss=False, note=None):
    return {"kind": kind, "count": n, **({"boss": True} if boss else {}), **({"note": note} if note else {})}


QUESTS = [
    {
        "id": "q_rf_sq_stores", "title": "Winter Stores", "acts": ["3", "4", "5"],
        "met": "Hobb, the Warren's storekeeper, shares the winter food out by how human you look. He hates it. The stores are short anyway.",
        "steps": [("s1", "Bring meat up to the Warren. Whatever you can carry.", ["has:meat"])],
        "told": "Give Hobb the meat, and see who it goes to.",
        "reward": {"xp": "S", "marks": "S"},
    },
    {
        "id": "q_rf_sq_snares", "title": "Long Ears for Sale", "acts": ["3", "4", "5"],
        "met": "A Warrenkin mother at the frozen falls: her son went to check the snares and the snares were someone else's.",
        "steps": [
            ("s1", "Follow the snare line down the storm gap to the hunters' camp.", ["at:rc_road"]),
            ("s2", "The snare-men have him in a cage, already priced. Get him out.", ["fight:enc_rf_sq_snares"]),
        ],
        "told": "Bring the boy back to the falls.",
        "reward": {"xp": "M", "marks": "S"},
        "fight": {"id": "enc_rf_sq_snares", "title": "The snare-men's camp", "act": "3", "win": "all_down", "protect": "the boy",
                  "goal": "Free the Warrenkin boy from the snare-men.",
                  "waves": [[F("raider", 3)], [F("raider", 1, boss=True, note="the buyer's man; he has the ledger of who paid for what")]]},
    },
    {
        "id": "q_rf_sq_forgets", "title": "The One Who Forgets", "acts": ["3", "4", "5"],
        "met": "Old Tamsin lost the word for 'mother' last winter and the word for 'snow' the one before. His granddaughter wants his story heard while he can still tell it.",
        "steps": [("s1", "Sit with Tamsin and hear how the Warren was made.", ["quest.rf_sq_forgets.heard"])],
        "told": "Tell his granddaughter you'll remember it.",
        "reward": {"xp": "S"},
    },
    {
        "id": "q_rf_sq_left", "title": "Those Who Left", "acts": ["4", "5"],
        "met": "Some Warrenkin went down to the human villages for work, hoods up. Word came back that a Cult crew took them. The Warren says they chose to leave.",
        "steps": [
            ("s1", "Find where the Cult holds them: the burned mill on the Herds' Highway.", ["at:w_camp_ash_hounds"]),
            ("s2", "Break the crew and open the pens.", ["fight:enc_rf_sq_left"]),
        ],
        "told": "Bring them to the Warren's gate, and see if it opens.",
        "reward": {"xp": "M", "marks": "M"},
        "fight": {"id": "enc_rf_sq_left", "title": "The pens at the burned mill", "act": "4", "win": "all_down", "protect": "the Warrenkin",
                  "goal": "Free the Warrenkin held by the Cult.",
                  "waves": [[F("cultist", 3), F("handler", 1)], [F("thrall_pack", 3)]]},
    },
    {
        "id": "q_rf_sq_hungry", "title": "What the Hungry Do", "acts": ["3", "4", "5"],
        "met": "A drover on the highway: hooded thieves, fast as hares, took a wagon of grain. Then something started howling.",
        "steps": [
            ("s1", "Follow the grain trail off the highway.", ["at:rc_foal"]),
            ("s2", "Young Warrenkin with the stolen grain, and Pack Hunters closing on them. Keep them alive.", ["fight:enc_rf_sq_hungry"]),
        ],
        "told": "Decide what to tell the drover.",
        "reward": {"xp": "M", "marks": "S"},
        "fight": {"id": "enc_rf_sq_hungry", "title": "The grain thieves and the pack", "act": "3", "win": "protect", "protect": "the young Warrenkin",
                  "goal": "Keep the young Warrenkin alive.",
                  "waves": [[F("thrall_pack", 4)], [F("thrall_pack", 2), F("thrall_warden", 1, boss=True, note="the pack's Warden")]]},
    },
]


def main():
    qdir, edir = os.path.join(ROOT, "data/quests"), os.path.join(ROOT, "data/encounters")
    fights = 0
    for q in QUESTS:
        key = q["id"][2:]
        steps = [{"id": "met", "goal": q["met"], "done": [f"quest.{key}.met"]}]
        steps += [{"id": i, "goal": g, "done": done} for i, g, done in q["steps"]]
        steps += [{"id": "told", "goal": q["told"], "done": [f"quest.{key}.told"]}]
        d = {"id": q["id"], "draft": True, "kind": "district", "title": q["title"], "acts": q["acts"], "where": "frostshatter_peaks",
             "heard": [], "start": [GATE], "talk": TALK.get(q["id"], []), "steps": steps, "done_sets": [f"quest.{key}.done"], "reward": q["reward"],
             "bot": {"main": "do", "evil": "do"}}
        with open(os.path.join(qdir, q["id"] + ".json"), "w", encoding="utf-8") as fh: fh.write(HEAD + json.dumps(d, indent=2) + "\n")
        if "fight" in q:
            fights += 1
            f = q["fight"]
            e = {"id": f["id"], "draft": True, "title": f["title"], "act": f["act"], "quest": q["id"], "order": "before",
                 "goal": f["goal"], "win": f["win"], "ends_on": f["goal"], "waves": [{"foes": w} for w in f["waves"]]}
            if f.get("protect"): e["protect"] = f["protect"]
            with open(os.path.join(edir, f["id"] + ".json"), "w", encoding="utf-8") as fh: fh.write(HEAD + json.dumps(e, indent=2) + "\n")
    assert fights * 5 == len(QUESTS) * 3, "three in five carry a fight"
    print(f"{len(QUESTS)} Rabbit Folk side quests, {fights} with a fight")


if __name__ == "__main__":
    main()
