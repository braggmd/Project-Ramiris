#!/usr/bin/env python3
"""Options-menu flavour text: difficulty modes (Harsh, Easier), difficulty rows, the accessibility list,
first-launch panel and menu tips. Words only; numbers come from StealthTuning.Difficulties and GameOptions
({harsh}, {easier} placeholders). Writes text/options_menu.json and story/Options_menu_text_v1_OPTION.md,
mirrors to project files. Source rules: systems/Difficulty_and_accessibility_v1_OPTION.md (Oriid: assists
are opt-in and off by default, never solve a room; difficulty never moves danger; no ending locked to it).
Spoiler-safe: this text is visible from the title screen, so no keeper, place or labyrinth names beyond the first two."""
import json, os, re, shutil
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MIR="/mnt/project-files/v9-plan"
BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I),
     re.compile(r"\b(press|click|tap|button|LB|RB|LT|RT)\b"),re.compile(r"\b(lamp-bearer|lamp shrine|favor|color)\b",re.I),
     re.compile(r"\b(Celestial|Cassius|Wade|Bellwright|Last Listener|Cinder Warden|Cascade|moon|ending name)\b")]
def chk(o,path=""):
    if isinstance(o,str):
        for b in BAD: assert not b.search(o),(path,o)
    elif isinstance(o,dict):
        for k,v in o.items(): chk(v,path+"/"+k)
    elif isinstance(o,list):
        for i,v in enumerate(o): chk(v,path+f"[{i}]")

