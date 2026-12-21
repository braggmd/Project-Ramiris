#!/usr/bin/env python3
"""Combat settings text (2026-12-03): the words for the combat difficulty rows, combat assists, tell visibility and tell
colours, hold or toggle per input, subtitles and floating-talk captions, and controls (one hand, remapping).
Design and numbers: systems/Combat_difficulty_and_accessibility_v1_OPTION.md. Writes scripts/text/options_combat.json and
story/Options_menu_combat_text_v1_OPTION.md, mirrors both to project files. Additive to options_menu.json: keys that already
exist there are marked "extends" and keep their key, so the build can merge the two files.
Numbers are placeholders in {braces}, filled from the tuning table, so a tuning change never needs a text edit.
Spoiler-safe: visible from the title screen, so no Keeper, place or labyrinth names beyond the first two."""
import json, os, re, sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MIR="/mnt/project-files/v9-plan"
BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I),
     re.compile(r"\b(press|click|tap|button|LB|RB|LT|RT|B|X|Y)\b"),re.compile(r"\b(lamp-bearer|lamp shrine|favor|favour|color)\b",re.I),
     re.compile(r"\b(posture|temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtue)\b",re.I),
     re.compile(r"\b(Celestial|Cassius|Wade|Bellwright|Last Listener|Cinder Warden|Rime Bride|Linesman|Cascade|moon)\b"),
     re.compile(r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b")]   # the build's StoryLint Triad
def chk(o,path=""):
    if isinstance(o,str):
        for b in BAD: assert not b.search(o),(path,o,b.pattern)
        no_three(path,o)
    elif isinstance(o,dict):
        for k,v in o.items():
            if k in ("key","values","default","extends","tuning","applies"): continue
            chk(v,path+"/"+k)
    elif isinstance(o,list):
        for i,v in enumerate(o): chk(v,path+f"[{i}]")

# (key, label, description, values, default, warning, extends, tuning)
SECTIONS=[
 ("combat_difficulty","Fights","How hard fights are. These rows follow the difficulty you chose; the assists below are yours to add.",[
  ("parry_window","Parry window","How long a well-timed guard turns a cut into an opening. A perilous thrust is met with the same window.",
   ["{harsh} s on Harsh","{easier} s on Easier"],"difficulty",None,"parry_window","combat.parry_window"),
  ("break_time","Break time","How long a foe reels after their guard breaks. Long enough to finish them.",
   ["{harsh} s on Harsh","{easier} s on Easier"],"difficulty",None,None,"combat.break_time"),
  ("same_tells","Tells","Foes warn you the same way on both settings. The assists below can give you longer to read them.",
   [],"fixed",None,None,None)]),
 ("combat_assists","Combat assists","Yours to turn on. All are off unless marked. None of them wins a fight for you.",[
  ("timing_window","Timing window","Widens the parry window and the dodge's safe moment together. Whiffed parries still shrink it.",
   ["Normal","Wider (+{step1} s)","Widest (+{step2} s)"],"Normal","Works with either difficulty.",None,"assist.timing_window"),
  ("tell_lead","Tell lead time","Foes take longer to wind up before a strike. The strike itself keeps its speed.",
   ["Normal","Longer","Longest"],"Normal",None,None,"assist.tell_lead"),
  ("slow_on_perilous","Slow on perilous","Time slows for a moment when a perilous attack begins, so you can choose guard or dodge.",
   ["Off","On"],"Off","In co-op it slows both players.",None,"assist.slow_on_perilous"),
  ("slow_on_perfect_parry","Slow on perfect parry","A perfect parry slows time for a moment so you can answer.",
   ["Off","On"],"Off",None,"slow_on_perfect_parry",None),
  ("input_buffer","Input buffer","How early an attack or dodge can be queued during the move before it. Parries are never queued.",
   ["Short","Normal","Long"],"Normal",None,None,"combat.input_buffer"),
  ("repeat_string","Hold to continue a string","Holding attack carries a weapon's string on, one step per beat. Weaves still need their own input.",
   ["Off","On"],"Off",None,None,"assist.repeat_string"),
  ("grab_escape","Grab escape","Break a hold by holding one input instead of mashing.",
   ["Mash","Hold"],"Mash",None,"grab_assist",None),
  ("aim_help","Aim help","Nudges thrown and cast aim toward the foe you are facing.",["Off","On"],"Off",None,"aim_help",None)]),
 ("tells","Tells","How foes warn you. Every tell has a shape and a sound as well as a colour.",[
  ("tell_colours","Tell colours","Colours for the two kinds of warning. Every set keeps the shapes and the sounds.",
   ["Default","Red-green","Blue-yellow","Single shade"],"Default","Changes tells only. The world keeps its own colours.","colourblind_presets_3",None),
  ("tell_size","Tell size","Size of the ring and the mark over a foe's head.",["Normal","Large","Largest"],"Normal",None,None,"assist.tell_size"),
  ("high_contrast_tells","High contrast tells","Adds a dark edge and a bright core to every tell so it stands out from fire and from the dark.",
   ["Off","On"],"Off",None,"high_contrast_tells",None),
  ("offscreen_tells","Off-screen tells","An arrow at the edge of the screen when a foe behind you starts a strike. A perilous strike gets the diamond.",
   ["Off","Perilous only","All"],"Perilous only",None,"offscreen_sound_marks",None),
  ("tell_sounds","Tell sounds","Volume of the warning sounds, apart from the rest of the effects.",["0 to 150%"],"100%",None,None,"audio.tell_bus"),
  ("tell_rumble","Tell rumble","The controller gives a short pulse when a perilous attack begins. Two pulses for one from behind.",
   ["Off","On"],"Off",None,None,"input.tell_rumble"),
  ("reduce_flashes","Reduce flashes","Swaps strobing for a slow fade and a steady glow. Damage and timing stay the same.",
   ["Off","On"],"Off","With this on, nothing flashes more than three times a second.","reduce_flashes",None)]),
 ("hold_toggle","Hold or toggle","Choose for each input that is normally held. Toggle releases on its own when you are knocked down.",[
  ("guard","Guard","Hold to guard, or toggle it up and down. Raising the guard is still the moment that parries.",["Hold","Toggle"],"Hold",None,"hold_block",None),
  ("power_wheel","Power wheel","Hold the wheel open, or toggle it. Time still slows while it is open.",["Hold","Toggle"],"Hold",None,"hold_wheels",None),
  ("aim","Aim","Hold to aim a cast, or toggle aiming on.",["Hold","Toggle"],"Hold",None,None,None),
  ("heavy_charge","Heavy charge","Hold to charge a heavy blow, or start the charge once and release it with a second input.",["Hold","Toggle"],"Hold",None,None,None),
  ("sprint","Sprint","Hold to run, or toggle running on until you stop.",["Hold","Toggle"],"Hold",None,None,None),
  ("crouch","Crouch","Hold to stay low, or toggle it.",["Hold","Toggle"],"Toggle",None,None,None),
  ("embody","Embodiment","Hold to stay embodied, or toggle it on until you let go or run dry.",["Hold","Toggle"],"Toggle",None,None,None),
  ("lock_on","Lock on","Hold to keep a foe locked, or toggle it.",["Hold","Toggle"],"Toggle",None,None,None)]),
 ("captions","Subtitles and captions","Story lines along the foot of the screen, and the talk that floats over people in the world.",[
  ("subtitles","Subtitles","Story and conversation lines along the foot of the screen.",["Off","On"],"On",None,"subtitles",None),
  ("floating_talk","Floating talk","Where the passing talk of the world appears. At the foot keeps every line in one place.",
   ["Over heads","Over heads and at the foot","At the foot only","Off"],"Over heads",None,None,"captions.floating_mode"),
  ("text_size","Text size","Size of subtitles and floating talk together.",["Small","Medium","Large","Largest"],"Medium",
   "Large text may wrap onto a second line in tight menus.","text_size_3",None),
  ("caption_background","Background","A dark panel behind subtitles and floating talk.",["None","Light","Dark"],"Light",None,"subtitle_background",None),
  ("speaker_names","Speaker names","Shows who is speaking beside each line.",["Off","On"],"On",None,"speaker_names",None),
  ("name_tints","Name tints","Gives each speaker's name its own tint. The name is always written too.",["Off","On"],"On",None,None,None),
  ("speaker_arrows","Speaker arrows","A small arrow beside a line when the speaker is out of view.",["Off","On"],"On",None,None,None),
  ("sound_captions","Sound captions","Writes out important sounds, such as a warning horn behind you or steel in the next room.",["Off","On"],"Off",None,None,None),
  ("fight_chatter","Talk in fights","How much floating talk shows during a fight. Story lines always show.",["All","Fewer","Story only"],"Fewer",None,None,"captions.fight_filter"),
  ("reading_time","Reading time","How long a line stays up. Longer gives slower readers more time.",["Normal","Longer","Until the next line"],"Normal",None,None,"captions.read_scale"),
  ("distance_fade","Fade with distance","Floating talk from far away grows smaller and fainter. Turn off to keep every line full size.",["Off","On"],"On",None,None,None)]),
 ("controls","Controls","Every action can be moved to any input, for each player and each device.",[
  ("one_hand_layout","One-hand layout","A layout for one hand on either side of the controller or keyboard. You can still move anything.",
   ["Off","Left hand","Right hand"],"Off","Your own bindings are saved and come back when you turn this off.","one_hand_layout",None),
  ("rebind","Change controls","Move any action to any input. If an input is already taken, you choose which action keeps it.",[],"",None,None,None),
  ("swap_sticks","Swap sticks","Move with the right stick and look with the left.",["Off","On"],"Off",None,None,None),
  ("camera_follow","Camera follow","The camera turns to keep your foe in view. Useful when one hand is busy.",["Off","Gentle","Strong"],"Off",None,None,None),
  ("stick_deadzone","Stick dead zone","How far a stick must move before it counts.",["0 to 30%"],"12%",None,None,None),
  ("trigger_point","Trigger point","How far a trigger must be pulled before it counts.",["10 to 90%"],"50%",None,None,None),
  ("restore_controls","Restore defaults","Puts every input in this section back as it was.",[],"",None,None,None)]),
]
LABELS={"tell_kinds":{
  "ordinary":{"name":"Ordinary strike","line":"A ring and a mark. Guard it or parry it."},
  "perilous":{"name":"Perilous strike","line":"A heavier ring with a diamond and a horn. A thrust can be parried. A sweep or a grab must be dodged."}},
 "sound_caption_samples":["[Warning horn, behind you]","[Steel rings, left]","[Fire takes hold, near]","[Ice cracks underfoot]","[Running water, ahead]"],
 "rebind":{"heading":"Change controls","waiting":"Use the new input now.","taken":"That input already does {action}. Give it to this action instead?",
   "swap":"Swap them","keep":"Keep the old one","cleared":"No input left for {action}. Choose one before leaving.","saved":"Controls saved.",
   "reset_q":"Put every control in this section back as it was?","reset_yes":"Restore","reset_no":"Keep mine"},
 "tips":["Every tell has a shape and a sound. Colour is only the third clue.",
   "Timing window helps your guard and your dodge together.",
   "Raising the guard is the parry, whether you hold it or toggle it.",
   "Talk in fights can be cut to the story lines alone.",
   "Each player in co-op keeps their own controls and their own assists.",
   "No reward or ending depends on any assist."]}
def build():
    J={"schemaVersion":1,"status":"DRAFT","draft":True,
       "about":"Combat settings text. Additive to options_menu.json: an option with 'extends' keeps that existing key. Numbers in {braces} come from the tuning key in 'tuning'. Spoiler-safe: visible from the title screen.",
       "source":"Claude/scripts/combat_options_text.py (story thread); design in Claude/systems/Combat_difficulty_and_accessibility_v1_OPTION.md",
       "sections":[],**LABELS}
    n=0
    for sid,name,blurb,opts in SECTIONS:
        sec={"id":sid,"name":name,"blurb":blurb,"options":[]}
        for k,l,d,vals,df,w,ext,tun in opts:
            o=dict(key=k,label=l,desc=d,values=vals,default=df)
            if w: o["warning"]=w
            if ext: o["extends"]=ext
            if tun: o["tuning"]=tun
            assert len(l)<=26 and len(d)<=130 and len(w or "")<=90,(k,len(d))
            sec["options"].append(o); n+=1
        J["sections"].append(sec)
    keys=[o["key"] for s in J["sections"] for o in s["options"]]
    assert len(keys)==len(set(keys)),"duplicate key"
    chk(J); assert all(len(t)<=80 for t in LABELS["tips"])
    return J,n
def md(J):
    L=["POSITION Combat settings text v1 (Claude): OPTION, paper only. The words for the combat parts of the settings menu. Design, numbers and the reasons are in `Claude/systems/Combat_difficulty_and_accessibility_v1_OPTION.md`. Spoiler-safe because it shows from the title screen. Luna owns final wording.\n",
       "# Combat settings text v1 (DRAFT)\n",
       "Claude · 2026-12-03. Data: `Claude/scripts/text/options_combat.json`, generated by `Claude/scripts/combat_options_text.py`. It adds to `options_menu.json`; where an option already exists there, the **Extends** column names the key it keeps. Numbers in `{braces}` are filled from the tuning table.\n"]
    for s in J["sections"]:
        L+=[f"## {s['name']}\n",f"*{s['blurb']}*\n","| Option | What it says | Choices | Default | Note | Extends |","|---|---|---|---|---|---|"]
        for o in s["options"]:
            L.append(f"| **{o['label']}** | {o['desc']} | {' / '.join(o['values'])} | {o['default']} | {o.get('warning','')} | {('`'+o['extends']+'`') if 'extends' in o else ''} |")
        L.append("")
    tk=J["tell_kinds"]
    L+=["## Tell names (shown in the Tells section and the move list)\n"]+[f"- **{v['name']}.** {v['line']}" for v in tk.values()]
    L+=["","## Sound caption samples\n"]+[f"- {x}" for x in J["sound_caption_samples"]]
    r=J["rebind"]
    L+=["","## Change controls panel\n",f"**{r['heading']}**\n",f"- Waiting: \"{r['waiting']}\"",f"- Taken: \"{r['taken']}\" [{r['swap']}] [{r['keep']}]",
        f"- Nothing left: \"{r['cleared']}\"",f"- Saved: \"{r['saved']}\"",f"- Restore: \"{r['reset_q']}\" [{r['reset_yes']}] [{r['reset_no']}]",
        "","## Menu tips\n"]+[f"- {t}" for t in J["tips"]]
    L+=["","## Lint\n","Checked by the generator: no button names, no words for the hidden meters, no list-of-three lines (the build's StoryLint Triad rule), no names past the first two labyrinths, labels at most 26 characters, descriptions at most 130."]
    return "\n".join(L)+"\n"
def main():
    J,n=build()
    for d in [os.path.join(ROOT,"scripts/text"),MIR+"/scripts/text"]:
        os.makedirs(d,exist_ok=True); json.dump(J,open(os.path.join(d,"options_combat.json"),"w"),indent=1,ensure_ascii=False)
    t=md(J)
    for d in [os.path.join(ROOT,"story"),MIR+"/story"]:
        os.makedirs(d,exist_ok=True); open(os.path.join(d,"Options_menu_combat_text_v1_OPTION.md"),"w").write(t)
    print("combat options",n,"sections",len(J["sections"]))
main()
