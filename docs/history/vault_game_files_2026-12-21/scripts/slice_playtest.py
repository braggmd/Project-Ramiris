# Slice playtest script (coordinator relay 22:51Z, 12/02/2026): what a tester should see and feel beat by beat in the
# playable slice (Prologue to Pyre cleared), with the expected lines, choices, flags and fail states, for the game thread to verify.
# Reads import/slice_v1/manifest.json (run import_set.py first) and the talk and quest files in scripts/.
# Clock and teaching beats come from plan/First_hour_and_onboarding_pacing_v1_OPTION.md. Output: plan/Slice_playtest_script_v1_OPTION.md
import json, re, os, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
def ld(p): return json.loads(re.sub(r'^\s*//.*$', '', open(p).read(), flags=re.M))
man = json.load(open(os.path.join(ROOT, "import", "slice_v1", "manifest.json")))

# Hand-written: clock, what the tester should see, what they should feel, fail states (F) and the pass check.
S = {
 "sc_p_01": ("0:00", "Origin night", "A short walk with one goal (door, stair or tally wall). Move and look only. A move picture appears only if the stick is idle 5 s.",
   "Small, safe, a child at home on a festival night.",
   ["A button picture shows without the 5 s idle", "Any text box or tutorial pop-up", "The goal can't be found inside 2 minutes"]),
 "sc_p_02": ("0:02", "Equinox in the Ring", "The friend's race to the lamps, the lamp-tender's wick, tag over the low stalls, the bell game (a Guard turns at the ring), the held HUD goal once. The moon is in every sky shot. Tamsin Horne, Pip Arden and Nell Fane near the Dais.",
   "Joy and noise. The city is worth saving. The bell's ring and the Guard's glance plant the noise lesson.",
   ["The bell rings with no Guard reaction", "The held HUD goal shows more than once", "The speech starts before the player reaches the crawl-gap", "The child can climb above about 1.2 m"]),
 "sc_p_03": ("0:10", "The speech", "Crawl-gap under the Dais. Hold still while the speech plays. Sets fest.heard_speech.",
   "Hushed, small, overhearing grown-ups. The first lesson in keeping still.",
   ["Movement is allowed to break the scene", "fest.heard_speech is not set after it ends"]),
 "sc_p_04": ("0:13", "The Cascade", "Three horn notes, the grates open (cs_p_cascade, 7 shots, 23 s, hold-to-skip). A Guard dies with a flash and stays dead. One Thrall turns toward the running crowd.",
   "This is real. Shock, then flight. Nothing explains the flash, and nothing should.",
   ["The Guard revives or ragdolls with blood (no blood: faint light only)", "The skip works on a tap instead of a hold, first time", "The Thrall hunts the player before it hunts the noise"]),
 "sc_p_05": ("0:16", "The hooded child and the escape", "A hand pulls the player into a crawl-gap: \"Still. They hear breathing.\" Then the lamp row (dark side hides), the bell alley (throw a rock to move the Thrall), the scripted grab with the escape needle, the Spine street.",
   "Fear with a friend. Learning by doing, each tool once.",
   ["Two new ideas in one beat", "The first grab can kill (it must always allow the second check)", "A failed stealth beat restarts more than 30 s back"]),
 "sc_p_06": ("0:23", "The one spare", "The pinned Cult runner. The player lifts the stall, walks past, or takes the satchel, with their hands. No timer, no choice wheel. Major choice row 1.",
   "The weight of a choice nobody is grading. No music sting telling the player what was right.",
   ["A choice wheel or timer appears", "Heart or Compass feedback is shown on screen", "The flag for the chosen action is missing"]),
 "sc_p_07": ("0:26", "The Citadel stair", "The first fight on the Spine stair with Katrina, then Wade. cs_p_citadel_stair (7 shots, 24.5 s).",
   "The first time the player hits back. Wade feels like a wall.",
   ["The fight can be lost without a 30 s restart", "Wade is beatable"]),
 "sc_1_01": ("0:30", "Lockdown Day 1", "The overflow shelter. Household heads at four doors (Tovik's opens only after the bell). Talking and Standing shown once on the held HUD.",
   "Displaced but looked after. Choosing a family.",
   ["Tovik's door opens by day", "The Standing change shows more than once"]),
 "sc_1_02": ("0:36", "Household midday", "The plaza word, and its test line. A slice route choice point (a1_plaza_word_test).",
   "Belonging starts.",
   []),
 "sc_1_03": ("0:38", "The Almoner's hall", "Ysolde Varn remembers the child's name. The first Record goes in the Journal; the menu picture shows once.",
   "Warm, and a little wrong. The tester shouldn't know why yet.",
   ["No Record is written", "Varn is played as a villain here"]),
 "sc_1_04": ("0:42", "The time skip", "Three frames with the household (child, done badly, done well), then cs_1_time_skip (4 shots, 21 s). The adult body.",
   "Growing up fast. The household's skill is learned by failing it once.",
   ["A frame can't be failed", "The adult body keeps child movement limits"]),
 "sc_1_05": ("0:48", "Teen job", "The job line (Brin for the demo), the roof shortcut, the first wage and a food stall, warrant 1 and how it fades, the first crystal shrine with Soul Level 2.",
   "Free in the city for the first time. Money is real, and so is the Guard.",
   ["Warrant 1 doesn't clear out of sight", "No shop at the pay table", "The shrine doesn't offer Soul Level 2"]),
 "sc_1_06": ("0:58", "The Awakening", "The First King's temple, a hand on the stone, cs_1_awakening (5 shots, 21 s). The Embodiment meter appears, empty. The vision of the King's hand holding a flame points to Pyre.",
   "Chosen, and frightened by it. The empty meter is a promise.",
   ["The meter starts filled", "The vision points the wrong way (follow Oriid's labyrinth-sites card for Pyre's place)"]),
 "sc_1_07": ("1:02", "The road out and Pyre, the Lamp Cellars", "The rail out of the city, then cs_1_pyre_gate (3 shots, 13 s). Rooms r1 to r6 (casting, burn choice, fuel lines and the first power fight, count before you burn, smoke and the first ward, the sealed store), the Echo, the Cinder Warden. In phase 2 the fire won't stay in the player's hands (emb_first_surge): the first Embodiment. The finisher, emb_first_after, lf_pyre_keeper_after, out at dusk.",
   "Mastery arriving. The overflow should feel like it happens to the player before the player does it, then like something they can hold.",
   ["A failed room kills instead of resetting", "Text explains a puzzle", "The ward doesn't crack on the first Pyre hit with a clear sound", "Phase 2 Pyre doesn't feed the Warden", "emb_first_surge doesn't fire at phase 2 or under 30% health", "The Embodiment holds with no drain", "power.pyre or labyrinth.pyre.cleared isn't set at the end"]),
}

