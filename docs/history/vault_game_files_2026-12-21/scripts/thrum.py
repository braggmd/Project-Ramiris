# Ironroot Cathedral, the Thrum labyrinth, scripted room by room (2026-12-03, coordinator relay 20:23Z).
# Layout: story/Labyrinth_interiors_Thrum_Draw_Dawnlight_v1_OPTION.md (rooms thrum_r1..r6). Keeper twist and look: the Keeper Fight Looks page
# (the Bellwright: a rhythm duel among great bells; strike on the beat to break wards; an iron tree with three bronze bells, the next bell
# swings first, green sound rings mark the beat).
# Existing talk kept and placed: lab_thrum_echo, lab_thrum_keeper, lab_thrum_trial_door (labs.py), bf_bellwright_intro (boss_fights.py),
# bs_keeper_bellwright_* (boss_talk), kt_thrum_* (kings_trials). Onboarding cards placed: tp_ring, tp_weave, tp_weld.
# Theme: give at the door; what you give comes back later. Refusing is never punished, only longer.
# Companions: Kaelin hears the Sixth King's story in the trees; Lirael names the trees (Ironroot is her soul rest).
# Writes scripts/ironroot/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
SC="Thrum"
def cards(id,c,lines,when,need=None,speaker=None):
    for _,l in lines: no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)
def door(id,c,ask,give_line,refuse_line,flag,when):
    no_three(id,ask); no_three(id,give_line); no_three(id,refuse_line)
    conv(id,c,"a",[N("a","Narration",ask,options=[O("Give it.","give",set=[flag]),O("Keep it. Take the long way.","keep")]),
     N("give","Narration",give_line),N("keep","Narration",refuse_line)],SC,when,"Narration")
SAIYA=["comp.saiya.state=party"]; KAELIN=["comp.kaelin.state=party"]; LIRAEL=["comp.lirael.state=party"]

# ---------- the approach: the ringing tree split down the middle, Verdant Veil ----------
cards("ic_woodward","A woodward at the split tree in the Verdant Veil.",[
 ("Woodward Hesk","Don't touch it. Everyone touches it. Then they hear it in their sleep for a week."),
 ("Woodward Hesk","The King walked in there once, they say. Young, with his hands full. Came out with his hands full too.")],
 "Reaching the split tree with labyrinth.thrum.known, once",need=["labyrinth.thrum.known"])
cards("ic_door","The gate: the split tree opens on a forest-cathedral whose horizon curves up.",[
 ("Narration","Through the split in the trunk, a forest goes up and up, and keeps going, until the far trees hang over your head like a roof."),
 ("Wall plaque","WHAT YOU GIVE HERE IS KEPT FOR YOU.")],
 "At the split tree gate, first time",need=["labyrinth.thrum.known"],speaker="Narration")
cards("ic_door_lirael","At the gate with Lirael. Ironroot is her soul rest.",[
 ("Lirael","I know this place. I've never been here, and I know it. That one's an ironroot. That one's older than the city."),
 ("Lirael","If I go quiet in here, leave me be a moment.")],
 "At the split tree gate with Lirael in the party",need=["labyrinth.thrum.known"]+LIRAEL)
# ---------- r1 The Ringing Tree: Thrum granted ----------
cards("ic_r1","The Ringing Tree. Answering its note with a hum opens the path; Thrum is in the ring.",[
 ("Narration","A tree in a clearing rings when you touch it, one long low note. It waits. It's waiting for you to answer."),
 ("Narration","You hum back without meaning to. The note goes into your chest and stays there, and the trees on the far side step apart.")],
 "Entering thrum_r1, first time; grants power.thrum",speaker="Narration")
cards("ic_r1_wrong","The Ringing Tree: a note out of tune.",[
 ("Narration","Your note goes sour against its note. The tree rings again, patient and a little lower. Try that.")],
 "The first off-key answer in thrum_r1",speaker="Narration")
# ---------- r2 Sound Paths: Thrum as sight ----------
cards("ic_r2","Sound Paths. Moving trees open only to sound; a Thrum pulse shows hidden paths for a few seconds.",[
 ("Narration","The trees here move when you aren't looking at them. Every path you find has closed by the time you reach it."),
 ("Wall plaque","LISTEN, AND THE WAY SHOWS ITSELF.")],
 "Entering thrum_r2",speaker="Narration")
cards("ic_r2_pulse","Sound Paths: the first pulse lights the hidden path.",[
 ("Narration","You ring, and the sound comes back off every trunk. For a few breaths you can see the path in green outline. Then it fades.")],
 "The first Thrum pulse in thrum_r2",speaker="Narration")
cards("ic_r2_kaelin","Sound Paths with Kaelin: the trees tell the Sixth King's story.",[
 ("Kaelin","Hear that? Under the ringing. Somebody's talking."),
 ("Kaelin","A young man, asking every door what it wants. He sounds so sure. I don't think I was ever that sure.")],
 "Entering thrum_r2 with Kaelin in the party",need=KAELIN)
