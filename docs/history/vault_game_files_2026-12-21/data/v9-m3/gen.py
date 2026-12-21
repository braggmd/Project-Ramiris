import json, os, re, sys
OUT = sys.argv[1]
STORY = sys.argv[2]  # vault Claude/story
def w(path, obj):
    p = os.path.join(OUT, path); os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'w') as f: json.dump(obj, f, indent=2, ensure_ascii=False); f.write('\n')
def sid(s): return re.sub(r'[^a-z0-9]+', '_', s.lower().replace("'", "")).strip('_')
HEAD = lambda note: {"schemaVersion": 1, "status": "DRAFT", "source": note}

# ---------- items ----------
items = []
def item(name, kind, price, weight=0.5, stack=1, built=False, **kw):
    d = {"id": sid(name), "name": name, "kind": kind, "price": price, "weight": weight, "stack": stack}
    if built: d["built"] = True
    d.update(kw); items.append(d)
W = [("Street Cleaver","slash","metal",0,True),("Knight's Sword","slash","metal",140,True),("Lamplighter's Hookblade","slash","metal",90,False),
 ("Solari Sunsabre","slash","metal",220,False),("Clan Sickle-sword","slash","bronze",120,False),("Guard Flechette","pierce","metal",110,True),
 ("Guard Pike","pierce","wood",70,False),("Thalor Boarding Spear","pierce","wood",95,False),("Hunter's Javelin","pierce","wood",12,False),
 ("Shadow Needle","jab","metal",80,True),("Rondel Dagger","jab","metal",45,False),("Twin Stilettos","jab","metal",130,False),
 ("Knuckle Spikes","jab","metal",30,False),("Iron Maul","blunt","metal",120,True),("Shock Baton","blunt","metal",160,False),
 ("Veyra Ore-Hammer","blunt","ore_iron",200,False),("Quarterstaff","blunt","wood",25,False),("Mason's Mallet","blunt","stone",40,False)]
for n,fam,mat,p,b in W:
    item(n,"weapon",p,weight={"slash":2.5,"pierce":3,"jab":1,"blunt":4.5}[fam],built=b,family=fam,material=mat,
         conducts=mat in("metal","bronze","ore_iron"),burns=mat=="wood",slots=0)
heal = [("Field Bandage",6,True),("Linen Wrap",8,False),("Herbal Salve",15,False),("Mender's Poultice",25,False),("Stitch Kit",30,False),("Shrine Water",20,False),("Healer's Draught",45,False),("Bone-set Splint",35,False)]
for n,p,b in heal: item(n,"consumable",p,0.2,5,b,group="healing",good="medicine")
energy=[("Echo Vial: Harmony",40,True),("Echo Vial: Steady",40,False),("Echo Vial: Surge",55,False),("Crystal-dust Tea",15,False),("Charge Salts",25,False),("Overload Ward",60,False)]
for n,p,b in energy: item(n,"consumable",p,0.2,5,b,group="energy",good="crystal")
food=[("Festival Skewers",3,True,"lumen_ring"),("Ring Bread",2,False,"lumen_ring"),("Lantern Pie",5,False,"crown_terraces"),("Dustveil Noodles",4,False,"dustveil"),
 ("Smoked Eel",5,False,"veinworks"),("Honey Cakes",4,False,"inkward"),("Clan Jerky",4,False,"outskirts"),("Grove Berries",2,False,"outskirts"),("Roast Chestnuts",3,False,"warrenrow"),("Plains Milk",2,False,"east_farms"),("Lantern Sugar",6,False,"lumen_ring")]
for n,p,b,d in food: item(n,"consumable",p,0.2,10,b,group="street_food",good="food",soldIn=d)
status=[("Drying Powder","clear_wet"),("Warming Tea","resist_cold"),("Cooling Salve","resist_heat"),("Grounding Chalk","resist_shock"),("Sludge Purge","clean_sludge"),
 ("Smelling Salts","end_dazzle"),("Antidote","cure_poison"),("Ear Plugs","block_rattle"),("Night Drops","see_dark"),("Focus Incense","steady_aim")]
