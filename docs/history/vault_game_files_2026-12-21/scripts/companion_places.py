# Companion lines on first coming near a map place (AI thread ask 12/04: companions read companion_field.json
# "place": {map place id: line} and the fallback "kind": {landmark|site|labyrinth|settlement|camp|door: line}).
# Story thread, 2026-12-04. DRAFT. Run: python3 companion_places.py <game data/text/companion_field.json>  (adds the two keys, keeps the rest)
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
X = BAD + [re.compile(p, re.I) for p in [r"\bfavou?r", r"\bcolou?r", r"\bcombo\b", r"\bblood", r"\bposture\b", r"\blamp-?bearer\b",
     r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b", r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",
     r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b", r"\b(button|key)\b"]]
KIND = {
 "saiya": {"landmark": "Everyone stops to stare at this. Nobody stops to buy anything.",
           "site": "Somebody left in a hurry. Somebody always does.",
           "labyrinth": "I'll wait out here and mind the pack. ...Fine. I'm coming.",
           "settlement": "A village. Let me do the talking if there's any haggling.",
           "camp": "That's a camp that doesn't want visitors. Walk soft.",
           "door": "A door with nobody minding it. That's either a gift or a trap."},
 "rhen": {"landmark": "There's a sight. The riders would ride half a day just to see it.",
          "site": "Tracks everywhere. Something happened here, and not long ago.",
          "labyrinth": "I hate going under. Give me sky. Go on, I'm behind you.",
          "settlement": "Farm folk. Good bread, bad gossip. Let's say hello.",
          "camp": "Smoke and no flag. Raiders, most likely. Stay low.",
          "door": "Big door. Somebody wanted to keep something in, or out."},
 "kaelin": {"landmark": "It's old. The shards go quiet near old things, like they're listening too.",
            "site": "Something here remembers. I can almost hear it.",
            "labyrinth": "It's humming. Can you feel it in your teeth? I can.",
            "settlement": "People. It's always a little loud after the groves.",
            "camp": "They're scared, whoever they are. Scared people bite.",
            "door": "Doors like this were made to be opened. Eventually."},
 "lirael": {"landmark": "Pretty. The moss has the right idea about it, slowly.",
            "site": "The ground's been torn up here. It'll heal if we let it.",
            "labyrinth": "Nothing grows down there. Let's be quick.",
            "settlement": "Somebody's kept a garden. Good. I like them already.",
            "camp": "They burn green wood. Wasteful. I hope they're careful with it.",
            "door": "Stone that thinks it can keep a root out. It can't."},
 "wade": {"landmark": "He looks at it a long moment, then checks the ground around it.",
          "site": "He crouches and reads the ground before he lets anyone pass.",
          "labyrinth": "He tightens his gauntlets and goes in first.",
          "settlement": "He hangs back at the edge of the village and lets you go ahead.",
          "camp": "He loosens his sword in its sheath and says nothing.",
          "door": "He sets a hand on the door and listens before he pushes."},
}
PLACE = {
 "w_old_castle": {"saiya": "Knights. They never pay. They just remember you owe them.", "rhen": "The old kings' hill. My grandmother called them good riders, for kings.",
                  "kaelin": "The First King slept here once. The stones still know his weight.", "lirael": "They cut the whole hillside bare to build that. It's grown back better.",
                  "wade": "He stops on the causeway and looks up at the walls, then walks on without a word."},
 "w_saltmouth": {"saiya": "Saltmouth sells everything. Even things that aren't for sale.", "rhen": "Too many boats. Not one of them would carry a horse.",
                 "kaelin": "It smells like rope and fish. I like it.", "lirael": "Salt in the soil for a mile. Only the tough things grow here."},
 "w_reef": {"saiya": "Pretty. Pretty things out here usually want to eat you.", "rhen": "I can't swim. Did I say? I can't swim.",
            "kaelin": "Under the water it's singing. Very low.", "lirael": "Alive all the way down. Mind where you step."},
 "w_warren_falls": {"saiya": "A frozen waterfall. Someone in the city would pay a fortune for a painting of that.", "rhen": "Cold enough to stop a river. Wrap up.",
                    "kaelin": "Listen. The ice creaks like it's breathing.", "lirael": "Nothing grows up here but lichen, and it takes its time."},
 "w_dam": {"saiya": "All that water, held back by somebody's arithmetic.", "rhen": "Two lakes, one wall. I don't trust it.",
           "kaelin": "Still water. I don't like seeing myself twice.", "lirael": "The fish hate it. You can tell."},
 "w_ring_tower": {"saiya": "An island and one road in. Whoever built this didn't want guests.", "rhen": "One causeway. A good place to hold, and a bad one to flee.",
                  "kaelin": "There's something in the tower. It's waiting.", "lirael": "Ivy's halfway up. Give it a hundred years.",
                  "wade": "He stops at the gate and turns back to look the way you came."},
 "w_lab_dawnlight": {"saiya": "The tomb. Let's be polite. Very polite.", "rhen": "My people don't come here. They say the King's still awake.",
                     "kaelin": "This is it. All of it starts here. And ends here, maybe.", "lirael": "The grass is gold here. I've never seen that.",
                     "wade": "He takes off his helm before he walks up the tomb road."},
 "w_riders_camp": {"rhen": "Home, near enough. Mind the horses, they bite strangers.", "saiya": "Riders. They haggle like it's a sport.",
                   "kaelin": "They sing to the horses at night. I've heard it from the groves.", "lirael": "Good grazing. They know what they're doing."},
 "w_menders_lab": {"saiya": "I know that smell. I wish I didn't.", "rhen": "Something died here and didn't stay dead. Easy.",
                   "kaelin": "It's so quiet. Nothing here wants to remember.", "lirael": "Nothing grows near it. Not even weeds. That tells you everything.",
                   "wade": "He stops at the threshold and won't look at the tables."},
 "gr_kaelin": {"kaelin": "This is mine. My clearing. Sit, if you like.", "saiya": "So this is where she hides. It suits her.",
               "rhen": "Quiet place. Too quiet for me, but I see why she likes it.", "lirael": "Someone tends this. Gently. Good."},
}
ERR = []
for tab in (KIND, PLACE):
    for k, v in tab.items():
        for c, t in v.items():
            if c == "wade": continue
            try:
                for b in X: assert not b.search(t), b.pattern[:20]
                no_three(k, t); assert len(t) <= 130
            except AssertionError as e: ERR.append((k, c, t, e.args))
for e in ERR: print("LINT", e)
assert not ERR
if len(sys.argv) > 1:
    p = sys.argv[1]; raw = open(p).read()
    head = "\n".join(l for l in raw.split("\n") if l.strip().startswith("//"))
    d = json.loads(re.sub(r"^\s*//.*$", "", raw, flags=re.M))
    for c in d["companions"]:
        d["companions"][c]["kind"] = KIND[c]
        d["companions"][c]["place"] = {pl: v[c] for pl, v in PLACE.items() if c in v}
    d["about"] = d["about"].split(" place.<")[0] + (" place.<map place id>: said once on first coming near that place with this companion; "
                 "kind.<landmark|site|labyrinth|settlement|camp|door>: the fallback for a place with no line of its own (story thread 12/04).")
    body = json.dumps(d, indent=1, ensure_ascii=False)
    open(p, "w").write(("{\n" + head + "\n" + body[2:]) if head else body)
print("kind", sum(len(v) for v in KIND.values()), "place", sum(len(v) for v in PLACE.values()))
