#!/usr/bin/env python3
"""[DRAFT - Claude] quests and progression thread 12/04. The seven labyrinths as one structure.

Reads what already exists (data/labyrinths/labyrinths.json for the rooms and the King's Trial, data/levels/<id>_blockout.json
for the foes, data/bosses for the Keepers and trial bosses, data/quests/q_lab_*, q_trial_*, q_own_* for the quests,
data/world/map.json for the place) and writes:

  data/labyrinths/plan.json             one row per labyrinth: room flow (role in the gain/rule/test/mix/pressure/hold
                                        pattern, what it teaches, the puzzle kit, the fight in it and its ward lesson),
                                        the reward ladder, the quests, the map place and the states the map shows.
  data/encounters/enc_lab_<id>_proving.json
                                        the Proving: a repeatable combat trial in the Keeper's hall once the labyrinth is
                                        cleared. It teaches the new power in a fight: wards it answers, then two at once,
                                        then a foe warded in the power itself (no power answers its own ward: swap, parry
                                        close or wear it down with the blade). First win pays; later runs are practice.

Systems/LabyrinthPlan.cs reads plan.json. Run: python3 tools/gen_labyrinth_plan.py
"""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)


def load(path):
    txt = open(path, encoding="utf-8").read()
    txt = re.sub(r'^\s*//.*$', '', txt, flags=re.M)
    return json.loads(txt)


# internal power id -> what the player reads (Shared/Elements.cs)
SHOW = {"Thermal": "Pyre", "Kinetic": "Hoarfrost", "Electrostatic": "Volt", "Aqua": "Aqua",
        "Resonant": "Thrum", "Luminous": "Dawnlight", "Gravitational": "Draw"}
BY_SHOW = {v: k for k, v in SHOW.items()}
# AI/EnemyWard.Answers: which powers break which ward
ANSWERS = {"Thermal": ["Aqua", "Kinetic"], "Kinetic": ["Thermal", "Resonant"], "Electrostatic": ["Aqua", "Gravitational"],
           "Aqua": ["Kinetic", "Electrostatic"], "Resonant": ["Gravitational", "Luminous"],
           "Gravitational": ["Resonant", "Electrostatic"], "Luminous": ["Gravitational", "Thermal"]}


def answered_by(power):
    """The wards this power breaks, in wheel order."""
    return [w for w, by in ANSWERS.items() if power in by]


def norm_ward(w):
    if not w: return ""
    return w if w in ANSWERS else BY_SHOW.get(w, w)


# the Proving's pay on the first win, by the act the labyrinth opens in (money scale 12/04: keepers pay 100 to 600)
PROVING_PAY = {1: 80, 2: 150, 3: 220, 4: 300, 5: 400}
ROLES = ["gain", "rule", "test", "mix", "pressure", "hold"]
ROLE_TEXT = {
    "gain": "the power arrives and is used once, safely",
    "rule": "one rule of the power, shown with nothing else in the way",
    "test": "the rule again, with a cost for getting it wrong",
    "mix": "the power with an element or a power already held",
    "pressure": "the same under a clock, foes or both",
    "hold": "everything at once, and the labyrinth's virtue choice",
}
MAP_STATES = [
    {"id": "unknown", "map": "not drawn"},
    {"id": "rumoured", "map": "a dashed square where the stories put it", "flag": "labyrinth.<id>.known or the region rumoured"},
    {"id": "found", "map": "an open square at the gate", "flag": "the place revealed on the map"},
    {"id": "walked", "map": "half-inked: the rooms are done, the Keeper waits", "flag": "labyrinth.<id>.walk"},
    {"id": "cleared", "map": "inked: the power is yours, the Proving is open", "flag": "labyrinth.<id>.cleared"},
    {"id": "proven", "map": "inked with a ring: the Proving won", "flag": "labyrinth.<id>.proving"},
    {"id": "trialled", "map": "gold edge: the King's Trial passed", "flag": "labyrinth.<id>.trial"},
    {"id": "mastered", "map": "gold: your own step passed, the Ascension fork open", "flag": "labyrinth.<id>.own_step"},
]


