# Block-out data for the Hoarfrost labyrinth (the Ice Dungeon), first pass. Same frame rules as pyre_blockout.py.
# Design note: Claude/story/Level_design_Hoarfrost_Ice_Dungeon_v1_OPTION.md. Rooms: Labyrinth interiors (Pyre and Hoarfrost), data/labyrinths/labyrinths.json.
import json, os, math
def obj(id,kind,pos,**k): d={"id":id,"kind":kind,"pos":pos}; d.update(k); return d
def foe(id,body,pos,tier=1,ward=None,behaviour="idle",wake=None):
    d={"id":id,"body":body,"tier":tier,"pos":pos,"behaviour":behaviour}
    if ward: d["ward"]=ward
    if wake: d["wake"]=wake
    return d
ICE={"bridgeLength":4,"bridgeSeconds":5,"note":"A Hoarfrost bridge cast from the edge forms 4 m along the aim line in 0.5 s and lasts 5 s (half that in a warm draft). Chained casts extend it. Tune to the built Hoarfrost heavy cast."}
R=[]
R.append({"id":"hoar_guide","name":"The frozen doorway","at":[0,0,0],"size":{"w":10,"l":10,"h":8},
 "ascii":["   +----[ way down ]----+  z=10","   |   EDDA (frozen)    |  z=6, in the ice of the inner arch","   |   lantern on hook  |  z=5, x=+2","   +-----[ arch ]-------+  z=0  the frost-sealed arch (entry)"],
 "objects":[obj("hg_edda","npc_frozen",[0,0,6],talk="hoar_guide",note="Edda Lorn, frozen mid-step. Grants power.hoarfrost and asks: bring my lantern to the bottom"),
   obj("hg_lantern","carry_item",[2,1.4,5],item="edda_lantern",note="Takes one hand while carried (single-hand casting only). Can be set down anywhere, any time, and picked up again. Sets hoar_lantern_carried while held"),
   obj("hg_exit","door",[0,0,10])],"foes":[],"echo":{"appears":True,"after":"on entry","path":[[0,0,1],[0,0,9]],"beat":"the Third King and the one he swore to walk out together as two figures of light, and go down ahead"},"minutes":2})
R.append({"id":"hoar_r1","name":"First Bridge","at":[0,-2,16],"size":{"w":12,"l":20,"h":10},
 "ascii":["   +------[exit]------+  z=20","   |   far ledge      |  z=13..20","   |~~~~ chasm 3.5 m ~~|  z=9.5..13  drop 6 m onto snow, climb back up a ramp","   |   near ledge      |  z=0..9.5","   +------[  ]--------+  z=0"],
 "objects":[obj("r1_chasm","gap",[0,0,9.5],width=3.5,depth=6,note="3.5 m, just over a sprint jump's 3 m. One bridge cast crosses it. A fall lands on soft snow with a ramp back up: no harm"),
   obj("r1_ice_wall","ice_surface",[0,0,13],note="Frost on the far lip shows where a bridge will hold")],
 "foes":[],"hint":"hints.json hoarfrost","echo":{"appears":True,"after":"first cast or 60 s","path":[[0,0,2],[0,0,9.5],[0,0,20]],"beat":"the two walk across on a bridge of their own that melts behind them"},"minutes":3})
R.append({"id":"hoar_r2","name":"The Melt","at":[0,-2,42],"size":{"w":14,"l":30,"h":12},
 "ascii":["   +------[exit]------+  z=30","   |   far ledge       |","   |~~~~~~~~~~~~~~~~~~~|  z=6..24  an 18 m gap over a warm vent","   |~ vent  ~  ~ vent ~|  warm draft: bridges last 2.5 s","   |   rock pillar p1  |  z=12, a 1.5 m pillar top (rest stop)","   |   rock pillar p2  |  z=18","   |   near ledge      |","   +------[  ]--------+  z=0"],
 "objects":[obj("r2_gap","gap",[0,0,6],width=18,depth=10,note="Too long for one bridge. Chain casts while walking, stepping onto each piece as it forms"),
   obj("r2_vent","warm_draft",[0,-10,15],bridgeSecondsMultiplier=0.5),
   obj("r2_p1","pillar",[0,0,12],top=1.5),obj("r2_p2","pillar",[1,0,18],top=1.5),
   obj("r2_fall","rule",[0,-10,15],note="A fall lands in warm shallow water at the bottom and a ladder of old ice steps leads back to the near ledge. 20 s to retry")],
 "foes":[],"echo":{"appears":True,"after":"first cast or 60 s","path":[[0,0,2],[0,0,12],[1,0,18],[0,0,30]],"beat":"they cross pillar to pillar, resting on each. Shows the pillars are rest stops"},"minutes":4})
