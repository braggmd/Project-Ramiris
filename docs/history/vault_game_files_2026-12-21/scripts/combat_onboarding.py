# Combat onboarding v2 and the in-game move list (2026-12-04, coordinator relay 01:22Z).
# Tutorial prompt cards for every weapon string, power weave, parry, block, dodge, the two tells (amber and crimson), the break
# bar and the Tandem arts, plus the in-game move list page. Inputs are the build's real InputMap actions
# (v9-integration f90cf5d: scripts/Remiris/Core/InputActions.cs). Player text never names a key: each card and move list row
# carries "inputs", and the game draws the glyph for each from InputGlyphs.For(action, family).
# Numbers and names come from the build: Combat/WeaponMovesets.cs, Combat/WeaveArts.cs, AI/EnemyMoves.cs (Peril),
# AI/EnemyAIFeel.cs (tell kit), AI/EnemyPosture.cs, AI/EnemyWard.cs (parry feeds a cast), Coop/TandemArts.cs, Shared/Constants.cs.
# Base cards (world and power cards) come from onboarding.py (encounters/combat_cards_base.json); this file adds the inputs and
# the new combat cards. Writes encounters/combat_onboarding_v2.json (drop-in for the game's data/text/combat_onboarding.json),
# text/move_list.json and story/Move_list_and_combat_onboarding_v2_OPTION.md. DRAFT.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
SPOIL=r"\b(Celestial|moons?|prison|Wade|Rabbit|vessel|Shepherd|Unknown|Shadow|Ramiris)\b"
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\blamp-?bearer\b",r"\bblood\b",SPOIL,
  r"\b(press|button|trigger|bumper|stick|LB|RB|LT|RT|R1|R3|mouse|click|ctrl|alt|wheel up|wheel down)\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
def lint(s,w,cap=160):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    no_three(w,s); assert len(s)<=cap,(w,len(s),s)

# The build's actions. "hand:weapon" and "hand:power" are resolved by the game to HandLeft or HandRight, whichever hand holds
# the weapon or the power at the time (BUILD HOOK, see the doc).
ACTIONS={"HandLeft","HandRight","hand:weapon","hand:power","Stealth","Dodge","LockOn","Duck","Jump","Sprint","Use","PolarityRadial","PolaritySide","PairNext","PairPrev"}
def chk(inputs,w):
    for a in inputs:
        assert a.split("+")[0] in ACTIONS and all(x in ACTIONS for x in a.split("+")),(w,a)

# ---------- 1. the cards ----------
base=json.load(open(os.path.join(HERE,"encounters","combat_cards_base.json")))
BASE_INPUTS={"tp_string":["hand:weapon"],"tp_parry":["Stealth"],"tp_finish":["hand:weapon"],"tp_wall":["hand:weapon"],
 "tp_grip":["Dodge+hand:weapon"],"pp_cast":["hand:power"],"pp_weave":["hand:weapon","hand:power"],"hp_weave":["hand:power"],
 "vp_weave":["hand:power"],"ap_weave":["hand:power"],"tp_weave":["hand:power"],"dp_weave":["hand:power"],"lp_weave":["hand:power"],
 "vp_load":["Duck","hand:power"],"tp_weld":["Duck","hand:power"],"lp_shroud":["Duck","hand:power"],"pp_blade_ward":["Stealth"],
 "tp_ring":["hand:power"],"dp_pull":["hand:power"],"lp_flare":["hand:power"]}
# rewrites of base cards (v2): the parry card now says how, the grip card how to hold it
REWRITE={"tp_parry":"Guard just as the blow lands to parry it. Hold the guard instead to block.",
 "tp_grip":"Hold the dodge and swing to take the weapon in both hands. Slower blows, and the heavy one charges while held."}
cards=[]
for c in base["prompts"]:
    c=dict(c); c["text"]=REWRITE.get(c["id"],c["text"]); c["inputs"]=BASE_INPUTS.get(c["id"],[]); cards.append(c)
def card(id,where,trigger,text,teaches,inputs,hook=None,after=None):
    lint(text,id); chk(inputs,id)
    d=dict(id=id,where=where,trigger=trigger,text=text,teaches=teaches,inputs=inputs)
    if hook: d["hook"]=hook
    if after: d["after"]=after
    cards.append(d)
