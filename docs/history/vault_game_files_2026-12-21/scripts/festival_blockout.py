# Block-out for the Festival and the child escape (sc_p_01 to sc_p_07): the pieces the vertical slice spec lists as gaps.
# The Ring plaza, the Dais, the grates, the crowd, the speech cutscene and the child body are built; this places the new beats on top.
# Frame: metres from the Ring's centre (the Lumen pillar) on the plaza floor, +x west (toward the Citadel on its hill), +z north. Fit to the built plaza.
# Design note: Claude/story/Level_design_Festival_and_escape_v1_OPTION.md. Timings: First_hour_and_onboarding_pacing_v1_OPTION.md.
import json, os
def b(id,clock,scene,where,pieces,teaches,status,**k):
    d={"id":id,"clock":clock,"scene":scene,"where":where,"pieces":pieces,"teaches":teaches,"status":status}; d.update(k); return d
BEATS=[
 b("origin_family","0:00","sc_p_01","A family flat interior off the west spoke street, about 60 m from the pillar (instanced room 8 x 6 m, one door)",
   [{"kind":"room","size":[8,6,3],"note":"Kitchen and front door. One goal: the door. Parent talk pro_origin_family plays at the door"},
    {"kind":"prompt","verb":"move","rule":"ShowOnce after 5 s of no stick input"}],"Moving and looking","Missing",
   alt="The orphan (shelter yard, Warrenrow) and escaped (hiding room, Dustveil) origins are the same shape: one small space, one door, one talk"),
 b("ring_entry","0:02","sc_p_02","West spoke street into the plaza (from x=60 to x=30)",
   [{"kind":"crowd_lane","note":"Crowd parts for running children. A friend NPC at x=40 shouts 'Race you to the lamps!' and runs toward the halo stair"}],"Sprinting","Partial (crowd built)"),
 b("lamp_tender","0:03","sc_p_02","Foot of the halo stair, north-east of the pillar (x=20, z=25)",
   [{"kind":"npc","id":"lamp_tender","talk":"pro_ring_lamp"},{"kind":"wick","note":"A held-out wick; the use picture shows on it once. Lighting it is the first fire the player makes"}],"Using things","Missing (check: is there a lamp-tender NPC?)"),
 b("stall_tag","0:04","sc_p_02","The stall rows south of the pillar (x=-10..15, z=-15..-30)",
   [{"kind":"stall_roofs","count":6,"height":1.1,"spacing":2.5,"note":"Canvas stall roofs at child-ledge height (1.2 m or less), 2.5 m apart. Three NPC children play tag across them; one is already on a roof"},
    {"kind":"rule","note":"Stall roofs are also the alley escape route later, so the player has walked it"}],"Climbing to 1.2 m","Missing"),
 b("bell_game","0:06","sc_p_02","Bell post by the stall rows (x=12, z=-12)",
   [{"kind":"bell","height":2.2,"note":"A hanging bell on a post. Pebbles in a bowl at 6 m. A hit rings it and a stall-keeper gives a sweet"},
    {"kind":"guard","note":"A King's Guard at x=18 turns to look at the ring. The friendly form of the noise lesson"},
    {"kind":"throwable","id":"pebble","note":"The child's rock throw (built stealth noise: rock hit)"}],"Throwing a rock","Missing"),
 b("crawl_gap","0:08","sc_p_03","Under the Dais front edge (x=0, z=12)",
   [{"kind":"crawl_space","size":[3,0.8,2],"note":"Starts the speech cutscene on entry. The stealth-hold picture shows if the child moves during it"}],"Keeping still","Built (check that the gap matches the cutscene camera)"),
 b("cascade_run","0:14","sc_p_04","Plaza west half, toward the Citadel hill (x=0..40)",
   [{"kind":"grates","note":"Built grates. One Thrall turns toward the running crowd at x=20 before it ever notices the child"}],"Sprint noise draws Thralls","Built (check the first Thrall's scripted turn)"),
 b("hooded_alley","0:16","sc_p_05","Stall alley at x=30..40, z=-20 (between the stall backs and a wall)",
   [{"kind":"crawl_space","size":[2,0.8,1.5],"note":"Under a cart. Trigger at x=32: the hooded child's hand pulls the player in (pro_hooded). A Thrall walks past at 0.5 m on a fixed path. Face never shown"}],"The stealth hold","Missing (check)"),
 b("lamp_row","0:18","escape","West spoke street, x=40..90 (the lamp row)",
   [{"kind":"tether_line","count":10,"side":"south","note":"Lamps go out one by one down the south side as the player enters. A shadow path (south) runs beside a lit path (north)"},
    {"kind":"foes","list":[{"body":"thrall","count":2,"path":"lit side"}]}],"Darkness hides you","Missing"),
 b("bell_alley","0:19","escape","A narrow alley off the lamp row (x=95, z=-5..-30), 2 m wide",
   [{"kind":"bell","pos":[103,-3],"note":"The same bell kind as the game, in a side niche on the lamp row 8 m past the alley mouth, off the player's line. Ringing it walks the Thrall out of the alley and away from the route. The grab corner stays the alley's pressure (Claude ruling 12/02: one lesson per beat, so the lure teaches a lure)"},
    {"kind":"foes","list":[{"body":"thrall","count":1,"pos":"blocking the alley mouth, facing in"}]}],"Throwing to move a Thrall","Missing"),
 b("grab_corner","0:21","escape","Blind corner at the alley's end (x=95, z=-30)",
   [{"kind":"scripted_grab","note":"One Warden reaches from behind a corner the camera cannot see round. It's a capture, not a strike (Pack Law, no child: coordinator ruling 12/04): it seizes the child by the collar and lifts them to carry off, and deals no damage. The escape needle shows once, and the child twists free. Always allows the second check (built grab assist)"}],"Escaping a grab","Partial (grab built; the scripted corner is missing)"),
 b("the_spare","0:23","sc_p_06","A collapsed stall on the cross street (x=120, z=-30)",
   [{"kind":"npc","id":"cult_runner","talk":"pro_spare","note":"Pinned under a stall frame"},
    {"kind":"interact","verbs":["lift (hold, 2 s, the stall frame)","take (the satchel)","walk past"],"note":"Done with the hands. No wheel, no timer. Heart major.01"}],"Choices are actions","Partial (--festival-spare branch built; the hand interactions are missing)"),
 b("spine_street","0:24","escape","The street up to the Citadel approach (x=130..220)",
   [{"kind":"mix","note":"One Handler, two Thralls, one hide spot (a rain barrel), one shadow path, one bell. Every tool works and none is required"},
    {"kind":"foes","list":[{"body":"handler","count":1},{"body":"thrall","count":2}]}],"Mixing it all","Partial"),
 b("citadel_stair","0:26","sc_p_07","Foot of the Citadel Spine stair (x=225, z=-75; the Citadel sits about 230 m west of the Ring, on the raised hill over the plaza)",
   [{"kind":"pickup","id":"corpse_blade","note":"Built. The attack picture shows on it"},
    {"kind":"foes","list":[{"body":"thrall_pack","count":1,"note":"Rears, flashes, lunges. The parry picture shows on the first rear. Four hits"}]},
    {"kind":"cutscene","id":"cs_p_citadel_stair","talk":"pro_stair"}],"The first fight and the parry","Partial (blade, Pack Hunter, bite built; cutscene data only)"),
]
DATA={"draft":True,"schemaVersion":1,"scene":"lumen_ring_festival",
 "about":"Beat-by-beat block-out for the Festival and the child escape, placed on the built Ring. Metres from the Lumen pillar (+x west toward the Citadel on its hill, +z north). Positions are a first fit: the game thread moves them to match the built plaza and keeps the order and distances.",
 "frame":"Origin at the Lumen pillar, plaza floor. The escape route runs west along the west spoke street and cross streets to the Citadel Spine, about 230 m.",
 "childBody":"Built: x0.7 speed, x0.75 jump (about 1.3 m apex), 1.2 m ledge reach, no parkour (Stealth numbers doc)",
 "foeBudget":"Never more than 4 Cult foes in view during the escape, under the crowd budget (Performance doc)",
 "beats":BEATS,"minutes":30}
for d in ["levels","/mnt/project-files/v9-plan/scripts/levels"]:
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/festival_blockout.json","w"),indent=1,ensure_ascii=False)
print("beats",len(BEATS))
