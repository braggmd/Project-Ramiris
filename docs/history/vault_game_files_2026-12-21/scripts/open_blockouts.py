# Block-outs for the three open-world labyrinths (Volt, Aqua, Thrum), first pass. Same object and foe format as pyre_blockout.py,
# but at open scale: each "room" is a site in one large pocket world, joined by open ground with a landmark in view, not tunnels.
# Frame per labyrinth: metres from the gate's arrival point, +x right, +y up, +z forward (toward the Keeper). Each site's objects use a local frame around its centre.
# Notes: Claude/story/Level_design_open_labyrinths_Volt_Aqua_Thrum_v1_OPTION.md. Rooms: Labyrinth interiors (Volt and Aqua; Thrum, Draw and Dawnlight), data/labyrinths/labyrinths.json.
import json, os
def o(id,kind,pos,**k): d={"id":id,"kind":kind,"pos":pos}; d.update(k); return d
def f(id,body,pos,tier=1,ward=None,behaviour="idle",wake=None):
    d={"id":id,"body":body,"tier":tier,"pos":pos,"behaviour":behaviour}
    if ward: d["ward"]=ward
    if wake: d["wake"]=wake
    return d
def site(id,name,centre,radius,ascii,objects,foes,echo,minutes,notes=(),virtue=False,walk=None):
    d={"id":id,"name":name,"centre":centre,"radius":radius,"ascii":ascii,"objects":objects,"foes":foes,"echo":echo,"minutes":minutes,"notes":list(notes)}
    if virtue: d["virtueRoom"]=True
    if walk: d["walkIn"]=walk
    return d
