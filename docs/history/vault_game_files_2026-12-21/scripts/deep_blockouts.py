# Block-outs for the two First King labyrinths: Draw (the Deep Warren, under the Rabbit Folk's Frostshatter Peaks) and Dawnlight (the Sunstone Waste and the tomb).
# Design note: Claude/story/Level_design_Draw_and_Dawnlight_v1_OPTION.md. Rooms and story: Claude/story/Labyrinth_interiors_Thrum_Draw_Dawnlight_v1_OPTION.md, Labyrinth_stories_v2_OPTION.md.
# Virtue answers applied: each labyrinth has two sides [Oriid Direct - 16:38 - 12/02/2026]: the King's Trial is the virtue side (labyrinth.<id>.trial) and the
# Awakening requirement is the anti-virtue side (labyrinth.<id>.own_step, the systems thread's seed id). With the power already carried both open in one visit.
# Draw's pair is Pride/Humility, the First King's own [Oriid via card - 16:25 - 12/02/2026]. Dawnlight's is Wrath/Patience (canon). Field Grammar pages follow ascension.json.
# Units: metres. Closed rooms use the Pyre/Hoarfrost frame (origin at the entry door centre, +z forward); open sites use centre and radius like the Volt/Aqua/Thrum block-outs.
import json, os
def obj(id,kind,pos,**k): d={"id":id,"kind":kind,"pos":pos}; d.update(k); return d
def foe(id,body,pos,tier=1,ward=None,behaviour="idle",wake=None):
    d={"id":id,"body":body,"tier":tier,"pos":pos,"behaviour":behaviour}
    if ward: d["ward"]=ward
    if wake: d["wake"]=wake
    return d
OUT=["levels","/mnt/project-files/v9-plan/scripts/levels"]
# =================================================================== DRAW ===================================================================
R=[]
R.append({"id":"draw_gate","name":"The burrow mouth","at":[0,0,0],"size":{"w":6,"l":10,"h":3},
 "objects":[obj("dg_mouth","door_labyrinth",[0,0,0],opensWhen="at:draw_gate (any Rabbit Folk route: welcome, escort, watched, sentenced, sneak, smuggler or force; Rabbit_Folk_access_v1)",note="A round burrow door the Warrenkin guard. The route in is decided outside (ws.rf.draw_route)"),
   obj("dg_guide","npc",[1.5,0,6],who="Listener guide",note="On the warren, escort and sentenced routes she walks in with the player. On sneak, smuggler or force routes nobody does, and room 3 and room 5 play without her (see each room)")],
 "foes":[],"minutes":1})
R.append({"id":"draw_r1","name":"The Fall","at":[0,0,10],"size":{"w":8,"l":8,"h":"a shaft 40 deep"},
 "objects":[obj("r1_floor","floor_gives",[0,0,4],size=[6,0.3,6],note="Gives way 2 s after the player stands on it. Never a death"),
   obj("r1_shaft","gravity_shaft",[0,-40,4],note="Gravity bends mid-fall toward the east wall. Pulling toward the glowing seam on the east wall (hold cast) lands the player soft on it: power.draw. Missing it lands them in deep moss at the bottom and the seam glows brighter for the retry"),
   obj("r1_seam","draw_source_seam",[4,-20,4])],"foes":[],"minutes":3})
R.append({"id":"draw_r2","name":"The Crawl","at":[4,-20,18],"size":{"w":1.2,"l":30,"h":0.9},
 "objects":[obj("r2_tunnel","crawl_tunnel",[0,0,0],to=[0,0,30],note="Crouch-crawl only, no casting (casting bumps the head and stops the player for 1 s). Warm, close, safe. Humility in the body"),
   obj("r2_marks","wall_marks",[0,0.5,15],note="Small hand marks at crawl height: the first Warren Corps came this way on their knees")],"foes":[],"minutes":2})
R.append({"id":"draw_r3","name":"Asking","at":[4,-20,50],"size":{"w":14,"l":12,"h":4},
 "objects":[obj("r3_fork","fork",[0,0,8],ways={"left":"loops back to the room's entry after 90 s of tunnel","right":"the way on"}),
   obj("r3_guide","npc",[0,0,6],who="Listener (seated)",talk="draw_ask",note="Ask the way (interact): she points right. Ignore her: the left loop. Without a guide (back-way routes), a seated statue of a Listener points right and nothing says so")],
 "foes":[],"minutes":2})
