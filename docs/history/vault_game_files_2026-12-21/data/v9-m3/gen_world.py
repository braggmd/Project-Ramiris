# Usage: python3 gen_world.py <out_dir> <vault Claude dir>. Rebuilds the DRAFT world data (rosters, spawns, NPC life, calendar).
import json, os, re, sys
OUT, VAULT = sys.argv[1], sys.argv[2]
def w(path, obj):
    p=os.path.join(OUT,path); os.makedirs(os.path.dirname(p),exist_ok=True)
    with open(p,'w') as f: json.dump(obj,f,indent=2,ensure_ascii=False); f.write('\n')
def H(src): return {"schemaVersion":1,"status":"DRAFT","source":src}
DAY=["dawn","day","dusk","night"]

# ---------- enemy defs used ----------
# built EnemyDefs ids: thrall, thrall_warden, thrall_pack, thrall_hulk, handler, cultist, beast; patch 0020: skirler, binder
NEW = {  # proposed defs: body = built def to borrow until art and AI exist
 "cult_adept": {"body":"cultist","tier":2,"note":"Cult caster with one fixed ward (Oriid: wards on adepts and priests)"},
 "thunderhoof_bison": {"body":"beast","tier":1,"note":"Endless Reach herd beast; charges, drawn to storms"},
 "thunderbird": {"body":"skirler","tier":1,"note":"Reach flyer; strikes tall wet things in storms"},
 "reef_warden": {"body":"beast","tier":2,"note":"Azure Shallows guardian; fixed Aqua ward"},
 "stormcaller": {"body":"cultist","tier":1,"note":"Sea pirate; weapons and tools, no power"},
 "drowned_legionnaire": {"body":"thrall","tier":2,"note":"Azure deeps; fixed Kinetic ward"},
 "veil_stalker": {"body":"thrall_pack","tier":1,"note":"Verdant Veil ambusher; moves with Veil Storms"},
 "rime_wolf": {"body":"thrall_pack","tier":1,"note":"Ice range and Peaks pack beast"},
 "edge_wraith": {"body":"thrall_hulk","tier":2,"note":"Rotting edge only; hardest fixed foe"},
 "wasp_swarm": {"body":"skirler","tier":1,"note":"Beast variant, Acts 2 and 3"},
 "stoat_pack": {"body":"thrall_pack","tier":1,"note":"Beast variant, Acts 2 and 3"},
 "infected": {"body":"thrall","tier":1,"note":"Act 4 Unknown Pressure; spreads with a tell"},
}
# ward answer table (draft): ward -> powers that break it. Runtime still filters with EnemyWard.Answerable.
ANSWERS={"Kinetic":["Thermal","Resonant"],"Aqua":["Kinetic","Electrostatic"],"Thermal":["Aqua","Kinetic"],"Luminous":["Gravitational","Thermal"]}
w("data/enemies/answers.json",{**H("Claude/systems/Power_ideas_from_Hogwarts_Legacy_v1_OPTION.md"),
  "notes":"Draft answer table, ward kind -> powers that break it. The built EnemyWard.Answers table wins if it differs. Blade wear and a clean parry break any ward.",
  "answers":ANSWERS})
w("data/enemies/defs_proposed.json",{**H("Claude/systems/Regions_and_open_world_v1_OPTION.md + Cult_enemy_bible"),
  "notes":"New enemy ids the rosters use. Until a def exists, spawn its body with the def's tier and ward rules.","defs":NEW})

def enc(id,units,weight=1,parts=DAY,minAct=1,maxAct=5,ward=None,weather=None,**kw):
    d={"id":id,"weight":weight,"units":[{"def":u,"count":c} for u,c in units],"dayParts":parts,"acts":[minAct,maxAct]}
    if ward: d["wardPool"]=ward
    if weather: d["weather"]=weather
    d.update(kw); return d
N=["night"]; DD=["dusk","night"]

