# The Hoarfrost labyrinth, the Ice Dungeon, scripted room by room (2026-12-03, coordinator relay 20:17Z: the next slice target).
# Layout: story/Level_design_Hoarfrost_Ice_Dungeon_v1_OPTION.md. Existing talk kept and placed: a1_frost_guide and a1_frost_bottom
# (act1.py), lab_hoar_echo, lab_hoar_keeper, lab_hoar_trial_door (labs.py), bf_rime_bride_intro (boss_fights.py), fh_road_west and
# fh_cutters_welcome (first_hours.py). Onboarding cards: hp_freeze, hp_brittle, hp_weave (onboarding.py).
# Theme: Chastity as keeping a promise. The lantern is the promise; setting it down is never punished, only noticed.
# Writes scripts/hoarfrost/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write
HERE=os.path.dirname(os.path.abspath(__file__))
SC="sc_1_10"
def cards(id,c,lines,when,need=None,speaker=None):
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)

# ---------- the approach ----------
cards("hf_hermit","The hermit at his bridge, on the way to the Ice Dungeon.",[
 ("Hermit","Going down the hole? Everyone who goes down comes up again. Mostly the same."),
 ("Hermit","If somebody down there asks you to carry something, carry it. That's all I know. That's all I've ever known.")],
 "Crossing the hermit's bridge with labyrinth.hoarfrost.known, once",need=["labyrinth.hoarfrost.known"])
cards("hf_door","The dungeon mouth: a door of old ice in a cliff past the bridge.",[
 ("Narration","A door of old ice in the cliff, clear enough to see through. On the other side, someone is standing very still."),
 ("Wall plaque","KEEP WHAT YOU CARRY.")],
 "At the Ice Dungeon door, first time",need=["labyrinth.hoarfrost.known"],speaker="Narration")
# ---------- the frozen doorway (hoar_guide): a1_frost_guide plays here ----------
cards("hf_doorway","The frozen doorway, before a1_frost_guide. Edda Lorn frozen mid-step, a lantern in her hand.",[
 ("Narration","A woman in a guide's coat, frozen in the middle of a step, a lantern held out in front of her. It is still lit."),
 ("Narration","Frost runs from her fingers into yours. Your hands go cold, and then they go clever.")],
 "Entering hoar_guide, first time; grants power.hoarfrost, then a1_frost_guide plays",speaker="Narration")
# ---------- r1 First Bridge ----------
cards("hf_r1","First Bridge. One bridge cast crosses a 3.5 m chasm.",[
 ("Narration","The floor stops. Far below, snow. On the far lip, frost has grown in the shape of a footprint."),
 ("Wall plaque","TWO WALKED HERE. THE ICE HELD FOR BOTH.")],
 "Entering hoar_r1",speaker="Narration")
cards("hf_r1_fall","First Bridge: the player falls into the snow below.",[
 ("Narration","Soft snow. A ramp of old ice leads back up. The ice doesn't mind waiting.")],
 "The first fall in hoar_r1",speaker="Narration")
# ---------- r2 The Melt ----------
cards("hf_r2","The Melt. Too long for one bridge: chain the casts while walking.",[
 ("Narration","A long gap over warm water, with ice pillars standing in it like stepping stones that never quite meet."),
 ("Wall plaque","ONE STEP. THEN THE NEXT. THEN REST.")],
 "Entering hoar_r2",speaker="Narration")
cards("hf_r2_fall","The Melt: a fall into the warm shallows.",[
 ("Narration","Warm water to the waist. Steps of old ice lead back up the side. Rest on the pillars next time.")],
 "The first fall in hoar_r2",speaker="Narration")
# ---------- r3 Fire and Ice ----------
cards("hf_r3","Fire and Ice. A warm trench, two thralls and a Cult adept with an Aqua ward on a ledge.",[
 ("Narration","A trench of hot ash steams across the room. On a ledge beyond it, a grey-robed adept is praying over a basin."),
 ("Cult adept","Another pilgrim. The cold will have you before I do.")],
 "Entering hoar_r3",speaker="Narration")
cards("hf_r3_ward","Fire and Ice: the adept's Aqua ward cracks under Hoarfrost.",[
 ("Narration","Your frost hits the adept's ward and the water in it freezes solid, then cracks like a pond in a hard winter."),
 ("Cult adept","No. Ours is older.")],
 "The first Hoarfrost hit on the adept's ward",speaker="Narration")
cards("hf_r3_gate","Fire and Ice: an optional rusted grille to the adept's ledge. Frost makes metal brittle; any hit shatters it.",[
 ("Narration","An iron grille, rusted shut. Frost blooms across it, and it goes grey and thin, like old bread.")],
 "First frost cast on the r3 grille (optional shortcut to the ledge)",speaker="Narration")
cards("hf_r3_both","Fire and Ice: the trench needs both powers with one hand free.",[
 ("Narration","Freeze the trench and it holds for a breath. Long enough, if you're quick. Fire behind you, frost in front.")],
 "The first time a bridge melts in the trench",speaker="Narration")
