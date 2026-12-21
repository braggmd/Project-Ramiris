# Block-out data for the false moon: the eighth labyrinth and the last room, first pass. Built for the game thread to block out directly.
# Design note: Claude/story/Level_design_moon_prison_v1_OPTION.md. Space brief: Claude/art/Moon_prison_layout_brief_v2_OPTION.md.
# Moon canon: [Oriid Direct - 16:15 - 12/02/2026]. Ending places and their acts: endings/ending_places.json.
# Units: metres. Each room has a local frame: origin at the centre of its entry door on the floor, +x right, +y up, +z forward.
# "at" is the room origin in scene space (moon_prison). Foe bodies follow data/enemies and data/bosses.
# Also writes two boss data proposals in the systems thread's format to bosses/ (the systems thread owns data/bosses/).
import json, os
def obj(id,kind,pos,**k): d={"id":id,"kind":kind,"pos":pos}; d.update(k); return d
def foe(id,body,pos,tier=1,ward=None,behaviour="idle",wake=None):
    d={"id":id,"body":body,"tier":tier,"pos":pos,"behaviour":behaviour}
    if ward: d["ward"]=ward
    if wake: d["wake"]=wake
    return d

PRIESTS=[("almoner","Ysolde Varn","hostage_ring","Two sludge figures hold a ring of light around the player. Break either figure and the ring opens"),
 ("shepherd","Radomir Kessel","binding_crook","A hooked chain of black iron that pulls the player toward Cassius. Parry it or cut it in the air"),
 ("mender","Baltasar Ondrák","sludge_tide","Sludge floods a third of the landing for 8 s and slows anyone in it. Aqua clears it at once"),
 ("reader","Konstantin Ruhl","stolen_clause","He casts the player's most used power back at them for one phase. Answering it with the same power cancels it"),
 ("chandler","Mathilde Saur","dimmed_arena","The landing goes dark for 10 s. Pyre or Dawnlight lights a 6 m circle around the player")]

R=[]
R.append({"id":"moon_gate","name":"The final gate","at":[0,0,0],"size":{"w":12,"l":14,"h":8},
 "ascii":["        +-----[ seamless wall ]-----+  z=14  the way on: a doorway with no door, into hall 1","        |                           |","        |      ( gate save )        |  z=6","        |                           |","        +---------[ GATE ]----------+  z=0  the Dawnlight gate, the same frame as the other seven"],
 "objects":[obj("g_gate","door_labyrinth",[0,0,0],opensWhen="power.dawnlight",note="Looks like every other labyrinth gate from the ground side. From inside it is a plain arch in pale stone. Behind the player it closes softly. Never a trap: the gate save sits right there"),
   obj("g_save","save_point",[0,0,6],id2="moon_gate_save",note="Save 1 of 2 (brief). Death anywhere before the last room returns the player here (regressor rule)"),
   obj("g_gravity","rule",[0,0,0],note="From this room on, gravity is lighter: jump height times 1.3 (brief). The first jump is the first physical hint. Nothing says why")],
 "foes":[],"echo":{"appears":False,"note":"No Echo anywhere in the prison. It is the one labyrinth no King built"},
 "minutes":1})
R.append({"id":"moon_hall1","name":"The cold door","at":[0,0,14],"size":{"w":20,"l":40,"h":10},
 "ascii":["   +-------[ far wall: no door ]-------+  z=40  opens where Dawnlight is held on it for 3 s","   |                                   |","   |   warm patch       warm patch     |  z=28  walls faintly warm, as if something breathes behind","   |                                   |","   |   (no lamps, no sky, no seams)    |","   |                                   |","   +----------------[  ]---------------+  z=0"],
 "objects":[obj("h1_dark","rule",[0,0,0],note="No light source in the hall. The player's Dawnlight glow (power idle light, 8 m) is the only light. Other powers' casts light briefly and die"),
   obj("h1_breath","sound",[0,5,20],note="The deep slow breathing sound (audio doc: amb_moon_breath). It stops whenever the player stands still for 2 s and starts again when they move"),
   obj("h1_warm_l","wall_warm",[-10,3,28],size=[0,4,6],note="Touch: the stone is warm. One line from any companion present (bark moon_warm, Luna to word)"),
   obj("h1_warm_r","wall_warm",[10,3,28],size=[0,4,6]),
   obj("h1_far_wall","door_light_held",[0,0,40],width=6,holdSeconds=3,power="dawnlight",alsoPower="shadow",
     note="A seamless wall. Holding Dawnlight on it for 3 s draws a doorway in light and the stone folds back. A Shadow wielder (power.shadow, no Dawnlight) opens it the same way (shadow_flame/sh_h1_wall, 12/03). Any other power leaves a mark that fades. The first-room hint after 45 s: 'The stone is waiting for the light you came in with.'")],
 "foes":[],"minutes":2})