R.append({"id":"draw_r4","name":"The Bent Hall","at":[4,-20,64],"size":{"w":12,"l":12,"h":12,"shape":"a cube; each face is a floor in turn"},
 "objects":[obj("r4_faces","gravity_faces",[0,6,6],order=["floor","east","ceiling","west","exit floor"],note="Draw pulls the player to the face they aim at. The exit is on the far face once it is down"),
   obj("r4_stones","loose_stones",[0,0,6],count=6)],
 "foes":[foe("r4_hunter_1","thrall_pack",[-3,0,8],wake="on_sight"),foe("r4_hunter_2","thrall_pack",[3,0,8],wake="on_sight"),
   foe("r4_warden","thrall_warden",[0,0,10],tier=2,ward="Resonant",behaviour="guard",wake="on_sight")],
 "notes":["The Shepherd's hunters followed the player in. The only fight in the Warren's Walk. The Warden's fixed Thrum ward (code Resonant): Draw answers it","A Listener never fights: on routes with a guide she takes cover and calls where the hunters are"],"minutes":5})
R.append({"id":"draw_r5","name":"The Dark","at":[4,-8,78],"size":{"w":3,"l":60,"h":3,"shape":"a winding tunnel with three side drops"},
 "objects":[obj("r5_dark","rule",[0,0,0],note="No light: casts light nothing here. A Listener walks ahead; her footfalls are spatial sound. Following them is always enough. Thrum, if held, shows the path as rings"),
   obj("r5_drops","side_drop",[0,0,20],also=[[0,0,35],[0,0,50]],note="Each drop is 3 m into soft spoil and a ladder back up. Never a death"),
   obj("r5_noguide","rule",[0,0,0],note="Without a guide (back-way routes): water drips mark the safe path in sound instead. Slower, never impossible")],"foes":[],"minutes":4})
R.append({"id":"draw_r6","name":"The Weight","at":[4,-8,140],"size":{"w":16,"l":16,"h":14},
 "objects":[obj("r6_small","liftable_stones",[0,0,6],count=8,note="Draw lifts these alone to build a stair halfway up"),
   obj("r6_big","great_stone",[0,0,10],size=[3,3,3],needs="two pullers",note="The top step. The player and the Listener pull it together (both hold cast on it). In co-op the second player counts. Without a guide, the room's echo of a Listener (a pale figure) pulls with the player: you were never doing it alone"),
   obj("r6_exit","door",[0,12,14])],"foes":[],"minutes":4})
DRAW_KEEP={"id":"draw_keeper","name":"The listening chamber","at":[4,4,160],"size":{"radius":10,"h":6},
 "boss":"keeper_last_listener","bossData":"data/bosses/keeper_last_listener.json","fight":False,
 "objects":[obj("k_seat","npc_seat",[0,0,6],who="The Last Listener",talk="draw_keeper_story",note="Sit and listen to her story to the end. It can be read at the player's pace or summarised; skipping is not allowed, the summary counts"),
   obj("k_echo","echo_scene",[0,0,9],note="draw_echo: the First King kneels to the first hundred he changed, the Warren Corps, and asks their forgiveness. The Listener names it"),
   obj("k_page","grammar_page",[-6,0,4],flag="campaign.grammar.8",note="Field Grammar page .8 (ascension.json: Draw labyrinth), on the Corps' roll board")],
 "rewards":["power.draw tier 1","item.warren_charter_half_2","labyrinth.draw.keeper"],"minutes":6}