# ---------- r4 The Fork ----------
conv("hf_r4","The Fork. Left is short but too narrow for the lantern; right is long. lab_hoar_echo plays on entry.","a",[
 N("a","Narration","The path splits. Left, a crack in the ice barely wide enough to turn sideways in. Right, a long road winding down.",options=[
  O("Take the short way.","left",set=["hoar_fork=left"]),
  O("Take the long way.","right",set=["hoar_fork=right"])]),
 N("left","Narration","There is a hook in the ice by the crack, worn smooth. Somebody hung a lantern here once. Somebody always does.",options=[
  O("Hang the lantern and go through.","hung",need=["hoar_lantern_carried"],set=["hoar_lantern_hooked"]),
  O("Go back the long way.","right",need=["hoar_lantern_carried"],set=["hoar_fork=right"]),
  O("Go through.","free",need=["!hoar_lantern_carried"])]),
 N("hung","Narration","The lantern swings on the hook. Its light follows you for a while into the crack, and then it doesn't."),
 N("free","Narration","You turn sideways and slide through. The ice is very close to your face."),
 N("right","Narration","The long road. The lantern's light reaches the next bend, and the next.")],
 SC,"At the fork in hoar_r4, after lab_hoar_echo","Narration")
cards("hf_r4_back","The Fork: the player went back for the hooked lantern.",[
 ("Narration","The lantern is where you left it. Still lit. It doesn't seem surprised.")],
 "Picking the lantern back up from the hook",need=["hoar_lantern_hooked"],speaker="Narration")
# ---------- r5 Hall of Statues ----------
cards("hf_r5","Hall of Statues. Twelve statues move only when unseen. Frost holds one for 8 s.",[
 ("Narration","A long hall of ice statues, all facing the middle. Their hands are out, as if they were about to pass something along."),
 ("Wall plaque","WATCH ONE. TRUST THE OTHER TO WATCH THE REST.")],
 "Entering hoar_r5",speaker="Narration")
cards("hf_r5_shove","Hall of Statues: the first time a statue reaches the player.",[
 ("Narration","A cold hand on your chest, and you are six steps back. Behind you, something grinds into place.")],
 "The first statue shove",speaker="Narration")
# ---------- r6 The Long Fall ----------
cards("hf_r6","The Long Fall. A 40 m shaft; frost on the veins makes ledges that last 10 s.",[
 ("Narration","The floor ends in a shaft that goes down further than the light. Frost veins run down the wall like a ladder somebody forgot to finish."),
 ("Wall plaque","HE CAME DOWN ALONE. HE WENT UP ALONE.")],
 "Entering hoar_r6",speaker="Narration")
cards("hf_r6_onehand","The Long Fall with the lantern: each ledge one-handed.",[
 ("Narration","One hand for the light, one for the ice. The lantern swings out over the dark every time you reach.")],
 "Entering hoar_r6 with hoar_lantern_carried",need=["hoar_lantern_carried"],speaker="Narration")
# ---------- the mirror hall: bf_rime_bride_intro, lab_hoar_keeper, then the fight lines (encounters/boss_fight_lines_v1.json) ----------
cards("hf_keeper_lantern","The mirror hall: the lantern shows the Bride's next copied move a beat early.",[
 ("Narration","In the lantern's light, her shadow moves before she does.")],
 "The Rime Bride's first copied move while hoar_lantern_carried",need=["hoar_lantern_carried"],speaker="Narration")
cards("hf_keeper_setdown","The mirror hall: the player sets the lantern down mid-fight.",[
 ("Narration","You set the lantern on the ice. She looks at it. For a moment, she doesn't copy you at all.")],
 "Setting the lantern down during the Rime Bride fight",speaker="Narration")
# ---------- after the Keeper: a1_frost_bottom plays, then the way out ----------
cards("hf_exit","The exit arch: the western hills at dawn.",[
 ("Narration","The arch opens on the western hills. Dawn, and a long way below, the smoke of the cutters' stoves."),
 ("Narration","Somewhere behind you, the ice settles. It sounds almost like someone breathing out.")],
 "Leaving through the exit arch after labyrinth.hoarfrost.keeper",need=["labyrinth.hoarfrost.keeper"],speaker="Narration")
conv("hf_edda","Edda Lorn waits outside if the lantern was delivered. Her first words in years.","a",[
 N("a","Edda Lorn","You carried it. All the way down.",next="b"),
 N("b","Edda Lorn","I made the same promise once. I put it down at the fork. I've been standing in that door ever since, wondering what would have happened.",options=[
  O("I put it down too, for a while.","hooked",need=["hoar_lantern_hooked"]),
  O("It wasn't heavy.","light",need=["!hoar_lantern_hooked"]),
  O("Go home, Edda.","home")]),
 N("hooked","Edda Lorn","And you went back for it. That's the part I never did.",next="end"),
 N("light","Edda Lorn","It is to some people. Not to me. Not then.",next="end"),
 N("home","Edda Lorn","Home. Yes. I wonder if anyone kept it.",next="end"),
 N("end","Edda Lorn","If you ever pass the cutting pond, ask for me. I'll be the one who can't stop looking at the sky.")],
 SC,"At the exit arch after a1_frost_bottom, if hoar_lantern_delivered","Edda Lorn",need=["hoar_lantern_delivered"])
cards("hf_cutters_back","Back at the cutting pond after Hoarfrost.",[
 ("Tally-man Orsk","You came up. And you're colder. Suits you."),
 ("Tally-man Orsk","Still got the fire in you as well? Then the stove, please.")],
 "Returning to the cutting pond after labyrinth.hoarfrost.cleared",need=["labyrinth.hoarfrost.cleared"])
write(["/mnt/project-files/v9-plan/scripts/hoarfrost",os.path.join(HERE,"hoarfrost")],"The Ice Dungeon (Hoarfrost), room by room: when each plays","PLAY_WHEN.md")
