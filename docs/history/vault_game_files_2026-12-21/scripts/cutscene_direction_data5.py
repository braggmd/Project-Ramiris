# Direction data, part 5 (2026-12-03, coordinator 21:41Z): today's new scenes that need staging. The Act 1 temple opening (act1_temple/at1_*),
# the boss intros (the six Keeper arrivals, the five priest arenas, Wade's and Cassius's openings, Overtime, the Celestial's puppet and chorus,
# the two great beasts) and the false moon's halls (moon_halls/mh_*, with the Shadow path's versions). Beats are listed in each file's node order;
# the helper reads the file so a node added later fails the check instead of drifting. DRAFT: Oriid owns staging.
import glob, json, os, re
from cutscene_direction_data1 import TALK
HERE=os.path.dirname(os.path.abspath(__file__))
def _nodes(id):
    fs=[f for f in glob.glob(os.path.join(HERE,"**",id+".json"),recursive=True) if "import/" not in f]
    t=open(fs[0]).read(); t=re.sub(r"^\s*//.*$","",t,flags=re.M); return [n["id"] for n in json.loads(t)["nodes"]]
GROUPS=[]
def T(group,id,title,scene,job,length,camera_rule,light,cue,step,plan,art,cues,beats):
    ids=_nodes(id); assert len(ids)==len(beats),(id,ids,len(beats))
    TALK[id]=dict(title=title,kind="talk",scene=scene,job=job,length=length,camera_rule=camera_rule,light=light,music=dict(cue=cue,step=step,plan=plan),
                  art=art,cues=cues,beats={n:dict(cam=b[0],light=b[1],block=b[2],sfx=b[3],music=b[4]) for n,b in zip(ids,beats)})
    for g in GROUPS:
        if g[0]==group: g[2].append(id); break
    else: GROUPS.append([group,"",[id]])
def intro(group,text):
    for g in GROUPS:
        if g[0]==group: g[1]=text

LAND="art/tools/lucendra_landmarks.html"; CAST="art/tools/cast_lineup.html"; HANDS="art/tools/kings_hands.html"; CIT="art/Citadel_west_hill_v2_OPTION.md"
KF="art/tools/keeper_fight_looks.html"; KP="art/tools/keepers_priests.html"; BF="art/tools/bosses_fight_looks.html"; MOON="art/tools/moon_prison.html"
MB="art/Moon_prison_layout_brief_v2_OPTION.md"; TELLS="art/Enemy_tells_kit_v1_OPTION.md"; BIG="art/Big_boss_fight_looks_v1_OPTION.md"

# ============================ The Act 1 temple opening ============================
G1="The Act 1 temple opening"
CARD="Title-card narration: no character on screen speaks. Each card is a slow held picture under the caption, one shot per node, cut on the caption change. The camera never moves faster than a walk."
T(G1,"at1_opening","Act 1 opens: Stone Day morning","sc_1_06, straight after cs_1_time_skip",
 "Years have passed in one cut. The city is calm and the player is grown. The cards set three things: the lamps are lit again, the small moon is gold and nobody looks at it, and today is Stone Day.",
 "About 30 s",CARD,
 "Early morning, cool blue going warm. The lamps are still lit as the dawn comes up, so amber and pale gold share every frame. The small moon is a faint gold disc in the west, smaller than the real one, which is warm cream.",
 "lucendra","in, soft","`lucendra` enters on the 'Act One' card on a single flute line, the same phrase that closed cs_1_time_skip a step flat, now resolved. It stays soft under every card and fades on e.",
 [LAND,CIT,CAST],["lucendra"],[
 ("Black, then a slow fade up on a wide of the city roofs at first light, locked","Dawn blue with the lamps still amber in the streets","Nothing moves but smoke from chimneys","Wind; one far bell; `story_card` on the caption","lucendra in on a flute line"),
 ("Normal-wide 55 deg, locked on a street where a lamplighter trims a lamp as the sun comes","Amber lamp against a paling sky","The lamplighter moves on to the next lamp","A wick snuffed; footsteps on wet stone","lucendra continues"),
 ("Hold the same street; a bell tower at frame right","The same, a little brighter","Pigeons lift off the bell tower as the hour strikes. Nobody in the street looks up","The bell, close, once; nobody reacts","lucendra continues"),
 ("Long 30 deg, locked, over the roofs to the west: two moons low in the dawn sky","The real moon warm cream and large; the small one faint gold","Nothing moves","Wind over tiles","lucendra holds one chord"),
 ("Slow push 4 percent over 5 s on the small gold moon","Its gold is faint and slightly sickly next to the cream","A woman hanging washing on a roof glances at it and turns away","Wind; a peg snaps shut on a line","lucendra continues, a little thinner"),
 ("Normal-wide 55 deg, locked, from below the temple road: a line of youths climbing the switchbacks to the temple on its hill","Morning sun on the road; the temple pale against the sky","Young people in their best clothes, some with families, walking uphill","Distant voices; boots on gravel","lucendra continues"),
 ("Close 35 deg on a hand-shaped hollow in a pale stone, worn smooth","Cool temple shade; the Stone grey and plain","Nothing; a fly lands on the Stone and leaves","Room tone; a pigeon's wings in the eaves","lucendra drops to one held note"),
 ("Normal 45 deg, eye level, on the temple steps: a youth comes out, shrugs and walks down past the camera","Bright morning on the steps","The youth shrugs at a friend; they walk off together toward a food stall","A laugh; a stall-keeper calling","lucendra fades out; control returns on the household's morning")])
