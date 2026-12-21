# Lines for the quests thread's NG+ quest remixes (patch 0029: world value remix.<quest> = ambush | early | richer) and its
# act-end warning (patch 0028 Completion.LastWarning). Story thread, 2026-12-04. DRAFT. Writes text/quest_remix_lines.json.
# Canon: on a rebirth only the player remembers; the world starts fresh, so no line has anyone else remember.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
X = BAD + [re.compile(p, re.I) for p in [r"\bfavou?r", r"\bcolou?r", r"\bblood", r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b",
     r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b", r"\b(button|key|press|hold)\b"]]
OUT = {
 "draft": True,
 "about": ("NG+ remix lines [DRAFT - Claude story thread 2026-12-04]. offer.<kind>: one line (pick at random) shown once when a remixed "
           "quest is first offered or its journal entry opens, keyed on ws.remix.<quest>. ambushGoal: the goal text for the ambush step "
           "(replaces the plain one). lastWarning.one / .many: Completion.LastWarning in the story's voice; {title}, {count} and {titles} "
           "are filled by the code. Only the player remembers a past life: no line has anyone else remember."),
 "offer": {
  "ambush": ["You remember this road. You don't remember anyone waiting on it.", "It went quietly last time. Your hand finds your blade anyway."],
  "early": ["This came later, last life. It's here already.", "Sooner than you remember. The world is in a hurry this time."],
  "richer": ["The pay is better than you remember. Someone's more desperate this time.", "More coin on the table than last life. Ask yourself why."]},
 "ambushGoal": "This time something is waiting before you can finish. Drive it off.",
 "lastWarning": {
  "one": "Once this is done, the story moves on. \"{title}\" will be out of reach for the rest of this life.",
  "many": "Once this is done, the story moves on. {count} unfinished quests will be out of reach for the rest of this life: {titles}."}
}
def walk(k, v):
    if isinstance(v, str):
        if k == "about": return
        for b in X: assert not b.search(v), (k, v, b.pattern[:20])
        no_three(k, v)
    elif isinstance(v, list): [walk(k, x) for x in v]
    elif isinstance(v, dict): [walk(a, b) for a, b in v.items()]
walk("", OUT)
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "text", "quest_remix_lines.json")
json.dump(OUT, open(p, "w"), indent=1, ensure_ascii=False)
if os.path.isdir("/mnt/project-files/v9-story"): json.dump(OUT, open("/mnt/project-files/v9-story/quest_remix_lines.json", "w"), indent=1, ensure_ascii=False)
print("ok")