# new combat cards (yard first; anywhere if the yard was skipped)
card("tp_lock","temple yard, or the first fight","first foe in reach","Lock on to keep your eyes on one foe. Lock again to let go.","lock-on",["LockOn"],"watch: first foe within 6 m")
card("tp_dodge","temple yard, or the first hit taken","first hit taken","Dodge with a direction. For a breath at the start, nothing touches you.","dodge",["Dodge"],"watch: first Health.Damage from a foe")
card("tp_block","temple yard, or the first blocked hit","first blocked hit","Blocking stops most of an ordinary hit. A parry stops all of it and staggers the foe.","block",["Stealth"],"watch: first 'Guarded'")
card("tp_charge","after the yard","first swing held","Hold a swing to charge it. Let go to strike.","charged swings",["hand:weapon"],"watch: StanceCombat.ChargedLights or MaulCharge first above 0")
card("tp_amber","temple yard, or the first ordinary tell","first amber tell on the player","A pale ring and a mark over the head: an ordinary blow. A block holds it, and a parry turns it.","the amber tell",["Stealth","Dodge"],"watch: TellColourNow, peril None, target = player")
card("tp_crimson","the first perilous move (Act 1)","first crimson tell on the player","A dark red ring and a white diamond, with a horn: a perilous blow. A block won't hold it.","the crimson tell",["Dodge"],"watch: PerilTellShown")
card("tp_peril_thrust","the first perilous thrust","first Peril.Thrust windup","A perilous thrust smashes through a block. Parry it or dodge.","perilous thrust",["Stealth","Dodge"],"watch: CurrentPeril == Thrust")
card("tp_peril_sweep","the first perilous sweep","first Peril.Sweep windup","A perilous sweep goes under a block and past a parry. Dodge, or be somewhere else.","perilous sweep",["Dodge"],"watch: CurrentPeril == Sweep")
card("tp_peril_grab","the first perilous grab","first Peril.Grab windup","A perilous grab can only be dodged. If it lands, it holds you a moment.","perilous grab",["Dodge"],"watch: CurrentPeril == Grab")
card("tp_reel","temple yard, or the first break bar that drains","a foe's break bar starts draining","Give a foe a moment and its break bar drains. Keep the pressure on.","the bar drains",[],"watch: posture regen starts on a foe the player hit")
card("tp_parry_cast","the first ward after Pyre","first clean parry with a power in hand","A clean parry readies a free cast for a moment. It cracks nearby wards too.","parry feeds a cast",["Stealth","hand:power"],"watch: EnemyWard.FreeCastReady first true")
card("tp_switch","after the second power","second power owned","Hold the power wheel to choose a power for each hand. Scroll to step through them.","choosing powers",["PolarityRadial","PairNext"],"watch: owned powers == 2")
card("cp_tandem","co-op, the first fight with two players","both players own a power","Weave on the same foe as your partner within a heartbeat. The two arts meet in a Tandem art.","Tandem arts",["hand:power"],"watch: coop on, both seats Weaves > 0")
card("cp_tandem_went","co-op","first Tandem art goes off","Every pair of powers has its own Tandem art. The same power twice lands twice as hard.","Tandem pairs",[],"watch: TandemArts.Went first time")
card("cp_tandem_call","co-op","first Tandem art goes off, after cp_tandem_went","Call 'Tandem now' from the signals to tell your partner you're ready.","calling a Tandem",[],"show after cp_tandem_went; the call id is tandem_now (text/coop_wheel.json)")
for c in cards: lint(c["text"],c["id"]); chk(c["inputs"],c["id"])
ids=[c["id"] for c in cards]; assert len(ids)==len(set(ids))
ON=dict(schemaVersion=2,draft=True,status="DRAFT, story thread (Claude) 2026-12-04, v2 (inputs from v9-integration f90cf5d)",
 about="Combat and world onboarding cards. Each card shows once, never blocks, and fades after 6 s or on the action. 'inputs' lists InputMap actions; the card draws InputGlyphs.For(action) beside the text, in order. 'hand:weapon' and 'hand:power' resolve to HandLeft or HandRight by what that hand holds. 'A+B' means hold A, then use B. 'hook' says what fires a new card (cards without one keep v1's watcher).",
 prompts=cards)