MODES={
 "Harsh":{
  "name":"Harsh",
  "line":"Fewer hits, a tighter parry, louder footsteps. The city as it is.",
  "description":"Foes hit at full strength and two can swing at once. The parry window is tight and your footsteps carry. Fights are quick to lose and clean to win.",
  "for_you":"For players who want every mistake to cost something.",
  "warning":"Some fights will take many tries. Hulks are deadly on both settings.",
  "tips":["Two foes can swing together. Keep a wall at your back.",
          "A tight parry rewards patience. Wait for the crouch.",
          "A broken ward closes fast. Change tools before it does.",
          "The dark is a weapon. Walk where the lamps are not."]},
 "Easier":{
  "name":"Easier",
  "line":"More hits, a wider parry, quieter feet. The same city, and the same story.",
  "description":"Foes hit softer and one swings at a time. The parry window is wider and your footsteps are quieter. You get longer to change tools against a ward.",
  "for_you":"For players who want the story and the world at a gentler pace.",
  "warning":"Foes stand where they stand and places are as strong as ever. Hulks are deadly on both settings.",
  "tips":["One foe swings at a time. Use the gap between swings.",
          "A wider parry still wants a read. Meet the swing as it lands.",
          "Wards give you longer to change tools. Use the time.",
          "Quiet feet carry further in the dark. Try the long way round."]},
}
SHARED={
 "heading":"How hard should the city be?",
 "note":"You can change this any time between fights. No ending or reward depends on it.",
 "same_both":"On both settings: foes stand in the same places, places are as strong as they are, puzzles ask the same thing, prices stay and every ending is open.",
 "switch_ok":"Changed. The city is the same.",
 "switch_locked":"Finish the fight first.",
 "switch_confirm":"Change difficulty now?",
}
ROWS={
 "hits":{"label":"Hits you can take","tip":"How much you can take before you fall in an escape."},
 "skill_zone":{"label":"Skill-check zone","tip":"How wide the sweet spot is when a task asks for timing."},
 "noise_ring":{"label":"Noise ring","tip":"How far your footsteps carry. A foe inside the ring turns to look."},
 "parry_window":{"label":"Parry window","tip":"How long a well-timed block turns a hit into an opening.","harsh":"{harsh} seconds","easier":"{easier} seconds"},
 "damage_taken":{"label":"Damage in fights","tip":"How hard foes hit you once you are grown.","harsh":"Full","easier":"About a third less"},
 "attack_tokens":{"label":"Foes attacking at once","tip":"How many foes may swing at you together.","harsh":"{harsh}","easier":"{easier}"},
 "ward_reform":{"label":"Ward re-form wait","tip":"How long a broken ward stays open before it closes again.","harsh":"{harsh} seconds","easier":"{easier} seconds"},
 "stagger_window":{"label":"Stagger window","tip":"How long a staggered big foe stays open to your blade.","harsh":"{harsh} seconds","easier":"{easier} seconds"},
 "blade_wear":{"label":"Blade wear on a ward","tip":"How fast steel dulls against a ward. Less wear means skill wins sooner.","harsh":"Normal","easier":"Half again as much"},
 "retry_hint":{"label":"Hint after defeats","tip":"After a few defeats in a row the game offers a hint. The same on both settings."},
 "hulks":{"label":"Hulks","tip":"Deadly on both settings, on purpose. Learn them or go round."},
}
ASSIST_RULES={
 "heading":"Assists",
 "line":"Assists are yours to turn on. All are off unless marked, and none of them solves a room.",
 "access_line":"Accessibility settings never change what a puzzle asks.",
}
GROUPS=[
 ("seeing","Seeing","Shapes, colour, contrast and size.",[
   ("element_shapes","Element shapes","Every power and ward gets its own shape as well as its colour.","on",None),
   ("colourblind_presets_3","Colour sets","Three colour sets for the common kinds of colour blindness.","off",None),
   ("high_contrast_tells","High contrast tells","Outlines attacks and wards so they stand out from the scene.","off",None),
   ("text_size_3","Text size","Small, medium or large text for subtitles, menus and signs.","medium","Large text may wrap onto a second line in tight menus."),
   ("subtitle_background","Subtitle background","A dark panel behind subtitles.","off",None),
   ("speaker_names","Speaker names","Shows who is speaking beside each subtitle.","on",None),
   ("fov_slider","Field of view","Changes how wide the view is. Try small steps if movement makes you uneasy.","default",None),
   ("reduce_flashes","Reduce flashes","Swaps strobing for a slow fade and a steady glow. Damage and timing stay the same.","off","With this on, nothing flashes more than three times a second.")]),
 ("hearing","Hearing","Sound shown on screen.",[
   ("offscreen_sound_marks","Off-screen sound marks","A small mark at the screen edge shows where an off-screen attack or alarm came from.","off",None),
   ("bellwright_beat_ring","Beat ring","In fights led by a rhythm, a ring shows the beat so you can play without sound.","off",None),
   ("statue_sound_tell","Statue sound tell","Statues in puzzle rooms add a sound tell for players who cannot track them by sight.","off",None)]),
 ("moving","Moving and timing","Help with reflexes and holding.",[
   ("slow_on_perfect_parry","Slow on perfect parry","A perfect parry slows time for a moment so you can answer.","off",None),
   ("aim_help","Aim help","Nudges thrown and cast aim toward the foe you are facing.","off",None),
   ("auto_pickup","Auto pickup","Picks up items as you walk over them.","off","Anything that belongs to someone else is never picked up for you."),
   ("hold_or_toggle","Hold or toggle","Choose hold or toggle for every input that is normally held.","hold",None),
   ("puzzle_timing_assist","Puzzle timing assist","Timed rooms run slower. It changes the speed and never the answer.","off",None),
   ("one_hand_layout","One-hand layout","A layout for one hand. You can still rebind anything.","off","Your own bindings are saved and come back when you turn this off.")]),
 ("thinking","Thinking and reading","Help with puzzles and long scenes.",[
   ("puzzle_outlines","Puzzle outlines","Pieces you have already touched keep a faint outline.","off",None),
   ("last_listener_text_or_summary","Long scenes as text","Read long spoken scenes at your own pace, or as a short summary. A summary counts as seeing the scene.","off","You can read a scene again from the journal afterwards."),
   ("quest_pin_on","Direction pin","Keeps the direction pin on screen.","on",None)]),
]
FIRST_LAUNCH={
 "title":"Before you start",
 "content":"This game has frequent graphic violence with no blood or gore, a child in danger in the opening scenes, and simulated gambling with in-game marks.",
 "flashes_q":"Some scenes use bright bursts and lightning. Turn on Reduce flashes?",
 "flashes_yes":"Reduce flashes",
 "flashes_no":"Leave as designed",
 "later":"Difficulty and assists can be changed at any time in Settings.",
 "continue":"Continue",
}
HINT={
 "heading":"Want a hint?",
 "yes":"Show me",
 "no":"I'll find it",
 "lines":["Stuck is allowed. A hint costs nothing.","Take a breath. The room has an answer.","Another way in may be closer than it looks."],
}
TIPS=[
 "Difficulty changes your margins. It never changes where foes are or how strong a place is.",
 "Assists are yours to turn on. None of them solves a room.",
 "You can change any of this between fights.",
 "No ending or reward is locked to a setting.",
 "If a room feels unfair, try the timing assist before the difficulty.",
 "Rebinding is under Controls. Hold or toggle is under Moving and timing.",
 "Reduce flashes can be switched on at any time, even mid-scene.",
 "A wider parry still wants a read.",
]
def build():
    acc={"rules":ASSIST_RULES,"groups":[]}
    for gid,name,blurb,items in GROUPS:
        acc["groups"].append({"id":gid,"name":name,"blurb":blurb,"options":[
            dict(key=k,label=l,desc=d,default=df,**({"warning":w} if w else {})) for k,l,d,df,w in items]})
    J={"schemaVersion":1,"status":"DRAFT","draft":True,
       "about":"Options-menu flavour text. {harsh} and {easier} are filled from StealthTuning.Difficulties; labels for accessibility keys match scripts/text/ui.json system.accessibility keys, and a label here may replace the shorter one in ui.json. Spoiler-safe: visible from the title screen.",
       "source":"Claude/scripts/options_text.py (story thread); rules in Claude/systems/Difficulty_and_accessibility_v1_OPTION.md",
       "difficulty":{**SHARED,"modes":MODES,"rows":ROWS},"accessibility":acc,"first_launch":FIRST_LAUNCH,"retry_hint":HINT,"menu_tips":TIPS}
    chk(J)
    # length limits and key coverage
    for m in MODES.values():
        assert len(m["description"])<=200 and len(m["warning"])<=120 and all(len(t)<=80 for t in m["tips"]),m["name"]
    for g in acc["groups"]:
        for o in g["options"]:
            assert len(o["desc"])<=125,o["key"]
            assert len(o.get("warning",""))<=90,o["key"]
    ui=json.load(open(os.path.join(ROOT,"scripts/text/ui.json")))["strings"]["system"]["accessibility"]
    keys=[o["key"] for g in acc["groups"] for o in g["options"]]
    assert set(keys)==set(ui),(set(keys)^set(ui))
    assert all(len(t)<=100 for t in TIPS)
    return J,keys
