# Stormheart, the Volt labyrinth, scripted room by room (2026-12-03, coordinator relay 20:23Z: the remaining five, same way as Hoarfrost).
# Layout: story/Labyrinth_interiors_Volt_Aqua_v1_OPTION.md (rooms volt_r1..r6). Keeper twist and look: the Keeper Fight Looks page
# (the Linesman mends broken circuits across the arena; cut them faster than he mends them; wet floors carry his strikes).
# Existing talk kept and placed: lab_volt_echo, lab_volt_keeper, lab_volt_trial_door (labs.py), bf_linesman_intro (boss_fights.py),
# bs_keeper_linesman_* (boss_talk), kt_volt_* (kings_trials). Onboarding cards placed: vp_metal, vp_pool, vp_crystal, vp_weave, vp_load.
# Theme: finish the whole chain; rushing resets it, a half-done job undoes itself. Never punished, only noticed.
# Saiya canon v1.1: she gave up Dawn Light and Volt to escape the lab, so this place is personal for her.
# Writes scripts/stormheart/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
SC="Volt"
def cards(id,c,lines,when,need=None,speaker=None):
    for _,l in lines: no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)
SAIYA=["comp.saiya.state=party"]; RHEN=["comp.rhen.state=party"]

# ---------- the approach: the ring of dead pylons under Thunder's Crown ----------
cards("sv_watcher","The pylon-watcher at the ring of dead pylons, Endless Reach.",[
 ("Pylon-watcher Bree","Forty years I've watched these posts. Not one spark. Then you come up the hill and the hair on my arms stands up."),
 ("Pylon-watcher Bree","Whatever's in there, it hates a job left half done. My father said so. He left a lot of jobs half done.")],
 "Reaching the pylon ring with labyrinth.volt.known, once",need=["labyrinth.volt.known"])
cards("sv_door","The gate: the ring of dead pylons opens on a highland under a thunderhead that never moves.",[
 ("Narration","Between two dead pylons the air goes thin and bright. Through it, grass under a black cloud that isn't moving."),
 ("Wall plaque","WHAT YOU BEGIN HERE, FINISH HERE.")],
 "At the pylon gate, first time",need=["labyrinth.volt.known"],speaker="Narration")
cards("sv_door_rhen","At the gate with Rhen.",[
 ("Rhen","The Clans call this the Unfinished Field. You don't graze a herd here. The grass is always standing up.")],
 "At the pylon gate with Rhen in the party",need=["labyrinth.volt.known"]+RHEN)
cards("sv_door_saiya","At the gate with Saiya. She once held Volt and gave it up to get out of the lab.",[
 ("Saiya","I had this once. The thing in the sky. I paid it to a door to get out of a room I wasn't meant to leave."),
 ("Saiya","Don't look at me like that. It was a good trade. Go on, it's yours now.")],
 "At the pylon gate with Saiya in the party",need=["labyrinth.volt.known"]+SAIYA)
# ---------- r1 The Dead Pylon: Volt is granted here ----------
cards("sv_r1","The Dead Pylon. A pylon holds Volt; the player takes it and charging the pylon opens the door.",[
 ("Narration","A single pylon in a ring of standing stones, taller than the rest. When you touch it, it touches you back."),
 ("Narration","It runs up your arm and settles behind your teeth. Every hair you have is listening.")],
 "Entering volt_r1, first time; grants power.volt",speaker="Narration")
cards("sv_r1_open","The Dead Pylon: the first charge sent back into it opens the door.",[
 ("Narration","You give a little of it back. The pylon hums, the door in the ring grinds open, and the cloud above you mutters."),
 ("Wall plaque","HE TESTED IT TWICE. YOU MAY TEST IT ONCE.")],
 "The first Volt cast into the pylon",speaker="Narration")
# ---------- r2 Copper Roots: shock travels through metal (vp_metal plays on the first cast) ----------
cards("sv_r2","Copper Roots. Root-wires run across the floor to a far switch.",[
 ("Narration","Copper roots break the soil and run across the room, thick as a wrist, green with age. They all end at one switch on the far wall."),
 ("Wall plaque","THE ROOT REMEMBERS WHERE IT GOES.")],
 "Entering volt_r2",speaker="Narration")
cards("sv_r2_thrall","Copper Roots: a thrall standing on a root when the player sends shock down it.",[
 ("Narration","The charge runs down the root and up the thrall standing on it. It drops where it stood and doesn't get up.")],
 "The first time shock down a root hits a thrall",speaker="Narration")
cards("sv_r2_cut","Copper Roots: a broken root drops the charge halfway.",[
 ("Narration","The spark races along the root and dies at a break in the copper. Half a job. The switch doesn't move.")],
 "The first charge that dies at a broken root",speaker="Narration")
