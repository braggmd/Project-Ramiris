# Combat onboarding (2026-12-03, coordinator relay 20:17Z). Teaches the weapon strings, parry, the break and finishers, weave arts,
# the element interactions with the world, and the four crouched casts, folded into the temple opening (the Stone Day yard) and the
# Pyre run, with first-use prompts for the later powers. Sources: systems/Combat_weapons_and_weave_v1_OPTION.md,
# systems/World_chemistry_v1_OPTION.md, story/Level_design_Pyre_Lamp_Cellars_v1_OPTION.md.
# Writes scripts/onboarding/ (spoken talk) and scripts/encounters/combat_cards_base.json (base prompt cards; combat_onboarding.py adds inputs and the combat cards, v2). No button names: the game
# fills the control glyph next to each prompt from the player's bindings. DRAFT.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b"]]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s)

# ---------- the Stone Day yard (temple road, before or after the Stone) ----------
H="Sergeant Holm"
def yard(id,c,nodes,when,need=None):
    conv(id,c,nodes[0].get("id") if isinstance(nodes[0],dict) else "a",nodes,"sc_1_06",when,H,need=need)
yard("ob_yard_intro","Stone Day bouts in the Guard yard on the temple road. Optional, nudged: the road passes the gate and Holm calls out. Starts the weapon lessons.",[
 N("a",H,"Stone Day bouts! Everyone gets knocked down once. Better here than somewhere it counts.",options=[
  O("Teach me.","yes",set=["ob.yard.on"]),O("I've had lessons.","skip",set=["ob.yard.skipped"])]),
 N("yes",H,"Good. Take the practice blade. Mind the edge. There isn't one, but mind it anyway."),
 N("skip",H,"Then you won't mind showing me. No? Off you go. The yard's here on the way back.")],
 "Passing the Guard yard gate on the temple road after act1.temple.called",need=["act1.temple.called"])
yard("ob_yard_string","Lesson 1, the weapon string. Plays when the player first swings in the yard.",[
 N("a",H,"Swing. Now swing again before the first one's done. And again.",next="b"),
 N("b",H,"Three in a row, and the last one lands heavy. That's a string. Stop halfway, and it starts over from the top.")],
 "First swing in the yard with ob.yard.on",need=["ob.yard.on"])
yard("ob_yard_parry","Lesson 2, the parry. Holm's knight swings slowly, then at speed.",[
 N("a",H,"Now he swings at you. Don't hide behind your blade. Meet his, right as it lands.",next="b"),
 N("b",H,"Too early and you're waving at him. Too late and you're on the floor. Right on the ring of it.")],
 "After the first full string, with ob.yard.on",need=["ob.yard.on"])
yard("ob_yard_break","Lesson 3, the break. Plays after the first successful parry.",[
 N("a",H,"See him rock back? Every clean hit wears his guard down, and a parry wears it most.",next="b"),
 N("b",H,"Keep at him. When his guard goes, he reels. That's your moment.")],
 "After the first parry in the yard",need=["ob.yard.on"])
yard("ob_yard_finish","Lesson 4, the finisher. Plays when the knight is broken.",[
 N("a",H,"He's open. Finish him. End your string on him, or bring a heavy blow down.",next="b"),
 N("b","Sparring knight","...Ow. Fair."),],
 "The first time the sparring knight is broken",need=["ob.yard.on"])
yard("ob_yard_wall","Lesson 5, breaking walls. The yard's back wall is rebuilt stone with a cracked panel.",[
 N("a",H,"Last thing. That panel's rebuilt stone, and it's cracked. Hit it hard enough and it comes down.",next="b"),
 N("b",H,"The old grey stone round the temple never breaks. Learn to tell them apart. Saves your arms.",options=[O("Break the panel.","c",set=["ob.yard.done"])]),
 N("c",H,"There. Now go and put your hand on a rock. Come back and tell me if it did anything.")],
 "After the finisher lesson",need=["ob.yard.on"])
yard("ob_yard_after","Back past the yard after the Awakening.",[
 N("a",H,"Well? ...No, don't tell me. I can see it on you. Keep your strings short out there.")],
 "Passing the yard after a1_awaken",need=["aging.adult"])

# ---------- prompt cards (the tutorial layer). One short line, a control glyph beside it, shown once ----------
P=[]
def p(id,where,trigger,text,teaches,after=None):
    lint(text,id); P.append(dict(id=id,where=where,trigger=trigger,text=text,teaches=teaches,**({"after":after} if after else {})))
