# Region side-quest chains in full (2026-12-03, coordinator relay 21:00Z): the field beats between the talk steps of
# region_chains.py, each with a combat or element twist from systems/World_chemistry_v1_OPTION.md where it fits
# (heat spreads through dry fuel; wet stops fire; cold freezes water and makes metal brittle; shock fills pools, runs through metal and
# charges crystals; Thrum rings cracked rebuilt stone apart and shatters ice and glass; ancient stone never breaks; Draw pulls).
# Every twist has a plain way through with the blade: powers make it easier, never possible.
# The chain quests themselves (q_rc_*) are built in quests.py from these files and region_chains/. Writes scripts/region_field/. DRAFT.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bcombo\b",r"\blamp-bearer\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
def cards(id,scene,c,lines,when,need=None,speaker=None):
    for w,l in lines: lint(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],scene,when,speaker or lines[0][0],need=need)
NA="Narration"

# ================= Crowns: The Observatory's Debt =================
S="Crowns chain: The Observatory's Debt"
cards("rg_obs_dome",S,"Between steps 1 and 2: the ledgers in the dome. The quarry House's crew is already setting charges on the hill below.",[
 (NA,"The dome smells of brass polish and old paper. Through the slit in the roof, the false moon hangs small and gold."),
 (NA,"Below the hill, a quarry crew is packing blasting powder into the rock. Their fuse runs up through dry gorse, straight toward the dome.")],
 "Entering the observatory dome with rc.obs.on",need=["rc.obs.on"])
cards("rg_obs_fuse",S,"Twist: the crew lights the fuse early. Fire runs up the dry gorse; water or frost on the fuse line stops it, or the player cuts it by hand.",[
 (NA,"Someone down there lights it anyway. The flame races up the fuse and the gorse either side catches with it, crackling."),
 ("Astronomer Pell Oakes","The telescope! Oh, my poor telescope.")],
 "The fuse is lit (once, on reaching the ledgers)",need=["rc.obs.on"])
cards("rg_obs_fuse_out",S,"Twist resolved: the fire on the hill is out.",[
 (NA,"The last of the flame hisses out a stride short of the charges. Smoke drifts up past the dome and the cat watches it go, offended."),
 ("Astronomer Pell Oakes","They were going to blow it up while we were inside. With the receipts.")],
 "The fuse fire is out (wet, frozen or cut)",need=["rc.obs.on"])
cards("rg_obs_thugs",S,"Before step 3: Dask's hired men at the quarry village. A fight on the quarry ledges; cracked rebuilt stone gives under a heavy blow or a Thrum ring.",[
 (NA,"Three men with picks are waiting on the quarry ledge outside Dask's house. The ledge they're standing on is new stone, set badly and cracked right across."),
 ("Quarry bruiser","Mister Dask's not seeing callers. Especially ones with paper.")],
 "Reaching Dask's house with rc.obs.agent or rc.obs.receipts",need=["rc.obs.agent|rc.obs.receipts"],speaker=NA)

# ================= Crowns: The Hill Shrine =================
S="Crowns chain: The Hill Shrine"
cards("rg_shrine_crew",S,"Between steps 1 and 2: the scrap crew at the shrine, prying plates off the floor. A short fight.",[
 (NA,"The scrap crew has the shrine half stripped. Old copper plates lie stacked by the door, and somebody is levering up the floor with a crowbar."),
 ("Scrap boss","This is a claim. Find your own hill.")],
 "Reaching the shrine with rc.shrine.on",need=["rc.shrine.on"],speaker=NA)
cards("rg_shrine_flood",S,"Twist: the crypt under the floor is flooded and the warm core is leaking charge into it. Shock fills the whole pool; freeze it to walk across, or wade at the cost of health.",[
 (NA,"Under the floor, a crypt half full of water, and in the middle of it something humming. Every so often, light skates across the surface."),
 (NA,"Whatever's down there is leaking into the water. You'd feel it all the way up your legs.")],
 "Opening the shrine floor (before rc_shrine_2)",need=["rc.shrine.on"])
cards("rg_shrine_brittle",S,"Twist: the core's housing is bolted shut; frost makes the bolts brittle and any blow snaps them. A Thrum ring does it too.",[
 (NA,"The core sits in a housing of old colony steel, bolted down tight. Frost creeps over the bolt heads and they go grey and thin. One knock, and they're gone.")],
 "First frost or Thrum on the core housing",need=["rc.shrine.on"])