T(G1,"at1_road_view","The temple road: the whole city","sc_1_06, the first switchback on the temple road",
 "The first time the grown player sees the whole city, and the Citadel on its raised hill to the west with its front half never built.",
 "About 9 s","Gameplay camera pulls out to a fixed vista for the two cards, then hands back. Never takes control from the stick for longer than the cards.",
 "Mid-morning, clear. The city in warm light below; the Citadel's unfinished front a pale scar on the west hill.",
 "region_verdant_crowns","step 0, soft","No change to the road's ambience; one horn note from `region_verdant_crowns` under the Citadel card.",
 [LAND,CIT],["region_verdant_crowns"],[
 ("Camera rises 3 m behind the player and pulls to ultra-wide 85 deg, locked, over the city","Warm light on a thousand roofs; the Ring a bright circle","The player stops at the rail","Wind; distant city hum","none"),
 ("Pan 20 deg west, slow, to the Citadel on its raised hill","The finished back half in shadow; the front a raw white edge where building stopped","Nothing moves on the hill","Wind","region_verdant_crowns: one horn note"),
 ("Return to the player's shoulder at normal-wide 55 deg as the stick is touched","The plaza a small grey circle far below","The player turns back to the road","Wind; footsteps resume","none")])
T(G1,"at1_queue","The queue at the Stone","sc_1_06, the temple porch, leading into a1_awaken",
 "Make the ordinary weight of the day felt: a queue, a scared youth, a small kindness or none, and then it's the player's turn.",
 "About 25 s, longer with the reply","Over-the-shoulder talk staging at the porch, locked between replies. The Stone stays visible at the back of every two-shot so the turn at the end needs no new establishing shot.",
 "Late morning in the porch shade, cool; the temple interior beyond is amber from the high window.",
 "region_verdant_crowns","silence","No music: the porch has its own sound (shuffling feet, a keeper's voice inside). Music returns with the awakening, as cs_1_awakening directs.",
 [LAND,"art/tools/dialogue_portraits.html (a nervous youth: afraid)"],[],[
 ("Normal-wide 55 deg, raised, along the queue winding round the porch","Shade on the queue; amber through the door","Youths shift from foot to foot; a parent straightens a collar","Shuffling; low talk","none"),
 ("Long 30 deg through the door to the Stone: a hand on it, a shrug","The Stone in the window beam","The youth at the front walks out shrugging","A keeper's voice inside, too quiet to hear","none"),
 ("Over the player's shoulder onto the nervous youth, normal 40 deg","Shade; the youth's face pale","They twist a charm on a string and keep their eyes on the door","Their breathing a little fast","none"),
 ("Single on the youth, normal 40 deg","The same","Shoulders drop a little; a small laugh","A breath out","none"),
 ("Single on the youth, normal 40 deg","The same","They grip the charm and shake their head, eyes on the door","Feet shuffle","none"),
 ("Two-shot, locked, the Stone small behind them","The same","They nod to themselves, then look straight ahead","Silence between them","none"),
 ("Long 30 deg from inside the temple, past the Stone, onto the player in the door","The beam on the Stone; the player a silhouette in the door","The keeper's hand lifts, beckoning","The keeper: the next name, quietly; footsteps on stone","none; cs_1_awakening takes over")])
T(G1,"at1_after","Leaving the temple","sc_1_06, the temple steps, right after a1_awaken",
 "Something happened and the queue saw it. The scene is about the quiet: no one says what they saw, and the walk home looks different.",
 "About 20 s","Locked two-shots on the steps; the camera never shows the player's hand in close-up here (the awakening already did). The last card hands back to gameplay on the road.",
 "Noon, bright and flat after the amber interior. The faint orange under the player's skin from the awakening has gone.",
 "region_verdant_crowns","silence, then soft","Silence on the steps. On c, `region_verdant_crowns` enters soft for the road home.",
 [LAND,"art/tools/dialogue_portraits.html (a nervous youth: afraid)"],["region_verdant_crowns"],[
 ("Wide 60 deg from the foot of the steps up to the door: the queue has drawn back from the player","Bright noon; the queue in shade","Every face turned toward the player; the nervous youth staring at their hand","No talk at all; a pigeon","none"),
 ("Two-shot, normal 45 deg, the youth a step below","The same","The youth doesn't come closer","Their voice small","none"),
 ("Single on the youth, normal 40 deg","The same","They step back once, nod too many times, and leave quickly","Their footsteps fast on the steps","none"),
 ("Single on the youth, normal 40 deg","The same","They look at the player, then at the queue, who are all still looking","Silence","none"),
 ("Normal-wide 55 deg behind the player on the road down","Noon on the road","The player walks; the camera follows at a walk","Gravel; wind","region_verdant_crowns enters soft"),
 ("Pan west to a far ridge with a small dark building on it, locked","The observatory a dark mass on the ridge","Nothing moves","Wind","region_verdant_crowns continues; control returns")])