# temple yard (backs up Holm's lines; shows only if the yard was skipped and the player meets the same thing later)
p("tp_string","temple yard, or the first fight anywhere if skipped","first swing","Swing again before the swing ends to keep the string going. The last swing lands heavy.","weapon strings")
p("tp_parry","temple yard, or the first foe windup if skipped","foe windup in range","Guard right as the blow lands to parry it.","parry")
p("tp_break","temple yard, or the first full break bar","foe's break bar shows","Clean hits and parries wear a foe's guard down. When it breaks, they reel.","the break")
p("tp_finish","temple yard, or the first broken foe","a foe reels","Finish a reeling foe with the end of your string or a heavy blow.","finishers")
p("tp_wall","temple yard, or the first cracked wall","near a cracked rebuilt-stone wall","Cracked rebuilt stone gives way to a heavy blow. Old grey stone never does.","breaking walls")
p("tp_grip","after the yard","two-hand grip first used","Grip with both hands for heavier, slower blows. Hold the blow to charge it.","the two-hand grip")
# Pyre run (Level design: Pyre Lamp Cellars)
p("pp_cast","Pyre r1, the Unlit Stair","the flame moves into the player's hands","Cast to throw fire. Hold the cast to charge it.","casting","r1 hint after 45 s: The lamp at the bottom of the stair is cold. So are your hands.")
p("pp_spread","Pyre r2, Root Door","first fire on dry fuel","Fire runs along anything dry. A blade cuts rope.","fire spreading")
p("pp_wet","Pyre r2, the drip under the vault","fire meets the wet stones","Wet things don't catch. Dry them first, or go round.","wet stops fire")
p("pp_weave","Pyre r3, Pitch Channel, the first power fight","the second swing of a string with energy to spare","Cast with your free hand mid-string. The next swing carries the fire: Flame arc.","weave arts")
p("pp_burning","Pyre r3","first foe set on fire","Burning foes break and run. Thralls don't run. They burn walking.","fire on foes")
p("pp_count","Pyre r4, the Cold Lamps","first lamp lit","A blade strike puts a lamp out. Count before you burn.","putting fire out")
p("pp_smoke","Pyre r5, Smoke Gallery","first bale burned","Smoke hides you from eyes. It won't hide you from ears.","smoke as cover")
p("pp_ward","Pyre r5, the adept on the balcony","first ward seen","A ward turns aside one kind of power. Find the one that cracks it.","wards")
p("pp_blade_ward","Pyre, the Cinder Warden, phase 2","the Warden drinks a cast","Your fire feeds it now. Use the blade, or parry it open.","blade-only wards")
p("pp_crush","Pyre, the Cinder Warden","the Warden is broken","A finisher on a reeling foe hits hardest of all.","crushing blows")
# later powers: element interactions and arts, first use
p("hp_freeze","Hoarfrost, first water","first frost cast near water","Frost turns water into ice you can walk on. It thaws in under a minute.","freezing water")
p("hp_brittle","Hoarfrost, first metal gate","first frost on metal","Frozen metal turns brittle. Any hit shatters it, for a few breaths.","brittle metal")
p("hp_weave","Hoarfrost, first fight","first weave with frost","Weave frost into your string: Shatter slam chills everything round you.","Shatter slam")
p("vp_pool","Volt, first pool","first shock cast into water","Shock fills the whole pool. Anything standing in it feels it, you too.","shock in pools")
p("vp_metal","Volt, first metal floor","first shock on metal","Metal carries shock to every metal thing touching it.","metal conducts")
p("vp_crystal","Volt, first crystal","first charge into a crystal","Crystal stores charge. Overfill it and it blows, and sets off its neighbours.","crystals")
p("vp_weave","Volt, first fight","first weave with shock","Weave shock into your string: Lightning lunge closes the gap in a heartbeat.","Lightning lunge")
p("vp_load","Volt, after the Keeper","Volt tier 1","Cast while crouched to Load: lay a quiet charge on a target, then set it off later.","Load")
p("ap_steam","Aqua, first fire","first water on fire","Water on fire makes steam. Steam hides you, and blocks your sight too.","steam")
p("ap_weave","Aqua, first fight","first weave with water","Weave water into your string: Undertow soaks them and mends you a little.","Undertow")
p("tp_ring","Thrum, first cracked wall","first push on cracked stone","A charged push rings cracked stone apart. Ice and glass shatter too.","breaking walls with Thrum")
p("tp_weave","Thrum, first fight","first weave with Thrum","Weave the ring into your string: Ringing blow breaks a guard faster than anything.","Ringing blow")
p("tp_weld","Thrum, after the Keeper","Thrum tier 1","Cast while crouched to Weld: a loose thing stays put. A foe stays put too, briefly.","Weld prop")
p("dp_pull","Draw, first loose prop","first pull","Draw pulls whatever it catches toward you.","pulling")
p("dp_weave","Draw, first fight","first weave with Draw","Weave Draw into your string: Reeling hook drags a foe into reach.","Reeling hook")
p("lp_glyph","Dawnlight, first ancient stone","Dawnlight near ancient stone","Old grey stone never breaks, but its marks glow under Dawnlight.","glyphs")
p("lp_weave","Dawnlight, first fight","first weave with Dawnlight","Weave light into your string: Dawn cut dazzles and shows what hides.","Dawn cut")
p("lp_shroud","Dawnlight, after the tomb","Dawnlight tier 1","Cast while crouched to Shroud: a pool of dark that hides whoever stands in it.","Shroud")
p("lp_flare","Dawnlight, first full-charge Mend","the first full-charge Mend","Mend at full charge and the light gets in your own eyes for a moment. That's Careless flare.","Careless flare")
out=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",
 about="Combat and world onboarding prompts. Each card shows once, with the player's control glyph beside it (never a button name in the text). Cards never block: no pause, they fade after 6 s or on the action. The spoken lessons are in scripts/onboarding/ (Sergeant Holm's yard on Stone Day).",prompts=P)
json.dump(out,open(os.path.join(HERE,"encounters","combat_cards_base.json"),"w"),indent=1,ensure_ascii=False)
write(["/mnt/project-files/v9-plan/scripts/onboarding",os.path.join(HERE,"onboarding")],"Combat onboarding: Sergeant Holm's Stone Day yard, when each lesson plays","PLAY_WHEN.md")
print("prompts",len(P))