for n,e in status: item(n,"consumable",12,0.1,5,group="status",good="medicine",effect=e)
deli={"solari":(["Sunfire Peppers","Ember-glazed Duck","Gilded Honey Wine","Lantern Sugar","Radiant Tea","Solar Loaf","Flamebrandy"],"warmth"),
 "thalor":(["Frost Oysters","Ice Wine","Pearl Custard","Sea-salt Essence","Snow Sorbet","Glacier Trout","Mist Liqueur"],"cooling"),
 "veyra":(["Stone-baked Roast","Orebread","Deep Mushroom Pie","Iron Stout","Root Truffles","Quarry Cheese"],"steadiness")}
for h,(ns,buff) in deli.items():
    for i,n in enumerate(ns): item(n,"consumable",30+i*8,0.3,5,group="delicacy",house=h,buff=buff,good="food",giftable=True)
for n,grades,prices in [("Ore",["scrap","iron","fine"],[4,15,60]),("Timber",["green","seasoned","heartwood"],[3,10,40]),("Cloth and Hide",["rough","woven","oiled"],[3,10,35])]:
    for g,p in zip(grades,prices): item(f"{n} ({g})","material",p,1,20,id_override=None,material=sid(n),grade=g,good="metal" if n=="Ore" else "cloth")
POW=["Thermal","Kinetic","Electrostatic","Aqua","Resonant","Gravitational","Luminous"]
for pw in POW:
    for g,p in zip(["chip","cut","flawless"],[20,80,300]): item(f"{pw} Shard ({g})","material",p,0.1,20,material="crystal_shard",power=pw,grade=g,good="crystal")
for g,p in zip(["bent","steel","master"],[5,25,120]): item(f"Lockpick Set ({g})","tool",p,0.2,1,grade=g,breaksOnFail=True)
for n,p in [("Aetherium",400),("Veilshard",450),("Teraforge",500)]: item(n,"material",p,0.5,5,material="late",source="houses_or_labyrinths",good="crystal")
item("Whetstone","tool",12,0.3,1)
# Story keys for the endings (story thread, Claude/scripts/endings/ending_places.json, 12/02). Never sold, never dropped.
for cid in ["saiya","rhen","kaelin","lirael","wade"]: item(f"Oath Token {cid.title()}","key",0,0,1,questItem=True,givenBy=f"companion.{cid}.oath")
for n,src in [("Council Seal","council_vaults"),("Flame Signet","old_castle_halls"),("Officer Badges","act4_officers"),("First King's Lamp","dawnlight_kings_trial")]: item(n,"key",0,0.2,1,questItem=True,source=src)
item("Barter Bundle","trade_good",0,2,5,worthMarks=60,perRegion=True)
for it in items:
    it.pop("id_override",None)
w("data/items/items.json", {**HEAD("Claude/systems/Items_companions_travel_saves_v1_OPTION.md + Economy_and_crafting_numbers_v1_OPTION.md"),
  "notes":"Base list: weapons, consumables, materials, tools. World objects are props, not items, and live in the puzzle kit. Built items keep their ItemDatabase ids; match by name if ids differ.",
  "items": items})

# ---------- economy ----------
w("data/economy/work_orders.json", {**HEAD("Economy_and_crafting_numbers_v1_OPTION.md"),
  "payByAct": {"small":[15,25,35,45],"medium":[40,70,100,130],"large":[120,180,250,300],"story":[50,100,200,300]},
  "salvagePerCultFight": [[5,10],[10,20],[20,35],[30,50]],
  "expectedTotalByAct": [400,1600,4000,6000],
  "powerUseBonus": 0.25, "resetEachDay": True, "perDistrictPerDay": [2,4]})
w("data/economy/prices.json", {**HEAD("Economy_and_crafting_numbers_v1_OPTION.md"),
  "currency": {"id":"mark","name":"the mark"},
  "services": {"meal":8,"lodging":10,"railFare":3,"spireGate":0,"crystalRecharge":5,"homeRentWeek":50,"homeUpgrade":[200,1500],"kitchenFee":[5,20]},
  "selling": {"shopBuyRate":0.30,"fenceBuyRate":0.20,"blackMarketTrophyRate":0.60,"sameDayResaleDrop":0.10,"resaleFloor":0.10},
  "goods": ["food","crystal","metal","cloth","medicine"],
  "supply": {"levels":["glut","normal","short","scarce","cut_off"],"mult":[0.85,1.0,1.2,1.5,2.0],"recoverDays":2,"cutOffRemovesRare":True},
  "standing": {"levels":["hostile","wary","neutral","trusted","honoured"],"mult":[None,1.15,1.0,0.9,0.8]},
  "loans": {"capByAct":[500,500,1500,4000],"weeklyInterest":0.10},
  "barter": {"bundleWorth":60,"chargedCrystalWorth":25},
  "deathCost": 0})