intro(G1,"Oriid's pick: Act 1 opens at the temple. The cards after the time skip, the road and the queue lead into `a1_awaken` and `cs_1_awakening` (already directed in part 2).")

# ============================ Boss intros ============================
G2="Boss intros"
ARRIVE="Arrival cards: the Keeper is revealed in one held wide and one closer shot, then the fight camera takes over on the last card. The Keeper never moves toward the camera during the cards; the first movement is the fight's first tell."
T(G2,"lf_pyre_keeper_arrive","The Cinder Warden arrives","The Pyre labyrinth's last cellar",
 "The first Keeper. Teach the player that a Keeper's room is its weapon: six braziers, a pit of ash, a grass ring that will burn.",
 "About 9 s",ARRIVE,"Low amber from six braziers round the ash pit; the rest of the cellar near black. The Warden's fire coat is the only saturated light (Pyre orange).",
 "keeper_cinder_warden","intro, then step 1","Silence until the ash stirs. The cue's intro is a low brass breath on l1_s2; step 1 starts on the first move.",
 [KF,KP,TELLS],["keeper_cinder_warden"],[
 ("Wide 60 deg, raised, over the ash pit and the six braziers","Brazier amber; the pit dark","Nothing moves; the braziers burn low","Brazier crackle, slow","none"),
 ("Normal 45 deg, low, on the pit: the Warden rises out of the ash wearing its fire","Fire climbs from its feet to its shoulders as it stands","It stands up slowly, ash falling off it","Ash pouring; a low roar building","keeper_cinder_warden intro"),
 ("Pull back to the fight camera; every brazier flares at once","All six braziers flare toward it","It turns to the player and the braziers breathe in","One deep in-breath of fire","keeper_cinder_warden step 1 on the first move")])
T(G2,"lf_hoarfrost_keeper_arrive","The Rime Bride arrives","The Hoarfrost labyrinth's frozen lake",
 "She is waiting for someone else. The staging makes the player feel like the wrong guest.",
 "About 14 s",ARRIVE+" Exception: the camera starts behind her, looking where she looks.",
 "Blue-white daylight through ice; the bridge a pale line over a dark lake. Her veil catches a little light; her ice body is translucent with Edda's face inside it.",
 "keeper_rime_bride","intro","A music-box figure on celeste enters on l1_s3 and plays once, slowing. The fight layer starts on her first step.",
 [KF,KP,"art/Hoarfrost_kit_and_combat_HUD_v1_OPTION.md"],["keeper_rime_bride"],[
 ("Ultra-wide 85 deg, locked, along the ice bridge out over the lake","Pale bridge, dark water under the ice","The player small at the near end","Ice ticking; wind across the lake","none"),
 ("Long 30 deg down the bridge to a veiled figure at the far end","Backlit by the far shore","She stands very still","Wind","none"),
 ("Hold; slow push 3 percent","The same","Nothing; the veil lifts a little in the wind","Wind","keeper_rime_bride: the music-box figure begins"),
 ("Close 35 deg from behind her, over her shoulder, toward the stair the player came down","Light through her ice body","She doesn't turn","The music box slows","keeper_rime_bride continues"),
 ("Reverse: close on her face through the veil, eyes fixed past the camera","Edda's face inside the ice","She looks past the player at the stair; then her eyes come to the player","The music box stops on a held note","fight layer on her first step")])
T(G2,"lf_volt_keeper_arrive","The Linesman arrives","The Stormheart pylon field",
 "A worker more than a monster: he is mending a line he'll never finish. The six switches are the fight; show all six before he moves.",
 "About 9 s",ARRIVE,"Under a still thunderhead, violet-grey; each switch post glows Volt blue-white. Wet ground shines.",
 "keeper_linesman","intro","A tick of current and a low synth hum enter with the cables. The Rider's echo plays over the cue's held chord.",
 [KF,KP,"art/Stormheart_kit_v1_OPTION.md"],["keeper_linesman"],[
 ("Ultra-wide 85 deg, raised, across the field: six switch posts, cables sagging between them","The thunderhead flat overhead; six blue-white posts","Sparks drip from one cable","Hum of live lines; rain on metal","keeper_linesman intro"),
 ("Long 30 deg up the highest post: a figure in a harness hanging from it, back to the player","Blue-white from the post on his hands","He splices a cable, patient","A wire twisting; a small crack of current","keeper_linesman continues"),
 ("Normal 45 deg, low, as he drops from the post to the ground; hand to the fight camera","The six posts all brighten as he lands","He lands, straightens and turns","The Rider's echo; one clap of thunder on the turn","fight layer on the clap")])