def first_line(d):
    n = {x["id"]: x for x in d.get("nodes", [])}
    s = n.get(d.get("start")) or (d.get("nodes") or [{}])[0]
    w = s.get("who", "")
    return ("the speaker passed to Converse" if w == "{speaker}" else w), s.get("line", "")
def choices(d):
    out = []
    for x in d.get("nodes", []):
        for o in x.get("options", []) or []:
            tag = []
            if o.get("set"): tag.append("sets " + ", ".join(f"`{f}`" for f in o["set"]))
            if o.get("need"): tag.append("needs " + ", ".join(f"`{f}`" for f in o["need"]))
            if o.get("heart"): tag.append("heart " + o["heart"])
            if o.get("major_choice"): tag.append(f"major choice {o['major_choice']}")
            out.append(f"\"{o['text']}\"" + (f" ({'; '.join(tag)})" if tag else ""))
    return out

L = ["POSITION Slice playtest script v1 (Claude): DRAFT, paper only. Generated by `Claude/scripts/slice_playtest.py` from `Claude/import/slice_v1/manifest.json`; rerun it after talk changes.", "",
 "# Slice playtest script v1 (DRAFT)", "",
 "Claude · 2026-12-02. For the game thread to verify the playable slice against, from the Prologue to Pyre cleared. The clock and the teaching beats are from `Claude/plan/First_hour_and_onboarding_pacing_v1_OPTION.md`. Event logging and tester rules are in `Claude/plan/v9_playtest_plan_v1_OPTION.md`, with numbered testers and no personal details.", "",
 "**How to use it.** Each scene has: what the tester should see, what they should feel, the lines that must play (first line of each talk, in manifest order), the choices and the flags they set, what must be true at the end, and the fail states to log. The campaign bot runs the same order with `routes/route_slice_v1.json`.", "",
 "**Whole-slice checks.** Target length is about 1:42 (Pyre Keeper down). No blood anywhere: wounds show faint light, and deaths outside the city flash and then turn to white stone. No tutorial text boxes. Each button picture shows once, and again only after three fails in one beat (two on Easier). Every cutscene is hold-to-skip on a first run. Player text says \"sync\", never the other word. UK spelling.", ""]
