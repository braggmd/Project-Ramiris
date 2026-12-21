# Endgame fight lines for combat's new endgame fights (vault systems/Endgame_fights_Celestial_Keepers_captains_v1_OPTION.md,
# combat patches on-0d95c36 0014 Keeper daises and 0015 captain duels). 2026-12-04, story thread. DRAFT.
# Writes text/endgame_fight_lines.json:
#   keepers.<labyrinth>: the new fight rules' lines (the braziers, the lantern, the ring surge, the basins and sores, the
#     beat, the sun shaft), plus the dais waking and going dark. The older per-fight events (phase_2, parried, ...) stay
#     in boss_fight_lines_v1 (Keeper_fight_scripts_v1); these add to them.
#   listener: chapter marks for lab_draw_listener (node id -> chapter), and lines for each new chapter's pull.
#   captains.<id>: open lines by meeting and record, each move's lines, last stand, the one mercy, the fall by record.
#     Record keys, first that holds wins: clean_stood (never struck first and stood for the weak), clean, spared
#     (was spared once and struck first anyway), struck_first. "meet" = a meeting before the last duel, "last" = the duel.
#   captain_fall_companions.<id>.<companion>: one line from the companion in the party when the captain falls.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r",r"\bcolou?r",r"\bcombo\b",r"\bblood",r"\bposture\b",r"\blamp-?bearer\b",
  r"\b(north|south|east|west)",r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b",
  r"\b(press|hold|tap)\s+[A-Z]\b|\b(button|key)\b"]]
ERR=[]; N=0
def chk(k,t,cap=130):
    global N; N+=1
    try:
        for b in X: assert not b.search(t),(k,t,b.pattern[:24])
        no_three(k,t); assert len(t)<=cap,(k,len(t),t)
    except AssertionError as e: ERR.append(e.args)
def walk(k,v):
    if isinstance(v,str): chk(k,v)
    elif isinstance(v,list): [walk(f"{k}[{i}]",x) for i,x in enumerate(v)]
    elif isinstance(v,dict): [walk(f"{k}.{a}",b) for a,b in v.items() if a not in ("chapters","who","note")]

