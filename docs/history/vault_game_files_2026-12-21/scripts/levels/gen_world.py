# Generates data/levels/world_blockout.json: the whole overworld on Oriid's map v3 (measured), overworld.json frame.
import json, sys
def site(i,name,c,r,objs=()):
    return {"id":i,"name":name,"centre":[c[0],0,c[1]],"radius":r,"objects":[dict(o) for o in objs],"foes":[],"echo":{"appears":False}}
def lm(i,size,color,light=None):
    o={"id":i,"kind":"landmark","pos":[0,0,0],"size":size,"color":color}
    if light:o["light"]=light
    return o
def talk(i,t,pos=(0,0),**kw):
    o={"id":i,"kind":"talk_spot","pos":[pos[0],0,pos[1]],"talk":t}; o.update(kw); return o
def door(i,level,reach=8): return {"id":i,"kind":"level_door","pos":[0,0,0],"level":level,"reach":reach}
def ws(region,pos=(0,0)): return {"id":"waystone_"+region,"kind":"waystone","pos":[pos[0],0,pos[1]],"region":region,"flag":"travel.waystone."+region}
S=[]
S.append(site("w_city","Lucendra, the City of Light",(0,20),40,[{"id":"w_start","kind":"spawn","pos":[0,0,0]}]))
# the seven labyrinth entrances at their map v3 sites
S+= [site("w_lab_pyre","The Aetherium Observatory (the Pyre labyrinth)",(-2620,-300),60,[lm("w_observatory",[30,46,30],"#B8A48A","#FFB060"),door("w_door_pyre","pyre")]),
     site("w_lab_hoarfrost","The Hoarfrost labyrinth (west face of the range)",(-1930,1110),50,[lm("w_hoarfrost_mark",[8,40,8],"#D8E8F4","#BFE0FF"),door("w_door_hoarfrost","hoarfrost")]),
     site("w_lab_volt","Stormheart under Thunder's Crown (the Volt labyrinth)",(2170,-2520),60,[lm("w_volt_mark",[8,60,8],"#BFD8FF","#BFD8FF"),door("w_door_volt","volt")]),
     site("w_lab_aqua","The Shallows (the Aqua labyrinth)",(450,2370),60,[lm("w_aqua_mark",[6,24,6],"#80C8E8","#A8E8FF"),door("w_door_aqua","aqua")]),
     site("w_lab_thrum","Ironroot Cathedral (the Thrum labyrinth)",(2570,590),70,[lm("w_cathedral",[30,140,30],"#5A6A3A","#FFE6A8"),door("w_door_thrum","thrum")]),
     site("w_lab_dawnlight","The First King's tomb and temple (the Dawnlight labyrinth)",(-1780,-2120),60,[lm("w_tomb",[24,30,24],"#E8E0C8","#FFE6A8"),door("w_door_dawnlight","dawnlight")]),
     site("w_lab_draw","The way to the Rabbit Folk valley and the Deep Warren (the Draw labyrinth, off the map)",(3660,2370),60,[lm("w_warren_mark",[10,30,10],"#D8D0C0"),door("w_door_draw","rabbit_valley")])]
# the Old Castle, its pond, the island and the ring tower
S.append(site("w_old_castle","The Old Castle",(-800,-100),70,[lm("w_keep",[40,34,40],"#A89A84")]))
S.append(site("w_ring_tower","The island castle and the ring tower",(-800,90),30,[lm("w_tower",[16,40,16],"#F2F0EA","#FFE6A8"),door("w_door_tower","ring_tower",5)]))
S.append(site("w_dam","The Twin Mirrors dam",(50,-925),30,[{"id":"w_dam_wall","kind":"obstacle","pos":[0,0,0],"size":[320,18,14]}]))
# the Groves (north region greybox clearings, moved to the map)
S+= [site("gr_road","The grove road (west shore)",(-500,-1500),30,[talk("gr_road_chime","amb_grove_road_chime_1")]),
     site("gr_sorrel","Sorrel's clearing (the wrong chime)",(-1000,-2000),40,[talk("gr_rq1","rq_groves_1")]),
     site("gr_village","The Grove Wardens' village",(-600,-2550),80,[talk("gr_village_chime","amb_warden_village_chime_1",(-20,-20)),talk("gr_matron","rq_groves_5",speaker="Matron Silverwhisper"),talk("gr_shards","fl_grove_shards",(12,8)),talk("gr_lodge","hm_groves_warden_lodge",(40,30)),ws("whispering_groves",(-30,30))]),
     site("gr_hollow","The singing hollow",(-1150,-2900),40,[talk("gr_rq2","rq_groves_2")]),
     site("gr_post","The listening post ruin (First War)",(650,-2950),50,[talk("gr_rq3","rq_groves_3"),{"id":"gr_post_wall","kind":"obstacle","pos":[-15,0,10],"size":[20,5,2]}]),
     site("gr_thieves","The Shard thieves' camp (Cult site)",(-150,-3300),50,[talk("gr_rq4","rq_groves_4")]),
     site("gr_kaelin","Kaelin's clearing",(700,-2450),40,[talk("gr_kaelin_meet","a3_kaelin_meet"),talk("gr_kaelin_test","a3_kaelin_test",(10,10),need="companion.kaelin.met")]),
     site("gr_blight","The grey ring (buried censer)",(-1300,-1500),40,[talk("gr_blight_talk","rq_groves_blight")]),
     site("gr_storm","The Chime Storm hollow",(-450,-3050),50,[talk("gr_lost","rq_groves_lost"),{"id":"gr_chimes","kind":"chime_storm","pos":[0,0,0],"radius":150}])]
