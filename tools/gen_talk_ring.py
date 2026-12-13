#!/usr/bin/env python3
"""[DRAFT - Claude] v10 inbox rulings (12/09, RAM-14 / RAM-42): data for the talk ring (data/world/talk_ring.json).

Oriid's three talk tiers (12/06, genre doc v3 "Talking to people: three tiers"):
  tier 1, the crowd (default; one hive mind per city): Greet, Antagonise
  tier 2, shopkeepers and secondary characters: + Ask (two or three questions from their talk file's opening options)
  tier 3, main cast and companions: + Talk (the full conversation)
Numbering is Oriid's (12/13); before that the file counted the other way.
Tiers come from the people codex (companions and the main cast sheet = 1, every other named person = 2), the
speakers of data/world/talk_spots.json (a row promotes a crowd person to 2) and the Ring folk who carry a talk file.
Greet and Antagonise lines are short sets by kind of person. Run: python3 tools/gen_talk_ring.py
"""
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(rel):
    with open(os.path.join(ROOT, rel), encoding="utf-8") as f:
        text = f.read()
    text = re.sub(r"^\s*//.*$", "", text, flags=re.M)
    return json.loads(text)


# The main cast sheet (art/cast, 12/02) plus every companion: tier 3. Ids are people_codex ids.
MAIN_CAST = ["saiya", "rhen", "kaelin", "lirael", "wade", "cassius", "aldric", "katrina", "irena"]

# Ring folk with a talk file (Story/RingFolk.Talks): secondary people.
RING_TALKERS = ["Old Marn", "Dace", "Hesper", "Widow Ansel"]   # 12/13: tier 2 regulars

# What kind of person a Ring folk role or a crowd job is, for the line sets.
KINDS = {
    "Ring Guard": "guard", "guard": "guard", "Guard": "guard",
    "bread seller": "vendor", "stall keeper": "vendor", "Ring smith": "vendor", "stall_keeper": "vendor", "fence": "vendor",
    "bread_seller": "vendor", "smith": "vendor",
    "lamp trimmer": "labourer", "letter runner": "labourer", "street sweeper": "labourer", "sweeper": "labourer",
    "dock_porter": "labourer", "letter_runner": "labourer", "lamp_trimmer": "labourer", "gardener": "labourer",
    "errand child": "child", "child": "child",
    "clerk": "noble", "house_servant": "labourer",
}

LINES = {
    "default": {
        "greet": ["Evening.", "Fair light to you.", "Mind the step there.", "Good to see a face that isn't scowling."],
        "antagonise": ["Charming.", "Keep walking.", "Say that again and see.", "Who raised you, the gutter?"],
    },
    "guard": {
        "greet": ["Move along, and keep safe.", "Light's holding. Stay in it.", "Citizen."],
        "antagonise": ["Careful.", "One more word and you'll spend the night in the cells.", "I've written up better than you."],
    },
    "vendor": {
        "greet": ["Fresh today, if you're buying.", "Ah, a customer. Or a browser?", "Coin talks, friend."],
        "antagonise": ["Off my stall.", "I've had better insults from the gulls.", "Guard! This one's trouble!"],
    },
    "labourer": {
        "greet": ["Long day. Good to see you.", "Hands full, but hello.", "Light keep you."],
        "antagonise": ["I don't have time for this.", "Go bother someone with a softer jaw.", "Push me again. Go on."],
    },
    "noble": {
        "greet": ["Yes? Make it brief.", "Good evening.", "One does try to be civil."],
        "antagonise": ["How tiresome.", "I'll remember your face.", "The Guard will hear of this."],
    },
    "child": {
        "greet": ["Hi! Did you see the lamps?", "Wanna race?", "My mam says don't talk to strangers. Hi."],
        "antagonise": ["You're mean!", "I'm telling!", "Meanie!"],
    },
    "cult_sympathiser": {
        "greet": ["The light gutters for all of us, friend.", "Walk softly.", "Mm."],
        "antagonise": ["You'll learn.", "Laugh while you can.", "Some of us remember faces."],
    },
}