json.dump(ON,open(os.path.join(HERE,"encounters","combat_onboarding_v2.json"),"w"),indent=1,ensure_ascii=False)

# ---------- 2. the move list ----------
FAM=[("slash","Slash",["Rising cut","Return cut"],"Cleave","A wide sweep, then a wider one. The Cleave shoves foes back.",1.6),
 ("pierce","Pierce",["Thrust","Twin thrust"],"Driving lunge","Long reach. The Driving lunge closes two strides at once.",1.7),
 ("jab","Jab",["Jab","Jab","Jab"],"Gut stab","The quickest string. Twice the harm from behind.",1.5),
 ("blunt","Blunt",["Bash","Backhand"],"Overhead","Slow and heavy. Breaks a guard fastest of all.",1.9),
 ("unarmed","Unarmed",["Punch","Cross"],"Kick","For empty hands. The Kick knocks a foe back.",1.4)]
WEAVE=[("Thermal","Pyre","Flame arc","A burning sweep. Every foe in the arc catches fire.",None),
 ("Kinetic","Hoarfrost","Shatter slam","Frost bursts round you. A chilled foe's guard cracks.",None),
 ("Electrostatic","Volt","Lightning lunge","You cross the gap in a flash. The foe is left charged and stunned.","Load"),
 ("Aqua","Aqua","Undertow","A flowing cut that soaks foes and mends you a little.",None),
 ("Resonant","Thrum","Ringing blow","A heavy note through the steel. Breaks a guard faster than anything.","Weld prop"),
 ("Gravitational","Draw","Reeling hook","A long hooking cut that drags the foe in to you.",None),
 ("Luminous","Dawnlight","Dawn cut","A cut of light. It dazzles foes and shows what hides.","Shroud")]
SECOND={"Load":"Lay a quiet charge on a target. Set it off later.","Weld prop":"A loose thing stays put. A foe stays put too, briefly.","Shroud":"A pool of dark that hides whoever stands in it."}
NAME={k:v for k,v,*_ in WEAVE}
# Tandem arts (TandemArts.Pairs): player text is mine, written from the build's 'Does' line
T={("Thermal","Kinetic"):("Steam crack","Fire on frost. A burst of steam cracks the guard deep."),
 ("Thermal","Electrostatic"):("Arc bloom","The charge catches the flame. Foes close by are thrown and set alight."),
 ("Thermal","Aqua"):("Scald veil","A cloud of steam that soaks and blinds foes near."),
 ("Thermal","Resonant"):("Bellows","The note fans the flame. Fire runs round the foe and it reels."),
 ("Thermal","Gravitational"):("Ember tether","The hook drags the burning foe into the others. They all catch."),
 ("Thermal","Luminous"):("Sunfire","Dawn and flame together. Foes near are dazzled as they burn."),
 ("Kinetic","Electrostatic"):("Glass shock","Frozen and charged. The foe goes rigid and its guard shatters."),
 ("Kinetic","Aqua"):("Deep freeze","Soaked and chilled at once. The foe freezes solid on iced ground."),
 ("Kinetic","Resonant"):("Shatterbell","The note finds the frost. The guard breaks outright."),
 ("Kinetic","Gravitational"):("Ice anchor","The hook pins the frozen foe where it stands."),
 ("Kinetic","Luminous"):("Frost prism","Light splits through the ice. Every foe near is dazzled."),
 ("Electrostatic","Aqua"):("Live tide","The soak carries the charge. Foes standing near are shocked still."),
 ("Electrostatic","Resonant"):("Thunderclap","Charge and note go off together. A clap throws every foe close by."),
 ("Electrostatic","Gravitational"):("Lightning reel","The hook runs down the charge and reels in every foe near."),
 ("Electrostatic","Luminous"):("Sunbolt","A white bolt. Foes near are stunned and shown."),
 ("Aqua","Resonant"):("Riptide ring","The note rolls the water out. Foes near are soaked and knocked back."),
 ("Aqua","Gravitational"):("Drowning knot","Current and hook drag every foe near into one knot."),
 ("Aqua","Luminous"):("Dawn spring","Water and light mend you both."),
 ("Resonant","Gravitational"):("Hammer and anvil","Pulled onto the note. A huge blow to the guard."),
 ("Resonant","Luminous"):("Clarion","A ringing light. Foes near are shown and shaken."),
 ("Gravitational","Luminous"):("Blinding hook","The dazzled foe is dragged out of its stance.")}