# the Reach: six settlements (four as drawn on map v3, two more) and four raider camps (two drawn)
for i,(sid,name,c,ppl) in enumerate([("hollin_farm","Hollin's Farm",(1580,-1290),14),("two_wells","Two Wells",(2120,-1630),30),("millbrook","Millbrook",(1190,-2270),40),
                                     ("redfield","Redfield",(2470,-2120),22),("kettle_ford","Kettle Ford",(800,-1350),26),("ashby_cross","Ashby Cross",(2850,-1550),35)]):
    S.append(site("w_"+sid,name,c,50,[{"id":sid,"kind":"settlement","pos":[0,0,0],"people":ppl}]))
for party,name,c in [("ash_hounds","The burned mill (Ash Hounds)",(1430,-1530)),("grey_choir","The sunken chapel (Grey Choir)",(1880,-2470)),
                     ("tallow_men","The lake-shore cliff caves (Tallow Men)",(500,-2150)),("redcaps","The stockade in the tall grass (Redcaps)",(2900,-1000))]:
    S.append(site("w_camp_"+party,name,c,40,[{"id":"camp_"+party,"kind":"raider_camp","pos":[0,0,0],"party":party}]))
# waystones (overworld.json travel.fastTravel)
S+= [site("w_ws_crowns","The Crowns waystone",(-2350,-150),15,[ws("verdant_crowns")]),
     site("w_ws_ice","The ice range waystone",(-2200,900),15,[ws("ice_range")]),
     site("w_ws_mirrors","The dam waystone",(260,-880),15,[ws("twin_mirrors")]),
     site("w_ws_reach","The Reach waystone",(1800,-1900),15,[ws("endless_reach")]),
     site("w_ws_farms","The east farms waystone",(1000,120),15,[ws("east_farms")]),
     site("w_ws_veil","The Veil waystone",(2250,750),15,[ws("verdant_veil")]),
     site("w_ws_azure","Saltmouth waystone",(320,2060),15,[ws("azure_expanse")])]
# the south: Saltmouth, the reef, the graveyard past it
S+= [site("w_saltmouth","Saltmouth (the river-mouth port)",(150,2150),80,[lm("w_light",[6,40,6],"#F2F0EA","#FFE6A8")]),
     site("w_reef","The reef",(-400,3960),40,[lm("w_reef_rocks",[60,3,8],"#5A6A6A")]),
     site("w_graveyard","The Abyssal Graveyard (unmarked, the drowned fleet)",(-400,4900),80,[lm("w_bell",[4,14,4],"#8A7A5A")]),
     site("w_colony_rockfall","The rockfall on the old colony road",(-3960,-300),40,[{"id":"w_rockfall","kind":"obstacle","pos":[0,0,0],"size":[30,8,40]}]),
     site("w_colony_ruin","The colony-era ruin (unmarked)",(-4500,-300),60,[lm("w_colony_mark",[20,18,20],"#9A8A74")]),
     site("w_warren_falls","The frozen waterfall (the warren gap)",(3000,2350),40,[lm("w_waterfall",[24,40,4],"#E8F4FF")]),
     site("w_corner_nw","",(-5000,-5000),10), site("w_corner_se","",(5000,5000),10)]
# ice range: two rows of snow peaks with the pass at z -350..-150 (the west road)
hills=[]
for row,x in enumerate([-1650,-1400]):
    z=-1750
    while z<=1800:
        if not (-450<=z<=-50):
            hills.append({"id":f"ice_{row}_{z}","at":[x+(row*30),z],"r":170,"h":360 if row==0 else 300,"snow":True})
        z+=220