DRAW_SIDES={
 "trial":{"id":"draw_trial","side":"virtue: Humility","flag":"labyrinth.draw.trial","grammar":"campaign.grammar.6","opens":"After the Keeper, any act from 3 on; on a run that carried Draw, from the first visit",
   "where":"The Walk again (draw_r2 to draw_r6) with no light at all",
   "rule":"Follow the Listener the whole way, by sound. Lantern finish: never leave her footfalls. Iron finish: walk it alone with Thrum to see, under 8 minutes",
   "beast":{"id":"trial_warden_king","body":"thrall_warden","tier":3,"ward":"adapting (reformMax 3)","where":"draw_r6","note":"The strung Warden-king the Shepherd sent down after the player. Fought in the dark: the Listener calls its moves"},
   "pass":"kt_draw_passed plays; sets labyrinth.draw.trial and campaign.grammar.6"},
 "awakening":{"id":"draw_pride","side":"anti-virtue: Pride, the First King's own (Oriid card 16:25)","flag":"labyrinth.draw.own_step","opens":"With labyrinth.draw.keeper; on a run that carried Draw, from the first visit",
   "where":"The Throne Well, below the listening chamber: a round shaft 12 m across and 60 deep. At the top, the First King's empty throne, carved for a man who meant to be the last King",
   "rule":"Draw can pull the player straight up to the throne in one pull. Sitting on it plays the First King's own failure (his Echo, alone, writing that he is the last King anyone will need) and drops the player back to the well floor. The step is to pull the throne down instead: Draw on its base for 6 s while it resists, until it falls into the well and breaks into a stair of stones the player climbs out by",
   "objects":[obj("p_throne","throne",[0,60,0],note="Sit: fail and replay. Pull down: the step"),obj("p_stair","rubble_stair",[0,0,0],to=[0,60,6],note="Forms from the broken throne")],
   "beast":None,"pass":"sets labyrinth.draw.own_step; a line from the Last Listener: 'He tried for seven hundred years to do that. Thank you.'"}}
DRAW={"draft":True,"schemaVersion":1,"scene":"lab_draw_deepwarren","labyrinth":"draw","order":"hidden, optional, never lost (Oriid 12/02)",
 "about":"Block-out for Draw, the Deep Warren under the Frostshatter Peaks: the burrow mouth, six Walk rooms, the listening chamber (the Last Listener is not a fight), and both sides: the King's Trial (Humility) and the Awakening side (Pride, the First King's own). Metres; closed rooms with the Pyre frame.",
 "player":{"assumes":"Act 3 or later, with Pyre and Hoarfrost at least. Gets Draw in draw_r1","noLight":"Draw is the one labyrinth where the player's own powers do not light the way"},
 "corridor":{"width":2,"height":2.2,"length":8,"note":"Low root-lined tunnels; reset stones are Listener cairns"},
 "rooms":R,"keeper":DRAW_KEEP,"sides":DRAW_SIDES,"minutesFirstRun":sum(r["minutes"] for r in R)+DRAW_KEEP["minutes"],
 "flags":["power.draw","labyrinth.draw.walk","labyrinth.draw.echo","labyrinth.draw.keeper","labyrinth.draw.cleared","labyrinth.draw.trial","labyrinth.draw.own_step","campaign.grammar.6","campaign.grammar.8"],
 "art":"Warm dark, roots, pale Listener cairns, no sky. The Throne Well is the one cold white space: the First King's stone."}
# ================================================================= DAWNLIGHT =================================================================
S=[]
def site(id,name,centre,radius,objects,foes,minutes,echo=None,notes=None):
    d={"id":id,"name":name,"centre":centre,"radius":radius,"objects":objects,"foes":foes,"minutes":minutes}
    if echo: d["echo"]=echo
    if notes: d["notes"]=notes
    S.append(d)
site("dawn_gate","The temple floor",[0,0,0],8,[obj("d0_floor","door_labyrinth",[0,0,0],opensWhen="sc_5_01 (Act 5); on a run that carried Dawnlight, from Act 1",note="The NW temple floor opens into steps down to the Sunstone Waste")],[],1)
site("dawn_r1","The Long Light",[0,0,120],40,[obj("d1_band","light_band",[0,0,0],width=12,cycleSeconds=90,note="A band of slow sunlight crosses the site east to west every 90 s. Outside it the player is pushed back toward the gate (a soft wind of dark, never damage)")],
 [foe("d1_c1","cultist",[10,0,10],wake="on_sight"),foe("d1_c2","cultist",[-10,0,12],wake="on_sight")],4,notes=["Cult who followed the player; they suffer the dark push too"])
site("dawn_r2","The Waiting Room",[0,-4,260],14,[obj("d2_door","door_wait",[0,0,12],opensWhen="player still in the light for one full cycle (90 s)",note="Any move resets the count. A sand-glass on the door shows it. The shadow does not speak here yet")],[],3)
site("dawn_r3","The Open Hand",[0,-4,380],16,[obj("d3_lamp","dawnlight_source",[0,1.5,10],note="The First King's echo holds Dawnlight in his open palm. Take it: power.dawnlight. If saiya.rite_done (a5_tomb_rite 'finish'), it comes in full form (dawn.full)"),
   obj("d3_saiya","npc_mark",[2,0,8],note="If Saiya is with the player, a5_tomb_rite plays here"),
   obj("d3_offer","light_offering",[0,1.5,10],needs="heart.evil_run (the dark path)",note="[Oriid Direct - 16:45 - 12/02/2026] On the dark path a second prompt opens: offer the light up. Dawnlight is given as a sacrifice, the way Cassius gave the world's strongest, and its lack is the Shadow: power.shadow (sets dawn.sacrificed). The Unknown notices the offering and looks through the empty place. Otherwise the prompt never shows. No lamps (Oriid 17:03)")],[],3,echo={"beat":"the First King in his last days, holding the light out in his open hand without looking up"})