NAR="Narration"
KEEPERS={
 "pyre":{"who":"The Cinder Warden",
  "wake":"Behind it the old dais wakes. A sigil of fire opens in the stone like an eye.",
  "brazier_out":["Dark. You've put out my supper.","One less mouth of fire. I still have five."],
  "brazier_fed":["You lit it for me? How thoughtful.","Every fire you make is mine. Keep making them."],
  "all_dark":"All six out. Cold. I'd forgotten cold.",
  "fall":"The sigil on the dais closes. The stone is only stone again."},
 "hoarfrost":{"who":"The Rime Bride",
  "wake":"Behind her the dais wakes. A sigil of frost spreads across it like breath on glass.",
  "lantern_first":"That lantern. Edda carried it to my wedding. It will tell you all my steps. Cheat, then.",
  "lantern_named":NAR+": Edda's lantern flares, and frost writes her next step in the air over the veil.",
  "no_lantern":"No lantern? Then you'll have to watch me properly.",
  "fall":"The frost sigil melts off the dais and runs away into the cracks."},
 "volt":{"who":"The Linesman",
  "wake":"Behind him the dais wakes. A sigil of light crawls along it, spitting.",
  "ring_surge":["Ring's live! Get off the floor if you can.","Mind the rail. It's the red one. It's always the red one."],
  "mend":["Spliced. Again.","There. Good as new. Nearly."],
  "wet_channel":"Water in the channels. That's going to sting somebody.",
  "all_cut":"Every line down at once. Nobody's ever done that.",
  "fall":"The sigil on the dais flickers twice and goes out with a small sad pop."},
 "aqua":{"who":"The Drowned Mercy",
  "wake":"Behind her the dais wakes. Its sigil rises through the stone like something coming up for air.",
  "basin_cleansed":["That basin's clear. How did you do that?","Clean water. I'd forgotten the sound of it."],
  "sore_healed":["It stopped hurting. Just there. Just for a moment.","Oh. That one's closed. Is that you?"],
  "sores_five":"I can rest now. Can I? Can I rest now?",
  "sores_five_narr":"The fifth sore closes. She stops reaching for you and looks at her own hands.",
  "fall":"The sigil sinks back into the stone like a stone into a pond."},
 "thrum":{"who":"The Bellwright",
  "wake":"Behind him the dais wakes. Its sigil hums before it shines.",
  "beat_answered":["Yes! On the beat!","That's it. That's ringing."],
  "beat_missed":["Early. You rang early.","Late. A bell won't wait for you."],
  "beat_run":"Three in a row. You're a ringer now.",
  "fall":"The sigil on the dais rings once, very softly. Then it goes dark."},
 "dawnlight":{"who":"King's Shadow",
  "wake":"Behind it the dais wakes. Its sigil lights in your own shape.",
  "break_in_light":["The light found me. It always does.","There. In the light, I'm only a man."],
  "struck_in_dark":["In the dark I'm your shadow. You can't cut your own shadow.","Wait for the light. He never could."],
  "shaft_near":NAR+": The light swings toward you both, slow as a clock hand.",
  "fall":"The sigil goes out, and for a moment your shadow lies where it should."},
}
LISTENER={
 "chapters":{"l1":1,"l2":1,"l3":1,"l3_s2":1,"l4":2,"l5":2,"l6":2,"l7":3,"l7_s2":3,"l8":3},
 "chapter_titles":{"1":"The mountain","2":"The Charter","3":"What we kept"},
 "chapter_2":"Now the middle. The dark leans in for the middle. Hold on to the stool.",
 "chapter_3":"Last part. It pulls hardest at the end. Everybody wants to hear an ending.",
 "pull_narr":NAR+": The dark pulls at your sleeves like a child who wants to show you something.",
 "who":"Last Listener",
 "note":"chapters: suggested chapter for each node of lab_draw_listener (so ListenerChapterLines can go). chapter_2/3 play as the chapter starts; pull_narr once when the pull first moves the stool."}