# ================= Groves: The Warden's Apprentice =================
S="Groves chain: The Warden's Apprentice"
cards("rg_appr_dusk",S,"Between steps 1 and 2: dusk in the chime grove. The chimes say the player's name too.",[
 (NA,"The chimes hang from every branch, and at dusk they ring on their own. You listen long enough and you hear it in them: your own name, very softly."),
 (NA,"It sounds like someone you miss. It isn't.")],
 "The chime grove at dusk with rc.appr.on",need=["rc.appr.on"])
cards("rg_appr_ring",S,"Twist: a Thrum ring answers the chimes in their own note and stills them for the night. The blade can cut them down, which the Wardens notice.",[
 (NA,"You ring back low, and the chimes fall silent all through the grove, one branch after another, like a crowd hushing."),
 ("Fen","How did you do that? Lesson three only says don't answer. It never says you can tell it to stop.")],
 "First Thrum ring in the chime grove with rc.appr.on",need=["rc.appr.on"])
cards("rg_appr_white",S,"After rc.appr.answered: what Fen met in the trees. A white-stone figure that walks, and a fight in the grove at dawn.",[
 (NA,"At dawn, a figure comes out of the trees after him. White stone, the shape of a boy a little older than Fen, walking stiffly."),
 ("Fen","It said it was him. It used his voice. Please don't let it follow me home.")],
 "The dawn after rc.appr.answered",need=["rc.appr.answered"])
cards("rg_appr_held",S,"After rc.appr.held: Fen at the chimes the next evening, holding his tongue.",[
 (NA,"The next evening Fen stands under the chimes with his hands in his pockets while they say his brother's name. He doesn't answer. He stays until they stop."),
 ("Fen","Lesson three. It's harder than it reads.")],
 "The evening after rc.appr.held",need=["rc.appr.held"])

# ================= Groves: The Dam Keepers =================
S="Groves chain: The Dam Keepers"
cards("rg_dam_night",S,"Step 2's field beat: the night watch on the dam. Hanne's lantern stays dark unless the player lights it.",[
 (NA,"The dam at night. Water roars through the spillway far below. On the walkway, grey robes move toward the sluice wheel, and they're singing."),
 ("Grey Choir singer","Let the water go home. Let it go home to the moon.")],
 "Night on the dam with rc.dam.on",need=["rc.dam.on"])
cards("rg_dam_spill",S,"Twist: the spillway below the walkway is full of water and the sluice wheel is iron. Shock in the spillway or along the wheel takes out every singer touching either.",[
 (NA,"Three of them are on the iron wheel, two more knee deep in the spillway. All that water, all that iron."),
 (NA,"Or you could just walk up and hit them. They're very busy singing.")],
 "First sight of the singers at the sluice",need=["rc.dam.on"])
cards("rg_dam_freeze",S,"Twist: frost on the open sluice freezes the flow and holds the gate until the keepers can wind it shut.",[
 (NA,"You freeze the water pouring through the open sluice. It stops mid-fall in a wall of white, and the wheel jams against it."),
 ("Dam keeper Hanne","Hold it! Hold it there! I'm coming with the crank.")],
 "First frost on the open sluice",need=["rc.dam.on"])
cards("rg_dam_camp",S,"After rc.dam.followed: the Grey Choir's gully camp, a fight among tents and dry grass. Fire spreads fast here; wet ground near the stream won't burn.",[
 (NA,"A gully full of tents and dry grass. A fire pit in the middle, and twenty grey robes sitting round it, still singing."),
 (NA,"One stray spark in here and the whole gully goes up. You, the tents and everything in it.")],
 "Reaching the gully camp with rc.dam.followed",need=["rc.dam.followed"])

# ================= Reach: The Ford That Burned =================
S="Reach chain: The Ford That Burned"
cards("rg_ford_raid",S,"Between steps 1 and 2: the Redcaps come back while the player is in the Ford. A raid defence; thatch roofs catch and spread; water on the roofs stops it.",[
 (NA,"Torches on the ridge at dusk. The Redcaps are back early. By the time you're out of the headwoman's door, the first roof is burning."),
 ("Headwoman Oda","The well! Get the roofs wet before it jumps!")],
 "The first evening in Kettle Ford with rc.ford.on",need=["rc.ford.on"],speaker=NA)
cards("rg_ford_wet",S,"Twist resolved: the roofs are soaked; the fire stops at the wet thatch.",[
 (NA,"The fire reaches the wet thatch and sulks there, smoking. The Redcaps on the ridge stop cheering."),
 ("Headwoman Oda","Three times we've watched it burn. Never once did it stop.")],
 "Three roofs soaked during the raid",need=["rc.ford.on"])
