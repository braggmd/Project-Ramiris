# Block-out data for the Pyre labyrinth (the Lamp Cellars), first pass. Built for the game thread to block out directly.
# Design note: Claude/story/Level_design_Pyre_Lamp_Cellars_v1_OPTION.md. Rooms and puzzles: Labyrinth interiors (Pyre and Hoarfrost) and data/labyrinths/labyrinths.json.
# Units: metres. Each room has a local frame: origin at the centre of its entry door on the floor, +x right, +y up, +z forward (into the room).
# "at" is the room origin in scene space (lab_pyre_cellars). Foe ids and bodies follow data/enemies and data/bosses.
import json, os
def obj(id,kind,pos,**k): d={"id":id,"kind":kind,"pos":pos}; d.update(k); return d
def foe(id,body,pos,tier=1,ward=None,behaviour="idle",wake=None):
    d={"id":id,"body":body,"tier":tier,"pos":pos,"behaviour":behaviour}
    if ward: d["ward"]=ward
    if wake: d["wake"]=wake
    return d
CORR={"width":2.5,"height":3.0,"length":6.0,"note":"Each room joins the next by a short root tunnel. A room reset stone stands in every tunnel mouth, facing the room it resets."}
R=[]
R.append({"id":"pyre_r1","name":"The Unlit Stair","at":[0,0,0],"size":{"w":8,"l":26,"h":"6 at the top, 16 at the bottom (the stair drops 10)"},
 "ascii":["        N (exit door, two cold sconces)","   +-----[====]-----+  z=26  floor y=-10","   |    landing     |","   |   ( lamp )     |  z=22, plinth 1 m","   +--+          +--+  z=20","      | \\ stair / |     40 steps, 0.25 up, 0.5 deep","      |  \\     /  |     z=0..20, y=0..-10","      |   \\   /   |","      +----[  ]---+  z=0  the iron oven door (entry)"],
 "objects":[obj("r1_gate","door_entry",[0,0,0],note="The iron oven door. Light from the world outside reaches about step 10, then it is dark"),
   obj("r1_stair","stair",[0,0,0],to=[0,-10,20],width=4,note="Walls close in to 4 m. No rail: falling off the side is 1.5 m onto rubble, no harm"),
   obj("r1_lamp","pyre_source_lamp",[0,-9,22],note="Interact: the flame jumps into the player's hands. Grants power.pyre (tier 0) and plays the cast tutorial picture once"),
   obj("r1_sconce_l","lamp",[-1.6,-8,26],state="unlit"),obj("r1_sconce_r","lamp",[1.6,-8,26],state="unlit"),
   obj("r1_exit","door_lamp_gated",[0,-10,26],opensWhen="r1_sconce_l.lit && r1_sconce_r.lit",note="The first cast. Two sconces, so the player casts twice and learns it repeats")],
 "foes":[],"hint":"hints.json pyre (45 s without a cast after taking the flame)",
 "echo":{"appears":False,"note":"No Echo here. The player meets the First King's flame alone"},
 "minutes":3})
R.append({"id":"pyre_r2","name":"Root Door","at":[0,-10,32],"size":{"w":10,"l":14,"h":4.5},
 "ascii":["   +----[ROOTS A]----+  z=14  exit door behind root mass A (3 m wide)","   |   ~~~strand~~~  \\ |       a dry root strand runs along the ceiling from A to B","   |                [B]|  z=9   root column B props the sagging vault (x=+3.5)","   |    sagging vault  |","   |   (over the entry)|","   +-------[  ]-------+  z=0"],
 "objects":[obj("r2_rootsA","fuel_roots",[0,0,13.5],size=[3,3,0.8],burnSeconds=6,note="Blocks the exit"),
   obj("r2_strand","fuel_roots",[1.8,3.8,11],size=[3.6,0.3,0.3],burnSeconds=2,cutByBlade=True,note="Carries fire from A to B in about 5 s. One jumping blade strike cuts it (it hangs at 3.8 m, inside jump reach). The cut end falls and is safe"),
   obj("r2_rootsB","fuel_roots",[3.5,0,9],size=[1.2,4.5,1.2],burnSeconds=8,onBurnt="r2_roof_fall"),
   obj("r2_roof_fall","collapse",[0,0,2],size=[10,4.5,4],note="Brick vault over the entry falls when B burns through. The way back is closed; the room reset stone in the exit tunnel puts everything back. Never a death: the fall is telegraphed by 3 s of dust and creaks, and anyone under it is pushed forward"),
   obj("r2_ash_lamp","lamp",[-4,1.5,6],state="unlit",note="A spare wall lamp. Lighting it does nothing but light the room; the Echo lights this one")],
 "foes":[],"solutions":["Cut the strand with the blade, then burn A","Burn A from its left edge and cut the strand while A burns (5 s window)","Burn B first by mistake: the roof falls, A still burns, the player goes on with the way back shut (the room counts as solved; reset is optional)"],
 "echo":{"appears":True,"after":"first cast in the room, or 60 s","path":[[0,0,1],[-4,0,5],[-4,0,6]],"lights":"r2_ash_lamp","exit":"walks into root mass A and through it like light, then fades"},
 "minutes":5})