# ---------- regions ----------
R={
 "verdant_crowns":dict(band="healing",danger=1,acts=[1,5],enc=[
   enc("crowns_thralls",[("thrall",2)],3),enc("crowns_pack",[("thrall_pack",3)],2,DD),
   enc("crowns_handler",[("handler",1),("thrall",2)],1,minAct=1),enc("crowns_adept",[("cult_adept",1),("cultist",2)],1,DD,minAct=2,ward=["Kinetic"])]),
 "whispering_groves":dict(band="healing",danger=2,acts=[1,5],enc=[
   enc("groves_pack",[("thrall_pack",3)],3),enc("groves_skirlers",[("skirler",3)],2,DD),
   enc("groves_wasps",[("wasp_swarm",3)],2,["day","dusk"],minAct=2,maxAct=3),enc("groves_adept",[("cult_adept",1),("thrall",2)],1,N,minAct=2,ward=["Kinetic"])]),
 "ice_range":dict(band="calcification",danger=3,acts=[1,5],enc=[
   enc("ice_wolves",[("rime_wolf",3)],3),enc("ice_thralls",[("thrall",2),("thrall_warden",1)],2),
   enc("ice_adept",[("cult_adept",1),("cultist",2)],1,minAct=2,ward=["Aqua","Kinetic"])]),
 "endless_reach":dict(band="calcification",danger=4,acts=[2,5],enc=[
   enc("reach_herd",[("thunderhoof_bison",4)],3,["dawn","day"],hostileIf="provoked"),enc("reach_birds",[("thunderbird",4)],2,weather=["storm"]),
   enc("reach_raiders",[("cultist",3),("handler",1),("beast",1)],2,minAct=2),enc("reach_stoats",[("stoat_pack",4)],1,minAct=2,maxAct=3),
   enc("reach_adepts",[("cult_adept",2),("thrall_warden",1)],1,DD,minAct=3,ward=["Aqua","Kinetic"])]),
 "azure_shallows":dict(band="calcification",danger=3,acts=[2,5],enc=[
   enc("shallows_wardens",[("reef_warden",2)],2,ward=["Aqua"]),enc("shallows_pirates",[("stormcaller",4)],3),
   enc("shallows_thralls",[("thrall",2),("skirler",2)],2,DD)]),
 "azure_deeps":dict(band="rotting_edge",danger=6,acts=[3,5],enc=[
   enc("deeps_legion",[("drowned_legionnaire",3)],3,ward=["Kinetic"]),enc("deeps_hulk",[("thrall_hulk",1),("drowned_legionnaire",1)],1,ward=["Kinetic","Aqua"])]),
 "verdant_veil":dict(band="calcification",danger=5,acts=[3,5],enc=[
   enc("veil_stalkers",[("veil_stalker",4)],3,weather=["veil_storm","clear"]),enc("veil_binders",[("binder",2),("thrall",2)],2),
   enc("veil_adepts",[("cult_adept",2),("thrall_warden",1)],2,ward=["Thermal","Aqua","Kinetic"]),enc("veil_hulk",[("thrall_hulk",1),("thrall_pack",2)],1,N)]),
 "frostshatter_peaks":dict(band="rotting_edge",danger=7,acts=[3,5],enc=[
   enc("peaks_wolves",[("rime_wolf",5)],3),enc("peaks_wraith",[("edge_wraith",1)],2,ward=["Thermal","Kinetic","Aqua"]),
   enc("peaks_hulks",[("thrall_hulk",1),("rime_wolf",2)],1,weather=["blizzard"])]),
 "kings_tomb":dict(band="story",danger=6,acts=[4,5],enc=[
   enc("tomb_shadows",[("thrall_warden",2),("cult_adept",1)],1,ward=["Thermal","Aqua","Kinetic","Luminous"])]),
}
for rid,r in R.items():
    w(f"data/world/regions/{rid}.json",{**H("Claude/systems/Regions_and_open_world_v1_OPTION.md"),"id":rid,"band":r["band"],
      "danger":r["danger"],"healthMult":{1:0.85,2:0.9,3:0.85,4:1.0,5:1.1,6:1.2,7:1.4}[r["danger"]],"reachable":r["acts"],"fixedDanger":True,
      "rules":{"tier3":"labyrinths and hunts only (see data/bosses)","wardPoolFiltered":"by EnemyWard.Answerable for the powers held","night":"more Cult and pack encounters"},
      "spawn":{"perAreaMax":3,"respawnDays":1,"minSpacing":60},"encounters":r["enc"]})

# ---------- city districts ----------
DIST={
 "lumen_ring":("Z1","guard",7),"citadel_spine":("Z13,Z4","guard",6),"crown_terraces":("Z7,Z5","house_retainers",5),
 "inkward":("Z9","guard",4),"warrenrow":("Z10","guard",2),"dustveil":("Z3","syndicates",1),"veinworks":("Z2,Z4","guard",3),
 "civic_heart":("Z13","veiled_flame",None),"parkside":("Z6","guard",None),"east_farms":("Z8","guard",None),
 "outskirts":("Z11","guard",None),"old_castle_town":("Z12","veiled_flame",None)}