R.append({"id":"hoar_r3","name":"Fire and Ice","at":[0,-2,78],"size":{"w":16,"l":20,"h":8},
 "ascii":["   +--[frozen door]---+  z=20  only Pyre melts it (4 s of fire)","   |   adept (Aqua)    |  z=17, on a ledge 1 m up","   |=== warm trench ===|  z=10..13  lava-warm, 3 m wide: Hoarfrost bridge only","   |   thrall  thrall  |  z=6","   +------[  ]--------+  z=0"],
 "objects":[obj("r3_trench","hazard_warm",[0,-1,10],width=3,note="Too warm to stand in (pushes the player back with a stagger and minor burn). A Hoarfrost bridge crosses it but melts in 2.5 s here"),
   obj("r3_door","door_frozen",[0,0,20],opensWhen="pyre on the door for 4 s"),
   obj("r3_lantern_gap","rule",[0,0,0],note="With the lantern in one hand, the player alternates hands: bridge with one, then melt with the same hand after setting nothing down. Single-hand casting covers both")],
 "foes":[foe("r3_t1","thrall",[-3,0,6]),foe("r3_t2","thrall",[3,0,6]),foe("r3_adept","cult_adept",[0,1,17],tier=2,ward="Aqua",behaviour="sentry",wake="sight")],
 "notes":["The adept's Aqua ward is answered by Hoarfrost: the second ward, broken by the new power.","Fire and ice in one room: the way through needs both powers."],
 "echo":{"appears":True,"after":"first cast or 60 s","path":[[0,0,2],[0,0,11],[0,0,19]],"beat":"he freezes, she burns: each uses one power. The player has to do both"},"minutes":5})
R.append({"id":"hoar_r4","name":"The Fork","at":[0,-2,104],"size":{"w":30,"l":24,"h":10},
 "ascii":["   LEFT: short (40 m)            RIGHT: long (90 m)","   +-[narrow crack]-+     +---[wide ice road, switchbacks]---+","   | 0.7 m wide:    |     | room for a person and a lantern  |","   | no lantern fits |     | 2 thralls on the way             |","   +-------+--------+-----+----------------+-----------------+","           |      the fork (z=6)          |","           +-------------[  ]-------------+  z=0"],
 "objects":[obj("r4_left","path_squeeze",[-8,0,6],length=40,width=0.7,note="A side-step squeeze. Too narrow with the lantern: the lantern has to be set down here to pass. Reaches r5 in about 40 s"),
   obj("r4_right","path",[8,0,6],length=90,width=3,note="Switchbacks down an ice road. Lantern fits. About 2.5 minutes"),
   obj("r4_lantern_hook","hook",[-8,1.4,6],note="Where a player who takes the left can hang the lantern. It stays there, noticed by nobody but the Echo")],
 "foes":[foe("r4_t1","thrall",[10,0,40],behaviour="patrol"),foe("r4_t2","thrall",[6,0,70],behaviour="patrol")],
 "echo":{"appears":True,"after":"on entry","beat":"at the fork they stop. She takes the right path. He takes the left, alone. The player can follow either (hoar_echo_followed = his | hers). Plays lab_hoar_echo","sets":"labyrinth.hoarfrost.echo"},"virtueRoom":True,"minutes":4})
R.append({"id":"hoar_r5","name":"Hall of Statues","at":[0,-6,140],"size":{"w":12,"l":36,"h":10},
 "ascii":["   +------[exit]------+  z=36","   |  S  statue  S     |","   |     Skirler        |  statues along both walls, 6 per side","   |  S        S       |","   |     Skirler        |","   |  S        S       |","   +------[  ]--------+  z=0"],
 "objects":[obj(f"r5_statue_{i}","statue_mover",[(-4 if i%2 else 4),0,4+i*2.6],moveWhenUnseen=True,speed=1.5,frozenByHoarfrost=8,note="Moves only when outside the camera's view cone. Reaching the player = a shove back 6 m, never damage") for i in range(12)],
 "foes":[foe("r5_sk1","skirler",[-1,0,14],behaviour="frozen_until_unseen"),foe("r5_sk2","skirler",[1,0,24],behaviour="frozen_until_unseen")],
 "notes":["Hoarfrost on a statue holds it for 8 s even when unseen.","The two Skirlers are real foes (tier 1) with the same rule: they wake when the player looks away.","Accessibility: statue_sound_tell (a grinding sound when one moves)."],
 "echo":{"appears":True,"after":"first cast or 60 s","path":[[0,0,2],[0,0,35]],"beat":"one echo walks forward, the other walks backward, watching. Shows the two-person answer to a one-person room"},"minutes":5})