hills+= [{"id":"thunders_crown","at":[2350,-2720],"r":260,"h":220},
         {"id":"east_hill_1","at":[2700,-450],"r":220,"h":120,"color":"#6A6E5A"},{"id":"east_hill_2","at":[3050,-200],"r":260,"h":170,"color":"#6A6E5A"},
         {"id":"east_hill_3","at":[3350,150],"r":300,"h":230,"color":"#6A6E5A"},{"id":"east_hill_4","at":[3600,500],"r":320,"h":300,"color":"#7A7E6A"},
         {"id":"glass_hill","at":[3800,-400],"r":240,"h":200,"color":"#C8D8E0"},
         {"id":"peak_1","at":[3350,2150],"r":420,"h":700,"snow":True},{"id":"peak_2","at":[3900,2650],"r":560,"h":950,"snow":True},{"id":"peak_3","at":[3500,2950],"r":380,"h":620,"snow":True},
         {"id":"tomb_hill","at":[-1900,-2350],"r":200,"h":120}]
world={"draft":True,"schemaVersion":1,"name":"The overworld","labyrinth":"",
 "about":"OPTION, DRAFT: the whole overworld as one continuous level, on Oriid's world map v3 (vault art world_map_v2B_labyrinth_sites_v3; picked B, the sea on the horizon, by card 17:46 ET 12/02) measured at about 4.94 m a pixel, in data/world/overworld.json's frame (the city at 0,0, north -z, east +x, the marked map 8 km square, the SE corner cut on the diagonal as drawn). The Old Castle (-800,-100) and the Twin Mirrors (50,-1680) match overworld.json after the systems thread's update. The seven labyrinth entrances sit at their map sites and load their block-outs; the ring tower's door loads ring_tower. Woods stream in 400 m cells within 1.5 km of the player. Fast travel: the eight lit waystones (overworld.json travel). Generated by Claude/scripts/levels/gen_world.py.",
 "world":{"size":[10400,10400],"sky":"dusk","ground":"the whole map","landmark":"the Lumen pillar"},
 "sites":S,
 "region":{
  "life":{
   "npcCap":16,"npcRange":120,"nodesPerRegion":4,
   "about":"People by district schedule (data/world/districts), shop and property doors, the shelter door, gathering nodes, ecology spawns, Cult sites, beast lairs and Keeper names (RegionKitLife.cs). The city's nine districts sit on RegionKit.DistrictRing; these are the outer ones.",
   "districts":{"old_castle_town":{"at":[-640,-190],"r":90},"east_farms":{"at":[1150,80],"r":220},"outskirts":{"at":[640,440],"r":120}},
   "villages":[{"id":"quarry_village","name":"The quarry village (the Crowns)","at":[-2450,150],"people":24},
               {"id":"cutters_hamlet","name":"The ice-cutters' hamlet","at":[-2150,640],"people":12},
               {"id":"windborne_camp","name":"The Windborne camp (Reach clan tents)","at":[2400,-1250],"people":18},
               {"id":"reefborn_village","name":"The Reefborn stilt village","at":[650,2250],"people":20},
               {"id":"canopy_village","name":"The canopy village (the Veil)","at":[1650,1050],"people":22},
               {"id":"outskirts_city","name":"The city outskirts","at":[700,520],"people":30}],
   "worldHomes":{"quarry_village":[-2425,175],"warden_village":[-560,-2580],"cutters_hamlet":[-2125,665],"windborne_camp":[2425,-1225],"reefborn_village":[675,2275],
                 "canopy_village":[1675,1075],"outskirts_city":[725,545]},
   "regions":{"east_farms":[1100,100,550],"verdant_crowns":[-2750,250,1150],"ice_range":[-1600,300,1500],"whispering_groves":[-450,-2550,1150],
              "twin_mirrors":[50,-1680,750],"endless_reach":[1750,-1600,1300],"verdant_veil":[1800,900,1100],"azure_expanse":[150,2650,1500],
              "frostshatter_peaks":[3600,2500,700],"kings_tomb":[-1780,-2120,250]},
   "cultSites":[{"id":"groves_thieves","region":"whispering_groves","at":[-180,-3260]},{"id":"crowns_altar","region":"verdant_crowns","at":[-3050,750]},
                {"id":"ice_cairn","region":"ice_range","at":[-1850,1500]},{"id":"reach_barrow","region":"endless_reach","at":[2650,-2350]},
                {"id":"veil_hollow","region":"verdant_veil","at":[2150,1350]},{"id":"azure_wreck","region":"azure_expanse","at":[-850,2300]},
                {"id":"mirrors_boathouse","region":"twin_mirrors","at":[420,-1250]},{"id":"farms_barn","region":"east_farms","at":[1450,-150]}],
   "hunts":[{"id":"hunt_thunderhoof","at":[2050,-1150]},{"id":"hunt_azure_drake","at":[1300,2020]}],
   "shelter":{"at":[-140,180],"level":"slice_spaces"}},
  "stream":400,"streamRadius":1500,"coastZ":2100,
  "city":{"at":[0,0],"radius":550},
  "water":[{"id":"twin_mirrors","at":[50,-1680],"rx":345,"rz":715},
           {"id":"castle_pond","at":[-800,60],"r":110},
           {"id":"reach_pond_1","at":[1720,-2270],"r":100},{"id":"reach_pond_2","at":[2270,-1430],"r":80},{"id":"crowns_pond","at":[-1930,-1000],"r":60},{"id":"veil_pond","at":[740,1190],"r":60},
           {"id":"channel","kind":"river","width":24,"points":[[50,-930],[30,-760],[0,-560]]},
           {"id":"river","kind":"river","width":40,"points":[[0,560],[-60,900],[60,1300],[-20,1700],[120,2000],[150,2250]]},
           {"id":"sea","kind":"sea","at":[100,4300],"r":2300}],
  "roads":[{"id":"west_road","width":12,"points":[[-560,0],[-800,-40],[-1300,-250],[-1700,-250],[-2350,-200],[-2620,-300]]},
           {"id":"north_road","width":10,"points":[[0,-560],[-250,-900],[-450,-1500],[-600,-2550],[-1300,-2300],[-1780,-2120]]},
           {"id":"herds_highway","width":14,"points":[[390,-390],[900,-900],[1430,-1530],[1800,-1900],[2170,-2520]]},
           {"id":"east_road","width":10,"points":[[560,0],[1000,120],[1700,400],[2250,750],[2570,590]]},
           {"id":"towpath","width":5,"points":[[40,580],[-20,900],[100,1300],[20,1700],[160,2000],[200,2150]]},
           {"id":"hoarfrost_track","width":5,"points":[[-1300,-250],[-1950,0],[-2200,900],[-1930,1110]]},
           {"id":"reach_tracks","width":6,"points":[[1580,-1290],[2120,-1630],[2850,-1550],[2470,-2120],[1190,-2270],[800,-1350],[1580,-1290]]}],
  "grass":[{"id":"reach","rect":[445,-2300,3050,-790],"color":"#C8B070"},{"id":"green_belt","rect":[-494,600,593,1976],"color":"#B8A860"},
           {"id":"east_farms","rect":[650,-300,1600,500],"color":"#8AA05A"},{"id":"beach","rect":[-1500,1950,1700,2050],"color":"#D8C89A"}],
  "woods":[{"id":"groves","at":[-400,-2400],"r":1100,"count":3200,"seed":51},{"id":"north_woods","at":[-1100,-3300],"r":700,"count":1200,"seed":52},
           {"id":"crowns","at":[-2750,250],"r":1200,"count":2600,"seed":53},{"id":"veil","at":[1800,850],"r":1100,"count":3200,"seed":54,"rise":[0.5,0.1]},
           {"id":"elder_canopy","at":[1700,2350],"r":650,"count":1400,"seed":55},{"id":"east_rise","at":[3100,1300],"r":600,"count":900,"seed":56,"rise":[0.4,0.4]}],
  "hills":hills,
  "signs":[{"text":t,"at":a,"y":y,"size":z} for t,a,y,z in [("The Whispering Groves",[-400,-2600],160,4),("The Twin Mirrors",[50,-1680],120,4),("The Endless Reach",[1900,-1700],160,4),
           ("The Verdant Crowns",[-2700,500],160,4),("The ice range",[-1550,-900],420,3),("The Verdant Veil",[1900,900],160,4),("The Green Belt",[0,1300],100,3),
           ("The Azure Expanse",[100,2900],120,5),("The Elder Canopy",[1700,2350],140,3),("The Frostshatter Peaks (off the map)",[3700,2600],1000,4),
           ("North: the woods go grey and still",[0,-4200],200,4),("West: the passes end at ice cliffs",[-4200,-1500],200,4),("East: the hills go to glass",[4200,-1000],200,4),("Beyond the storm: the ruins of the old war",[0,-5100],300,5)]],
  "edge":True}}
json.dump(world,open(sys.argv[1],'w'),indent=1)
print(len(S),"sites")