# ---------- r3 The Order Board ----------
conv("sv_r3","The Order Board. Five switches in order; the wrong one resets all five. The plaque gives the order 3, 1, 4, 2, 5 in the Fifth King's hand (matches the build).","a",[
 N("a","Narration","Five switches on a stone board, with a brass plate beside them, scratched over in small careful writing.",options=[
  O("Read the plate first.","read",set=["volt_order_read"]),
  O("Try the switches.","try")]),
 N("read","Wall plaque","THE MIDDLE FIRST, THEN THE FAR LEFT. THEN THE FOURTH AND THE SECOND, COUNTING FROM THE LEFT. THE FAR RIGHT LAST. CHECK EACH ONE TWICE.",next="after"),
 N("after","Narration","Under it, in a younger hand: I always check them twice."),
 N("try","Narration","The first switch clicks over. It looks right. They always look right.")],
 SC,"Entering volt_r3","Narration")
cards("sv_r3_reset","The Order Board: a wrong switch resets all five.",[
 ("Narration","A crack like a whip. All five switches snap back to where they started. The board is very patient about it.")],
 "The first reset on the Order Board",speaker="Narration")
cards("sv_r3_done","The Order Board solved.",[
 ("Narration","The fifth switch closes and stays closed. Somewhere ahead, a door you haven't seen yet unlocks.")],
 "Solving the Order Board",speaker="Narration")
# ---------- r4 Wet Floor: shock fills pools (vp_pool), the adept with an Aqua ward, ice does not conduct ----------
cards("sv_r4","Wet Floor. Pools across the floor; thralls stand in them. A Cult adept with a fixed Aqua ward on a dry dais.",[
 ("Narration","Rain has pooled across the floor in wide flat sheets. Grey shapes stand ankle deep in it, waiting. On a dry dais, a robed adept."),
 ("Cult adept","Go on. Light the water. See who's standing in it.")],
 "Entering volt_r4",speaker="Narration")
cards("sv_r4_self","Wet Floor: the player shocks a pool they are standing in.",[
 ("Narration","The whole pool jumps, and you jump with it. Your teeth ache. The thralls in it are worse off than you.")],
 "The first time the player is caught in their own shocked pool",speaker="Narration")
cards("sv_r4_ice","Wet Floor: frost turns a pool to ice, and ice does not carry shock.",[
 ("Narration","The pool goes white and hard. Lightning skates across the ice and dies at the edge. Dry feet at last.")],
 "The first time Hoarfrost freezes a pool in volt_r4",speaker="Narration")
cards("sv_r4_ward","Wet Floor: the adept's Aqua ward splits under Volt.",[
 ("Narration","Your strike hits the adept's ward and the water in it boils with light, then bursts."),
 ("Cult adept","It was blessed. It was blessed!")],
 "The first Volt hit on the adept's Aqua ward",speaker="Narration")
cards("sv_r4_saiya","Wet Floor with Saiya.",[
 ("Saiya","Mind your feet. And mine. I'm fond of mine.")],
 "Entering volt_r4 with Saiya in the party",need=SAIYA)
# ---------- r5 Storm Gallery: strikes on a beat, crystals (vp_crystal), Skirlers ----------
cards("sv_r5","Storm Gallery. Lightning strikes from the ceiling on a beat; each strike can charge a switch. Crystal clusters line the walls.",[
 ("Narration","A long gallery open to the cloud. Lightning comes down in the same places every time, on a beat you can almost hum."),
 ("Wall plaque","WAIT FOR THE SKY. THEN USE IT.")],
 "Entering volt_r5",speaker="Narration")
cards("sv_r5_rhen","Storm Gallery with Rhen: he times the strikes aloud.",[
 ("Rhen","Now. And wait. Wait. Now. It's like crossing a river of horses. Go when the gap opens."),
 ("Rhen","Now!")],
 "Entering volt_r5 with Rhen in the party",need=RHEN)
cards("sv_r5_crystal","Storm Gallery: an overfilled crystal blows and sets off its neighbours, taking out a grille and the Skirlers nested behind it.",[
 ("Narration","The crystal glows white, then whiter. It goes off like a bell made of glass, and its neighbours go with it."),
 ("Narration","When the light clears, the grille is gone and so is whatever was screaming behind it.")],
 "The first crystal chain in volt_r5",speaker="Narration")
cards("sv_r5_struck","Storm Gallery: the player is caught by a strike.",[
 ("Narration","White. Then the floor, close up. The beat goes on above you as if nothing happened.")],
 "The first time a ceiling strike hits the player",speaker="Narration")
# ---------- r6 The Long Circuit: hold the chain to the end; lab_volt_echo plays at its far door ----------
cards("sv_r6","The Long Circuit. One circuit across the room, with breaks the player bridges by standing in them and casting.",[
 ("Narration","A single cable runs the length of the room, broken in a dozen places. Each gap is the width of a person standing still."),
 ("Wall plaque","ALL OF IT. NO REST.")],
 "Entering volt_r6",speaker="Narration")
cards("sv_r6_drop","The Long Circuit: leaving a gap early drops the chain.",[
 ("Narration","You step out of the gap a breath too soon. The light runs back down the cable and goes out, gap by gap."),
 ("Narration","The room waits for you to start again. It isn't angry. It just isn't finished.")],
 "The first time the chain drops in volt_r6",speaker="Narration")