R.append({"id":"hoar_r6","name":"The Long Fall","at":[0,-6,182],"size":{"w":12,"l":12,"h":40,"shape":"vertical shaft, going down"},
 "ascii":["   side view","   y=0    [top lip]  start","   y=-6        (freeze a ledge here)","   y=-12  (here)","   ...    six ledge spots marked by frost veins, 6 m apart","   y=-36  [bottom]  the lantern's place, door to the Keeper"],
 "objects":[obj("r6_veins","freeze_spots",[0,0,6],spots=[[-3,-6,6],[3,-12,6],[-3,-18,6],[3,-24,6],[-3,-30,6],[0,-36,6]],note="Hoarfrost on a frost vein makes a ledge that lasts 10 s. Drop 6 m between ledges (a safe drop). A missed ledge drops the player to the last ledge they made, never to their death"),
   obj("r6_bottom","platform",[0,-36,6],size=[8,0.5,8]),obj("r6_lantern_place","lantern_niche",[0,-36,10],sets="hoar_lantern_delivered")],
 "foes":[],"notes":["With the lantern, each ledge must be made one-handed: the player faces the vein and casts with the free hand."],
 "echo":{"appears":True,"after":"on entry","beat":"only his echo arrives at the bottom. A plaque: 'He came back for no one.'"},"minutes":4})
KEEP={"id":"hoar_keeper","name":"The mirror hall","at":[0,-42,200],"size":{"radius":14,"h":14},
 "ascii":["            N  exit arch (opens on win) -> the western hills at dawn","     (ice floor, mirror-smooth; the Bride starts opposite the player)","            S  entry from the shaft, retry stone 'hoarfrost_keeper_door'"],
 "boss":"keeper_rime_bride","bossData":"data/bosses/keeper_rime_bride.json",
 "objects":[obj("hk_retry","reset_stone",[0,0,-1]),obj("hk_exit","door",[0,0,28],opensWhen="labyrinth.hoarfrost.keeper"),
   obj("hk_lantern","rule",[0,0,0],note="If the player still carries the lantern, its light shows the Bride's next copied move a beat early. Setting it down is allowed mid-fight")],
 "flow":["Intro card from text/bosses.json","Phase 1: Aqua ward; Hoarfrost answers","Phase 2: the ward returns as Hoarfrost; Pyre answers","Phase 3: she leans against the player's most-used power","Input replay: she repeats the player's last move one beat late (arena piece input_replay). Alternate powers, parry, or change hands to break the pattern","Win: finisher. Setting the lantern at the bottom thaws Edda, who walks out (sets hoar_guide_thawed)"],
 "foes":[],"minutes":7}
total=sum(r["minutes"] for r in R)+KEEP["minutes"]
DATA={"draft":True,"schemaVersion":1,"scene":"lab_hoarfrost_ice","labyrinth":"hoarfrost",
 "about":"Block-out for the Hoarfrost labyrinth's first pass: the frozen doorway, six Walk rooms, the Echo, and the Keeper arena. Metres, room-local frames (origin at the entry door centre, +z forward, +y up). Every room resets from a stone in its exit tunnel.",
 "player":{"assumes":"As pyre_blockout.json. Holds Pyre; gets Hoarfrost at the doorway.","ice":ICE},
 "corridor":{"width":3,"height":4,"length":6,"note":"Ice tunnels between rooms, each with a reset stone."},
 "rooms":R,"keeper":KEEP,"minutesFirstRun":total,
 "flags":["power.hoarfrost","hoar_lantern_carried","hoar_echo_followed","labyrinth.hoarfrost.echo","hoar_lantern_delivered","labyrinth.hoarfrost.walk","labyrinth.hoarfrost.keeper","hoar_guide_thawed","labyrinth.hoarfrost.cleared"],
 "art":"Blue glacier chasms, frozen halls, a sky of slow snow (labyrinths.json). The art thread's Hoarfrost interior concepts (Claude/art/tools/labyrinth_interiors.html). Warm light only from the lantern and the player's Pyre."}
for d in ["levels","/mnt/project-files/v9-plan/scripts/levels"]:
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/hoarfrost_blockout.json","w"),indent=1,ensure_ascii=False)
print("rooms",len(R),"minutes",total)