R.append({"id":"pyre_r3","name":"Pitch Channel","at":[0,-10,52],"size":{"w":18,"l":16,"h":5},
 "ascii":["   +--[D1 exit]---[D2 kennel]---[D3 store]--+  z=16  doors at x=-6, 0, +6","   |   w1            w2            w3        |  wicks above each door","   |                                         |","   W=======================================E   z=8  pitch trough (0.4 m wide, sunk 0.3)","   |  west lamp niche              east lamp  |  niches at x=-8.5 and x=+8.5","   |                                         |","   +-------------------[  ]------------------+  z=0 entry at x=0"],
 "objects":[obj("r3_trough","fuel_line",[-8.5,0,8],to=[8.5,0,8],spreadMetresPerSecond=3,note="One spark at either end runs the whole line in about 6 s and lights each door's wick as it passes"),
   obj("r3_wick_D1","wick",[-6,3,16],opens="r3_D1"),obj("r3_wick_D2","wick",[0,3,16],opens="r3_D2"),obj("r3_wick_D3","wick",[6,3,16],opens="r3_D3"),
   obj("r3_D1","door",[-6,0,16],leadsTo="pyre_r4"),obj("r3_D2","door",[0,0,16],leadsTo="kennel (3x4 m)"),obj("r3_D3","door",[6,0,16],leadsTo="store alcove (3x3 m): one herbal_salve and 20 marks"),
   obj("r3_niche_W","lamp",[-8.5,1,8],state="unlit",note="The right end. Fire runs east: D1 opens first, the kennel 2 s later, the store last. The foes come out across a burning line and many catch fire"),
   obj("r3_niche_E","lamp",[8.5,1,8],state="unlit",note="The near, obvious end. Fire runs west: the store and the kennel open first and the foes reach the player before the line between them is burning")],
 "foes":[foe("r3_hunter_1","thrall_pack",[-0.8,0,18],behaviour="kennel",wake="r3_D2.open"),foe("r3_hunter_2","thrall_pack",[0.8,0,18],behaviour="kennel",wake="r3_D2.open"),
   foe("r3_thrall_1","thrall",[5,0,18],wake="r3_D3.open"),foe("r3_thrall_2","thrall",[7,0,18],wake="r3_D3.open"),foe("r3_thrall_3","thrall",[6,0,19],wake="r3_D3.open")],
 "notes":["The first fight with a power. Pyre works on all five. Nothing says so.","Two Pack Hunters is the systems data's count. Five foes stays under the 12-foe labyrinth budget.","Burning foes break and run (Pyre's mark): a player who lit the west end sees it happen early."],
 "echo":{"appears":True,"after":"first cast, or 60 s","path":[[0,0,1],[-8,0,6],[-8.5,0,7.5]],"lights":"r3_niche_W","exit":"walks through D1 before it opens and fades. It always shows the right end"},
 "minutes":6})
R.append({"id":"pyre_r4","name":"The Cold Lamps","at":[-6,-10,74],"size":{"w":12,"l":12,"h":6,"shape":"round, radius 6"},
 "ascii":["            +---[door: 3 wax seals]---+   z=12","          a1        b1        c1         lamps on a ring of radius 4","        (round chamber, centre z=6)","          c2        b2        a2         a, b, c: three cage shapes, a pair of each","            +----------[  ]-----------+   z=0"],
 "objects":[obj("r4_a1","lamp",[-3.5,0,8],cage="a"),obj("r4_a2","lamp",[3.5,0,4],cage="a"),obj("r4_b1","lamp",[0,0,10],cage="b"),obj("r4_b2","lamp",[0,0,2],cage="b"),
   obj("r4_c1","lamp",[3.5,0,8],cage="c"),obj("r4_c2","lamp",[-3.5,0,4],cage="c"),
   obj("r4_seals","door_seals",[0,0,12],seals={"a":"one a-lamp lit softens it; both melt it","b":"same, b-lamps","c":"same, c-lamps"},
     opensWhen="each cage has exactly one lamp lit (8 valid sets)",lockWhen="any cage has both lamps lit: that seal melts and runs, the door locks for 20 s",
     note="Each seal shows its state: hard grey, soft amber, running orange. Strike a lit lamp with the blade to put it out")],
 "foes":[],"rule":"Count before you burn. The Echo lights one lamp here (b1), which is part of a valid set and shows the pairs are the point",
 "echo":{"appears":True,"after":"on entry (this room teaches by his example)","path":[[0,0,1],[0,0,9.5]],"lights":"r4_b1","exit":"stands at the door until the player lights a second lamp, then fades"},
 "minutes":5})