cards("sv_r6_held","The Long Circuit held to the end.",[
 ("Narration","The last gap closes. Light runs the whole length of the cable at once and the far door opens on a field of switches.")],
 "Finishing the Long Circuit; lab_volt_echo plays next",speaker="Narration")
# ---------- the Linesman: bf_linesman_intro, lab_volt_keeper, then these and the fight lines ----------
cards("sv_keeper_mend","The Linesman's arena: the first circuit he mends.",[
 ("Narration","You cut the line at the second post. Before you've turned round he's already there, long copper fingers knotting it shut."),
 ("The Linesman","Shoddy. Who taught you to cut?")],
 "The first time the Linesman mends a cut line",speaker="Narration")
cards("sv_keeper_feed","The Linesman's arena: every post he holds feeds his ward.",[
 ("Narration","Violet light runs along the cables into the slit in his face plate. The more posts are live, the brighter it burns.")],
 "The first time his ward heals from a live post",speaker="Narration")
cards("sv_keeper_wet","The Linesman's arena: a wet floor carries his strike to the player.",[
 ("Narration","He slaps a cable into the puddle at your feet. The water does the rest.")],
 "The first time the player is hit through wet ground",speaker="Narration")
cards("sv_keeper_frozen","The Linesman's arena: the player freezes the wet floor.",[
 ("Narration","You freeze the puddle under you. His next strike skates off the ice and spits into the dark."),
 ("The Linesman","Now that's a tidy job.")],
 "The first time the player freezes a puddle in the arena",speaker="Narration")
cards("sv_keeper_half","The Linesman's arena: the player stops with some lines still live.",[
 ("Narration","Four posts dark, two still live. He walks to the nearest dark one without hurrying. He has all the time in the world.")],
 "The first time he mends a post while at least one other is still live",speaker="Narration")
cards("sv_keeper_dark","The Linesman's arena: all six lines cut at once.",[
 ("Narration","The last post goes dark. For the first time, the Linesman stands still with nothing to mend. The slit in his face goes out."),
 ("The Linesman","All six. Nobody's ever cut all six.")],
 "All six posts dark at once; the ward is open for the finisher",speaker="Narration")
cards("sv_keeper_saiya","The Linesman's arena with Saiya.",[
 ("Saiya","He's fast. But he only has two hands. Cut the one he's furthest from.")],
 "The Linesman fight with Saiya in the party, after his first mend",need=SAIYA)
# ---------- after the Keeper: the way out ----------
cards("sv_exit","The way out: the thunderhead breaks.",[
 ("Narration","The cloud that never moved begins, very slowly, to move. Rain comes down warm and the grass lies flat for the first time."),
 ("Narration","The gate is open behind you. Through it, the pylon ring and Bree waving both arms.")],
 "Leaving the arena after labyrinth.volt.keeper",need=["labyrinth.volt.keeper"],speaker="Narration")
cards("sv_load","After the Keeper: Load is learned (vp_load plays after this).",[
 ("Narration","The charge in you has gone quiet. Crouch, and you can lay it on something like a coat on a chair, and leave it there for later.")],
 "On labyrinth.volt.keeper, before vp_load",need=["labyrinth.volt.keeper"],speaker="Narration")
conv("sv_bree","Back at the pylon ring: one pylon hums for the first time in forty years.","a",[
 N("a","Pylon-watcher Bree","Listen. That one's humming. Forty years and it's humming.",next="b"),
 N("b","Pylon-watcher Bree","Did you finish it? Whatever was in there. Did you finish the job?",options=[
  O("All of it.","all"),
  O("I had to start over a few times.","over"),
  O("Ask me again tomorrow.","tired")]),
 N("all","Pylon-watcher Bree","Then I'll stop watching. Maybe. One more night, to be sure.",next="end"),
 N("over","Pylon-watcher Bree","That's how it's done. My father never started over. He just stopped.",next="end"),
 N("tired","Pylon-watcher Bree","Fair. I'll still be here. I'm always here.",next="end"),
 N("end","Pylon-watcher Bree","If the Reach riders ask, tell them the posts are live. They'll want to see it.")],
 SC,"Back at the pylon ring after labyrinth.volt.cleared","Pylon-watcher Bree",need=["labyrinth.volt.cleared"])
cards("sv_saiya_after","Saiya after Stormheart.",[
 ("Saiya","It looks better on you. I mean that. It always made my hands shake."),
 ("Saiya","Don't tell anyone I said something nice.")],
 "Leaving the pylon ring with Saiya in the party after labyrinth.volt.cleared",need=["labyrinth.volt.cleared"]+SAIYA)
write(["/mnt/project-files/v9-plan/scripts/stormheart",os.path.join(HERE,"stormheart")],"Stormheart (Volt), room by room: when each plays","PLAY_WHEN.md")