w("data/economy/upgrades.json", {**HEAD("Economy_and_crafting_numbers_v1_OPTION.md"),
  "weapon": [
    {"level":1,"cost":50,"needs":[["ore_scrap",2]],"wait":"now"},
    {"level":2,"cost":120,"needs":[["ore_iron",3]],"wait":"now"},
    {"level":3,"cost":300,"needs":[["ore_iron",5],["shard_cut",1]],"wait":"next_morning","needsMetalSupply":"normal"},
    {"level":4,"cost":650,"needs":[["ore_fine",3],["shard_cut",2]],"wait":"one_day","needsMetalSupply":"normal"},
    {"level":5,"cost":1200,"needs":[["ore_fine",5],["teraforge",1]],"wait":"one_day","needsMetalSupply":"normal"}],
  "armourCostMult":0.8, "repairShareOfLast":0.10, "pyreForgeDiscount":0.15,
  "resonantBench": {"slotsByQuality":[0,3],"setCost":{"chip":25,"cut":75,"flawless":200},"removeCost":0,"grade2Needs":"discipline_reader"},
  "fieldKit": [{"makes":"field_bandage","needs":[["cloth_and_hide_rough",2]]},{"makes":"torch","needs":[["timber_green",1],["cloth_and_hide_rough",1]]}],
  "notes":"Item ids in needs use grade suffixes: ore_scrap = 'Ore (scrap)'. shard_cut means any Cut shard."})

# ---------- law ----------
crimes=[("trespass",5,{}),("curfew",5,{}),("pickpocket",10,{"hotDays":3}),("theft",10,{"hotDays":3}),("lockpick",10,{"hotDays":3}),
 ("break_prop",5,{}),("break_rebuilt",15,{}),("assault",20,{}),("tavern_brawl",5,{}),("power_on_people",20,{"crowdNoticesAtOnce":True}),
 ("arson",35,{"perSpread":5,"guardSeenMult":2}),("kill_citizen",45,{"returnsNextDay":True,"districtHeatBonus":10,"bonusDays":3}),
 ("kill_guard",70,{"sendsHunters":True}),("kill_house_member",70,{"sendsHunters":True}),("free_cult_prisoner",100,{"storyOnly":True}),("treason",100,{"storyOnly":True})]
w("data/law/crimes.json", {**HEAD("Crime_and_wanted_numbers_v1_OPTION.md"),
  "crimes":[{"id":c,"heat":h,**x} for c,h,x in crimes],
  "repeatSameDistrictDay":0.25,
  "guardStandingMult":{"honoured":0.5,"trusted":0.75,"neutral":1.0,"wary":1.25,"hostile":1.5},
  "witness":{"reportSeconds":[15,30],"bellPostSpacing":80,"hushCost":[10,50]},
  "recognition":{"start":1.0,"minus":{"hood":0.30,"mask":0.50,"night":0.20,"rainOrFog":0.15,"over20m":0.30},"unknownBelow":0.40,"clothesRememberedDays":2},
  "otherLaw":{"houseStandingDropAtLevel":2,"syndicateDebtInsteadAtLevels":[1,2],"syndicateDebt":[50,300],"seatsOfPowerStartLevel":3},
  "fireBrigadeSeconds":45})