def md(J):
    L=["POSITION Options menu text v1 (Claude): OPTION, paper only. Words for the difficulty modes, the difficulty rows, the accessibility list, the first-launch panel and the menu tips. Numbers are filled by the game from the difficulty table. Spoiler-safe by design because it shows from the title screen. Luna owns final wording.\n",
       "# Options menu text v1 (DRAFT)\n",
       "Claude · 2026-12-03. Data: `Claude/scripts/text/options_menu.json` (generated by `Claude/scripts/options_text.py`). Rules come from `Claude/systems/Difficulty_and_accessibility_v1_OPTION.md`: two difficulties only (Harsh and Easier, Oriid's canon); difficulty moves your margins and never where foes are; assists are opt-in, off by default and never solve a room; no ending or reward is locked to a setting.\n",
       "## Difficulty\n",f"**{SHARED['heading']}**\n",f"*{SHARED['note']}*\n"]
    for m in MODES.values():
        L+= [f"### {m['name']}\n",f"> {m['line']}\n",m["description"]+" "+m["for_you"]+"\n",f"**Warning:** {m['warning']}\n","**Tips:**\n"]+[f"- {t}" for t in m["tips"]]+[""]
    L+=[SHARED["same_both"]+"\n",f"Switching: \"{SHARED['switch_confirm']}\" then \"{SHARED['switch_ok']}\". During a fight: \"{SHARED['switch_locked']}\"\n","### Difficulty rows\n","| Row | Tip | Harsh | Easier |","|---|---|---|---|"]
    for k,r in ROWS.items(): L.append(f"| {r['label']} | {r['tip']} | {r.get('harsh','')} | {r.get('easier','')} |")
    L+=["","## Accessibility\n",ASSIST_RULES["line"]+" "+ASSIST_RULES["access_line"]+"\n"]
    for gid,name,blurb,items in GROUPS:
        L+=[f"### {name}\n",f"*{blurb}*\n","| Option | What it does | Default | Note |","|---|---|---|---|"]
        for k,l,d,df,w in items: L.append(f"| **{l}** | {d} | {df} | {w or ''} |")
        L.append("")
    L+=["## First launch\n",f"**{FIRST_LAUNCH['title']}**\n",FIRST_LAUNCH["content"]+"\n",FIRST_LAUNCH["flashes_q"]+f" [{FIRST_LAUNCH['flashes_yes']}] [{FIRST_LAUNCH['flashes_no']}]\n",FIRST_LAUNCH["later"]+" ["+FIRST_LAUNCH["continue"]+"]\n",
        "## Hint after defeats\n",f"**{HINT['heading']}** [{HINT['yes']}] [{HINT['no']}]\n"]+[f"- {x}" for x in HINT["lines"]]
    L+=["","## Menu tips (rotate at the foot of the options screen)\n"]+[f"- {t}" for t in TIPS]
    L+=["","## For the game thread\n",
        "- Show `{harsh}` and `{easier}` from `StealthTuning.Difficulties`; the damage, blade-wear and hits rows are words so the table can change without a text edit.",
        "- Labels here may replace the shorter strings in `text/ui.json` under `strings.system.accessibility`; the keys are identical (checked by the generator).",
        "- Auto pickup must skip anything owned by someone else (law rules). That promise is in the option's warning, so the code must honour it. GUESS: the game thread confirms.",
        "- One-hand layout must save and restore the player's own bindings.",
        "- The first-launch panel shows once, before the title screen's first run, and repeats nowhere else.",
        "","## Guesses\n","Every line is DRAFT. The two mode descriptions repeat the numbers' direction (softer hits, wider parry) but promise no figures. The tips are plain on purpose: the options menu is the one place the game may speak to the player directly."]
    return "\n".join(L)+"\n"
def main():
    J,keys=build()
    for d in [os.path.join(ROOT,"scripts/text"),MIR+"/scripts/text"]:
        os.makedirs(d,exist_ok=True); json.dump(J,open(os.path.join(d,"options_menu.json"),"w"),indent=1,ensure_ascii=False)
    t=md(J); open(os.path.join(ROOT,"story/Options_menu_text_v1_OPTION.md"),"w").write(t)
    os.makedirs(MIR+"/story",exist_ok=True); open(MIR+"/story/Options_menu_text_v1_OPTION.md","w").write(t)
    print("options",len(keys),"modes",len(MODES),"rows",len(ROWS),"tips",len(TIPS))
main()