def rooms_of(b):
    rs = b.get("rooms") or b.get("sites") or []
    return [r for r in rs if re.search(r"_r\d$", r.get("id", ""))]


def fight_of(room):
    foes = room.get("foes") or []
    if not foes: return None
    count = {}
    for f in foes:
        count[f.get("body", "?")] = count.get(f.get("body", "?"), 0) + 1
    wards = [{"body": f.get("body"), "ward": norm_ward(f.get("ward", "")), "tier": f.get("tier", 1)} for f in foes if f.get("ward")]
    return {"foes": count, "wards": wards}


def proving(lab, power, act):
    wards = answered_by(power)
    a1, a2 = wards[0], wards[1] if len(wards) > 1 else wards[0]
    pack = "thrall_pack" if act >= 1 else "thrall"
    leader = "thrall_warden" if act >= 3 else "cult_adept"
    extra = "skirler" if act >= 2 else "thrall"
    waves = [
        {"note": f"The lesson: a {SHOW[a1]} ward, which {SHOW[power]} breaks.",
         "foes": [{"kind": "thrall", "count": 2 + min(act, 3)}, {"kind": "cult_adept", "count": 1, "ward": a1}]},
        {"note": f"Two wards at once ({SHOW[a1]} and {SHOW[a2]}): mark both, then the blade.",
         "foes": [{"kind": pack, "count": 2}, {"kind": "cult_adept", "count": 1, "ward": a1}, {"kind": "cult_adept", "count": 1, "ward": a2},
                  {"kind": extra, "count": 1 if act >= 2 else 2}]},
        {"note": f"A {SHOW[power]} ward: your new power does not answer itself. Swap to {SHOW[ANSWERS[power][0]]} or {SHOW[ANSWERS[power][1]]}, parry close, or wear it down with the blade.",
         "foes": [{"kind": leader, "count": 1, "boss": True, "ward": power}, {"kind": pack, "count": 1 + min(act, 3)}]},
    ]
    return {
        "id": f"enc_lab_{lab['id']}_proving",
        "draft": True,
        "title": f"The Proving: {lab['name']}",
        "act": str(act),
        "scene": lab["scene"],
        "quest": "",
        "order": "after",
        "goal": f"Win the Proving with {SHOW[power]}.",
        "win": "all_down",
        "teaches": f"{SHOW[power]} in a fight: the wards it breaks ({', '.join(SHOW[w] for w in wards)}), two at once, and the one it cannot.",
        "ends_on": "The last of the third wave down.",
        "repeat": True,
        "powers": True,
        "waves": waves,
    }