R.append({"id":"moon_hall2","name":"The Cult's scaffold","at":[0,0,58],"size":{"w":30,"l":60,"h":24,"levels":"floor y=0, catwalk L1 y=8, catwalk L2 y=16"},
 "ascii":["   +--------------[ exit, L2 y=16 ]--------------+  z=60","   |  L2 ======================== tool bench (L2)   |  z=50","   |       ladder           ladder                |","   |  L1 ========================== thrall post    |  z=34","   |   ~~sludge crack~~        ~~sludge crack~~   |  z=24  black sludge seeps down the pale stone","   |  floor: priest's dropped tools, 4 thralls     |","   +--------------------[  ]---------------------+  z=0  entry from hall 1"],
 "objects":[obj("h2_cw1","catwalk",[-12,8,10],to=[12,8,38],width=2,note="Black Cult iron bolted into the pale stone. Zig-zags up the east wall"),
   obj("h2_cw2","catwalk",[12,16,38],to=[-12,16,58],width=2,note="The upper walk to the exit"),
   obj("h2_ladders","ladder",[-12,0,20],also=[[10,8,38]],note="Two ladders, floor to L1 and L1 to L2. A third way: mantle the hanging chains (h2_chains) for players who fight up"),
   obj("h2_chains","chain_climb",[0,0,30],to=[0,16,44],note="Hanging chains in jump reach (lighter gravity makes the gaps reachable). Faster than the ladders"),
   obj("h2_sludge_a","sludge_pool",[-8,0,24],radius=3,effect="slow 50 percent, drains stamina",cleanse="aqua"),
   obj("h2_sludge_b","sludge_pool",[8,0,26],radius=3,effect="slow 50 percent, drains stamina",cleanse="aqua"),
   obj("h2_sludge_crack","sludge_seep",[0,12,24],note="A crack down the full wall. Cannot be cleansed: Aqua pushes it back for 10 s. The corruption is in the prison too (brief)"),
   obj("h2_tools","lore_pickup",[4,0,12],item="priest_seal_tools",note="A priest's dropped tools: chisels worn to stubs, a ledger of shifts going back centuries. Text: items.json. No reward beyond the read"),
   obj("h2_bench","lore_pickup",[-6,16,50],item="cult_work_log",note="The last page of the scaffold log. The final line is in Cassius's hand (Luna to word)")],
 "foes":[foe("h2_t1","thrall",[-4,0,14],wake="on_sight"),foe("h2_t2","thrall",[4,0,16],wake="on_sight"),foe("h2_t3","thrall",[0,0,20],wake="on_sight"),foe("h2_t4","thrall",[-2,0,22],wake="on_sight"),
   foe("h2_warden","thrall_warden",[10,8,34],tier=2,ward="Gravitational",behaviour="guard_post",wake="player_on_L1"),
   foe("h2_skirler_1","skirler",[-10,16,46],wake="player_on_L2"),foe("h2_skirler_2","skirler",[-8,16,52],wake="player_on_L2")],
 "notes":["A short fight and a climb (brief). Seven foes, under the 12-foe labyrinth budget.","The Warden's fixed ward is Draw (code Gravitational). On a run without Draw, the blade and the parry still break it: tier 2 wards are fixed but a clean parry breaks any ward (built rule).","Thralls here are older than any in the city: pale grey cloth, Cult iron rings. They are the people who worked the seal (art thread)."],
 "minutes":4})