w("data/law/levels.json", {**HEAD("Crime_and_wanted_numbers_v1_OPTION.md"),
  "levels":[
   {"level":1,"name":"Noticed","heat":10,"response":"patrol_warns","loseSeconds":20,"fine":25},
   {"level":2,"name":"Wanted","heat":30,"response":"guards_2_3_nonlethal","arriveSeconds":30,"loseSeconds":45,"fine":100,"takesHotGoods":True},
   {"level":3,"name":"Hunted","heat":60,"response":"guards_4_6_sergeant","arriveSeconds":20,"loseSeconds":90,"fine":300,"cellNight":True},
   {"level":4,"name":"Manhunt","heat":100,"response":"kings_guard_2x4_officer","loseSeconds":180,"mustLeaveDistrict":True,"closesRail":True,"fine":800,"serviceOrders":5,"hearing":"council_hall"},
   {"level":5,"name":"Bounty","fromLevel4Hours":3,"decays":False,"bountyBase":300,"bountyPerKill":100,"bountyMax":2000,"payAt":"gate_ward_office"}],
  "heatDecayPerSecondUnseen":1,
  "bribe":{"shareOfFine":0.5,"needsGuardStanding":"wary","refuseChance":0.33},
  "hunters":{"roster":6,"bands":[[0,600,1],[600,1200,2],[1200,None,3]],"perDay":1,"cutPerWin":0.20},
  "fastTravelBlockedFrom":2})

# ---------- difficulty ----------
w("data/difficulty/difficulty.json", {**HEAD("Difficulty_and_accessibility_v1_OPTION.md"),
  "notes":"New rows for StealthTuning.Difficulties. Parry window is built and canon. Ward rules, puzzles, prices, placement, endings and rewards never change with difficulty.",
  "rows":{"Harsh":{"parryWindow":0.2,"damageTakenAdult":1.0,"attackTokens":2,"wardReformSeconds":7,"bossStaggerSeconds":4,"bladeWardWear":1.0,"retryHintAfterDeaths":2,"guestXp":0.40},
          "Easier":{"parryWindow":0.3,"damageTakenAdult":0.7,"attackTokens":1,"wardReformSeconds":9,"bossStaggerSeconds":5,"bladeWardWear":1.5,"retryHintAfterDeaths":2,"guestXp":0.50}},
  "changeAnyTimeOutsideFight":True,
  "ngplus":{"source":"[Oriid Direct - 16:38 - 12/02/2026]: difficulty rises slightly each playthrough, a few bonus enemies and 1-2 new items per run to keep it fresh; late runs are fast because the soul keeps everything",
    "perRun":{"enemyHealthPct":8,"enemyDamagePct":6,"capPct":40,"wardReformMaxPlus":"see Regressor tier (story thread)"},
    "bonusPerRun":{"newEnemyVariants":2,"newItems":[1,2]},
    "runCap":8,"note":"Run 1 is the first game. Run n gets (n-1) steps, capped. Difficulty choice (Harsh/Easier) still applies on top. The player's kept soul outgrows the scaling on purpose, so runs 6-8 feel overpowered"},
  "accessibility":{"seeing":["element_shapes","colourblind_presets_3","high_contrast_tells","text_size_3","subtitle_background","speaker_names","fov_slider","reduce_flashes"],
   "hearing":["offscreen_sound_marks","bellwright_beat_ring","statue_sound_tell"],
   "movingAndTiming":["slow_on_perfect_parry","aim_help","auto_pickup","hold_or_toggle","puzzle_timing_assist","one_hand_layout"],
   "thinkingAndReading":["puzzle_outlines","last_listener_text_or_summary","quest_pin_on"]}})

# ---------- heart ----------
PAIR={1:"aqua",2:"hoarfrost",3:"thrum",4:"hoarfrost",5:"dawnlight",6:"thrum",7:"aqua",8:"draw",9:"dawnlight",10:"thrum",11:"volt",12:"pyre",13:"volt",14:"hoarfrost",
 15:"thrum",16:"draw",17:"aqua",18:"volt",19:"pyre",20:"hoarfrost",21:"draw",22:"thrum",23:"pyre",24:"hoarfrost",25:None,26:"dawnlight",27:"thrum",28:"aqua",29:"dawnlight",
 30:"thrum",31:"dawnlight",32:"draw",33:None,34:"draw",35:"thrum",36:"volt",37:"aqua",38:"pyre",39:"aqua",40:"thrum",41:"draw",42:"draw",43:"dawnlight",44:"volt",45:"hoarfrost",46:"volt",47:"draw"}