T(G2,"lf_aqua_keeper_arrive","The Drowned Mercy","The Azure Shallows' basin hall",
 "A Keeper in pain. The five poisoned basins are the fight. The staging is pity first: she is hurt before she is dangerous.",
 "About 14 s",ARRIVE+" The camera descends with the basins, one per shot, so the player learns the room's shape before the fight.",
 "Sea-green light from above; black water in every basin. Her wound gives off a faint glassy light (no gore).",
 "keeper_drowned_mercy","intro","Water drips are the only rhythm. A low cello enters on l2 and holds under the cut to the fight.",
 [KF,KP,"art/Azure_shallows_kit_v1_OPTION.md"],["keeper_drowned_mercy"],[
 ("Wide 60 deg, high, down the stepped basins","Green from above; black water","Nothing moves on the water","Drips; a far wave","none"),
 ("Tilt down one basin at a time, a slow crane","The water blacker as it goes down","Black water with a skin on it","Drips","none"),
 ("Normal 45 deg on the deepest basin: a woman sitting, hands pressed to a wound","Faint glassy light from the wound between her fingers","She rocks a little","Her breathing, shallow","none"),
 ("Close 35 deg on her face, eyes shut","The same","She makes a small sound and the water in every basin shivers","One small sound; every basin ripples","keeper_drowned_mercy: the cello enters")])
T(G2,"lf_thrum_keeper_arrive","The Bellwright","Ironroot, the foot of the great tree",
 "Scale and sound. He is as tall as three men and speaks in rings; the player should feel him before they see all of him.",
 "About 9 s",ARRIVE+" Frame him from the player's height so his size reads; never a top-down shot.",
 "Green dusk under the great tree; bronze bells catch a little gold. His rope-burned hands are dark against the rope.",
 "keeper_bellwright","intro","No music until he rings. His first ring is the cue's downbeat.",
 [KF,KP,"art/Ironroot_kit_v1_OPTION.md"],["keeper_bellwright"],[
 ("Wide 60 deg, low, on three bells hanging in the roots","Green dusk; bronze glints","The bells sway very slightly","Root creak; the bells hum faintly","none"),
 ("Tilt up from the bells' ropes, past his hands, to his face 5 m up","His face lost in the leaf shade","He holds the ropes, still","His breath, deep and slow","none"),
 ("Normal 45 deg from the player's height; hand to the fight camera","The bells catch the light as they lift","He waits; then rings once, a question","One ring that shakes leaves down","keeper_bellwright downbeat on the ring")])
T(G2,"lf_dawn_keeper_arrive","The King's Shadow","The King's Tomb hall",
 "The First King's wrath, left behind. The hall is half lit and he rises from the dark half: split every frame between light and dark.",
 "About 14 s",ARRIVE+" Hard split framing: the light side always frame left, the dark side frame right.",
 "One side of the hall in warm Dawnlight, the other in near black. The Shadow is the First King's shape in black with no features, edged in thin gold.",
 "keeper_kings_shadow","intro","Silence on l1. A reed note (the First King's motif) on l1_s2, inverted, and the cue's intro under his lines.",
 [KF,KP,HANDS],["keeper_kings_shadow"],[
 ("Wide 60 deg, locked: the hall split down the middle by light","Gold on the left, black on the right","The player on the light side","The tomb's hush; dust falling","none"),
 ("Normal 45 deg on the dark half: a shape stands up out of the King's own shadow","Thin gold edge on a black figure","It rises without a sound","A reed note, inverted","keeper_kings_shadow intro"),
 ("Close 35 deg on the featureless head, locked","Gold edge only","It speaks without moving","His voice close, dry and calm","keeper_kings_shadow continues"),
 ("Normal 45 deg, both halves; hand to the fight camera","The dark side widens a step toward the player","He steps fully out of the shadow","One footstep, heavy","fight layer on the step")])