# ---------- r3 The First Door: an item ----------
door("ic_r3","The First Door. It asks for an item; give it, or take the long way round.",
 "A door of living wood with a hollow in it the size of two hands. Words grow in the bark: SOMETHING YOU CARRY.",
 "You set it in the hollow. The wood closes over it gently, the way a hand closes, and the door opens.",
 "You keep it. The door stays shut, and a long slow side path opens through the brambles.",
 "thrum_gift_item","Entering thrum_r3")
cards("ic_r3_lirael","The First Door with Lirael.",[
 ("Lirael","It isn't taking. It's holding. There's a difference, in here.")],
 "At the thrum_r3 door with Lirael in the party",need=LIRAEL)
# ---------- r4 The Hollow Wall: Thrum finds the hollow; Pyre burns it, Volt blasts it; the adept's Hoarfrost ward ----------
cards("ic_r4","The Hollow Wall. Thrum finds the hollow behind a root wall. A Cult adept with a fixed Hoarfrost ward guards the far side.",[
 ("Narration","A wall of roots blocks the way, thick as a house. When you ring, one part sounds wrong. Hollow, and patched with cracked mortar."),
 ("Wall plaque","SOMEONE BUILT OVER THE DOOR. THE TREE REMEMBERS.")],
 "Entering thrum_r4",speaker="Narration")
cards("ic_r4_ring","The Hollow Wall: a charged ring breaks the patched stone (tp_ring plays here).",[
 ("Narration","The ring goes into the mortar and the mortar gives up. It falls out of the roots in a dry grey heap. The old stone behind it doesn't so much as hum.")],
 "The first charged ring on the patched wall in thrum_r4",speaker="Narration")
cards("ic_r4_burn","The Hollow Wall: Pyre burns through dry roots instead.",[
 ("Narration","The dead roots catch and the fire runs along them. Living wood smokes and won't burn. The hollow behind them is black and warm.")],
 "Burning the root wall in thrum_r4, if power.pyre",need=["power.pyre"],speaker="Narration")
cards("ic_r4_ward","The Hollow Wall: the adept's Hoarfrost ward shatters under Thrum.",[
 ("Narration","Ice cracks like a dropped plate. The adept's ward falls off him in shards."),
 ("Cult adept","That was meant to hold. Everything here was meant to hold.")],
 "The first Thrum hit on the adept's Hoarfrost ward",speaker="Narration")
cards("ic_r4_glass","The Hollow Wall: the adept's glass lanterns shatter to a ring.",[
 ("Narration","Every glass on his ledge goes at once. In the sudden dark you can hear him trying to find his feet.")],
 "The first ring near the adept's glass lanterns",speaker="Narration")
# ---------- r5 The Second Door: a power charge ----------
door("ic_r5","The Second Door. It asks for a power charge; one power is weaker until the end of the Walk.",
 "A second door, carved with the marks of every power you hold. Under them: SOMETHING YOU ARE.",
 "You put a hand flat on it and let one of your powers go into the wood. It goes quiet in you, like a fire banked for the night.",
 "You keep your hands to yourself. A second side path opens up the trunk of a fallen tree, steep the whole way.",
 "thrum_gift_charge","Entering thrum_r5")
cards("ic_r5_saiya","The Second Door with Saiya. She once paid two powers to a door.",[
 ("Saiya","I've paid a door with a power before. You get used to the quiet. Mostly.")],
 "At the thrum_r5 door with Saiya in the party",need=SAIYA)
# ---------- r6 The Third Door: health ----------
door("ic_r6","The Third Door. It asks for health; the Keeper's door gives back half of it.",
 "The last door is plain wood with a single word grown into it. ENOUGH.",
 "It takes from you all at once. Your legs go weak and your breath short. You walk on anyway, slower.",
 "You turn from it. The way round is a long climb through thorns, and you feel every one.",
 "thrum_gift_health","Entering thrum_r6")
cards("ic_r6_back","The end of the Walk: every gift comes back with something added. lab_thrum_echo plays next.",[
 ("Narration","At the Keeper's door your gifts are waiting in the roots, set out neatly. Each one is a little more than you gave."),
 ("Wall plaque","KEPT. AND A LITTLE OVER.")],
 "Reaching the Keeper's door with any of thrum_gift_item, thrum_gift_charge or thrum_gift_health",need=["thrum_gift_item|thrum_gift_charge|thrum_gift_health"],speaker="Narration")
cards("ic_r6_none","The end of the Walk with nothing given.",[
 ("Narration","The roots at the Keeper's door are empty. You took the long way every time. You're tired, and you have everything you came in with.")],
 "Reaching the Keeper's door with no gift given",need=["!thrum_gift_item","!thrum_gift_charge","!thrum_gift_health"],speaker="Narration")