# Oriid 12/13: each city's crowd (tier 1) is one hive mind. Its standing (WorldState talk.crowd.<city>, -100..100) sits in
# a band; the band changes what the crowd says when greeted, how the Guard greets you, what passers-by mutter, and what
# shops in that city ask. "at" is the lowest standing of the band; bands are checked from the top.
CROWD = {
    "bands": [
        {"id": "loved", "at": 30, "price": 0.9},
        {"id": "warm", "at": 10, "price": 0.95},
        {"id": "neutral", "at": -9, "price": 1.0},
        {"id": "wary", "at": -29, "price": 1.08},
        {"id": "hostile", "at": -100, "price": 1.18},
    ],
    "greet": 1,
    "rude": -3,
    "barkGap": 25,
    "lines": {
        "loved": {
            "greet": ["It's you! Light keep you, friend.", "My cousin says you pulled a man out of the smoke. Is it true?", "Anything you need, you only ask."],
            "guard": ["Evening. Good to have you on the street.", "Go on through. Nobody's stopping you here."],
            "bark": ["That's the one. The one who helped.", "Make room, make room.", "Mam, look who it is."],
        },
        "warm": {
            "greet": ["Evening to you.", "Heard good things. Keep it up.", "Fair light."],
            "guard": ["Citizen. Keep safe tonight.", "You're all right. Move along."],
            "bark": ["That one's decent, I heard.", "Nod back, it costs nothing.", "Saw them help with the carts."],
        },
        "wary": {
            "greet": ["What do you want?", "Say it quick.", "We've heard about you."],
            "guard": ["Hands where I can see them.", "I've got my eye on you."],
            "bark": ["Keep your purse close.", "That's the one they talk about.", "Don't look at them."],
        },
        "hostile": {
            "greet": ["Get away from me.", "Somebody fetch the Guard.", "You've got some nerve, showing your face."],
            "guard": ["One wrong step and you're in the cells.", "Walk on. Now."],
            "bark": ["Stray.", "Lock the shutters.", "They shouldn't let that one in the Ring."],
        },
    },
}

# How an antagonised person reacts, by kind: the first time, then when it keeps happening.
REACT = {
    "default": ["walk_off", "shove"],
    "guard": ["warn", "warn"],
    "vendor": ["call_guard", "call_guard"],
    "labourer": ["walk_off", "shove"],
    "noble": ["walk_off", "call_guard"],
    "child": ["walk_off", "walk_off"],
    "cult_sympathiser": ["walk_off", "walk_off"],
}


def main():
    codex = load("data/text/people_codex.json")
    spots = load("data/world/talk_spots.json")["spots"]
    tiers = {}
    for e in codex["entries"]:
        tier = 3 if e["group"] == "companions" or e["id"] in MAIN_CAST else 2
        for name in [e["name"]] + (e.get("speakers") or []):
            if "(" in name:
                continue
            tiers[name] = max(tier, tiers.get(name, 1))
    for s in spots:
        who = s.get("who", "")
        if who and who != "Narration":
            tiers.setdefault(who, 2)
    for who in RING_TALKERS:
        tiers.setdefault(who, 2)
    out = {
        "_comment": "[DRAFT - Claude] generated by tools/gen_talk_ring.py (v10 inbox rulings 12/09, RAM-14/42). Edit the script, not this file.",
        "schemaVersion": 1,
        "status": "DRAFT",
        "draft": True,
        "about": "The talk ring: hold the left trigger (right mouse) to focus on someone, then Greet, Antagonise, Ask or Talk by their tier. Tiers (Oriid 12/13): 1 the crowd, 2 mid, 3 main cast. Anyone not listed is tier 1.",
        "tiers": dict(sorted(tiers.items())),
        "kinds": KINDS,
        "lines": LINES,
        "react": REACT,
        "reactLines": {
            "walk_off": "{name} walks off.",
            "shove": "{name} shoves you back.",
            "call_guard": "{name} shouts for the Guard.",
            "warn": "{name} warns you off.",
        },
        "ask": {"max": 3, "empty": "Nothing more to ask."},
        "crowd": CROWD,
    }
    with open(os.path.join(ROOT, "data/world/talk_ring.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)
        f.write("\n")
    counts = {t: sum(1 for v in tiers.values() if v == t) for t in (2, 3)}
    print(f"talk_ring.json: {len(tiers)} named people, tier 3 {counts[3]}, tier 2 {counts[2]}")


if __name__ == "__main__":
    main()