PRIEST="Priest arenas: the priest is found at work, unaware or pretending to be. One wide that shows the room's hazard, one shot on the priest, one line, then the fight. The priest never draws first on camera."
for id,title,scene,job,light,hz,beats in [
 ("gf_almoner_arena","The Almoner in the relief hall","The Almoner's hunt: the relief hall","She serves soup to a crowd that doesn't know. The crowd is the hostage and the player feels it before any threat.",
  "Warm steam and lamp amber, the most homely light of any boss room. The crowd in plain clothes.",
  "art/tools/keepers_priests.html",[
  ("Wide 60 deg, raised, along the long tables","Steam and amber","A hundred people eating; bowls passed down","Spoons; low talk","none"),
  ("Long 30 deg down the hall to the far end","The same","She ladles soup and touches each person's shoulder","Her voice too quiet to hear; a laugh","none"),
  ("Normal 45 deg two-shot, the crowd still eating behind her","The same","She looks up and smiles at the player, ladle in hand","Her voice warm, ordinary","sting_hunt at the end of the line")]),
 ("gf_chandler_arena","The Chandler at the substation","The Chandler's hunt: the substation","She reads her dials and calls the player over budget. Show the main switch and the bus bars: the fight is about cutting her power.",
  "Cold copper and blue-white arcs; the mains flicker.","art/Stormheart_kit_v1_OPTION.md",[
  ("Wide 60 deg across humming bus bars to a lectern by the main switch","Blue-white hum on copper","The lights dip and surge back","A deep electrical hum","none"),
  ("Normal 40 deg on her at the lectern, side-on","Dial glow on her glasses","She makes a note in the ledger and doesn't look up","A pen; the hum","none"),
  ("Normal 45 deg; she turns to camera","The mains surge brighter on her line","She closes the ledger on one finger","Her voice flat; the hum rises","sting_hunt on the surge")]),
 ("gf_mender_arena","The Mender in his lab","The Mender's hunt: the lab","He is gentle with things that should not exist. Show the tanks and the beds before the man; the hybrids are corpse puppets of the old cryo stock.",
  "Green tank light from inside; black sludge in the drains. No gore: the shapes under sheets are only shapes.","art/Tomb_moon_approach_priests_art_v1_OPTION.md",[
  ("Wide 60 deg, low, down a corridor of lit tanks","Green from inside the tanks","Something turns slowly in one tank","Bubbling; a pump","none"),
  ("Track slowly along a row of beds under sheets","Green spill on white sheets","Nothing moves","The pump; a drip","none"),
  ("Normal 45 deg on him leaning over a bed, ear to a chest","Green rim on his tools","He listens, very still","His breathing","none"),
  ("Close 35 deg; he looks up at the player without straightening","The same","He holds up one hand: quiet","His voice soft","sting_hunt held under the line")]),
 ("gf_reader_arena","The Reader in the deep stacks","The Reader's hunt: the deep stacks","He is nearly at the end of a stolen clause. The glowing pages are his weapon; show them before him.",
  "Pages give off a pale gold light; the stacks rise into dark.","art/tools/keepers_priests.html",[
  ("Ultra-wide 85 deg, low, up shelves taller than houses","Pale gold from the pages","Dust drifting through the page light","Paper rustling with no wind","none"),
  ("Normal 45 deg on his desk in the middle, three books open","Page light under his face","His lips move over the words","Whispering, overlapping","none"),
  ("Close 35 deg; he raises one finger without looking up","The same","He finishes a line before speaking","The whispering stops","sting_hunt after the line")]),
 ("gf_shepherd_arena","The Shepherd in the pens","The Shepherd's hunt: the pens","A big man counting what he owns. The pens, the chained Warden and the Hulk in irons are all one release away.",
  "A low grey sky over muddy pens; the thralls dull grey, mindless.","art/Enemy_tells_kit_v1_OPTION.md",[
  ("Wide 60 deg, raised, over rows of pens","Low grey sky; mud","Grey shapes in the pens stand still, heads down","Mud; chains shifting","none"),
  ("Normal 45 deg tracking with him along the hurdles","The same","He taps each pen with a crook, counting under his breath","His counting; the crook on wood","none"),
  ("Normal 45 deg; he stops and turns","The same","He leans on the crook; behind him a Warden strains on its chain","His voice easy; the chain snaps taut","sting_hunt on the chain")])]:
    T(G2,id,title,scene,job,"About 10 s",PRIEST,light,"sting_hunt","on the line","No music until the priest's line. `sting_hunt` lands on the last beat and the fight layer follows.",[hz,BF],["sting_hunt"],beats)
T(G2,"gf_wade_open","Wade's duel opens","Wade's duel at the plaza door, after bs_army_wade_pre",
 "The salute is answered. He lowers his visor and waits: a knight's opening, with the whole Cult army holding still at the edges.",
 "About 8 s","Gesture cards, as part 4 set for Wade: locked, full figure, at least 4 s per card, no close-up of the helm.",
 "The plaza at dusk, the moon still whole. Grey shield rows at the edges; Wade dark and cool; the sky catches the blade.",
 "army_wade","drone, then step 1","Wade's cello drone holds from the salute. `army_wade` step 1 enters on the first blow, as part 4 directs.",
 [CAST,BIG],["army_wade"],[
 ("Normal 45 deg, eye level, locked, full figure","Dusk on the plate","He lowers the visor with one hand","The visor's click","army_wade drone"),
 ("Wide 60 deg, locked, the shield rows at both edges","Grey wall of shields against the dusk","The army stays still","Wind through banners","drone continues"),
 ("Normal 45 deg, full figure, locked","The blade catches the sky","He takes the sword in both hands and waits","Leather creak on the grip","army_wade step 1 on the first blow")])
T(G2,"gf_cas_door_open","Cassius at the door","sc_5_02a, the prison door landing",
 "Nine hundred years of courtesy before a killing. He folds his coat and draws the First War blade. Nothing hurried.",
 "About 12 s","Locked and a little low, as on the Spine roof. Cassius always against the door's line of cold white light. The coat stays in frame for the whole fight as a set piece.",
 "Void violet; the sealed door's light line behind him. His silver hair is the bright note; the blade is darker than the room.",
 "cult_choir","in on the draw","Silence for the coat. `sting_cassius` (four tritone bells) on the draw, then `cult_choir` enters as the fight loop.",
 [CAST,BIG,MOON],["sting_cassius","cult_choir"],[
 ("Normal 45 deg, eye level, locked; he kneels on the step","The door's light line behind him","He folds his coat and sets it down on the step","Cloth folded; nothing else","none"),
 ("Close 35 deg on the blade leaving the scabbard","The blade drinks the room's light","He draws it slowly, plain and long","A long dry draw","sting_cassius: four tritone bells"),
 ("Normal 45 deg, low; hand to the fight camera","Scarlet pupils a faint warm point","He takes a First War stance, one hand open","His voice level","cult_choir enters as the fight loop")])