cards("rg_ford_duel",S,"After rc.ford.fought: Corran Red's duel. He fights with a torch in his off hand and throws it into the dry grass to cut the player off.",[
 (NA,"He takes a torch in his left hand and a hatchet in his right, and grins."),
 ("Corran Red","Ford rules. No powers, no friends. I'll be honest, I won't follow either."),
 (NA,"He throws the torch into the grass between you. The circle goes up in flame.")],
 "The duel after rc.ford.fought",need=["rc.ford.fought"],speaker=NA)
cards("rg_ford_sister",S,"Before step 3: Corran's sister in the Ford, if the player talked.",[
 ("Ford woman","Corran? He used to carry me on his shoulders to see the Clans ride past. Tell him supper's at dark. Tell him I'll set a plate.")],
 "In Kettle Ford after rc.ford.talked",need=["rc.ford.talked"])

# ================= Reach: The Thunder Foal =================
S="Reach chain: The Thunder Foal"
cards("rg_foal_storm",S,"Between steps 1 and 2: finding the foal in a Thunderstep storm. Lightning strikes the iron fence posts the Tallow Men drove into the grass.",[
 (NA,"Rain sideways, and the grass flat under it. Somewhere ahead, a small shape runs in circles, and every few strides it sparks."),
 (NA,"Somebody has driven iron posts into the plain in a ring round her. Every strike finds a post, and every post finds whoever is standing near it.")],
 "The storm on the plain with rc.foal.on",need=["rc.foal.on"])
cards("rg_foal_cage",S,"Twist: the Tallow Men's cage is iron and they are holding it. Shock through the cage stuns all of them; the foal's own sparks do the same if she is frightened.",[
 (NA,"Four Tallow Men are walking an iron cage toward her on poles, slow and careful. The foal backs up against a post and starts to glow."),
 ("Wick-boss Harl","Easy, girl. Easy. Nobody needs to get lit up.")],
 "The Tallow Men close in on the foal",need=["rc.foal.on"],speaker=NA)
cards("rg_foal_calm",S,"Twist resolved: the player stands still in the storm and she comes to them.",[
 (NA,"You stop. You stand in the rain with your hands open. After a long while she comes over and puts her nose against your coat. Every hair you have stands up.")],
 "The player stands still near the foal for 5 s",need=["rc.foal.on"])

# ================= Azure: The River Mouth =================
S="Azure chain: The River Mouth"
cards("rg_mouth_walk",S,"Between steps 1 and 2: walking the river up. The dead fish lead to a stretch of black water; Aqua cleans it a stride at a time.",[
 (NA,"Dead koi on every bend, belly up and black at the gills. Further up, the river itself goes dark, like ink in a glass."),
 (NA,"Clean water pushes the black back where you put your hand in. It doesn't stay clean for long.")],
 "Walking upriver with rc.mouth.on",need=["rc.mouth.on"])
cards("rg_mouth_pipe",S,"Twist: the outflow pipe is iron and spewing. Frost seals it; a heavy blow on frozen iron breaks the mouth shut. Hybrids crawl out of it when it is blocked.",[
 (NA,"An iron pipe juts out of the bank, coughing black into the river. Something inside it is humming."),
 (NA,"Freeze it and it stops. A heartbeat later, something knocks on the inside of the ice.")],
 "Reaching the pipe in the riverbank",need=["rc.mouth.on"])
cards("rg_mouth_koi",S,"Before step 3: the river runs clear; the first koi come back.",[
 ("Net-mender Isa","There. Did you see? Gold, under the bridge. One. That's how it starts."),
 (NA,"A flick of gold under the water, then gone. Then another.")],
 "At the river mouth after rc.mouth.blocked",need=["rc.mouth.blocked"])

# ================= Azure: The Stormcaller's Ransom =================
S="Azure chain: The Stormcaller's Ransom"
cards("rg_storm_deck",S,"After rc.storm.end=fought: the fight on Vasha Gale's deck. The deck is wet; her crew stand in the scuppers; Volt clears them, and Draw pulls a crewman off the rigging.",[
 (NA,"A wet deck rolling in the swell, the crew in a ring round you, standing in the water that slops in the scuppers. Two more up in the rigging with hooks."),
 ("Vasha Gale","First one off the plank buys the drinks. Lads, I'm thirsty.")],
 "The deck fight on rc.storm.end=fought",need=["rc.storm.end=fought"],speaker=NA)
cards("rg_storm_plank",S,"The deck fight: the player knocks Vasha's mate off the plank.",[
 (NA,"Her mate goes off the end of the plank with a shout and a big splash. The crew cheer. They'd cheer for anything."),
 ("Vasha Gale","Well, he's buying.")],
 "The first foe knocked overboard",need=["rc.storm.end=fought"])