R.append({"id":"pyre_r5","name":"Smoke Gallery","at":[-6,-10,92],"size":{"w":8,"l":30,"h":6},
 "ascii":["   +--[exit]--+       z=30  exit up a stair behind the balcony","   |  BALCONY | adept  z=26..30, 2.5 m up","   |  s4      |        bales s1..s4 (fuel, smoke)","   |      t3  |  ledge walk along the east wall, 2 m up, z=6..24","   |  s3      |","   | t2       |","   |  s2      |","   |      t1  |","   |  s1      |","   +---[  ]---+        z=0"],
 "objects":[obj(f"r5_s{i}","fuel_smoke",[-2,0,4+i*5],smokeRadius=4,smokeSeconds=25) for i in range(1,5)]+[
   obj("r5_ledge","ledge_walk",[3.2,2,6],to=[3.2,2,24],width=0.6),obj("r5_balcony","platform",[0,2.5,28],size=[8,0.4,4]),
   obj("r5_choke","rule",[0,0,0],note="Smoke over 50 percent of the gallery (three bales burning at once) chokes the player: 4 s of coughing, then pushed back to the entry door. The bales relight-ready after 25 s. Never a death")],
 "foes":[foe("r5_t1","thrall",[2,0,8],behaviour="patrol",wake=None),foe("r5_t2","thrall",[-2,0,15],behaviour="patrol"),foe("r5_t3","thrall",[2,0,20],behaviour="patrol"),
   foe("r5_adept","cult_adept",[0,2.5,28],tier=2,ward="Kinetic",behaviour="sentry",wake="sight")],
 "notes":["Smoke blocks the foes' sight. Thralls also hunt noise (built stealth rules), so the stealth hold still matters inside smoke.","The adept wears a Hoarfrost ward (code Kinetic). The first Pyre hit cracks it with a clear sound. The first ward the player meets and the first they break.","The player can fight everything, sneak through smoke, or walk the ledge. One or two bales at a time is the comfortable amount."],
 "echo":{"appears":True,"after":"first cast, or 60 s","path":[[0,0,1],[-2,0,9],[3.2,2,10],[3.2,2,24]],"lights":"r5_s1","exit":"lights one bale and walks the ledge through his own smoke, then fades at the balcony"},
 "minutes":5})
R.append({"id":"pyre_r6","name":"The Sealed Store","at":[-6,-10,128],"size":{"w":14,"l":10,"h":14,"shape":"vertical shaft"},
 "ascii":["   side view, looking east            top y=12: bridge to the Keeper's door","   y=12  ==========[bridge]=====>","   y=10  [L6]","   y=8        [L5]          ||","   y=6   [L4]               || blast crack (only after the store burns)","   y=4        [L3]          ||","   y=2.4 [L2]               ||","   y=1.2      [L1]   [SEALED STORE] brass-banded doors, east wall","   y=0   ---[entry]------------------"],
 "objects":[obj("r6_store","fuel_store_sealed",[5.5,0,5],size=[3,3.5,2],onBurnt=["r6_blast","flag:pyre_store_burned","wake:keeper_cinder_warden"],
     note="Pyre on the doors for 3 s ignites it. 2 s warning hiss, then a blast that knocks the player down (no damage beyond a stagger) and opens the crack"),
   obj("r6_blast","ramp_crack",[5.5,0,5],to=[5.5,12,8],note="A rubble ramp up the east wall. Fast, about 20 s to the top"),
   obj("r6_ledges","ledge_climb",[-6,0,2],ledges=[[-5,1.2,2],[-2,2.4,3],[-5,4,4],[-2,6,5],[-5,8,6],[-3,10,7]],width=0.4,
     note="Narrow ledges up the west wall, each in mantle or jump reach. Two of them crumble 2 s after the player stands on them (L3, L5), so the climb is careful. A fall drops to the last solid ledge or the floor, never a death. About 2.5 minutes"),
   obj("r6_bridge","bridge",[-3,12,7],to=[0,12,10],width=2),
   obj("r6_plaque","plaque",[0,12,10],text="He came back for it later.",when="labyrinth.pyre.echo")],
 "foes":[],"virtueRoom":True,
 "echo":{"appears":True,"after":"on entry","path":[[0,0,1],[4,0,4]],"lights":None,"beat":"stands over the store, laughs (lab_pyre_echo), walks to the ledges and climbs. If the store is already burnt when he arrives, he stops at the crack and looks at it a long moment (lab_pyre_echo_burned)","sets":"labyrinth.pyre.echo when he fades at the bridge"},
 "minutes":4})