L={}
# ---------------- VOLT: Stormheart ----------------
L["volt"]={"scene":"lab_volt_stormheart","name":"Stormheart","world":{"size":[700,700],"sky":"a thunderhead that never moves, centred over the Keeper's ring","ground":"open highland, copper-root fields, dead pylons to the horizon","landmark":"the Keeper's ring of six pylons on a rise at z=520, always visible under the storm's eye"},
 "holds":"Pyre and Hoarfrost; gets Volt in s1. Aqua possibly.",
 "sites":[
 site("volt_r1","The Dead Pylon",[0,0,30],15,["   pylon P (20 m tall, dead) at centre","   door: a copper arch at +z 12, shut","   arrival ring of small pylons behind the player"],
   [o("v1_pylon","volt_source_pylon",[0,0,0],note="Touch: Volt jumps to the hands (power.volt). Cast at it to charge: the arch opens"),o("v1_arch","door_charge",[0,0,12],opensWhen="v1_pylon.charged")],[],
   {"after":"first cast or 60 s","beat":"the young Fifth King touches the pylon twice before casting, then walks on. Rhen's grandmother rides a small echo beside him"},3),
 site("volt_r2","Copper Roots",[0,0,110],35,["   root-wires (copper) run across a 70 m field","   far switch S on a stone at +z 30, beyond a crevasse 8 m wide","   the wire crosses the crevasse; the player cannot"],
   [o("v2_wire","conductor_line",[-30,0,-25],to=[0,0,30],note="Volt cast on any part of the wire runs to the switch in 1 s"),o("v2_switch","switch",[0,0,30],opens="v2_bridge"),
    o("v2_bridge","bridge_rising",[0,0,20],note="A copper bridge rises over the crevasse when the switch closes"),o("v2_break","conductor_gap",[-10,0,0],width=2,note="One break in the wire. The player bridges it by casting while standing in the gap (preview of r6), or with Hoarfrost ice which does not carry, so it fails: teaches metal carries, ice doesn't")],
   [f("v2_t1","thrall",[15,0,-5]),f("v2_t2","thrall",[-20,0,10])],{"after":"first cast or 60 s","beat":"he tests the wire twice at the break, then casts"},5,walk="80 m of open copper-root field from r1, the r2 switch-stone visible"),
 site("volt_r3","The Order Board",[60,4,200],20,["   five switches on a curved stone board, 3 m apart","   a plaque on a cairn 15 m to the left, half buried, shows the order"],
   [o("v3_board","switch_sequence",[0,0,0],count=5,order=[3,1,4,2,5],wrong="all five reset with a crack",note="Order is read from the plaque in the Fifth King's hand"),o("v3_plaque","plaque_readable",[-15,0,-4],text="Third, first, fourth, second, last. Test each twice.")],
   [],{"after":"on arrival","beat":"he walks to the plaque first and reads it. Diligence: read first"},4,virtue=True,walk="90 m diagonal up a low ridge; the board's five posts on the skyline"),
 site("volt_r4","Wet Floor",[20,0,290],25,["   a basin of shallow pools between stones","   thralls stand in the pools; the adept on a dry rock in the middle"],
   [o("v4_pools","water_pools",[0,0,0],count=5,radius=4,note="Volt into a pool shocks everyone standing in it, the player too. Hoarfrost freezes a pool (no longer carries) for 15 s")],
   [f("v4_t1","thrall",[-6,0,-4]),f("v4_t2","thrall",[5,0,-2]),f("v4_t3","thrall",[0,0,6]),f("v4_adept","cult_adept",[0,1,0],tier=2,ward="Aqua",behaviour="sentry",wake="sight")],
   {"after":"first cast or 60 s","beat":"he freezes his own pool before he shocks the others"},5,notes=["The adept's Aqua ward is answered by Volt: the third ward, broken by the new power."],walk="90 m down into a shallow bowl"),
 site("volt_r5","Storm Gallery",[0,10,380],30,["   a ridge walk 60 m long under the thunderhead's edge","   lightning strikes marked spots on a 4-beat (every 2 s)","   three switches along the ridge, each beside a strike spot"],
   [o("v5_strikes","lightning_beat",[0,0,0],beatSeconds=2,spots=8,note="A spot glows half a beat before a strike. A strike on a switch charges it"),
    o("v5_switches","switch",[0,0,0],count=3,note="Stand clear and let the strike charge each one, or cast Volt yourself. All three open the ridge gate")],
   [f("v5_sk1","skirler",[-5,6,-10],behaviour="flock"),f("v5_sk2","skirler",[0,6,-12],behaviour="flock"),f("v5_sk3","skirler",[5,6,-10],behaviour="flock")],
   {"after":"on arrival","beat":"he walks the ridge between strikes without hurrying"},5,walk="90 m up to the ridge"),
 site("volt_r6","The Long Circuit",[0,6,460],35,["   one circuit loops round a hill: 6 pylons, 3 breaks","   stand in each break and cast to hold it; leaving drops the chain"],
   [o("v6_circuit","circuit_hold",[0,0,0],pylons=6,breaks=3,holdSeconds=4,note="Each break must be held 4 s while the charge passes. The charge travels the loop; a break left early drops it back to the start. Hoarfrost cannot help (ice doesn't carry). Aqua, if held, makes a wet bridge that carries for 6 s")],
   [],{"after":"on arrival","beat":"at the last switch he tests it a third time; it fails; he walks away and leaves it broken. Plaque: the seal's weakest point","sets":"labyrinth.volt.echo"},6,walk="80 m; the Keeper's ring is right behind this hill"),
 ],
 "keeper":{"id":"volt_keeper","boss":"keeper_linesman","centre":[0,12,540],"radius":24,"ascii":["   six pylon-switches on a ring of radius 18 (every 60 deg)","   the Linesman starts at the centre; the storm's eye overhead"],
   "objects":[o("vk_switches","switch",[0,0,0],count=6,radius=18,effect="heal_ward",note="Every switch the Linesman holds heals its ward. It runs to re-close any the player breaks. Close all six in order while it is stunned to finish it")],
   "flow":["Phase 1 Aqua ward: Volt or Hoarfrost","Phase 2 returns against the breaking power","Phase 3 leans against the most-used power","Win: all six switches closed in order during a stun, then a finisher"],"minutes":7}}