JOBS={
 "lumen_ring":["lamp_trimmer","bread_seller","letter_runner","sweeper","busker","stall_keeper"],
 "citadel_spine":["guard","smith","letter_runner","sweeper"],
 "crown_terraces":["house_servant","guard","gardener","letter_runner"],
 "inkward":["scholar","letter_runner","lamp_trimmer","sweeper"],
 "warrenrow":["beggar","bread_seller","sweeper","rabbit_folk_listener"],
 "dustveil":["stall_keeper","dock_porter","busker","beggar","fence"],
 "veinworks":["crane_worker","dock_porter","smith","sweeper"],
 "civic_heart":["clerk","guard","letter_runner","sweeper"],
 "parkside":["gardener","bread_seller","letter_runner","busker"],
 "east_farms":["farmer","carter","bread_seller"],
 "outskirts":["settler","stable_hand","guard"],
 "old_castle_town":["royal_servant","guard","stall_keeper"]}
SCHED={ # job -> where in each day part (place tags the district scene provides)
 "lamp_trimmer":{"dawn":"lamps","day":"home","dusk":"lamps","night":"tavern"},
 "bread_seller":{"dawn":"bakery","day":"stall","dusk":"home","night":"home"},
 "letter_runner":{"dawn":"home","day":"route","dusk":"route","night":"home"},
 "sweeper":{"dawn":"street","day":"street","dusk":"home","night":"home"},
 "busker":{"dawn":"home","day":"square","dusk":"square","night":"tavern"},
 "stall_keeper":{"dawn":"stall","day":"stall","dusk":"stall","night":"home"},
 "guard":{"dawn":"post","day":"patrol","dusk":"post","night":"patrol"},
 "smith":{"dawn":"forge","day":"forge","dusk":"tavern","night":"home"},
 "house_servant":{"dawn":"manor","day":"errand","dusk":"manor","night":"manor"},
 "gardener":{"dawn":"garden","day":"garden","dusk":"home","night":"home"},
 "scholar":{"dawn":"home","day":"academy","dusk":"library","night":"observatory"},
 "beggar":{"dawn":"relief_hall","day":"street","dusk":"street","night":"shelter"},
 "rabbit_folk_listener":{"dawn":"digs","day":"digs","dusk":"well","night":"digs"},
 "dock_porter":{"dawn":"docks","day":"docks","dusk":"tavern","night":"home"},
 "fence":{"dawn":"home","day":"home","dusk":"undercity","night":"undercity"},
 "crane_worker":{"dawn":"cranes","day":"cranes","dusk":"tavern","night":"home"},
 "clerk":{"dawn":"home","day":"council_hall","dusk":"tavern","night":"home"},
 "farmer":{"dawn":"fields","day":"fields","dusk":"home","night":"home"},
 "carter":{"dawn":"road","day":"market_run","dusk":"road","night":"home"},
 "settler":{"dawn":"yard","day":"yard","dusk":"home","night":"home"},
 "stable_hand":{"dawn":"stables","day":"stables","dusk":"stables","night":"home"},
 "royal_servant":{"dawn":"castle","day":"royal_town","dusk":"castle","night":"castle"}}
DENS={ # passer-by density by day part (share of the district's budget)
 "default":{"dawn":0.3,"day":1.0,"dusk":0.7,"night":0.2},
 "dustveil":{"dawn":0.5,"day":1.0,"dusk":0.8,"night":0.4},"crown_terraces":{"dawn":0.2,"day":0.6,"dusk":0.5,"night":0.1},
 "inkward":{"dawn":0.2,"day":0.8,"dusk":0.6,"night":0.3},"veinworks":{"dawn":0.6,"day":1.0,"dusk":0.6,"night":0.15}}
CITY_ENC={ # city foes: healing band; Cult only at night or in story, guards are law not spawns
 "default":[enc("night_cell",[("cultist",2),("handler",1)],1,N,minAct=2),enc("thrall_slip",[("thrall",2)],1,N,minAct=3)],
 "dustveil":[enc("undercity_crew",[("cultist",3)],2,N,minAct=1),enc("thrall_slip",[("thrall",2),("skirler",1)],1,N,minAct=2)],
 "warrenrow":[enc("digs_skirlers",[("skirler",2)],1,N,minAct=2),enc("night_cell",[("cultist",2),("cult_adept",1)],1,N,minAct=3,ward=["Kinetic","Aqua"])],
 "veinworks":[enc("works_raid",[("cultist",3),("handler",1),("thrall_pack",2)],1,DD,minAct=2)]}