# ---------- the Bellwright: bf_bellwright_intro, lab_thrum_keeper, then these and the fight lines ----------
cards("ic_bell_look","The bell hollow: an iron tree with three bronze bells.",[
 ("Narration","An iron tree five times your height, roots in the floor and the ceiling both. Three bronze bells hang from it, each bigger than a cart."),
 ("Narration","When one rings, a green ring of sound rolls out across the floor and you feel it in your teeth.")],
 "After lab_thrum_keeper, before the first toll",speaker="Narration")
cards("ic_bell_next","The bell hollow: the next bell to ring always swings first.",[
 ("Narration","Watch the bells. The one that's about to ring leans back before it swings. Every time.")],
 "The first time a bell leans back before a toll",speaker="Narration")
cards("ic_bell_beat","The bell hollow: a strike on the beat breaks a piece of the ward.",[
 ("Narration","Your blow lands right as the green ring reaches you, and the two notes meet. A piece of its ward falls away like old bark.")],
 "The first on-beat strike",speaker="Narration")
cards("ic_bell_miss","The bell hollow: a strike off the beat.",[
 ("Narration","Your blow lands between rings and the iron shrugs it off. The ring that follows knocks you flat.")],
 "The first off-beat strike that gets the player hit",speaker="Narration")
cards("ic_bell_kaelin","The bell hollow with Kaelin: she hums the next ring a beat early.",[
 ("Kaelin","Low one next. Then the two high ones together. Then wait."),
 ("Kaelin","Now!")],
 "The Bellwright fight with Kaelin in the party, from the first toll",need=KAELIN)
cards("ic_bell_silence","The bell hollow: the silence move; nothing rings, and the player has to wait.",[
 ("Narration","All three bells stop. The hollow goes so quiet you can hear your own heart. Don't swing. Not yet.")],
 "The first silence move",speaker="Narration")
cards("ic_bell_three","The bell hollow: three patterns answered in a row; the ward is open for the finisher.",[
 ("Narration","Three answers, three on the beat. The tree rings one last long note and leans toward you, wide open.")],
 "Three patterns answered in a row",speaker="Narration")
cards("ic_bell_lirael","The bell hollow with Lirael.",[
 ("Lirael","Nine hundred years of ringing. Be gentle when you end it. It's tired.")],
 "The Bellwright fight with Lirael in the party, at the last quarter",need=LIRAEL)
# ---------- after the Keeper: Weld, the way out ----------
cards("ic_weld","After the Keeper: Weld is learned (tp_weld plays after this).",[
 ("Narration","The note in your chest has gone low and steady. Crouch and hum it into something loose, and it stays where it is.")],
 "On labyrinth.thrum.keeper, before tp_weld",need=["labyrinth.thrum.keeper"],speaker="Narration")
cards("ic_exit","The way out: the split tree from inside.",[
 ("Narration","The way out is the same split trunk, seen from inside. Every tree you passed is quiet now. Every one of them."),
 ("Narration","Except the first. It rings once as you pass, very softly, the way you'd say goodbye to somebody asleep.")],
 "Leaving after labyrinth.thrum.keeper",need=["labyrinth.thrum.keeper"],speaker="Narration")
conv("ic_hesk","Back at the split tree with the woodward.","a",[
 N("a","Woodward Hesk","You touched it, didn't you. I can hear it on you.",next="b"),
 N("b","Woodward Hesk","Was it worth it? What was in there?",options=[
  O("It gave back everything I gave it.","gave",need=["thrum_gift_item|thrum_gift_charge|thrum_gift_health"]),
  O("I kept everything. It let me.","kept",need=["!thrum_gift_item","!thrum_gift_charge","!thrum_gift_health"]),
  O("A tree that rang too long.","tree")]),
 N("gave","Woodward Hesk","That's the old story. The King came out with his hands full. I never believed it.",next="end"),
 N("kept","Woodward Hesk","Long way round, then. Thorns in your sleeves. I'd have done the same.",next="end"),
 N("tree","Woodward Hesk","Hm. Rang too long. I know a few people like that.",next="end"),
 N("end","Woodward Hesk","The Almoner's people came asking about this tree last year. I sent them off. Thought you'd want to know.")],
 SC,"Back at the split tree after labyrinth.thrum.cleared","Woodward Hesk",need=["labyrinth.thrum.cleared"])
cards("ic_lirael_after","Lirael after Ironroot.",[
 ("Lirael","When I go, if there's anything left to put somewhere, put it here. Under the ironroot. I'll be no trouble.")],
 "Leaving the split tree with Lirael in the party after labyrinth.thrum.cleared",need=["labyrinth.thrum.cleared"]+LIRAEL)
write(["/mnt/project-files/v9-plan/scripts/ironroot",os.path.join(HERE,"ironroot")],"Ironroot Cathedral (Thrum), room by room: when each plays","PLAY_WHEN.md")