T(G2,"gf_cas_ot_start","Overtime: the lights going out","The outskirts at night, Overtime (every priest dead)",
 "He has no fingers left, so he uses his hands. Show the line of farms going dark before the man; the player rides after him.",
 "About 14 s","One long crane down the road with three caption cards, then his line from behind him. The ride's chase camera takes over on the last beat.",
 "Night on the outskirts. Farm windows amber; each goes out as he passes. Moonlight cream on the road.",
 "cult_choir","from silence","Silence on the farms. `cult_choir` enters on his line at half speed and builds into the chase.",
 [CAST,BIG,"art/Ring_tower_Overtime_crowds_art_v1_OPTION.md"],["cult_choir"],[
 ("Ultra-wide 85 deg, high crane, over the outskirts at night","Amber farm windows on dark fields","Nothing moves","Crickets; a dog far off","none"),
 ("Crane down the road; windows go out one by one toward the camera","Amber to dark, farm by farm","Each window goes out a beat apart","Each going-out is a small soft thud of air","none"),
 ("Long 30 deg down the road: a man walking at the head of the dark","His silver hair the only light","He walks, unhurried","His footsteps, even","none"),
 ("Normal 45 deg from behind him, low; hand to the chase camera","The next farm's window ahead of him","He doesn't turn to say it","His voice level","cult_choir enters half speed")])
for sfx_id,line_note in [("bs_archon_cassius_pre","He came alone: no one left to send."),("bs_archon_cassius_pre_good","Good band: the question about thanks."),("bs_archon_cassius_pre_evil","Evil band: the offer of understanding.")]:
    T(G2,sfx_id,"Cassius's pre-line","sc_5_02a, before the fight, after the door opening",
     "One line before steel. "+line_note,"About 4 s","One locked shot on Cassius, eye level; no cut. The line plays over gf_cas_door_open's last frame where both play.",
     "Void violet; the door line behind him.","cult_choir","held","No music under the line; `cult_choir` holds its first chord until the line ends.",[CAST,BIG],["cult_choir"],[
     ("Normal 45 deg, eye level, locked on Cassius","Scarlet pupils a faint warm point","He tilts his head slightly toward the player","His voice level","cult_choir first chord held")])
T(G2,"gf_cel_puppet","The puppet comes down","The Celestial, tier 1",
 "The first sight of what lives behind the membrane is a puppet, faceless and curious. Wrong scale and wrong care: a child with a jar.",
 "About 20 s","Locked shots, very slow pushes. The puppet's threads are always in frame up to the membrane so the player knows it is held.",
 "Cold white from the membrane; violet threads. Moon-stone skin, Cult grey rags.",
 "celestial_moon","tone, then tier 1","One held `celestial_moon` tone from the membrane. The tier 1 layer starts on the head tilt.",
 [MOON,BIG],["celestial_moon"],[
 ("Wide 60 deg, low, up to the membrane","Cold white","Violet threads drop through the membrane","A high held tone","celestial_moon tone"),
 ("Normal 45 deg; a shape descends on the threads","The same","It turns slowly as it comes","Threads creaking like rigging","tone holds"),
 ("Hold","The same","Its limbs hang loose, like a coat on a hook","The same","tone holds"),
 ("Close 35 deg on its body","Moon-stone skin; grey rags","Rags stir with no wind","Cloth","tone holds"),
 ("Close 35 deg on the smooth place where a face should be","Cold white on a blank face","Nothing","Silence for one beat","tone drops out"),
 ("Normal 45 deg; it lands","The same","It lands with no sound at all","No sound on the landing","none"),
 ("Normal 45 deg, eye level, locked; hand to the fight camera","The threads go taut","It tilts its head at the player","Threads creak","celestial_moon tier 1 layer")])
T(G2,"gf_cel_chorus_first","The chorus speaks","The Celestial, phase 2 opening",
 "The first time the Celestial speaks: many voices, slow, surprised that the player moves on their own.",
 "About 12 s","No faces to cut to. The camera holds on the membrane and on the player; the chorus is sound only.",
 "Cold white; the membrane brightens a little on each word.","celestial_sky","in on the chorus","The chorus is the music. `celestial_sky` enters under n2.",
 [MOON,BIG],["celestial_sky"],[
 ("Long 30 deg up to the membrane, locked","It brightens on the word","Nothing moves","Many voices, very slow","none"),
 ("Hold","Brighter on each word","The threads twitch","The same","none"),
 ("Normal 45 deg on the player, from above, locked","The membrane's light falls on the player","The player looks up","The voices fade","celestial_sky enters"),
 ("Hold","The same","Nothing","A long echo","celestial_sky continues")])