cur = None
for o in man["files"]:
    sc = o["scene"]
    if sc == "all": continue
    if sc != cur:
        cur = sc; clock, title, see, feel, fails = S[sc]
        L += ["", f"## {clock} · {sc} · {title}", "", f"**See.** {see}", "", f"**Feel.** {feel}", ""]
        S[sc] = S[sc] + (fails,)
    p = os.path.join(HERE, o["file"].split("/", 1)[1].replace("talk/", "")) if o["kind"] != "quest" else os.path.join(HERE, o["file"])
    if o["kind"] == "talk":
        src = os.path.join(HERE, "/".join(o["file"].split("/")[1:]))
        d = ld(src); who, line = first_line(d)
        L.append(f"- **`{d['id']}`** ({o['note']}). {who}: \"{line}\"")
        for c in choices(d): L.append(f"  - Choice: {c}")
    elif o["kind"] == "quest":
        d = ld(os.path.join(HERE, o["file"]))
        L.append(f"- **Quest `{d['id']}`**: " + "; ".join(f"{s['goal']} (done: {', '.join('`'+x+'`' for x in s['done'])})" for s in d.get("steps", [])) +
                 (f". Ends with {', '.join('`'+x+'`' for x in d.get('done_sets', []))}." if d.get("done_sets") else ""))
    elif o["kind"] == "cutscene":
        d = ld(os.path.join(HERE, "cutscenes", os.path.basename(o["file"])))
        L.append(f"- **Cutscene `{d['id']}`**: {len(d.get('shots', []))} shots. {o['note']}")
    elif o["kind"] == "level":
        L.append(f"- **Level** `{os.path.basename(o['file'])}` loaded.")
    nxt = None
for sc, v in S.items():
    pass
# fail states appended per scene: rebuild with them after each scene block
out = []; seen = set()
for line in L:
    if line.startswith("## "):
        if out and seen:
            pass
    out.append(line)
txt = "\n".join(out)
for sc, v in S.items():
    fails = v[4]
    block = "\n\n**Fail states to log.** " + ("; ".join([fails[0]] + [f[0].lower() + f[1:] for f in fails[1:]]) + "." if fails else "None special; the whole-slice checks apply.") + "\n"
    nxt = re.search(r"\n## [^\n]*· " + re.escape(sc) + r" ·", txt)
    if not nxt: continue
    m = re.search(r"\n## ", txt[nxt.end():])
    at = nxt.end() + m.start() if m else len(txt)
    txt = txt[:at] + block + txt[at:]
txt += "\n\n## End of slice\n\nThe gate opens to the hills at dusk. Soul Level 3, Pyre tier 1, the Embodiment meter part-used. The demo end card shows. The bot's expect list must all be set: `quest.main_sc_1_06.done`, `labyrinth.pyre.walk`, `labyrinth.pyre.echo`, `labyrinth.pyre.keeper`, `labyrinth.pyre.cleared`, `power.pyre`.\n"
dst = os.path.join(ROOT, "plan", "Slice_playtest_script_v1_OPTION.md")
open(dst, "w").write(txt)
if os.path.isdir("/mnt/project-files/v9-plan"): shutil.copy(dst, "/mnt/project-files/v9-plan/")
print(len(txt.splitlines()), "lines")