R.append({"id":"moon_hall3","name":"The long ramp","at":[0,16,118],"size":{"w":8,"l":120,"h":"10, rising with the floor","rise":24},
 "ascii":["          +--[ the door landing: Cassius ]--+  z=120  y=+24","          |   glow grows white              |","          |   sludge thins: last seep z=60  |","          |   (no foes)                     |","          +----------[  ]-------------------+  z=0  y=0 (scene y=16)"],
 "objects":[obj("h3_ramp","ramp",[0,0,0],to=[0,24,120],width=8,note="1 in 5. A walk of about 80 s, a run of about 30 s. No foes, no puzzle. This is the breath before the door"),
   obj("h3_glow","light_gradient",[0,24,120],note="White glow from the top. Lerp from the player's own light (z=0) to full white at z=110. The breath sound slows"),
   obj("h3_seep","sludge_seep",[3.5,6,40],to=[3.5,10,60],note="The last sludge, thinning. Above z=60 the walls are clean white stone where the First King's light hardened"),
   obj("h3_names","wall_marks",[-4,14,80],note="Seven hand marks pressed into the white stone at shoulder height, one per labyrinth, in order. A player who has done all seven Trials sees all seven glow faintly. Pure flavour: it sets nothing")],
 "foes":[],"minutes":1.5})

CASS={"id":"moon_door_landing","name":"The door landing","at":[0,40,238],"size":{"w":36,"l":30,"h":14},
 "ascii":["   +------[ THE DOOR: sealed with light ]------+  z=30  the last room's doorway, white light leaking","   |   p   p   p     (kneel ring, r=9)   p   p   |  kneel marks for spared priests, on an arc near the door","   |                                           |","   |              Cassius (z=18)               |","   |                                           |","   |  pillar        pillar         pillar      |  z=8   three low pillars of hardened light (cover)","   +-------------------[  ]--------------------+  z=0  top of the long ramp; retry stone 'core_door'"],
 "boss":"archon_cassius","bossData":"data/bosses/archon_cassius.json (proposed arena: bosses/archon_cassius_arena_patch.json)",
 "objects":[obj("c_retry","reset_stone",[0,0,-1],id2="core_door",note="The retry shrine keeps its systems id. A defeat returns the player here with the fight reset, never to the gate"),
   obj("c_door","door_sealed_light",[0,0,30],width=10,opensWhen="campaign.cassius.dead",leadsTo="moon_last_room"),
   obj("c_kneel","kneel_ring",[0,0,24],radius=9,slots=6,note="One mark per priest. A spared priest (campaign.priest.spared.<id>) kneels on their mark when the fight starts. Dead priests' marks stay empty"),
   obj("c_pillar_w","cover_pillar",[-10,0,8],size=[2,3,2]),obj("c_pillar_c","cover_pillar",[0,0,10],size=[2,3,2]),obj("c_pillar_e","cover_pillar",[10,0,8],size=[2,3,2]),
   obj("c_seal_glow","light_source",[0,6,30],note="Light leaking round the sealed door. Seal_pull draws it across the floor in phase 3")],
 "foes":[],"minutes":7}