DARK={"open":0,"tense":1,"locked_down":2,"lost":3}
for did,(zones,law,act4order) in DIST.items():
    jobs=JOBS[did]
    w(f"data/world/districts/{did}.json",{**H("Claude/systems/Districts_and_services_v1_OPTION.md + NPC_life_and_crowds_v1_OPTION.md"),
      "id":did,"zones":zones.split(","),"law":law,"act4DarkOrder":act4order,
      "people":{"named":[8,15],"regulars":[20,40],"jobs":jobs,"passersBy":DENS.get(did,DENS["default"])},
      "schedules":{j:SCHED[j] for j in jobs},
      "foes":{"band":"healing","encounters":CITY_ENC.get(did,CITY_ENC["default"]),
              "act4":{"perStateExtra":{"tense":[["cultist",2]],"locked_down":[["cultist",3],["binder",1]],"lost":[["thrall",4],["cult_adept",1],["infected",3]]},"lostWardPool":["Kinetic","Aqua","Thermal"]}},
      "guards":{"perPost":2,"nightWatchPairsInFog":True}})

w("data/world/crowd.json",{**H("Claude/systems/NPC_life_and_crowds_v1_OPTION.md"),
  "alarm":{"levels":["calm","uneasy","afraid","panic"],"coolStepSeconds":30,
    "triggers":{"uneasy":["weapon_drawn","run_through_crowd","cast","cult_sign"],"afraid":["fight","crime_seen","big_cast","body"],"panic":["monster","fire_spreading","district_dark"]},
    "react":{"ordinary":{"uneasy":"stare_step_aside","afraid":"hide_or_run","panic":"flee_home_or_guard"},
             "guard":{"uneasy":"watch_hand_on_hilt","afraid":"halt_and_come","panic":"form_line_call_help"},
             "tough":{"uneasy":"square_up","afraid":"join_or_leave_by_standing","panic":"grab_and_go"}},
    "archetypes":{"child":"follow_when_calm_hide_when_afraid_points_you_out","elder":"never_runs_scolds","house_servant":"fetch_retainers","dustveil":"sees_nothing_unless_paid","rabbit_folk":"seen_only_by_choice"},
    "standing":{"high":"fear_becomes_help","low":"fear_becomes_report"}},
  "needs":["work","eat","rest"],
  "weather":{"rain":{"density":0.6,"walkSpeed":1.2,"shelterUnderArches":True,"fearVolt":True},"storm":{"density":0.15,"shutters":True},
             "fog":{"nightCrime":1.3,"guardPairs":True},"snow":{"density":0.5,"childrenPlay":True},"heat":{"seekShadeByWater":True,"marketOpensEarly":True}},
  "festival":{"density":2.0,"recognitionMinus":0.20},
  "streetFight":{"ringRadius":6,"returnAfterSeconds":20,"sendForGuard":True},
  "cityMoments":[{"id":"lamp_lighting","dayPart":"dusk","who":"lamp_trimmer","citywide":True},{"id":"lamp_snuff","dayPart":"dawn","who":"lamp_trimmer"}]})

# ---------- calendar and street events ----------
WEEK=[("pyreday","Forge-fire day",{"smithFaster":True,"workOrders":["crane","furnace"]}),("frostday","Cold-cart deliveries",{"priceMult":{"house:thalor":0.8},"workOrders":["cold_cart_escort"]}),
 ("voltday","Rail and signal repairs",{"railLineClosed":"part_of_day"}),("tideday","Fish and water market",{"supplyStep":{"dustveil.food":1}}),
 ("bellday","Guard bell drill",{"heatMult":1.25,"guardsMult":1.5}),("drawday","Freight and hauling",{"priceMult":{"good:metal":0.85},"dockCrowds":True}),
 ("dawnday","Rest day",{"shopsCloseAt":"dusk","nightGuardsMult":0.7,"reliefHallEventsMult":1.5})]