for id,title,scene,job,light,b in [
 ("bs_hunt_azure_drake_pre","The Azure Drake rises","The Azure Drake hunt, the Veils","A great beast poisoned by the Cult, hunting for the bell. Pity and scale.",
  "Sea light; black running from its gills.",[
  ("Wide 60 deg, low on the water","Sea light","It rises out of the Veils","Water pouring off it","hunt_horns intro"),
  ("Normal 45 deg on its head","Black running from its gills","It turns its head, searching","A low call","sting_hunt")]),
 ("bs_hunt_thunderhoof_pre","The Thunderhoof lowers his horns","The Thunderhoof hunt, the Endless Reach","The herd bull of the storm plains, maddened by a Cult censer.",
  "Storm light on the plain; a scorched ring round his feet.",[
  ("Wide 60 deg, low on the grass","Storm light","He lowers his horns","Thunder far off","hunt_horns intro"),
  ("Normal 45 deg on the scorched ring and the censer","Censer smoke","The censer swings from a post","Hooves stamping","sting_hunt")])]:
    T(G2,id,title,scene,job,"About 6 s","Two held shots, low, so the beast fills the frame. No cut to the player.",light,"hunt_horns","intro","`hunt_horns` intro under the first card; `sting_hunt` on the second.",[BF,"art/Wildlife_set_art_v1_OPTION.md"],["hunt_horns","sting_hunt"],b)
intro(G2,"The Keeper arrivals, the priest arenas, Wade's and Cassius's openings, Overtime, the Celestial's first two beats and the two great beasts. The fight cameras and tells are the Enemy tells kit's; this only covers the cards before control returns.")

