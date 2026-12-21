#!/usr/bin/env python3
"""Co-op interaction wheel text (2026-12-04, coordinator relay 00:26Z). Oriid: "develop co-op emotes where the players can emote
with each other ... hell divers, an interaction wheel with co-op options including the emote menu". The co-op thread
(cmsg_...7FFkBKFimv7bhzSVHkHhTh) builds the wheel; its first list was ping, come here, revive, trade, high five. Ids below
keep those names. "combo now" ships as "Tandem now", the game's word for two players' arts meeting (Coop_text_v1).
The player is not voiced: a call shows as floating talk over the caller with a grunt from their voice set (as the callouts).
No button names: the game draws the player's own glyph. Writes scripts/text/coop_wheel.json and
story/Coop_wheel_and_emotes_v1_OPTION.md, mirrors to project files. DRAFT."""
import json, os, re, sys, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolou?r\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtues?)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b",
   r"\b(Celestial|moon|eclipse|Wade|Rabbit)\b",r"\bblood\w*\b"]]+[re.compile(r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b")]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    no_three(w,s); assert len(s)<=90,(w,len(s)); return s

WHEEL={"name":"Signals","hint":"Hold to open. Let go on a choice.","pages":{"calls":"Calls","replies":"Replies","emotes":"Emotes","together":"Together"},
 "blocked_talk":"Not while someone is talking.","blocked_fight":"Emotes wait until the fight is over.",
 "partner_far":"Too far away. Get closer.","solo":"Signals need a partner."}

# id, label, captions (one picked at random), note for the build
CALLS=[
 ("ping","Mark",{"foe":["There!","Foe there."],"item":["Something here.","Look at this."],"place":["Look there.","There."]},
  "Places a mark on what the caller is looking at. The caption depends on what was marked. The mark lasts 10 s."),
 ("follow_me","Follow me",{"any":["Follow me.","With me.","This way."]},"Shows a trail to the caller on the partner's screen for 8 s."),
 ("come_here","Come here",{"any":["Over here.","To me.","Come here."]},"A beacon on the caller until the partner arrives."),
 ("wait","Wait",{"any":["Hold here.","Wait.","Hold up."]},"No mechanic. Just the caption and a hand raised."),
 ("revive","Revive me",{"any":["Help me up!","I'm down!","Get me up!"]},"Only while the caller is down. Points the partner's way."),
 ("tandem_now","Tandem now",{"any":["Now! With me!","Together, now!","On my strike!"]},"Lights the partner's art ring for 3 s so the two arts meet. This is the co-op 'combo now'."),
 ("cover_me","Cover me",{"any":["Cover me.","Watch my back.","I need a moment."]},"Marks the caller's attackers for the partner."),
 ("trade","Trade",{"any":["Want to trade?","Swap with me?"]},"Opens a trade offer on the partner's screen. Out of combat only."),
]
REPLIES=[
 ("yes","Yes",["Yes.","Right.","On it."]),
 ("no","No",["No.","Not that.","Leave it."]),
 ("thanks","Thanks",["Thanks.","Owe you one."]),
 ("sorry","Sorry",["Sorry.","My mistake."]),
 ("well_done","Well done",["Well done.","Nice work."]),
 ("go_on","You first",["You first.","After you."]),
]
# id, label, what the body does, caption (optional)
SOLO=[
 ("wave","Wave","A raised hand, side to side.","Hey!"),
 ("bow","Bow","A short bow from the waist.",""),
 ("cheer","Cheer","Both fists up.","Ha!"),
 ("laugh","Laugh","Head back, laughing.",""),
 ("shrug","Shrug","Shoulders up, palms out.","Who knows?"),
 ("point","Point","Points where the camera faces.",""),
 ("sit","Sit","Sits on the ground. Moving stands up.",""),
 ("salute","Salute","A fist to the chest, the Guard's salute.",""),
]
# paired: id, label, ask caption, join prompt, both do, left hanging captions
PAIRED=[
 ("high_five","High five","Up high!","Join in: High five","They slap hands overhead.",["...Fine.","Left hanging, then."]),
 ("arm_clasp","Arm clasp","Good to have you.","Join in: Arm clasp","They grip forearms, the old soldiers' greeting.",["Another time."]),
 ("embrace","Embrace","Come here, you.","Join in: Embrace","A quick hug and two thumps on the back.",["Suit yourself."]),
 ("back_to_back","Back to back","Back to back!","Join in: Back to back","They stand back to back with weapons out, ready for anything.",["Guess I'll watch both ways."]),
 ("toast","Toast","To us.","Join in: Toast","They knock flasks together and drink.",["More for me."]),
]
PAIR_UI={"asked":"{name} wants to {emote}.","join":"Join in","timeout_s":6,"radius_m":3}

J={"schemaVersion":1,"status":"DRAFT","source":"Claude/scripts/coop_wheel.py","wheel":{k:(lint(v,"wheel."+k) if isinstance(v,str) else {a:lint(b,"page."+a) for a,b in v.items()}) for k,v in WHEEL.items()},
 "calls":[dict(id=i,label=lint(l,i),captions={k:[lint(x,i) for x in v] for k,v in c.items()},note=n) for i,l,c,n in CALLS],
 "replies":[dict(id=i,label=lint(l,i),captions=[lint(x,i) for x in c]) for i,l,c in REPLIES],
 "emotes":[dict(id=i,label=lint(l,i),body=b,caption=lint(c,i) if c else None) for i,l,b,c in SOLO],
 "paired":[dict(id=i,label=lint(l,i),ask=lint(a,i),prompt=lint(p,i),body=b,leftHanging=[lint(x,i) for x in h]) for i,l,a,p,b,h in PAIRED],
 "pairUi":{k:(lint(v,"pair."+k) if isinstance(v,str) else v) for k,v in PAIR_UI.items()}}
p=os.path.join(HERE,"text/coop_wheel.json"); json.dump(J,open(p,"w"),indent=1,ensure_ascii=False)

L=["POSITION Co-op wheel text v1 (Claude): OPTION, paper only. Labels and captions for the co-op interaction wheel the co-op thread is building.","",
 "# Co-op wheel and emotes v1 (DRAFT)","",
 "Claude · 2026-12-04. Oriid asked for Helldivers-style co-op emotes on an interaction wheel with co-op options. Data: `Claude/scripts/text/coop_wheel.json`, generated by `scripts/coop_wheel.py`.","",
 "- **The wheel is called Signals.** It has three pages: Calls, Replies and Emotes.",
 "- **The player isn't voiced.** A call shows as floating talk over the caller, with a grunt from their chosen voice set, the same as the co-op callouts (`Coop_text_v1_OPTION.md`). One caption is picked at random.",
 "- **\"Combo now\" ships as \"Tandem now\".** Tandem is the game's word for two arts meeting, and \"combo\" is off the house word list.",
 "- **No control names in text.** The game draws the player's own glyph.","",
 f"Wheel hint: *{WHEEL['hint']}* Blocked: *{WHEEL['blocked_talk']}* / *{WHEEL['blocked_fight']}* / *{WHEEL['partner_far']}*","",
 "## Calls","","| Id | Label | Captions | What it does |","|---|---|---|---|"]
for i,l,c,n in CALLS:
    cap=" ".join(f"({k}) "+" / ".join(v) if k!="any" else " / ".join(v) for k,v in c.items())
    L.append(f"| `{i}` | **{l}** | {cap} | {n} |")
L+=["","## Replies","","| Id | Label | Captions |","|---|---|---|"]+[f"| `{i}` | **{l}** | {' / '.join(c)} |" for i,l,c in REPLIES]
L+=["","## Emotes (solo)","","| Id | Label | Body | Caption |","|---|---|---|---|"]+[f"| `{i}` | **{l}** | {b} | {c or '—'} |" for i,l,b,c in SOLO]
L+=["","## Paired emotes","",f"One player starts and the other sees *\"{PAIR_UI['asked']}\"* with a **{PAIR_UI['join']}** prompt. They have {PAIR_UI['timeout_s']} s and must be within {PAIR_UI['radius_m']} m. If nobody joins, the starter says a left-hanging line.","",
 "| Id | Label | Ask | Prompt | Both do | Left hanging |","|---|---|---|---|---|---|"]+[f"| `{i}` | **{l}** | {a} | {pr} | {b} | {' / '.join(h)} |" for i,l,a,pr,b,h in PAIRED]
L+=["","## For the co-op thread","",
 "- Ids match your first list: `ping`, `come_here`, `revive`, `trade`, `high_five`. If you've already named something differently, your id wins. Send it and I'll rename it here.",
 "- `ping` captions are keyed by what was marked: `foe`, `item` or `place`.",
 "- Emotes are blocked in combat and during story talk. Calls and replies work in a fight too (confirmed with the co-op thread, 12/04). `trade` is out of combat only, and it's left off the ring until a trade system exists.",
 "- Layout (co-op thread): the first ring is Calls, plus page wedges for Replies and Emotes. Emotes has a Together wedge holding the paired emotes. `revive` shows only while the caller is down.",
 "- The Guard's salute is the fist to the chest. It reads as the player's home city.",""]
d=os.path.join(ROOT,"story/Coop_wheel_and_emotes_v1_OPTION.md"); open(d,"w").write("\n".join(L))
for f in (p,d):
    r=os.path.relpath(f,ROOT); os.makedirs(os.path.dirname(os.path.join(MIR,r)),exist_ok=True); shutil.copy(f,os.path.join(MIR,r))
print("calls",len(CALLS),"replies",len(REPLIES),"emotes",len(SOLO),"paired",len(PAIRED))