FEST=[{"id":"lamp_festival","acts":[0,6],"where":["lumen_ring"],"days":1},
 {"id":"ledger_fair","acts":[2],"where":["crown_terraces","dustveil"],"days":3,"effects":{"priceMult":0.9,"propertySales":True,"eventsLean":["ev_crown_duel","ev_crown_carriage"]}},
 {"id":"founding_night","acts":[3],"where":"all_cells","days":1,"effects":{"dimmed":True,"eventsLean":["ev_dust_lamp"]}},
 {"id":"long_vigil","acts":[4],"where":["shelters","citadel_spine"],"whileDarkDistricts":True,"effects":{"hourlyBells":True,"candles":True,"sheltersHoldLonger":True}},
 {"id":"outskirts_market","acts":[1,2,3,4],"where":["outskirts","reach_road","shore"],"every":"7th_tideday","effects":{"barterBest":True}}]
w("data/world/calendar.json",{**H("Claude/systems/Festival_and_street_event_calendar_v1_OPTION.md"),
  "week":[{"id":i,"what":n,"effects":e} for i,n,e in WEEK],"dayParts":DAY,
  "festivals":FEST,"festivalCommon":{"crowdMult":2,"scoreStepsAside":True,"recognitionMinus":0.20,"festivalEventsFirst":True}})
# day parts per event short name, from the calendar table; weekday leans
PARTS={"glasses":"day","race":"day","horn":"day","preacher":"dusk","lamp":"night","carver":"dawn","helmet":"day","bribe":"day","bell":"night",
 "letter":"day","gate":"day","carriage":"day","duel":"dusk","servant":"dusk","copyist":"day","scholars":"day","glyph":"dusk","pages":"night",
 "bread":"dawn","knock":"day","debt":"day","wall":"night","pickpocket":"day","cat":"day","cells":"dusk","crews":"night","shift":"dawn","whistle":"day",
 "winch":"day","payroll":"dusk","wreck":"dawn","spring":"dawn","rider":"day","herd":"day","blight":"day","stone":"dusk","shard":"night","cold":"night",
 "binder":"dusk","looters":"dusk","halo":"night","boats":"night","child":"night","storm":"any"}
LEAN={"ev_lumen_preacher":"dawnday","ev_spine_bell":"bellday","ev_warren_bread":"dawnday","ev_vein_whistle":"pyreday","ev_vein_payroll":"drawday"}
PREF={"lumen":"lumen_ring","spine":"citadel_spine","crown":"crown_terraces","ink":"inkward","warren":"warrenrow","dust":"dustveil","vein":"veinworks",
 "grove":"whispering_groves","reach":"endless_reach","shore":"azure_shallows","veil":"verdant_veil","pens":"endless_reach","band":"outskirts","dark":"act4_dark"}
pw=open(os.path.join(VAULT,"scripts/street_events/PLAY_WHEN.md")).read()
when={m.group(1):m.group(2) for m in re.finditer(r'^\| `(ev_[a-z_]+)\.json` \|[^|]*\| ([^|]*)\|',pw,re.M)}
events=[]
for f in sorted(os.listdir(os.path.join(VAULT,"scripts/street_events"))):
    if not f.endswith(".json"): continue
    eid=f[:-5]; _,pre,short=eid.split("_",2)
    t=when.get(eid,"")
    m=re.search(r'Acts? (\d)(?: to (\d)|\+)?',t); acts=[1,5]
    if m: acts=[int(m.group(1)), int(m.group(2)) if m.group(2) else (5 if "+" in t[m.start():m.end()+1] else int(m.group(1)))]
    if "Any act" in t: acts=[1,5]
    ages=[a for a in ("child","teen","adult") if a in t] or ["any"]
    tag=re.search(r'Director tag: (\w+)',t); lead=re.search(r'leads to (\w+)',t)
    e={"id":eid,"conversation":f"Claude/scripts/street_events/{f}","place":PREF.get(pre,pre),"dayPart":PARTS.get(short,"any"),"acts":acts,"ages":ages,
       "tag":tag.group(1) if tag else "plain","repeatable":False}
    if eid in LEAN: e["weekdayLean"]=LEAN[eid]
    if lead: e["leadsTo"]=lead.group(1)
    if pre=="dark": e.update({"urgent":True,"needs":"district_state>=locked_down"})
    if short=="storm": e["weather"]=["storm"]
    events.append(e)
w("data/world/street_events.json",{**H("Calendar doc + Claude/scripts/street_events/PLAY_WHEN.md"),
  "deal":{"oneDeckPerPlace":True,"gapRealMinutes":[8,12],"notDuring":["quest_step","fight"],"cooldownDays":3,"leanMult":2,"heartDriftLean":{"towardDrift":0.67,"against":0.33}},
  "events":events})
print(len(R),"regions;",len(DIST),"districts;",len(events),"events")