# ---------------- AQUA: the Azure Shallows ----------------
L["aqua"]={"scene":"lab_aqua_shallows","name":"The Azure Shallows","world":{"size":[900,400],"sky":"green, low sun","ground":"an endless tidal flat, ankle-deep water, coral halls rising like ribs, warm pools","landmark":"the coral spire over the Drowned Mercy's lagoon at z=700, always on the horizon","tide":"a slow 4-minute tide: the flat floods knee-deep and drains. Never deep enough to drown"},
 "holds":"Pyre and Hoarfrost; gets Aqua in s1. Volt possibly.",
 "sites":[
 site("aqua_r1","The Tide Pool",[0,0,30],12,["   a round pool 8 m across, 3 m deep","   the wounded crab-thing at the bottom, glowing faintly"],
   [o("a1_crab","aqua_source_creature",[0,-3,0],note="Dive or reach: touching it grants Aqua (power.aqua). Heal it: it climbs out and the coral ahead parts")],[],
   {"after":"first cast or 60 s","beat":"the Second King heals a wounded rival here and walks on beside him"},3),
 site("aqua_r2","Rising Water",[0,0,140],40,["   two coral halls side by side, joined by a sluice","   hall A (left) flooded, hall B (right) dry; the exit is high in A","   the adept stands in B"],
   [o("a2_halls","water_level_pair",[0,0,0],note="Aqua pulls water from one hall into the other. Lower A to walk its floor and reach a lever; raise A to swim up to the high exit. Three steps: lower A, pull the lever (opens the high ledge), raise A, swim up")],
   [f("a2_adept","cult_adept",[15,0,5],tier=2,ward="Pyre",behaviour="sentry",wake="sight"),f("a2_t1","thrall",[12,0,-5])],
   {"after":"first cast or 60 s","beat":"the two kings work the water together"},6,notes=["The adept's Pyre ward is answered by Aqua."],walk="110 m of tidal flat; the halls' coral ribs on the horizon"),
 site("aqua_r3","The Wounded Door",[-40,0,230],10,["   a stone door with a cracked face, weeping light"],
   [o("a3_face","heal_target",[0,2,0],healSeconds=4,note="Heal it and it opens. Hitting it does nothing")],[],{"after":"on arrival","beat":"he lays a hand on it as he heals it"},2,walk="90 m along a coral reef wall"),
 site("aqua_r4","Sludge Channel",[0,0,330],35,["   a channel 60 m long choked with black sludge","   cleansed water carries the player along the channel as a current","   Binders hide in the sludge banks"],
   [o("a4_sludge","sludge_block",[0,0,0],segments=6,cleanseSeconds=3,note="Aqua cleanses one segment at a time. Each cleansed segment becomes current that carries the player 10 m")],
   [f("a4_b1","binder",[-4,0,-10],behaviour="ambush"),f("a4_b2","binder",[4,0,15],behaviour="ambush"),f("a4_t1","thrall",[0,0,25])],
   {"after":"first cast or 60 s","beat":"he cleanses only what he needs to pass"},6,notes=["Binders seize first and squeeze until struck hard (built). The Mender tie."],walk="100 m; smell of the sludge before it's in sight"),
 site("aqua_r5","The Wounded Hall",[0,0,440],25,["   a coral hall where the thralls the player wounded on the way in now lie","   the last door shows a count of the wounded"],
   [o("a5_count","door_count",[0,0,20],note="Opens with the count at zero. Each wounded thrall can be healed (it gets up and fights: corpse puppets) or finished. Healing then beating them counts the same; the door only asks that nobody is left wounded"),
    o("a5_rule","rule",[0,0,0],note="The hall spawns one wounded thrall per thrall the player left wounded in r2 and r4, minimum 2, maximum 5")],
   [f("a5_wounded","thrall",[0,0,0],behaviour="wounded",wake="healed")],{"after":"on arrival","beat":"he heals the rival's men too"},4,virtue=True,walk="90 m"),
 site("aqua_r6","Tide Gate",[0,0,560],30,["   a gap in a reef wall where the tide pours through","   hold it back with Aqua and cross 25 m; or freeze the wave with Hoarfrost"],
   [o("a6_wave","tide_push",[0,0,0],width=25,note="Aqua held pushes the water aside for as long as held (energy drains). Hoarfrost freezes the standing wave for 6 s into a wall to walk under. Both together: a frozen arch that lasts 20 s")],
   [],{"after":"on arrival","beat":"at the gate he stops and looks back at a wounded Rabbit Folk figure behind them, and walks out without healing it. Plaque: the Charter was ignored in his reign","sets":"labyrinth.aqua.echo"},5,walk="120 m"),
 ],
 "keeper":{"id":"aqua_keeper","boss":"keeper_drowned_mercy","centre":[0,0,700],"radius":35,"ascii":["   a lagoon 60 m across under the coral spire, waist-deep","   the Drowned Mercy rises in the middle; five sludge sores on its body"],
   "objects":[o("ak_sores","heal_target",[0,0,0],count=5,note="Healing a sore ignores the ward (healing is not an attack). Five cleansed: it sinks and rests (sets labyrinth.aqua.mercy_cleansed). Or fight it through the ward")],
   "flow":["Phase 1 Pyre ward: Aqua or Hoarfrost","Phase 2 against the breaking power","Phase 3 leans against the most-used power","Two wins: the cleanse or the fight. Both clear the labyrinth"],"minutes":7}}