TURNED={30:15,31:14,32:13}   # a later stand that can betray an earlier good one: Oriid's "save them, then threaten them" weighs -2 against the +1
rows=[]
txt=open(os.path.join(STORY,"Major_choices_v1_OPTION.md")).read()
for line in txt.splitlines():
    m=re.match(r'^\| (\d+) \| ([^|]*)\|([^|]*)\|([^|]*)\|([^|]*)\|([^|]*)\|([^|]*)\|',line)
    if not m: continue
    n,act,src,ch,g,e,ne=[x.strip() for x in m.groups()]
    a=act.lower()
    actn=0 if "prologue" in a else 6 if "epilogue" in a else int(re.search(r'\d',a).group())
    r={"id":f"major.{int(n):02d}","act":actn,"source":src,"choice":ch,
       "options":{k:v for k,v in (("good",g),("evil",e),("neither",ne)) if v}}
    # Virtue pair (the power whose virtue the choice tests), main-story gate, and turned stands. Story thread, per Oriid 16:35 ET and the systems ask.
    r["pair"]=PAIR.get(int(n))
    r["main"]=not re.match(r'(Faction|Region|City,)',src)
    if int(n) in TURNED: r["turnedFrom"]=f"major.{TURNED[int(n)]:02d}"
    rows.append(r)
w("data/story/heart.json", {**HEAD("Systems_audit_v2_OPTION.md (the Heart) + Claude/story/Major_choices_v1_OPTION.md"),
  "notes":"Private Heart: only major choices count. Small deeds, tone and crimes never touch it (they feed the public Compass). Each pick writes heart.<choiceId>=good|evil|neither.",
  "actWeight":{"0":1.0,"1":1.0,"2":1.0,"3":1.2,"4":1.4,"5":1.5,"6":1.5},
  "absoluteShare":0.75,
  "absoluteOpens":"last_10_percent_of_side_content",
  "neverLocksDialogue":True,
  "runs":{"radiant":{"goodShareAtLeast":0.75},"hollow":{"evilShareAtLeast":0.75}},
  "endingGate":{"source":"[Oriid Direct - 16:35 - 12/02/2026]; Claude/scripts/endings/ending_cycle.json","counts":"choices with main=true only","weights":{"good":1,"evil":-2,"neither":0},"turned":"an evil pick on a choice with turnedFrom, after a good pick on that earlier choice, is -2 (so the pair nets -1)","pairs":"pair names the power whose virtue the choice tests: the meters read it, the gate does not"},
  "choices":rows})

# ---------- companions ----------
base={"health":140,"speed":5.2,"damage":12}
C=[("saiya","Saiya",None,"knives",["delicacy","street_food","trade_good"],"healing",{"lantern":1,"iron":1},"soulrest_monastery_far_west","saiya_shop",["hollow_refuses_oath"]),
   ("rhen","Rhen Windmane","Electrostatic","sickle_sword",["street_food","material","weapon"],"delicacy",{"lantern":0.5,"iron":1},"soulrest_sky_sentinel_grove","clans_camp",[]),
   ("kaelin","Kaelin Windreed","Resonant","quarterstaff",["status","healing","trade_good"],"weapon",{"lantern":1,"iron":0.5},"soulrest_whispering_shrine","whispering_groves",[]),
   ("lirael","Lirael Mossvein","Aqua","spear_roots",["healing","street_food","status"],"material",{"lantern":1,"iron":0.5},"soulrest_ironroot_cathedral","verdant_veil",["leaves_if_lantern_below_15","hollow_leaves"]),
   ("wade","Wade Merrick",None,"best_sword",["weapon","material","delicacy"],"street_food",{"lantern":0.5,"iron":1},"soulrest_citadel_stair","citadel",["good_branch_only","silent"])]
LOVED={"kaelin":"grove_berries","lirael":"shrine_water","rhen":"clan_jerky","saiya":"lantern_sugar","wade":"whetstone"}   # story thread 12/02
for cid,name,pw,style,likes,dislikes,wt,rest,home,rules in C:
    w(f"data/companions/{cid}.json", {**HEAD("Claude/systems/Companion_systems_v1_OPTION.md; who they are: Claude/story/Companion_arcs_v1_OPTION.md"),
      "id":cid,"name":name,"power":pw,"fightingStyle":style,"stats":dict(base),
      "trust":{"start":{"lantern":20,"iron":40 if cid=="wade" else 20},"weights":wt},
      "gifts":{"likedGroups":likes,"dislikedGroup":dislikes,"loved":LOVED[cid],"values":{"loved":6,"liked":4,"neutral":2,"disliked":-2},"perDay":1,"cap":30},
      "soulRest":rest,"home":home,"rules":rules,
      "banter":f"Claude/scripts/companion_banter/bk_{cid}_*.json"})