# ============================ The false moon's halls ============================
G3="The false moon's halls"
HALL="Gameplay-camera cards: the player keeps control. The camera may ease to a framing for a card and hand back when the stick moves. Nothing names a moon; the player does not know where they are."
HL="Pale seamless stone, no lamps and no sky. The player's own light is the only light in the cold door. Black Cult iron on the scaffold. White glassy stone and a white glow up the ramp."
for id,title,room,job,cue,step,plan,b in [
 ("mh_gate_in","The gate closes","moon_gate","Arrival. Lighter gravity, and nothing says why.","celestial_moon","tone, very soft","A single `celestial_moon` tone, so low it reads as room tone. It never stops in the halls.",[
  ("Normal-wide 55 deg behind the player; the gate closing at frame back","Pale stone; the gate's light dying behind","The gate closes softly","A soft seal; then near silence","celestial_moon tone, very soft"),
  ("Hold","The same","The player takes a step and floats a little further than expected","Footstep lands late","tone holds"),
  ("Hold","The same","The next step is careful","A careful footstep","tone holds")]),
 ("mh_h1_dark","The cold door","moon_hall1","No light at all except the player's.","celestial_moon","tone holds","No music; the tone only.",[
  ("Normal 45 deg close behind the player; the player's light a small circle","Only the player's light; black beyond","The player raises their light","Breath; footsteps with no echo","tone holds"),
  ("Hold; the light reaches no far wall","The same","The player walks","The same","tone holds")]),
 ("mh_h1_breath","Something breathing","moon_hall1","The walls breathe and stop when the player stops.","celestial_moon","tone holds","The breathing is a sound cue on the tone's pitch.",[
  ("Normal 45 deg, eased to a still frame as the player stops","The player's light only","The player stands still","Slow deep breathing, very far down","tone holds"),
  ("Hold until the player moves","The same","The player moves; the breathing starts a beat later","Breathing resumes, a little after them","tone holds")]),
 ("mh_h1_wall","The far wall opens","moon_hall1","The far wall drinks Dawnlight and remembers it was a door.","celestial_moon","tone rises a fifth","On n1 the tone rises a fifth and holds there.",[
  ("Normal-wide 55 deg on the far wall in the player's light","The wall drinks the light","Nothing for a long moment","Silence but the tone","tone holds"),
  ("Hold; the wall opens into a passage","White light seeps through","The stone parts without a sound","A soft exhale of air","tone rises a fifth")]),
 ("mh_h2_enter","The Cult's scaffold","moon_hall2","Show the three iron levels and the foes on them before the fight: four thralls below, a Warden on the first walk, two Skirlers above.","cult_choir","in, low","`cult_choir` enters low under the tone as the foes come into view.",[
  ("Wide 60 deg, low, up three levels of black iron catwalks","Pale stone, black iron","Bolts and welds everywhere, hurried work","Iron ticking","tone holds"),
  ("Hold; slow tilt up the levels","The same","The catwalks climb out of sight","The same","tone holds"),
  ("Normal-wide 55 deg on the sludge pools below","Black sludge on pale stone","Thralls stand in the pools, heads down","A wet drip; no voices","cult_choir in, low"),
  ("Long 30 deg up to the first rail: a Warden on four legs","Black iron against pale stone","It waits at the rail","A low growl","cult_choir continues")]),
 ("mh_h2_tools","The Mender's tools","moon_hall2","A canvas roll of worn tools on the bench, recognised from the lab under the city.","celestial_moon","tone holds","No music; a single note of the Mender's hunt theme on n1, faint.",[
  ("Close 35 deg on the canvas roll on the bench","Pale stone light on worn handles","The player unrolls it","Canvas; tools clink","tone holds"),
  ("Hold","The same","The handles are worn pale by one pair of hands","The same","tone holds"),
  ("Hold","The same","The player rolls it up again","Canvas","tone holds")]),
 ("mh_h2_tools_blind","The tools (never saw the lab)","moon_hall2","The same bench for a player who never saw the Mender's lab.","celestial_moon","tone holds","No music.",[
  ("Close 35 deg on the canvas roll on the bench","Pale stone light on worn handles","The player unrolls it","Canvas; tools clink","tone holds"),
  ("Hold","The same","The player rolls it up again","Canvas","tone holds")]),
 ("mh_h2_clear","The scaffold is quiet","moon_hall2","After the fight: the iron cools and the stone above is bare.","celestial_moon","cult_choir out","`cult_choir` cuts on the last foe; the tone alone returns.",[
  ("Normal-wide 55 deg on the catwalks","The same","The last foe goes still","Iron ticking as it cools","cult_choir cuts"),
  ("Tilt up past the top walk to bare white stone","White stone with no bolts","Nothing","The tone alone","tone holds")]),
 ("mh_h3_ramp","The long ramp","moon_hall3","A long straight climb into white. The sludge thins and the glow whitens.","celestial_moon","tone brightens","The tone brightens by a step every 40 m of climb.",[
  ("Ultra-wide 85 deg, low, up the ramp","Rising into a white glow","The player at the foot","Wind with no source","tone brightens"),
  ("Hold; the camera follows at a walk","Less black underfoot, then none","The player climbs","Footsteps, louder as the sludge goes","tone brightens"),
  ("Hold","White underfoot","The player keeps climbing","The same","tone brightens")]),
 ("mh_h3_marks","The hand marks","moon_hall3","Seven hand marks at shoulder height, one per labyrinth, glowing for each one finished.","celestial_moon","tone holds","No music. Each glowing mark has a soft note in its element's motif as the player passes.",[
  ("Normal 45 deg side-on along the wall","White stone; marks at shoulder height","The player walks past them","Footsteps","tone holds"),
  ("Hold","Some marks glow faintly","Nothing","A soft note per glowing mark","tone holds"),
  ("Close 35 deg on the player's hand going to the nearest mark","The mark glows under the palm","The hand fits","A warm tone, once","tone holds"),
  ("Hold","The same","The player takes the hand away","The same","tone holds")]),
 ("mh_h3_marks_all","All seven marks","moon_hall3","Every labyrinth finished: all seven glow.","celestial_moon","tone holds","The seven motif notes play together once, as a chord.",[
  ("Normal-wide 55 deg along the wall","All seven glowing","The player stands back to see them","Seven soft notes as one chord","tone holds"),
  ("Hold","The same","The player walks on","Footsteps","tone holds")]),
 ("mh_h3_top","The top of the ramp","moon_hall3","The door landing. Cassius is waiting, the way he has waited for everything.","sting_cassius","on the reveal","The tone holds; `sting_cassius` plays very soft on n1 as he comes into view.",[
  ("Wide 60 deg up the last of the ramp to a landing","White glow behind a sealed door","The player crests the ramp","Footsteps stop","tone holds"),
  ("Long 30 deg across the landing to the door and its ring","The ring catches the glow","Nothing","The tone","sting_cassius, very soft"),
  ("Normal 45 deg; a figure in front of the door","Silver hair against white","He stands with his hands behind him","Nothing","tone holds; gf_cas_door_open next")]),
 ("sh_gate","The gate (Shadow path)","moon_gate","For a Shadow wielder the gate opens onto nothing lit.","celestial_moon","tone, lower","The tone sits a fourth lower on the Shadow path for the whole halls.",[
  ("Normal-wide 55 deg behind the player","No light beyond the gate","The gate opens onto dark","A soft seal","celestial_moon, a fourth lower"),
  ("Hold","The same","The player walks in","Footsteps with no echo","tone holds")]),
 ("sh_h1_dark","The cold door (Shadow path)","moon_hall1","No light at all; the player walks it by the breathing.","celestial_moon","tone holds","No music.",[
  ("Normal 45 deg close behind the player; a faint rim light only","Near black","The player walks","Slow breathing, closer than before","tone holds"),
  ("Hold","The same","The player turns toward the breathing","The breathing","tone holds")]),
 ("sh_h1_wall","The far wall (Shadow path)","moon_hall1","The far wall stops being there for the Shadow.","celestial_moon","tone falls","On n1 the tone falls a step and holds.",[
  ("Normal-wide 55 deg on the far wall; the player's dark held on it","A darker patch spreading on dark stone","Nothing","Silence but the tone","tone holds"),
  ("Hold; the wall is simply gone","A passage beyond, faintly white","The player steps through","A soft exhale of air","tone falls a step")])]:
    T(G3,id,title,f"sc_5_04 ({room})",job,"About 6 s",HALL,HL,cue,step,plan,[MB,MOON],[cue] if cue!="celestial_moon" else ["celestial_moon"],b)
intro(G3,"The eighth labyrinth's opening halls ([Oriid Direct - 16:15 - 12/02/2026]: \"just a labyrinth so the player adjusts\"). The companion hall lines and the short barks (the warm wall, the first jump, the iron, the sludge, the hint) need no staging beyond the gameplay camera.")