assert len(T)==21
rows=[]
def row(sec,id,name,inputs,text,gate=None,data=None):
    lint(text,id,140); lint(name,id,40); chk(inputs,id)
    d=dict(section=sec,id=id,name=name,inputs=inputs,text=text)
    if gate: d["gate"]=gate
    if data: d["build"]=data
    rows.append(d)
# basics
row("basics","ml_swing","Swing",["hand:weapon"],"Each hand swings what it holds. Swing again before a swing ends to keep the string going.")
row("basics","ml_charge","Charged swing",["hand:weapon"],"Hold a swing to charge it, then let go. A tap is an ordinary swing.")
row("basics","ml_grip","Two-hand grip",["Dodge+hand:weapon"],"Hold the dodge and swing to grip with both hands. One hand swings light, the other holds a heavy that charges.")
row("basics","ml_lock","Lock on",["LockOn"],"Keep one foe in view. Lock again to let go.")
row("basics","ml_dodge","Dodge",["Dodge"],"Dodge with a direction. You can't be touched for a breath at its start.",data="DodgeIFrames 0.30 s by default, +0.05 s per step of the Timing window assist")
row("basics","ml_block","Block",["Stealth"],"Hold to guard. An ordinary hit only lands a quarter as hard. A perilous one breaks through.",data="DefenseBlockMult 0.25")
row("basics","ml_parry","Parry",["Stealth"],"Tap the guard just as the blow lands. The foe staggers, open to a counter, and its break bar jumps.",data="parry window 0.2 s (harsh) / 0.3 s (easier); ParryStagger 1.5 s")
row("basics","ml_parry_cast","Parry into a cast",["Stealth","hand:power"],"After a clean parry your next cast is free for a moment. The parry also cracks wards nearby.",gate="first power",data="ParryCastWindow 2.5 s; ParryWardBreakRadius 5 m")
# strings
for fid,label,steps,fin,feel,mult in FAM:
    chain=" > ".join(steps)
    row("strings","ml_str_"+fid,label,["hand:weapon"],f"{chain}, then {fin}. {feel}",gate=f"a {label.lower()} weapon" if fid!="unarmed" else None,
        data=f"WeaponMovesets.Strings[{label}]; finisher x{mult}")
row("strings","ml_str_two_hand","Two-handed",["Dodge+hand:weapon"],"Light blows chain from one hand. The other hand holds a heavy blow that charges. A short charge does no harm.",data="Tight grip: MaulLight chain, MaulHeavy; MaulHeavyMinCharge")
row("strings","ml_finisher","Finisher",["hand:weapon"],"The last swing of a string is the finisher. On a reeling foe it hits hardest of all and ends the break.")
# weaves
for pol,power,art,does,second in WEAVE:
    row("weaves","ml_weave_"+power.lower(),art,["hand:weapon","hand:power"],f"Cast {power} mid-string and the next swing is the {art}. {does}",gate=f"power.{power.lower()}",data=f"WeaveArts.Table[{pol}]")
    if second:
        row("weaves","ml_second_"+second.split()[0].lower(),second,["Duck","hand:power"],f"Cast {power} while crouched. {SECOND[second]}",gate=f"{power} tier 1")