w("data/companions/_rules.json", {**HEAD("Claude/systems/Companion_systems_v1_OPTION.md"),
  "trustRange":[0,100],"words":[[0,"Wary"],[30,"Steady"],[60,"Close"],[85,"Sworn"]],
  "changes":{"matchSeen":5,"matchBigChoice":10,"againstSeen":-5,"crimeSeenLantern":-3,"cityKillSeen":-10,"testPassed":15,"unseenShare":0.5},
  "oath":{"needsBeats":["need","test"],"trackAtLeast":60},
  "claimTrial":{"minutes":5,"keepsTrust":True},
  "cultRescue":{"days":3,"afterTimer":"prison_rescue_late"},
  "party":{"slots":1,"secondSlotFromAct":4},
  "banter":{"minGapSeconds":90,"onePerAreaVisitPerFile":True,"priority":["arc","danger","choice","place"],"combat":"one_callout_only"},
  "flags":["companion.<id>.met","companion.<id>.recruited","companion.<id>.test_lantern","companion.<id>.test_iron","companion.<id>.oath","companion.<id>.dead","companion.<id>.soul","companion.<id>.soul_taken","companion.<id>.left"],
  "values":["ws.companion.<id>.lantern","ws.companion.<id>.iron","ws.companion.<id>.beat","ws.companion.<id>.oath_track","ws.companion.<id>.gift_day","ws.party.slot1","ws.party.slot2"]})

# ---------- bosses ----------
B=[("keeper_cinder_warden","The Cinder Warden","keeper","thrall_warden",1500,3,"Kinetic",{"bladeOnlyWard":True,"arena":[{"piece":"brazier","count":6,"effect":"heal_ward"}]},"pyre",["lamp_slam","drink_fire","brazier_relight","cinder_rush"]),
 ("keeper_rime_bride","The Rime Bride","keeper","thrall_warden",1600,3,"Aqua",{"arena":[{"piece":"input_replay","count":1,"effect":"copy_one_beat_late"}]},"hoarfrost",["mirror_step","ice_lance","copy_cast","frost_veil"]),
 ("keeper_linesman","The Linesman","keeper","thrall_warden",1900,3,"Aqua",{"arena":[{"piece":"switch","count":6,"effect":"heal_ward"}]},"volt",["line_whip","arc_jump","switch_flip","ring_surge"]),
 ("keeper_drowned_mercy","The Drowned Mercy","keeper","thrall_hulk",2000,3,"Thermal",{"altWin":{"id":"cleanse_sores","count":5}},"aqua",["undertow","sore_burst","tide_wall","drown_hold"]),
 ("keeper_bellwright","The Bellwright","keeper","thrall_warden",2300,3,"Kinetic",{"arena":[{"piece":"bell","count":3,"effect":"rhythm_pattern"}]},"thrum",["toll","double_toll","rattle_wave","silence"]),
 ("keeper_last_listener","The Last Listener","keeper","none",0,0,None,{"noBossBar":True,"storyOnly":True},"draw",[]),
 ("keeper_kings_shadow","The King's Shadow","keeper","thrall_warden",3000,3,"Resonant",{"arena":[{"piece":"light_cycle","count":1,"effect":"breaks_count_in_light"}]},"dawnlight",["shadow_step","crown_fall","eclipse","last_order"])]
for bid,name,kind,body,hp,tier,ward,extra,lab,moves in B:
    d={"id":bid,"name":name,"kind":kind,"body":body,"health":hp,"tier":tier,"startWard":ward,"reformMax":3 if tier==3 else 0,"staggerSeconds":4,
       "phases":[{"stage":i,"addMove":m} for i,m in enumerate(moves)],
       "music":{"intro":f"mus_keeper_{lab}_in","firstBreak":f"mus_keeper_{lab}_full","reform":"stg_ward_turn","finisher":"stg_finisher"} if tier else {},
       "onWin":[f"labyrinth.{lab}.keeper"],"rewards":[f"{lab}_tier_1"],
       "retry":{"shrine":f"{lab}_keeper_door","hintAfter":2,"assistAfter":4}}
    d.update(extra); w(f"data/bosses/{bid}.json",{**HEAD("Claude/systems/Boss_data_spec_v1_OPTION.md"),**d})