def C(meet,last,**k): return {"open":{"meet":meet,"last":last},**k}
CAPTAINS={
 "ysgar":C(
   {"first":"Look at me when you do it.","clean":"You again. You still strike second. Good.",
    "spared":"One mercy. You've had it.","struck_first":"The one who strikes while others speak. I remember you."},
   {"clean_stood":"You stood for the small ones. I give you your name. Few of your kind have one.",
    "clean":"I give you your name. Few of your kind have one.",
    "spared":"I let you live once. Show me it was worth the breath.",
    "struck_first":"Come then, city-thing. Let us end it."},
   hook=["Come here.","Closer. I want to see your eyes.","The crook brings everything home."],
   hook_dodged=["Good feet. Old wolves notice feet.","Out of the crook. Not many manage it."],
   last_stand={"clean":"There. Now it is a fight worth the name.","struck_first":"Not yet. A wolf stands until it can't."},
   spare="Stay down. You've earned the rest.",
   fall={"clean":"Wear it. Tell your King a wolf fell standing.","spared":"Tell your King a wolf fell standing.",
         "struck_first":"You struck while I spoke. ...Still. I fell standing."},
   cloth_narr=NAR+": He holds out a strip of cloth from his halberd. His hand is steady until it isn't."),
 "hessa":C(
   {"first":"I could have taken them. That isn't how it's done.","clean":"You again. Still pretending you're different.",
    "spared":"I let you live. Was it worth it? Show me.","struck_first":"Struck first again. Of course you did."},
   {"clean_stood":"You stood for the weak again. They forgot you. I didn't.",
    "clean":"No more horns after this one. Let's see what you are.",
    "spared":"No more horns. No more mercy either.",
    "struck_first":"No more horns after this one. You'll die the way your kind fights."},
   wave=["Sisters. Brothers. To me.","Again. Wear it down.","Last call. Make it count."],
   horn_drop=["Enough horns. Alone, then.","The pack's done its part. Now it's mine."],
   last_stand={"clean":"Your kind always flinches about now. ...You didn't.","struck_first":"There it is. The flinch."},
   spare="Live. Watch them go.",
   fall={"clean":"Your kind is soft. You were... less soft.","spared":"As I said. Your kind.","struck_first":"As I said. Your kind."}),
 "korrund":C(
   {"first":"Your walls. My wall. We'll see.","clean":"Back again. The wall's still here.",
    "spared":"One mercy, I said. I keep count.","struck_first":"Hit me while I talked. Hit the wall, then."},
   {"clean_stood":"You stand in front of people. So do I. Let's see whose wall breaks.",
    "clean":"I hold. That's what I am.","spared":"I hold. And this time I don't let you up.",
    "struck_first":"I hold. That's what I am."},
   order_charge=["Hulks. Through them.","Break their line."],
   brace=["Hit the wall. Go on.","Wall holds."],
   clock_half="Half your time gone. The wall's still here.",
   clock_last="Nearly. The wall always holds in the end.",
   held=["The wall holds.","Go home. Count what you lost."],
   last_stand={"clean":"Cracked. Still standing.","struck_first":"Cracked. Still standing."},
   spare="Stay down. One mercy. Next time, the wall wins.",
   fall={"clean":"Something... got through. Good. Something should.","spared":"Something... got through.","struck_first":"Something... got through."},
   hulks_freed=NAR+": The chains go slack. His Hulks stand over him, then come at you with nothing left to hold them."),
}
FALL={
 "ysgar":{"saiya":"He meant that. About the name. I hate that he meant it.","rhen":"The riders would have sung for him. Enemy or not.",
          "kaelin":"He didn't run. He was never going to run.","lirael":"Rest, old wolf. Whatever's left of you.",
          "wade":"He lowers his sword point to the ground until the old wolf is still."},
 "hessa":{"saiya":"She wanted us to be what she said. We weren't. Good.","rhen":"Last of her pack. She called and nobody came.",
          "kaelin":"She was so sure. Right up to the end she was so sure.","lirael":"She hated us so carefully. It must have been exhausting.",
          "wade":"He picks up the bone horn and sets it on her chest."},
 "korrund":{"saiya":"Walls fall. That's the whole trick of them.","rhen":"Big lad. Took some moving.",
            "kaelin":"Is it over? The gate's open. It's actually open.","lirael":"The Hulks are free of him. Of each other. Of everything.",
            "wade":"He sets his shoulder to the tower shield and tips it flat over the captain."},
}
for k,v in KEEPERS.items(): walk("keepers."+k,v)
walk("listener",LISTENER); walk("captains",CAPTAINS); walk("fall",FALL)
for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
out={"draft":True,"about":("Endgame fight lines [DRAFT - Claude story thread 2026-12-04] for combat's Keeper daises (0014) and captain "
  "duels (0015). Lines starting 'Narration: ' are narration, the rest the Keeper's or captain's own (bubble plus subtitle). "
  "Lists: pick one per event, no repeat until all are used. Record keys for captains: clean_stood if never struck first and "
  "warden.<id>.stood, clean if never struck first, spared if warden.<id>.spared_player, else struck_first; a key that is "
  "missing falls back to the next one down. meet.first is the first meeting. Wade's lines are gestures."),
  "keepers":KEEPERS,"listener":LISTENER,"captains":CAPTAINS,"captain_fall_companions":FALL}
os.makedirs(os.path.join(HERE,"text"),exist_ok=True)
json.dump(out,open(os.path.join(HERE,"text","endgame_fight_lines.json"),"w"),indent=1,ensure_ascii=False)
print("lines",N)
