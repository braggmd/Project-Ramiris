# The Azure Shallows, the Aqua labyrinth, scripted room by room (2026-12-03, coordinator relay 20:23Z).
# Layout: story/Labyrinth_interiors_Volt_Aqua_v1_OPTION.md (rooms aqua_r1..r6). Keeper twist and look: the Keeper Fight Looks page
# (the Drowned Mercy: two ways to win, defeat her or clean the poisoned basins while dodging; her black veins fade as basins are cleaned).
# Existing talk kept and placed: lab_aqua_echo, lab_aqua_keeper, lab_aqua_trial_door (labs.py), bf_drowned_mercy_intro (boss_fights.py),
# bs_keeper_drowned_mercy_* (boss_talk), kt_aqua_* (kings_trials). Onboarding cards placed: ap_steam, ap_weave.
# Theme: the last door will not open while anything inside is wounded. Hybrids are not alive (Oriid 11/25): healing slows them, finishing them
# also counts. Neither is punished. Saiya starts her first real talk about the lab at the Sludge Channel.
# Writes scripts/shallows/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
SC="Aqua"
def cards(id,c,lines,when,need=None,speaker=None):
    for _,l in lines: no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)
SAIYA=["comp.saiya.state=party"]; RHEN=["comp.rhen.state=party"]

# ---------- the approach: the tide pool that never drains, Azure Expanse ----------
cards("as_keeper_marro","Tide-keeper Marro at the tide pool that never drains.",[
 ("Tide-keeper Marro","Sixty tides a month and that pool never moves. I sweep the shells off it. Somebody has to."),
 ("Tide-keeper Marro","Lately the shells come up black. Mind your hands in there.")],
 "Reaching the tide pool with labyrinth.aqua.known, once",need=["labyrinth.aqua.known"])
cards("as_door","The gate: the tide pool opens on an endless tidal flat under a green sky.",[
 ("Narration","You step into the pool and your foot finds no bottom. Then it does. Warm sand, and a green sky going on forever."),
 ("Wall plaque","LEAVE NO ONE HURTING BEHIND YOU.")],
 "At the tide pool gate, first time",need=["labyrinth.aqua.known"],speaker="Narration")
cards("as_door_saiya","At the gate with Saiya.",[
 ("Saiya","Warm water. I don't trust warm water. Things grow in it.")],
 "At the tide pool gate with Saiya in the party",need=["labyrinth.aqua.known"]+SAIYA)
# ---------- r1 The Tide Pool: a wounded crab-thing holds Aqua ----------
cards("as_r1","The Tide Pool. A wounded crab-thing at the bottom of a pool holds Aqua. Healing it opens the way.",[
 ("Narration","At the bottom of a clear pool, a crab as big as a cart lies on its side. One claw is cracked open. Light leaks out of the crack."),
 ("Narration","You reach in. The water takes your hand and closes the crack with it. The crab rights itself and walks off sideways, unbothered.")],
 "Entering aqua_r1, first time; grants power.aqua",speaker="Narration")
cards("as_r1_open","The Tide Pool: the crab leaves and the way opens.",[
 ("Wall plaque","HE MENDED WHAT HE PASSED. MOSTLY.")],
 "The crab leaves aqua_r1",speaker="Wall plaque")
# ---------- r2 Rising Water: move water; the adept with a Pyre ward; steam (ap_steam) ----------
cards("as_r2","Rising Water. Halls flood on a tide; lower one hall to raise another. A Cult adept with a fixed Pyre ward keeps braziers burning on a ledge.",[
 ("Narration","Two halls side by side, joined at the floor. One is full to the ceiling. The other is dry, with a ledge too high to reach."),
 ("Wall plaque","WATER GOES WHERE IT IS ASKED.")],
 "Entering aqua_r2",speaker="Narration")
cards("as_r2_raise","Rising Water: the player draws one hall down and the other rises.",[
 ("Narration","You pull, and the full hall sighs and sinks. Next door the water climbs the walls and lifts you to the ledge.")],
 "The first hall swap in aqua_r2",speaker="Narration")
cards("as_r2_adept","Rising Water: the adept on the ledge, braziers lit.",[
 ("Cult adept","Fire keeps the sea back. Everyone knows that."),
 ("Narration","You throw the tide over his braziers. Thick white steam rolls across the ledge. Neither of you can see a thing.")],
 "Reaching the adept's ledge in aqua_r2",speaker="Cult adept")
cards("as_r2_ward","Rising Water: the adept's Pyre ward goes out under Aqua.",[
 ("Narration","Water hits his ward and the fire in it hisses down to a glow, then nothing."),
 ("Cult adept","Cold. Why is it cold?")],
 "The first Aqua hit on the adept's Pyre ward",speaker="Narration")
# ---------- r3 The Wounded Door: heal things too ----------
cards("as_r3","The Wounded Door. A door with a wounded stone face.",[
 ("Narration","The door has a face carved into it, and the face has a crack across one cheek, weeping salt water. It watches you."),
 ("Narration","It doesn't ask. It just keeps watching.")],
 "Entering aqua_r3",speaker="Narration")