cards("rg_storm_dive",S,"After rc.storm.end=traded: the dive to the Graveyard's edge. Frost on the water makes an air bubble that holds for a breath; the bell is ancient stone and does not move.",[
 (NA,"Down past the reef into blue, then grey. At the Graveyard's edge an old bell sits on the seabed, half buried, with Vasha's mark scratched into the sand beside it."),
 (NA,"Whatever she wants down here, it isn't the bell. It's what's inside it.")],
 "The dive on rc.storm.end=traded",need=["rc.storm.end=traded"])

# ================= Veil: The Healer's Silence =================
S="Veil chain: The Healer's Silence"
cards("rg_heal_tree",S,"Between steps 1 and 2: the oldest tree. A Thrum ring shows something hung in it that rings back wrong.",[
 (NA,"The oldest tree in the village is hung with charms and ribbons. When you ring, every charm answers in its own note, except one, high in the branches."),
 (NA,"That one doesn't ring. It listens.")],
 "First Thrum ring near the oldest tree with rc.heal.on, or reaching it without Thrum",need=["rc.heal.on"])
cards("rg_heal_fire",S,"Twist: burning the relic out sets the living tree and the village round it on fire; soaking the tree first lets the relic burn alone. Climbing for it by hand works too.",[
 (NA,"You could burn it out. The branches round it are dry, and so is every roof in the village."),
 ("Healer Sorrel","Not fire. Please. We live in it.")],
 "The player readies fire near the oldest tree",need=["rc.heal.on"],speaker=NA)
cards("rg_heal_down",S,"Twist resolved: the relic comes down.",[
 (NA,"It drops into your hand. A little copy of an eye, in pale stone, warm as skin. It's looking at you.")],
 "The relic is cut down",need=["rc.heal.on"])

# ================= Veil: The Path That Moved =================
S="Veil chain: The Path That Moved"
cards("rg_path_moss",S,"Between steps 1 and 2: reading the moss. The trees move when unseen; Draw pulls a fallen trunk across a gap; the bark letters lie.",[
 (NA,"The trees shift when you look away. The bark letters on them point three different ways at once. The moss on the stones all grows thickest on one side."),
 (NA,"Moss can't lie. It's too slow.")],
 "Entering the moving wood with rc.path.on",need=["rc.path.on"])
cards("rg_path_gap",S,"Twist: a gully the trees opened. Draw pulls a fallen trunk across it; frost on the stream below makes a crossing; or the long way round.",[
 (NA,"A gully that wasn't on any map, opened up overnight. A fallen trunk lies on the far side. It would make a fine bridge, if it were on this side.")],
 "Reaching the gully in the moving wood",need=["rc.path.on"])
cards("rg_path_wound",S,"Step 2's field beat: the Veil's Wound. Grey creeps through the roots; things made of it fight; fire spreads into the grey and burns it back, and the living green around it does not catch.",[
 (NA,"Past the last moving tree the green stops. Grey roots, grey leaves, grey ground, spreading slowly in every direction."),
 ("Ash","It was a stride further back yesterday. I marked it. Every day I mark it, and every day it's a stride further.")],
 "Reaching the Wound's edge with rc.path.on",need=["rc.path.on"])

# ================= Rabbit Folk: The Unmarked Road =================
S="Rabbit Folk chain: The Unmarked Road"
cards("rg_road_storm",S,"Step 2's field beat: the storm gap on the Peaks. Lightning finds metal; the player's own blade draws it if drawn. Sheathing it, or walking low, gets through.",[
 (NA,"The storm breaks on the Peaks in a wall of white. Lightning walks the ridge, and it likes metal. Your blade hums in its sheath."),
 (NA,"Put it away. Keep low. The Rabbit Folk cross here every season with nothing in their hands.")],
 "Entering the storm gap with rf.road.on",need=["rf.road.on"])
cards("rg_road_ice",S,"Twist: an ice bridge over the gap's chasm. Thrum shatters it; frost thickens it; the blade leaves it alone.",[
 (NA,"An ice bridge over the chasm, thin as a pane. Somebody has scratched small marks into it: ears and a paw. It holds, they say."),
 (NA,"It will hold. As long as you don't sing at it.")],
 "Reaching the ice bridge in the storm gap",need=["rf.road.on"])
write(["/mnt/project-files/v9-plan/scripts/region_field",os.path.join(HERE,"region_field")],"Region chain field beats: when each plays","PLAY_WHEN.md")