# The last room. Frame: origin at the doorway centre on the floor, +x east, +z north toward the window.
W,D=140,100
LAST={"id":"moon_last_room","name":"The window room","at":[0,40,268],"size":{"w":W,"l":D,"h":"ceiling lost in the dark (about 80)"},
 "shape":"A dome of black stone ribs whose whole far (north) side is the window, with stone mullions and a sill (art thread v2). The floor plan below stays a 140 x 100 rectangle for blocking; the dome wall curves in toward the window at the sides","window":{"wall":"north (z=100), curving with the dome","w":140,"h":60,"bottom_y":4,"view":"The dead planet fills most of it: black, marbled with sludge. One small bright green spot, the haven, with the Ring's lamps on its night side. The real moon at the window's east edge (brief). The art thread's most important image"},
 "ascii":["   z=100 =========================== WINDOW (140 x 60) ===========================","         |     black planet, one green spot      tether line runs up the glass  :  |","         |                                                    anchor (x+34) o     |","   z=85  |                                                     seal stone [] (x+60)|","         |   black seam  ~~~~  (x-42, z 40..60)     /\\  stair of seven (x0, z 50..70)|","         |                                         membrane at the top (z 72)   |","   z=12  |  iron ring O (x-30, z 12)                                            |","   z=0   +-------------------------------[ DOOR ]-------------------------------+","         x=-70                              x=0                              x=+70"],
 "objects":[obj("lr_door_save","save_point",[0,0,2],id2="moon_door_save",note="Save 2 of 2. Death in this room returns here (regressor rule). Never an ending"),
   obj("lr_reveal","camera_hold",[0,1.7,2],lookAt=[0,30,100],seconds=6,note="The window shot. Unskippable the first time. Then one slow pan over the five places (skippable). a5_moon plays as the pan ends"),
   obj("lr_stair","ending_place",[0,0,50],place="stair_of_seven",size=[16,12,22],
     sockets=[{"power":p,"step":i+1,"pos":[0,round((i+1)*12/7,2),50+round((i+1)*20/7,1)]} for i,p in enumerate(["pyre","hoarfrost","volt","aqua","thrum","draw","dawnlight"])],
     note="Seven broad steps rising 12 m to the membrane at z=72. One cold socket per step, Pyre at the bottom. Silhouette: a vertical line"),
   obj("lr_membrane","celestial_membrane",[0,12,72],radius=9,note="A round membrane of white light about 18 m across (art thread v2, matching the gates' round motifs). Behind it the Celestial is half seen: a vast, many-limbed dark violet bulk with a row of pale eyes (Oriid: closer to Cthulhu than Lucifer). It never speaks. Its limbs move slowly while nobody commits; it does not notice the player"),
   obj("lr_seal_stone","ending_place",[60,0,85],place="seal_stone",size=[2,1.1,1.4],ringRadius=6,light="pale warm white",note="Waist-high, cracked, worn smooth where hands rested. Silhouette: a low block in a circle"),
   obj("lr_iron_ring","ending_place",[-30,0,12],place="iron_ring",radius=2.5,sockets=6,socketHeight=1.0,light="ember red, pulsing",note="Near where Cassius fell at the door. Black iron with token sockets at hip height. Silhouette: a flat circle with teeth"),
   obj("lr_black_seam","ending_place",[-42,0,40],to=[-38,0,60],place="black_seam",width=2,light="none",note="A crack 20 m long that swallows light; the sludge's source. Three marked steps inside it (the commit is the third). Silhouette: a horizontal black gash"),
   obj("lr_tether_line","ending_place",[34,0,98],place="tether_line",to=[34,60,100],stones=12,note="An anchor stone at the foot of the glass, then a chain of tether stones up the window toward the green spot, one per Ring district. Holding the anchor puts districts out one by one (a5_tether_line); the commit is past the sixth. Silhouette: a dotted line going up"),
   obj("lr_paths","rule",[0,0,0],note="Walking distances from the doorway: iron ring 32 m, stair foot 50 m, seam 58 m, seal stone 104 m, tether anchor 103 m. Between places 30 to 60 m, so 20 to 40 s on foot (brief). No foes, no hazard and no clock until a commit begins"),
   obj("lr_breath","sound",[0,40,80],note="amb_moon_breath, loudest here. Stops when the player stands still. During pressure it quickens")],
 "boss":"celestial","bossData":"bosses/celestial.json (proposed for data/bosses/; three tiers, Final_boss_Celestial_v1_OPTION.md)",
 "minutes":"5 to 15, the player's own pace"}