cards("as_r3_strike","The Wounded Door: the player hits it.",[
 ("Narration","Stone chips. The crack goes deeper. The face closes its eyes and the door stays shut.")],
 "The first time the player strikes the door in aqua_r3",speaker="Narration")
cards("as_r3_healed","The Wounded Door healed.",[
 ("Narration","The crack closes like a mouth after a long day. The face looks at you a while longer, then the door swings in.")],
 "Healing the door in aqua_r3",speaker="Narration")
# ---------- r4 Sludge Channel: cleanse a little at a time; Saiya's first talk about the lab ----------
cards("as_r4","Sludge Channel. Black sludge from the Mender's waste blocks a channel. Binders in the muck.",[
 ("Narration","The channel ahead is black from wall to wall. It doesn't flow. It sits, and now and then it moves on its own."),
 ("Wall plaque","THIS WAS NOT HERE WHEN THE KING WALKED.")],
 "Entering aqua_r4",speaker="Narration")
cards("as_r4_clean","Sludge Channel: the first stretch cleansed; the clean water carries the player.",[
 ("Narration","Clear water pushes the black back a few strides at a time. Where it's clean, it lifts you and carries you on.")],
 "The first cleansed stretch in aqua_r4",speaker="Narration")
cards("as_r4_binder","Sludge Channel: a Binder rises out of the sludge.",[
 ("Narration","Part of the black stands up. It has arms. It has too many arms, and they're all reaching for your ankles.")],
 "The first Binder in aqua_r4",speaker="Narration")
conv("as_r4_saiya","Sludge Channel with Saiya: her first real talk about the lab that made her (canon v1.1: a Cult desert lab).","a",[
 N("a","Saiya","Stop a moment. That smell.",next="b"),
 N("b","Saiya","The tanks where I was made had this at the bottom. They drained it every morning, and every morning there was more.",options=[
  O("Where was that?","where"),
  O("You don't have to tell me.","spare"),
  O("Then let's clean it.","clean")]),
 N("where","Saiya","A long way south. Sand, and a door that only opened from outside. I opened it from inside. Once.",next="end"),
 N("spare","Saiya","I know. That's why I might.",next="end"),
 N("clean","Saiya","Yes. All of it. Every last stretch.",next="end"),
 N("end","Saiya","Somebody's still making it. That's what I can't stop thinking. Somebody is still making it.")],
 SC,"Entering aqua_r4 with Saiya in the party","Saiya",need=SAIYA)
# ---------- r5 The Wounded Hall: the count at the last door ----------
cards("as_r5","The Wounded Hall. The thralls the player hurt on the way in are here, still moving.",[
 ("Narration","They're all here. Every grey thing you hit on the way in and didn't finish, standing in the shallows, swaying."),
 ("Narration","Black runs from their joints into the water. They don't seem to know where they are.")],
 "Entering aqua_r5 with aqua_wounded_count above zero",speaker="Narration")
cards("as_r5_empty","The Wounded Hall with nobody in it.",[
 ("Narration","An empty hall, knee deep in clear water. Whatever was meant to be waiting here, you didn't leave it behind.")],
 "Entering aqua_r5 with aqua_wounded_count at zero",speaker="Narration")
cards("as_r5_door","The Wounded Hall: the last door shows how many are left.",[
 ("Narration","Small shells are set into the door, one for each of them. They're black. When one of them stops moving, a shell goes white."),
 ("Wall plaque","ALL OF THEM. ONE WAY OR THE OTHER.")],
 "At the r5 door with aqua_wounded_count above zero",speaker="Narration")
cards("as_r5_healed","The Wounded Hall: healing a hybrid clears the black from its joints and slows it.",[
 ("Narration","The black lifts out of its joints in a thin cloud. It turns toward you slower now, like something remembering how tired it is.")],
 "The first hybrid healed in aqua_r5",speaker="Narration")
cards("as_r5_finished","The Wounded Hall: finishing one counts the same.",[
 ("Narration","It folds into the water and stays there. On the door, a shell goes white.")],
 "The first hybrid finished in aqua_r5",speaker="Narration")
cards("as_r5_shock","The Wounded Hall: Volt in the shallows, if held. Wet foes take lightning harder.",[
 ("Narration","Lightning finds the water and the water finds every one of them at once. Several shells go white together.")],
 "The first Volt cast into the r5 shallows, if power.volt",need=["power.volt"],speaker="Narration")
# ---------- r6 Tide Gate: hold the tide; or freeze the wave ----------
cards("as_r6","Tide Gate. Hold the tide back while crossing; with Hoarfrost, freeze the wave instead. lab_aqua_echo plays at the far side.",[
 ("Narration","A gate in a sea wall, and beyond it a long causeway. Every few breaths, a wave comes over the wall and fills it to the brim."),
 ("Wall plaque","HOLD IT FOR THEM. THEN FOR YOURSELF.")],
 "Entering aqua_r6",speaker="Narration")