KEEP={"id":"pyre_keeper","name":"The furnace hall","at":[-6,2,144],"size":{"radius":16,"h":12},
 "ascii":["              N  exit gate (opens on win) -> tunnel up to the Crowns at dusk","          B1           B2","     B6     (Warden starts at centre)    B3      braziers on a ring of radius 12, every 60 degrees","          B5           B4","              S  entry bridge from pyre_r6, retry stone 'pyre_keeper_door'"],
 "boss":"keeper_cinder_warden","bossData":"data/bosses/keeper_cinder_warden.json",
 "objects":[obj(f"k_B{i+1}","brazier",[round(12*__import__('math').sin(__import__('math').radians(30+60*i)),2),0,round(16+12*__import__('math').cos(__import__('math').radians(30+60*i)),2)],state="lit",
   bladeHitsToPutOut=2,effect="heal_ward") for i in range(6)]+[
   obj("k_retry","reset_stone",[0,0,-1],id2="pyre_keeper_door"),obj("k_exit","door",[0,0,32],opensWhen="labyrinth.pyre.keeper"),
   obj("k_ceiling_vent","light_shaft",[0,12,16],note="The buried sky: a round vent over the centre shows a slow dark sky. Dusk light falls through it after the win")],
 "flow":["Intro card from text/bosses.json (THE CINDER WARDEN / Keeper of the Lamp Cellars / Every fire you light, it drinks.)","Phase 1: Hoarfrost ward (code Kinetic). Pyre breaks it","Phase 2: drink_fire: the ward comes back as Pyre (bladeOnlyWard). The Warden visibly drinks the player's casts. Blade or a clean parry opens it","Phase 3: brazier_relight relights one brazier every 20 s; cinder_rush","Every lit brazier heals the ward. Two blade hits put one out. A player who learned r4 starves it","Win: finisher on the stagger. Defeat line plays. Sets labyrinth.pyre.keeper; Soul Level 3; Pyre tier 1"],
 "earlyWake":"If pyre_store_burned: the Warden is already standing when the player crosses the bridge and the intro card plays at once (no slow rise). Nothing else changes",
 "foes":[],"budget":"Boss + 6 braziers' fire, inside the boss-arena budget (Performance doc)",
 "minutes":6}
total=sum(r["minutes"] for r in R)+KEEP["minutes"]
DATA={"draft":True,"schemaVersion":1,"scene":"lab_pyre_cellars","labyrinth":"pyre","builder":{"who":"The First King","source":"[Oriid via coordinator - 16:51 - 12/02/2026]","note":"His first labyrinth and the first step of his oath. Art: his mark, a hand holding a flame, is cut over the Unlit Stair lamp and the furnace hall door. The Fourth King built none; his failure plays out in these Cellars (Labyrinth stories v2)"},
 "about":"Block-out for the Pyre labyrinth's first pass: six Walk rooms, the Echo in each, and the Keeper arena. Positions are metres in each room's local frame (origin at the entry door centre, +z into the room); 'at' places the room in the scene. Every room has failure reset_room and a reset stone in its exit tunnel.",
 "player":{"assumes":"Teen/adult body with parkour (pacing doc). Mantle 1.2 m, jump apex about 1.6 m (reach about 3.9 m with arms), sprint gap 3 m. Tune to Constants.cs; TrialReach should prove every ledge in r5 and r6","enters":"Blade only. Gets Pyre in r1"},
 "corridor":CORR,"rooms":R,"keeper":KEEP,"minutesFirstRun":total,
 "flags":["power.pyre","labyrinth.pyre.walk (set on entering the Keeper bridge)","labyrinth.pyre.echo","labyrinth.pyre.keeper","labyrinth.pyre.cleared","pyre_store_burned"],
 "art":"Matches the art thread's interior concepts (Claude/art/tools/labyrinth_interiors.html): low brick vaults, lamp shelves, hanging dry roots, the sealed pitch store with brass bands, a round furnace hall ringed with iron braziers (R=16). Ember orange as the only warm light."}
for d in ["levels","/mnt/project-files/v9-plan/scripts/levels"]:
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/pyre_blockout.json","w"),indent=1,ensure_ascii=False)
print("rooms",len(R),"minutes",total)