site("dawn_r4","Making Light",[60,-4,470],30,[obj("d4_gaps","dark_gaps",[0,0,0],count=4,note="Four stretches of full dark between light pools. Dawnlight makes a 4 m pool for 8 s; chain them across")],
 [foe("d4_w","thrall_warden",[0,0,15],tier=2,ward="Thermal",wake="on_sight")],4)
site("dawn_r5","Every Power",[0,-4,600],50,[obj("d5_rooms","power_rooms",[0,0,0],note="One short puzzle per power the player holds, done in the light, each a callback to its labyrinth: burn a root door, bridge a crack, close a circuit, raise a spring, ring a bell, pull a pillar. A power not held is a closed door, never a block")],
 [foe("d5_mix","cultist",[0,0,30],tier=2,ward="per room",wake="on_sight")],8)
site("dawn_r6","The Last Step",[0,-8,720],10,[obj("d6_edge","light_edge",[0,0,8],note="The light stops at the Keeper's door and waits, a full cycle. Walking in early: the door is dark and won't open. The player waits with it"),
   obj("d6_page","grammar_page",[-4,0,4],flag="campaign.grammar.9",note="Field Grammar page .9 (ascension.json: the First King's tomb, before Dawnlight's Keeper), under the step where he waited")],[],3)
DAWN_KEEP={"id":"dawn_keeper","name":"The tomb hall","at":[0,-8,740],"size":{"radius":18,"h":14},
 "boss":"keeper_kings_shadow","bossData":"data/bosses/keeper_kings_shadow.json",
 "objects":[obj("k_light","light_cycle",[0,12,0],cycleSeconds=60,note="A shaft of sun crosses the hall every 60 s (arena piece light_cycle: breaks count in light). The shadow is strongest in the dark and urges the player to fight there"),
   obj("k_echo","echo_scene",[0,0,14],note="dawn_echo: the First King at a writing desk, waiting. He stays for the whole fight and finishes one line of the seal at the win"),
   obj("k_gate","moon_gate_mark",[0,0,18],note="The win opens the moon gate's ground side (sc_5_04)")],
 "rewards":["power.dawnlight full","labyrinth.dawnlight.keeper","the moon gate open"],"minutes":7}
DAWN_SIDES={
 "trial":{"id":"dawn_trial","side":"virtue: Patience","flag":"labyrinth.dawnlight.trial","grammar":"campaign.grammar.5","opens":"After the King's shadow falls, before the moon gate; on a run that carried Dawnlight, from the first visit",
   "where":"The Waste at night: the slow sun has set and will not rise",
   "sockets":[{"power":p,"site":s,"puzzle":z} for p,s,z in [("pyre","dawn_r1","burn a buried lamp"),("hoarfrost","dawn_r2","bridge a sinkhole"),("volt","dawn_r4","close a dead circuit"),("aqua","dawn_r4","raise a dry spring"),("thrum","dawn_r5","find a buried bell by sound"),("draw","dawn_r5","pull a fallen pillar upright"),("dawnlight","dawn_r6","hold a pool of light until the door reads it")]],
   "rule":"Outside light the player makes, the dark pushes them back to the last lit socket. Lantern finish: never let your own light go out. Iron finish: all seven under 20 minutes",
   "beast":{"id":"keeper_kings_shadow","tier":3,"ward":"full adapting","note":"Returns, strongest in the dark; fight only inside light you made"},
   "pass":"kt_dawnlight_passed: the Echo lies down to sleep; sets labyrinth.dawnlight.trial and campaign.grammar.5"},
 "awakening":{"id":"dawn_wrath","side":"anti-virtue: Wrath","flag":"labyrinth.dawnlight.own_step","opens":"With labyrinth.dawnlight.keeper; on a run that carried Dawnlight, from the first visit",
   "where":"The Unanswered Hall, behind the tomb: a bare hall with the Echo of the First King asleep at its centre",
   "rule":"The King's Shadow (Cassius as he was) comes in and strikes the sleeping Echo again and again, taunting the player. Striking the Shadow first fails the step (it laughs and the hall resets). The step is to stand between them and only parry, a full 60 s cycle, until the light comes round. Then he can be struck, and he goes",
   "objects":[obj("w_echo","echo_sleeping",[0,0,10]),obj("w_shadow","npc_hostile",[0,0,16],who="The King's Shadow",note="Uses the Keeper's moves at half damage; never attacks the player first")],
   "pass":"sets labyrinth.dawnlight.own_step; the Echo, still asleep, says one word: 'Thank you.'"}}
