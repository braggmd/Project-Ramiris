# Companion callouts for combat's companion kits patch 0016 (down and back up instead of turning to stone): self_down when the
# companion goes down and can be helped up, revived when they stand again. Story thread, 2026-12-04. DRAFT.
# Run: python3 companion_down_lines.py <game data/text/companion_combat.json>  (sets the two events, keeps the rest)
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
X = BAD + [re.compile(p, re.I) for p in [r"\bfavou?r", r"\bcolou?r", r"\bcombo\b", r"\bblood", r"\bposture\b",
     r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b", r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b", r"\b(button|key|press|hold)\b"]]
L = {
 "saiya": {"self_down": ["I'm down. Come and get me before somebody robs me.", "Down. Hurry up, I'm losing money lying here."],
           "revived": ["Up. I'll put it on your account.", "Thanks. Don't tell anyone."]},
 "rhen": {"self_down": ["I'm down! Get me up and I'll ride again.", "Thrown. Give me a hand up."],
          "revived": ["Back in the saddle. Where were we?", "Up! Ha. Took more than that."]},
 "kaelin": {"self_down": ["I'm down. Please come back for me.", "I can't get up. I'm here, though. I'm here."],
            "revived": ["Thank you. I'm all right. Mostly.", "Up. I heard you coming."]},
 "lirael": {"self_down": ["Down. Get me up when you can. Not before.", "My legs have gone. Come here."],
            "revived": ["Deep roots. Back to it.", "Up. That one hurt."]},
 "wade": {"self_down": ["He goes to one knee with the sword point down and holds out his free hand."],
          "revived": ["He gets up without a word and rolls his shoulder once."]},
}
for c, ev in L.items():
    if c == "wade": continue
    for k, ls in ev.items():
        for t in ls:
            for b in X: assert not b.search(t), (c, k, t, b.pattern[:20])
            no_three(c, t); assert len(t) <= 110
if len(sys.argv) > 1:
    p = sys.argv[1]; raw = open(p).read()
    head = "\n".join(l for l in raw.split("\n") if l.strip().startswith("//"))
    d = json.loads(re.sub(r"^\s*//.*$", "", raw, flags=re.M))
    for c, ev in L.items(): d["companions"][c]["lines"].update(ev)
    if "events" in d and isinstance(d["events"], dict):
        d["events"]["self_down"] = "the companion goes down in a fight and can be helped up (combat 0016)"
        d["events"]["revived"] = "the companion stands again, helped up or after the fight (combat 0016)"
    body = json.dumps(d, indent=1, ensure_ascii=False)
    open(p, "w").write(("{\n" + head + "\n" + body[2:]) if head else body)
print("ok")