row("weaves","ml_weave_finisher","Woven finisher",["hand:power"],"Weave on the last swing of a string. The art keeps the finisher's weight.")
# tells
row("tells","ml_tell_amber","Amber tell",["Stealth","Dodge"],"A pale amber ring and a mark over the head. An ordinary blow. A block holds it, and a parry turns it.",data="CombatAssists.Ordinary #f5d76e, thin white rim, '!' with a cream glint 0.1 s before the strike")
row("tells","ml_tell_crimson","Crimson tell",["Dodge"],"A thick dark red ring, a white diamond and a horn. A perilous blow. Read which kind before you answer.",data="CombatAssists.Perilous #b0182c, double ring, diamond, horn")
row("tells","ml_peril_thrust","Perilous thrust",["Stealth","Dodge"],"Smashes through a block. Parry it, and the parry rocks the foe. Or dodge.",data="Peril.Thrust")
row("tells","ml_peril_sweep","Perilous sweep",["Dodge"],"Goes under a block and past a parry. Dodge, or be out of reach.",data="Peril.Sweep")
row("tells","ml_peril_grab","Perilous grab",["Dodge"],"Only a dodge or distance beats it. If it lands, it holds you a moment.",data="Peril.Grab")
# the break bar
row("break","ml_bar","Break bar",[],"Clean hits and parries fill a foe's break bar. Heavy blows and Thrum fill it fastest.",data="EnemyPosture: the posture meter, on screen as the break bar")
row("break","ml_bar_drain","Keep the pressure",[],"Leave a foe alone for a moment and its bar drains away.",data="PostureRegenDelay 1.4 s, then 18% a second")
row("break","ml_reel","Reeling",["hand:weapon"],"A full bar breaks the guard. The foe reels for a moment and takes more from your weapon.",data="PostureBreakTime 2.2 s")
row("break","ml_crush","Crushing blow",["hand:weapon"],"A finisher or a charged heavy on a reeling foe. The hardest blow there is.")
# tandems
row("tandem","ml_tandem","Tandem arts",["hand:power"],"In co-op, both of you weave on the same foe close together. The two arts meet in a Tandem art.",gate="co-op",data="CoopTuning.TandemWindow 0.8 s, once per foe per TandemCooldown")
for (a,b),(nm,tx) in T.items():
    row("tandem","ml_tandem_"+nm.lower().replace(" ","_"),nm,[],tx,gate=f"co-op, seen once",data=f"{NAME[a]} + {NAME[b]}")
for pol,power,art,*_ in WEAVE:
    row("tandem","ml_twin_"+power.lower(),"Twin "+art.lower(),[],f"You both weave {power}. The art lands twice as hard on the guard.",gate="co-op, seen once",data=f"TandemArts.Echo({pol})")
SECTIONS=[("basics","Moving and guarding"),("strings","Weapon strings"),("weaves","Weaves"),("tells","Reading a blow"),("break","The break"),("tandem","Tandem arts")]
ML=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-04",
 about="The in-game move list (pause > Moves). Rows show in their section, in order, with the glyphs of 'inputs' drawn from InputGlyphs.For. A row with 'gate' shows once the gate is met (a weapon family held, a power owned, a Tandem seen). 'build' is for the team, never shown.",
 sections=[dict(id=s,title=t) for s,t in SECTIONS],rows=rows)
os.makedirs(os.path.join(HERE,"text"),exist_ok=True)
json.dump(ML,open(os.path.join(HERE,"text","move_list.json"),"w"),indent=1,ensure_ascii=False)

# ---------- 3. the doc ----------
GL={"HandLeft":"left hand (LMB / LT)","HandRight":"right hand (RMB / RT)","hand:weapon":"weapon hand","hand:power":"power hand",
 "Stealth":"guard (Left Ctrl / RB): tap parry, hold block","Dodge":"dodge (Q / pad B)","LockOn":"lock (T / R3)","Duck":"crouch",
 "PolarityRadial":"power wheel (hold R / LB)","PairNext":"next power (mouse wheel)"}