total=sum(r["minutes"] for r in R)+CASS["minutes"]
DATA={"draft":True,"schemaVersion":1,"scene":"moon_prison","labyrinth":"moon","order":8,
 "about":"Block-out for the false moon [Oriid Direct - 16:15 - 12/02/2026]: the gate, three halls built by no King, Cassius at the door landing, and the window room with the five ending places. Positions are metres in each room's local frame; 'at' places the room in the scene. The player does not know this is the moon until the window.",
 "sceneOrder":["sc_5_04: moon_gate, moon_hall1, moon_hall2, moon_hall3","sc_5_02: moon_door_landing (Cassius; moved here from 'the core', the retry id core_door kept)","sc_5_03: the accounts cut plays as the sealed door opens","sc_5_05: moon_last_room (a5_moon, then the places)"],
 "player":{"assumes":"All seven powers on the Best route, at least Pyre, Hoarfrost and Dawnlight on any route (Dawnlight opens the gate). Gravity: jump height times 1.3 from the gate on","enters":"Full kit"},
 "corridor":{"width":6,"height":6,"length":4,"note":"Short joins of pale stone between rooms. No reset stones in the prison: hall rooms have no puzzle that can lock"},
 "rooms":R,"cassius":CASS,"lastRoom":LAST,"minutesToTheWindow":total,
 "flags":["labyrinth.moon.entered (gate)","labyrinth.moon.hall2 (leaving the scaffold)","campaign.cassius.dead","labyrinth.moon.window (reveal shot ends)","ending.chosen, ws.ending (ending_places.json)"],
 "art":"Pale seamless stone, black Cult iron, and white glassy stone where the First King's light hardened (brief). The halls give no hint of sky. The only warm light before the window room is the player's own."}

CASS_PATCH={"status":"DRAFT","proposedBy":"Claude (story thread)","for":"data/bosses/archon_cassius.json",
 "keep":"Every field as it stands: health 4500, tier 3, startWard per_build, reformMax 3, finalWard celestial, staggerSeconds 4, extraPatternPerLivingPriest, the four phases, music, onWin, retry core_door.",
 "add":{"arena":[{"piece":"cover_pillar","count":3,"effect":"blocks_binding_crook"},{"piece":"kneel_ring","count":1,"effect":"spared_priests_kneel"},{"piece":"door_light","count":1,"effect":"seal_pull_drags_player"}],
   "priestPatterns":{p[0]:{"move":p[2],"priest":p[1],"goneIf":f"campaign.priest.dead.{p[0]}","note":p[3]} for p in PRIESTS},
   "spendKneeling":{"when":"campaign.priest.spared.<id> and the priest kneels in the ring","effect":"At each ward break, Cassius lays a hand on one kneeling priest, says their name (a5_cassius 'names'), and the priest fades. His ward re-forms at once with no wait. Each spent priest's pattern leaves the fight","note":"CANON lock: he spends kneeling spared priests"}}}

SINS=[("sweep","wrath","Bands of light cross the room with one gap, shown by a dark line on the floor 2 s ahead"),
 ("mirror","envy","Copies the player's last cast and throws it back. Answer with a different power"),
 ("gather","greed","Pulls lit sockets, tokens or tether stones toward itself. Stand on them to hold them"),
 ("lull","sloth","Time thickens in a 6 m circle: half speed inside. Dash out"),
 ("swallow","gluttony","Drinks every light in a cone. Stand in a lit socket's glow"),
 ("lure","desire","Speaks in a companion's voice from the wrong place. Follow the real one"),
 ("fold","pride","Folds the floor like paper; two places swap sides of the room. Stair only, last. Pride/Humility is the First King's pair (Oriid, card 16:25 ET): the trial he failed")]