P=[("almoner","The Almoner","Kinetic","Resonant",["ledger_call","hostage_bind","alms_storm","debt_chain"]),
   ("shepherd","The Shepherd","Resonant","Gravitational",["crook_bind","release_warden","herd_call","chain_hulk"]),
   ("mender","The Mender","Thermal","Aqua",["skirler_flock","regrow_warden","sludge_spray","stitch"]),
   ("reader","The Reader","Aqua","Electrostatic",["read_clause","copy_power","seal_word","unwrite"]),
   ("chandler","The Chandler","Kinetic","Thermal",["lamps_out","false_dawn","wick_lash","light_drink"]),
   ("vestal","The Vestal","Thermal","Kinetic",["blade_vow","circle_close","punish_rush","last_rite"])]
for pid,name,ward,edge,moves in P:
    w(f"data/bosses/hunt_{pid}.json",{**HEAD("Claude/systems/Boss_data_spec_v1_OPTION.md; Claude/story/Priest_hunts_v1_OPTION.md"),
      "id":f"hunt_{pid}","name":name,"kind":"priest","body":"cultist","health":2400,"tier":3,"startWard":ward,"edgePower":edge,"reformMax":3,"staggerSeconds":4,
      "withdrawAt":0.25,"chase":f"chase_{pid}","phases":[{"stage":i,"addMove":m} for i,m in enumerate(moves)],
      "music":{"intro":f"mus_priest_{pid}_in","firstBreak":"mus_priest_full","reform":"stg_ward_turn","finisher":"stg_finisher"},
      "onWin":[f"campaign.priest.dead.{pid}"],"onLetGo":[f"campaign.priest.spared.{pid}"],
      "rewards":["grammar_piece","standing_guard_1"],"retry":{"shrine":f"hunt_{pid}_shrine","hintAfter":2,"assistAfter":4}})
w("data/bosses/army_wade.json",{**HEAD("Boss_data_spec_v1_OPTION.md"),"id":"army_wade","name":"Wade Merrick","kind":"army","body":"cultist","health":2000,"tier":2,"startWard":"Gravitational","reformMax":0,"staggerSeconds":4,"silent":True,
  "phases":[{"stage":0,"addMove":"formation_call"}],"music":{"intro":"mus_wade_in","firstBreak":"mus_wade_full","finisher":"stg_finisher"},"onWin":["campaign.wade.first_meeting"],"rewards":[],"retry":{"shrine":"wade_field","hintAfter":2,"assistAfter":4}})
w("data/bosses/archon_cassius.json",{**HEAD("Boss_data_spec_v1_OPTION.md"),"id":"archon_cassius","name":"Cassius","kind":"archon","body":"cultist","health":4500,"tier":3,"startWard":"per_build","reformMax":3,"finalWard":"celestial","staggerSeconds":4,
  "extraPatternPerLivingPriest":True,"phases":[{"stage":i,"addMove":m} for i,m in enumerate(["first_war_blade","priest_pattern","seal_pull","celestial_mantle"])],
  "music":{"intro":"mus_cassius_in","firstBreak":"mus_cassius_full","reform":"stg_ward_turn","finisher":"stg_finisher"},"onWin":["campaign.cassius.dead"],"rewards":[],"retry":{"shrine":"core_door","hintAfter":2,"assistAfter":4}})
for hid,name,tier,ward,region in [("thunderhoof","Thunderhoof",2,"Electrostatic","endless_reach"),("azure_drake","The Azure Drake",3,"Aqua","azure_expanse")]:
    w(f"data/bosses/hunt_{hid}.json",{**HEAD("Boss_data_spec_v1_OPTION.md"),"id":f"hunt_{hid}","name":name,"kind":"hunt","body":"beast","health":2500 if tier==3 else 1800,"tier":tier,"startWard":ward,
      "reformMax":3 if tier==3 else 0,"staggerSeconds":4,"region":region,"phases":[{"stage":0,"addMove":f"{hid}_charge"}],"onWin":[f"hunt.{hid}.done"],"rewards":["trophy_"+hid],"retry":{"shrine":f"{region}_waystone","hintAfter":2,"assistAfter":4}})
print(len(items),"items;",len(rows),"major choices")