DAWN={"draft":True,"schemaVersion":1,"scene":"lab_dawn_tomb","labyrinth":"dawnlight","order":"seventh, Act 5 (or early on a run that carried it)",
 "name":"The Sunstone Waste and the First King's tomb","world":{"shape":"Open desert of sand and stone, about 1.6 km across, under a slow sun (one crossing an hour on the first pass; the Walk's sites use their own 60 to 90 s light cycles)","tomb":"At the centre, sunk 8 m","holds":"Six light stations along the sun's path to the tomb"},
 "about":"Block-out for Dawnlight: the temple floor, six Walk sites across the Waste, the tomb hall and the King's Shadow, and both sides: the King's Trial (Patience, seven sockets at night) and the Awakening side (Wrath: the Unanswered Hall). Sites use centre and radius like the open block-outs.",
 "player":{"assumes":"Act 5 with six powers; gets Dawnlight at dawn_r3"},
 "shadowPath":{"source":"[Oriid Direct - 16:45 - 12/02/2026]","rule":"A player on the dark path (heart.evil_run) can turn Dawnlight into darkness by offering it up as a sacrifice in the Open Hand room. The lack of light is the Shadow, and the Unknown's attention fills it (DRAFT, fits Oriid 17:03: sacrifice is what draws the Celestial). Otherwise it stays Dawnlight",
   "power":"power.shadow replaces power.dawnlight for the rest of the run; dawn.sacrificed is set. Systems thread owns its casts (DRAFT: the four Dawnlight casts inverted: Flash Step becomes a step through dark, light pools become pools of dark that hide the player, the ward answer is the same slot)",
   "walk":"Sites 4 to 6 still play: the dark gaps become safe and the light bands push the player instead. The Waiting Room's door opens after one cycle standing in the dark",
   "keeper":"The King's Shadow greets the player as kin: it is the First King's own wrath, the part of him he could not carry up (DRAFT). The lamp-bearer reading is dropped [Oriid via coordinator - 17:03 - 12/02/2026]",
   "trial":"The Patience trial still needs the seven sockets; the seventh is filled with held darkness. The Unanswered Hall plays the same",
   "moonGate":"Opens to darkness as well as to light: the seal answers either one",
   "endings":"Only the evil-run places answer a Shadow wielder (iron ring, tether line, black seam). Ascension needs Dawnlight; a Shadow wielder who walks the black seam (Redemption) gets Dawnlight back for one breath before every power goes out",
   "saiya":"If Saiya is present she leaves when the light is offered up (a5_tomb_rite's 'take' path reads the same)"},
 "sites":S,"keeper":DAWN_KEEP,"sides":DAWN_SIDES,"minutesFirstRun":sum(s["minutes"] for s in S)+DAWN_KEEP["minutes"],
 "flags":["power.dawnlight","dawn.full","power.shadow","dawn.sacrificed","labyrinth.dawnlight.walk","labyrinth.dawnlight.echo","labyrinth.dawnlight.keeper","labyrinth.dawnlight.cleared","labyrinth.dawnlight.trial","labyrinth.dawnlight.own_step","campaign.grammar.5","campaign.grammar.9"],
 "art":"White stone and pale sand under a low gold sun; the tomb hall's single shaft of light. At night the Waste is the darkest place in the game."}
for d in OUT:
    os.makedirs(d,exist_ok=True)
    json.dump(DRAW,open(d+"/draw_blockout.json","w"),indent=1,ensure_ascii=False)
    json.dump(DAWN,open(d+"/dawnlight_blockout.json","w"),indent=1,ensure_ascii=False)
print("draw minutes",DRAW["minutesFirstRun"],"dawnlight minutes",DAWN["minutesFirstRun"])