def main():
    labs = load(P("data/labyrinths/labyrinths.json"))
    pattern = labs["rules"]["pattern"]
    assert pattern == ROLES, pattern
    places = {p["id"]: p for p in load(P("data/world/map.json"))["places"]}
    out = []
    for lab in labs["labyrinths"]:
        lid, power = lab["id"], lab["power"]
        b = load(P(f"data/levels/{lid}_blockout.json"))
        brooms = {r["id"]: r for r in rooms_of(b)}
        qlab = load(P(f"data/quests/q_lab_{lid}.json"))
        act = int(qlab["acts"][0])
        keeper = lab["firstPass"]["keeper"]
        kdata = load(P(keeper["data"]))
        tdata = load(P(f"data/bosses/trial_{lid}.json"))
        rooms = []
        lesson = None
        for r in sorted(lab["firstPass"]["rooms"], key=lambda r: r["order"]):
            assert r["id"] in brooms, f"{lid}: room {r['id']} not in the block-out"
            fight = fight_of(brooms[r["id"]])
            row = {"id": r["id"], "order": r["order"], "name": r["name"], "role": ROLES[r["order"] - 1],
                   "teaches": r.get("teaches", ""), "puzzle": r.get("puzzle", ""), "kit": r.get("kit", []),
                   "virtueRoom": bool(r.get("virtueRoom")), "failure": r.get("failure", "reset_room")}
            if fight:
                row["fight"] = fight
                for w in fight["wards"]:
                    if w["ward"] in ANSWERS and power in ANSWERS[w["ward"]] and lesson is None:
                        lesson = {"room": r["id"], "ward": w["ward"], "foe": w["body"]}
            rooms.append(row)
        assert len(rooms) == 6, lid
        place = f"w_lab_{lid}"
        assert place in places, place
        enc = proving(lab, power, act)
        pay = PROVING_PAY[act]
        with open(P(f"data/encounters/{enc['id']}.json"), "w", encoding="utf-8") as f:
            f.write("// [DRAFT - Claude] the Proving (quests thread 12/04). Built by tools/gen_labyrinth_plan.py; edit there.\n")
            json.dump(enc, f, indent=2, ensure_ascii=False); f.write("\n")
        fl = lab["flags"]
        out.append({
            "id": lid, "power": power, "shows": SHOW[power], "name": lab["name"], "virtue": lab["virtue"], "act": act,
            "unlock": lab["unlock"], "gate": lab["gate"], "region": places[place]["region"], "place": place,
            "quests": {"walk": f"q_lab_{lid}", "trial": f"q_trial_{lid}", "own": f"q_own_{lid}"},
            "rooms": rooms,
            "wardLesson": lesson,
            "keeper": {"boss": keeper["boss"], "name": keeper["name"], "marks": kdata.get("rewardMarks", 0), "gives": kdata.get("rewards", [])},
            "proving": {"encounter": enc["id"], "opensOn": fl["cleared"], "where": "the Keeper's hall, at the reset stone",
                        "flag": f"labyrinth.{lid}.proving", "marks": pay, "xp": "M", "repeat": "practice, no pay"},
            "kingsTrial": {"boss": f"trial_{lid}", "opensOn": lab["secondPass"]["opensOn"], "goal": lab["secondPass"]["kingsTrial"]["goal"],
                           "marks": tdata.get("rewardMarks", 0), "flag": fl["trial"]},
            "ownStep": {"needsTier": lab["secondPass"]["ownStep"]["needsTier"], "flag": fl["ownStep"], "gives": f"ascension.fork.{lid}"},
            "ladder": [
                {"step": "walk", "flag": fl["walk"], "gives": "the six rooms; the reset stone by the Keeper's door"},
                {"step": "keeper", "flag": fl["keeper"], "gives": f"{', '.join(kdata.get('rewards', [])) or 'story'}; {kdata.get('rewardMarks', 0)} marks"},
                {"step": "cleared", "flag": fl["cleared"], "gives": f"power.{lid} ({SHOW[power]}); quest xp L"},
                {"step": "proving", "flag": f"labyrinth.{lid}.proving", "gives": f"{pay} marks, xp M (first win)"},
                {"step": "trial", "flag": fl["trial"], "gives": f"{tdata.get('rewardMarks', 0)} marks; quest xp"},
                {"step": "own", "flag": fl["ownStep"], "gives": f"ascension.fork.{lid}; quest xp L"},
            ],
        })
    data = {
        "_comment": "[DRAFT - Claude] generated by tools/gen_labyrinth_plan.py (quests thread 12/04). Edit the tool, not this file.",
        "schemaVersion": 1, "status": "DRAFT",
        "roles": ROLE_TEXT, "mapStates": MAP_STATES, "provingPay": PROVING_PAY,
        "labyrinths": out,
    }
    with open(P("data/labyrinths/plan.json"), "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1, ensure_ascii=False); f.write("\n")
    for l in out:
        les = l["wardLesson"]
        print(f"{l['id']:10} act {l['act']}  lesson {les['room'] + ' ' + les['ward'] if les else 'NONE'}  proving {l['proving']['marks']}")


if __name__ == "__main__":
    main()