# ---------------- THRUM: Ironroot ----------------
L["thrum"]={"scene":"lab_thrum_ironroot","name":"Ironroot","world":{"size":[600,600],"sky":"none: the horizon curves up on every side into more forest (a small inverted world; the far side hangs overhead)","ground":"a forest-cathedral of ringing iron-barked trees, mossy floor, light in shafts","landmark":"the great tree, a giant ringing tree at the world's centre (the Bellwright, a 5 m ringer, fights at its foot), visible overhead from anywhere"},
 "holds":"Pyre and Hoarfrost, often Volt and Aqua; gets Thrum in s1.",
 "sites":[
 site("thrum_r1","The Ringing Tree",[0,0,30],12,["   a tree split down the middle, the gate tree's twin","   touch: it rings one note; the path behind it is closed"],
   [o("t1_tree","thrum_source_tree",[0,0,0],note="Touch: it rings. Hum back (hold cast) to answer: Thrum enters the hands (power.thrum) and the trees ahead lean apart")],[],
   {"after":"first cast or 60 s","beat":"the young Sixth King answers the tree and bows to it"},3),
 site("thrum_r2","Sound Paths",[0,0,120],40,["   a ring of moving trees 70 m across","   a Thrum pulse shows hidden paths for 6 s as rings of light on the moss"],
   [o("t2_trees","moving_trees",[0,0,0],note="The trees shift every 20 s. A pulse shows the current open path for 6 s. Paths change, so the player pulses, walks, pulses again")],
   [f("t2_p1","thrall_pack",[20,0,10],behaviour="patrol"),f("t2_p2","thrall_pack",[-20,0,-10],behaviour="patrol")],{"after":"first cast or 60 s","beat":"he walks the path without pulsing; he has done this all his life"},5,walk="70 m under the canopy"),
 site("thrum_r3","The First Door",[0,0,220],12,["   a door of living wood with a bowl; it asks for an item","   the long way round: 250 m loop through the trees"],
   [o("t3_door","door_asks",[0,0,0],asks="item",note="Any item from the inventory. Given items come back at the end (Thrum r6 / Keeper). Refuse: the long loop (about 3 min, 2 Pack Hunters)"),o("t3_loop","path",[0,0,0],length=250)],
   [],{"after":"on arrival","beat":"he gives at once"},3,virtue=True,walk="80 m"),
 site("thrum_r4","The Hollow Wall",[30,0,300],20,["   a wall of roots with a hollow behind it","   the adept guards the clearing in front"],
   [o("t4_wall","hollow_wall",[0,0,10],reveal="thrum",open=["pyre","volt"],note="Thrum finds it (the wall hums). Pyre burns it open, Volt blasts it open")],
   [f("t4_adept","cult_adept",[0,0,4],tier=2,ward="Kinetic",behaviour="sentry",wake="sight"),f("t4_t1","thrall",[-5,0,0]),f("t4_t2","thrall",[5,0,0])],
   {"after":"first cast or 60 s","beat":"he finds the hollow by ear"},5,notes=["The adept's Hoarfrost ward is answered by Thrum or Pyre."],walk="90 m"),
 site("thrum_r5","The Second Door",[0,0,380],12,["   a door that asks for a power charge"],
   [o("t5_door","door_asks",[0,0,0],asks="power_charge",note="Cast one power into it: that power is weaker (half strength) until the labyrinth ends. Refuse: the long way (the canopy climb, 3 min)")],[],
   {"after":"on arrival","beat":"he gives his strongest"},2,virtue=True,walk="80 m"),
 site("thrum_r6","The Third Door",[0,0,450],12,["   a door that asks for health"],
   [o("t6_door","door_asks",[0,0,0],asks="health",amount="half of current",note="Give it and walk on hurt. The Keeper's door gives back half. Refuse: the longest way (5 min, a Pack Hunter pair)")],[],
   {"after":"on arrival","beat":"his gifts come back to him here and he looks at them a long time. Plaque, newer than the rest: 'He is old now.'","sets":"labyrinth.thrum.echo"},2,virtue=True,walk="70 m"),
 ],
 "keeper":{"id":"thrum_keeper","boss":"keeper_bellwright","centre":[0,0,540],"radius":30,"ascii":["   the great tree at the world's centre; the Bellwright, a 5 m ringer, at its foot","   three hanging bells on its lower branches set the rhythm"],
   "objects":[o("tk_bells","bell",[0,6,0],count=3,effect="rhythm_pattern",note="It rings a pattern. Answer each ring with Thrum on the beat: stagger, ward open to any power. Miss: the ring hits. Kaelin hums the next ring a beat early if present. Accessibility: bellwright_beat_ring"),
    o("tk_return","rule",[0,0,-20],note="The Keeper's door returns the given item, half the given health, and the given power charge")],
   "flow":["Phase 1 Hoarfrost ward: Thrum or Pyre","Phase 2 against the breaking power","Phase 3 leans against the most-used power","Win: three patterns answered in a row, then a finisher"],"minutes":7}}
out={}
for k,v in L.items():
    mins=sum(s["minutes"] for s in v["sites"])+v["keeper"]["minutes"]
    walk=len(v["sites"])*1  # about a minute of walking between sites
    v.update({"draft":True,"schemaVersion":1,"labyrinth":k,"minutesFirstRun":mins+walk,
      "about":"Open-scale block-out: sites in one pocket world, joined by open ground with the next site or the Keeper's landmark in view. Sites are placed in metres from the gate arrival (centre); each site's objects are local to its centre. Each site has a reset stone at its edge; failure resets the site, never the labyrinth.",
      "flags":[f"power.{k}",f"labyrinth.{k}.walk",f"labyrinth.{k}.echo",f"labyrinth.{k}.keeper",f"labyrinth.{k}.cleared"]})
    for d in ["levels","/mnt/project-files/v9-plan/scripts/levels"]:
        os.makedirs(d,exist_ok=True); json.dump(v,open(f"{d}/{k}_blockout.json","w"),indent=1,ensure_ascii=False)
    print(k,len(v["sites"]),"sites",mins+walk,"min")