CELESTIAL={"schemaVersion":1,"status":"DRAFT","source":"Claude/story/Final_boss_Celestial_v1_OPTION.md",
 "canon":"[Oriid Direct - 16:15 - 12/02/2026] and [Oriid Direct - 16:23 - 12/02/2026]",
 "id":"celestial","name":"The Celestial","kind":"celestial","body":"celestial",
 "health":None,"tier":3,"startWard":None,"reformMax":0,"finalWard":None,"staggerSeconds":0,"extraPatternPerLivingPriest":False,
 "tiers":[
  {"tier":1,"id":"it_plays","scene":"moon_prison/moon_last_room","lethal":False,
   "startsOn":["socket_lit (stair_of_seven)","token_set (iron_ring)","anchor_held (tether_line)","hands_on_stone (seal_stone)","seam_step (black_seam)"],
   "calmsAfterSeconds":4,
   "onCaught":{"knockbackMetres":6,"undo":"the current step: a socket goes dark, a token pops out, the tether line reties one district, the stone hold cancels and gives powers back, the seam pushes the player out one step"},
   "pressureByPlace":{"seal_stone":0.3,"iron_ring":0.6,"tether_line":0.7,"black_seam":0.8,"stair_of_seven":1.0},
   "games":[{"id":g,"sin":sn,"what":w} for g,sn,w in SINS],
   "phases":"One game added per step of the act (stair: per socket; ring: per token; tether line: per district; stone: every 2 s held; seam: per step). Fold only on the stair",
   "endsWhen":{"seal routes":"the act commits: it is sealed again while still playing","stair_of_seven":"socket 7 lit and the player on the top step: it is satisfied, goes still and looks at the player","tether_line":"district 6 put out: the sacrifices carry the player through"},
   "assist":"After 4 catches every gap widens by 1 m and the sweep slows by a fifth"},
  {"tier":2,"id":"outside_time","scene":"celestial_sky (a stopped low-detail copy of the world)","routes":["best (awakened player or Saiya)","damnation (bloody route)"],
   "playerForm":"ultra_embodiment: free flight (Dawnlight light flight), dash any direction, lock-on, step_through_time on a perfect dodge (the attack stops in the air), undo one hit per phase, power ultimates chain without the Embodiment meter",
   "health":"GUESS 9000","phases":[{"stage":0,"addMove":"sky_tear"},{"stage":1,"addMove":"horizon_fold"},{"stage":2,"addMove":"pull_down"}],
   "arena":[{"piece":"frozen_rain","effect":"shatters into light, no gameplay"},{"piece":"stopped_lightning","effect":"grab and throw (Volt)"},{"piece":"frozen_wave","effect":"cover (Aqua)"},{"piece":"stopped_birds_clouds","effect":"perch: land and recover"}],
   "endsWhen":"pull_down finishes: both crash into the Endless Reach"},
  {"tier":3,"id":"the_land","scene":"celestial_crater (Endless Reach, edge of the green)","playerForm":"full ground kit, ultra outline kept",
   "health":"GUESS 6000","phases":[{"stage":0,"addMove":"paper_ground"},{"stage":1,"addMove":"sin_storm"}],
   "frozenPeople":"Anyone still in time is cover and is never harmed: player hits pass through them",
   "worldChange":["world.celestial_crater","world.reach_watchtower_cracked","world.sky_scar"],
   "endsWhen":"both health bars low and locked: the stalemate"}],
 "ending":{"best":"Ramiris steps in at the stalemate (a body of light shaped like the player's female romance, Oriid 16:43; every healing light turns toward it). What happens to the Celestial after: Oriid's card","damnation":"No Ramiris. The sacrifices tip the stalemate; the dead stay dead in every dimension"},
 "music":{"intro":"mus_celestial_in","firstBreak":"none (music stops at the shift to tier 2)","reform":"stg_celestial_turn","finisher":"stg_ending_commit"},
 "onWin":["ending.chosen","celestial.faced"],"rewards":[],
 "retry":{"shrine":"moon_door_save","hintAfter":2,"assistAfter":4,"tier2and3":"a defeat restarts the current tier, never the walk"},
 "notes":["NEW kind: celestial, with tiers in place of wards. Systems thread to confirm the shape.","Tier 1 has nothing to hit. Tiers 2 and 3 have health and use the normal sync strike, parry and finisher rules.","Flight combat and the ultra embodiment are new systems and need their own spec and prototype."]}

for d in ["levels","/mnt/project-files/v9-plan/scripts/levels"]:
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/moon_prison_blockout.json","w"),indent=1,ensure_ascii=False)
for d in ["bosses","/mnt/project-files/v9-plan/scripts/bosses"]:
    os.makedirs(d,exist_ok=True)
    json.dump(CELESTIAL,open(d+"/celestial.json","w"),indent=2,ensure_ascii=False)
    json.dump(CASS_PATCH,open(d+"/archon_cassius_arena_patch.json","w"),indent=2,ensure_ascii=False)
print("rooms",len(R)+2,"minutes to the window",total)