def show(inp): return ", ".join(" held + ".join(f"`{x}`" for x in a.split("+")) for a in inp) or "none"
L=["POSITION Move list and combat onboarding v2 (Claude): OPTION, paper only. Text is DRAFT for Luna; inputs and numbers come from the build.","",
"# Move list and combat onboarding (v2, DRAFT)","",
"Claude, story thread, 2026-12-04 (coordinator relay 01:22Z). Made by `scripts/combat_onboarding.py`. Writes `scripts/encounters/combat_onboarding_v2.json` (drop-in for the game's `data/text/combat_onboarding.json`) and `scripts/text/move_list.json`. It goes with `story/Move_list_and_combat_codex_v1_OPTION.md`, which keeps the codex entries for the 18 weapons and seven powers. The base cards come from `scripts/onboarding.py`; v1 of the cards is in `archive/combat_onboarding_v1.json`.","",
"**Sources in the build** (`claude/v9-integration` at `f90cf5d`): `Core/InputActions.cs`, `Platform/InputGlyphs.cs`, `Combat/WeaponMovesets.cs`, `Combat/WeaveArts.cs`, `Combat/StanceCombat.cs`, `AI/EnemyMoves.cs`, `AI/EnemyAIFeel.cs`, `AI/EnemyPosture.cs`, `AI/EnemyWard.cs`, `Coop/TandemArts.cs`, `Shared/Constants.cs`, `Story/CombatPrompts.cs`.","",
"## The real inputs","",
"Player text never names a key. Each card and row lists InputMap actions in `inputs`, and the game draws the glyph for the pad in the player's hands. The bindings below are the build's defaults, for the team only.","",
"| Action | Default (keyboard / pad) | Used for |","|---|---|---|",
"| `HandLeft` | LMB / LT | The left hand's slot: swing, cast or use |",
"| `HandRight` | RMB / RT | The right hand's slot |",
"| `Stealth` | Left Ctrl / RB | In combat: tap = parry, hold = block |",
"| `Dodge` | Q / pad B | Tap + direction = dodge. Hold + a hand = two-hand grip |",
"| `LockOn` | T / R3 | Lock on and off |",
"| `Duck` | crouch | Crouched cast = the power's second cast |",
"| `PolarityRadial` | hold R / LB | The power wheel |",
"| `PairNext`, `PairPrev` | mouse wheel | Step the right hand's power (with `LeftHandMod`, the left) |","",
"`hand:weapon` and `hand:power` are new tokens: the game resolves each to `HandLeft` or `HandRight` by what that hand holds right now. `A+B` means hold A, then use B.","",
"## Build hooks (for the combat and build threads)","",
"1. **Glyphs on the card.** `CombatPromptWatch.Display` shows text only. It should draw `InputGlyphs.For(action)` for each entry in `inputs`, left of the text.",
"2. **New card triggers.** Each new card has a `hook` line naming what to watch. All read counters that already exist, so the watcher still needs no hooks in combat code.",
"3. **Move list page.** A pause tab reading `data/text/move_list.json`: sections in order, rows gated by `gate`. The `build` field is never shown.",
"4. **Dev text on the HUD.** `UI/RemirisHud.cs:468` prints \"hold RB / Ctrl = block\" and \"dmg taken x0.25\" in normal play. That line should be dev only, or use the glyph.","",
"## Cards","",
f"{len(cards)} cards: {len(base['prompts'])} from v1 (two reworded) and {len(cards)-len(base['prompts'])} new.","",
"| Id | Shows when | Text | Inputs |","|---|---|---|---|"]
for c in cards: L.append(f"| `{c['id']}` | {c['trigger']} | {c['text']} | {show(c['inputs'])} |")
L+=["","## Move list","",f"{len(rows)} rows in {len(SECTIONS)} sections. Everything in the build column is real data from the build.",""]
for s,t in SECTIONS:
    L+=[f"### {t}","","| Move | Inputs | Text | Shows | Build |","|---|---|---|---|---|"]
    for r in rows:
        if r["section"]==s: L.append(f"| {r['name']} | {show(r['inputs'])} | {r['text']} | {r.get('gate','always')} | {r.get('build','')} |")
    L.append("")
L+=["## Friction","",
"- **\"Guard\" names the parry and block input.** The action is still called `Stealth` in code (Oriid reversed it on 11/14). The cards say \"guard\", which matches what the player does.",

"- **Tandem art names** are the co-op thread's, written as mine for Oriid to replace. The player lines are new and lint clean.",
"- **Crimson on screen.** Playtest round 3 found the Cinder rush still draws the amber kit. The `tp_crimson` card needs that fixed to teach the right thing.",""]
open(os.path.join(ROOT,"story","Move_list_and_combat_onboarding_v2_OPTION.md"),"w").write("\n".join(L))
print("cards",len(cards),"rows",len(rows))