cards("as_r6_swept","Tide Gate: the wave takes the player back to the start.",[
 ("Narration","Salt in your mouth, sand in your ears, and the gate a long way off again. The sea is in no hurry.")],
 "The first time a wave sweeps the player back",speaker="Narration")
cards("as_r6_frozen","Tide Gate: Hoarfrost freezes the wave mid-fall.",[
 ("Narration","The wave stops in the air above you and turns to green glass. You walk under it. It doesn't drip on you once.")],
 "The first time Hoarfrost freezes a wave in aqua_r6",speaker="Narration")
# ---------- the Drowned Mercy: bf_drowned_mercy_intro, lab_aqua_keeper, then these and the fight lines ----------
cards("as_mercy_look","The lagoon: the Drowned Mercy rises, half in the water.",[
 ("Narration","Six strides of pale body rise out of the lagoon. Black veins run under the skin like roots. Her eyes are blue and very tired."),
 ("Narration","Around her, five stone basins brim with black water.")],
 "After lab_aqua_keeper, before the first attack",speaker="Narration")
cards("as_mercy_basin","The lagoon: the first basin cleaned; her veins fade.",[
 ("Narration","The basin runs clear. Along her side, one of the black veins fades to grey, then to nothing. She stops thrashing for a breath."),
 ("The Drowned Mercy","Oh. Oh, that's better.")],
 "The first basin cleaned during the fight",speaker="Narration")
cards("as_mercy_thrash","The lagoon: she thrashes while the player is at a basin.",[
 ("Narration","She doesn't mean it. That doesn't make the wave any smaller.")],
 "The first time the player is hit while cleaning a basin",speaker="Narration")
cards("as_mercy_half","The lagoon: three basins clean.",[
 ("Narration","More grey than black now. She's watching you work, and she's trying very hard to keep still.")],
 "Three basins cleaned",speaker="Narration")
cards("as_mercy_clean","The lagoon: all five basins clean; she sinks and rests (aqua_mercy_cleansed).",[
 ("Narration","The last basin runs clear. The last vein fades. She lets out a breath that ripples the whole lagoon, and sinks."),
 ("Narration","Under the water, her eyes close.")],
 "All five basins cleaned; sets aqua_mercy_cleansed, then bs_keeper_drowned_mercy_defeat",speaker="Narration")
cards("as_mercy_fought","The lagoon: she is fought down.",[
 ("Narration","She goes down slowly, the way a tide goes out. The black stays in her veins. The basins stay full.")],
 "Defeating the Drowned Mercy in the fight, without aqua_mercy_cleansed",need=["!aqua_mercy_cleansed"],speaker="Narration")
cards("as_mercy_saiya","The lagoon with Saiya.",[
 ("Saiya","She's not trying to kill us. She's trying to get it out. I know what that looks like.")],
 "The Drowned Mercy fight with Saiya in the party, after the first thrash",need=SAIYA)
# ---------- after the Keeper: the way out, the sludge trail to Warrenrow ----------
cards("as_exit","The way out: the sludge trail.",[
 ("Narration","The green sky dims to evening. Back at the gate, a thin black line runs out of the pool and away across the rocks, east, toward the city."),
 ("Narration","Somebody has been pouring this in. The trail goes all the way to Warrenrow.")],
 "Leaving the lagoon after labyrinth.aqua.keeper",need=["labyrinth.aqua.keeper"],speaker="Narration")
conv("as_marro","Back at the tide pool: it drains for the first time, and fills again clean.","a",[
 N("a","Tide-keeper Marro","It went out. Sixty years and it went out, all the way down to the sand. Then it came back in clear.",next="b"),
 N("b","Tide-keeper Marro","What was down there?",options=[
  O("Something sick. It's resting now.","rest",need=["aqua_mercy_cleansed"]),
  O("Something sick. It's gone.","gone",need=["!aqua_mercy_cleansed"]),
  O("Somebody's been poisoning your pool.","poison")]),
 N("rest","Tide-keeper Marro","Resting. Good. I'll sweep quieter, then.",next="end"),
 N("gone","Tide-keeper Marro","Gone. Well. The water's clear. That's something.",next="end"),
 N("poison","Tide-keeper Marro","Black shells. I knew it. I'll keep a few for whoever wants to hang them.",next="end"),
 N("end","Tide-keeper Marro","Go on. You've got salt in your hair and somewhere to be.")],
 SC,"Back at the tide pool after labyrinth.aqua.cleared","Tide-keeper Marro",need=["labyrinth.aqua.cleared"])
cards("as_saiya_after","Saiya after the Shallows, following the black trail.",[
 ("Saiya","That trail goes to the digs. I'm going to follow it whether you come or not."),
 ("Saiya","I'd rather you came.")],
 "Leaving the tide pool with Saiya in the party after labyrinth.aqua.cleared",need=["labyrinth.aqua.cleared"]+SAIYA)
write(["/mnt/project-files/v9-plan/scripts/shallows",os.path.join(HERE,"shallows")],"The Azure Shallows (Aqua), room by room: when each plays","PLAY_WHEN.md")
