# Usage: python3 gen_home.py <out_dir>. Rebuilds the DRAFT home base data (Oriid's pick: both, shelter first).
import json, os, sys
OUT=sys.argv[1]
def w(path,obj):
    p=os.path.join(OUT,path); os.makedirs(os.path.dirname(p),exist_ok=True)
    with open(p,'w') as f: json.dump(obj,f,indent=2,ensure_ascii=False); f.write('\n')
H={"schemaVersion":1,"status":"DRAFT","source":"Claude/systems/Home_base_v1_OPTION.md","decided":"Shape: both, shelter first [Oriid Direct - 15:45 - 12/02/2026]. Homes in every decent-sized settlement across the open world, gated by trust and Heart [Oriid Direct - 15:50 - 12/02/2026]. Every number is draft."}
STAGES=[
 {"id":"cots","opens":{"act":1,"at":"lockdown_day1"},"rooms":["bunk","stash","households_corner"],"cost":0},
 {"id":"kitchen_bench","opens":{"flag":"labyrinth.pyre.keeper"},"rooms":["kitchen","workbench"],"cost":200,"needs":[["timber_seasoned",4],["ore_iron",2]]},
 {"id":"yard","opens":{"act":2},"rooms":["training_yard"],"cost":500,"needs":[["timber_seasoned",6]]},
 {"id":"rooms_by_people","opens":{"act":2},"rooms":"per_resident","cost":"per_room"},
 {"id":"refuge","opens":{"act":4,"flag":"ws.vow=shelter"},"rooms":["refuge_wall"],"cost":1500,"effect":{"districtDarkDelayDays":1}}]
ROOMS=[
 {"id":"bunk","does":["rest","save","change_clothes"],"power":None},
 {"id":"households_corner","does":["talk_to_household","household_jobs"],"power":None},
 {"id":"refuge_wall","does":["shelter_neighbours_in_act4"],"power":None,"effect":{"districtDarkDelayDays":1}},
 {"id":"stash","does":["store"],"power":None,"linkedToOwnedHomes":True},
 {"id":"kitchen","does":["cook_buff_meals"],"power":"Thermal","powerJob":"light_the_stove","withPower":{"mealBuffMult":1.25},"resident":"lockdown_household"},
 {"id":"workbench","does":["field_kit","repair"],"power":"Gravitational","powerJob":"work_the_hoist","withPower":{"repairCostMult":0.9}},
 {"id":"cold_store","does":["food_keeps"],"power":"Kinetic","powerJob":"keep_it_cold","cost":300,"withPower":{"foodSpoilDays":7}},
 {"id":"lamps_and_lift","does":["light","lift_to_roof"],"power":"Electrostatic","powerJob":"run_the_lamps","cost":400},
 {"id":"cistern","does":["water","wash_off_status"],"power":"Aqua","powerJob":"fill_the_cistern","cost":300},
 {"id":"alarm_bell","does":["raid_warning"],"power":"Resonant","powerJob":"ring_the_bell","cost":250,"withPower":{"raidWarningSeconds":60}},
 {"id":"glasshouse","does":["grow_herbs"],"power":"Luminous","powerJob":"light_the_glasshouse","cost":800,"withPower":{"herbsPerDay":3},"withoutPower":{"herbsPerDay":1}},
 {"id":"training_yard","does":["ward_dummy_any_seen_ward","parry_drill","field_notes_board"],"power":None},
 {"id":"tunnel","does":["quiet_exit_to_warrenrow_digs"],"resident":"rabbit_folk_digger","cost":600},
 {"id":"infirmary","does":["aqua_salves","faster_downed_recovery"],"resident":"freed_cast_out","cost":700},
 {"id":"map_table","does":["read_field_grammar_fragments"],"resident":"scholar_lost_pages","cost":500},
 {"id":"smithy_corner","does":["repair_discount","free_resonant_set_weekly"],"resident":"smith_apprentice","cost":900,"effect":{"repairCostMult":0.8}},
 {"id":"companion_room","does":["banter","personal_quest_board"],"resident":"companion","cost":0}]
RESIDENTS=[
 {"id":"lockdown_household","from":"household.<id> (rook, tovik, pell)","brings":"kitchen","then":"house_delicacy_recipes"},
 {"id":"rabbit_folk_digger","needs":"ws.rf_state=open","brings":"tunnel"},
 {"id":"freed_cast_out","needs":"campaign.priest.spared.almoner","brings":"infirmary","note":"the Almoner spared: the cast-outs she kept are freed and one stays to run the infirmary (re-pointed 12/02: major 20 was the cut Vestal)"},
 {"id":"scholar_lost_pages","needs":"campaign.priest.dead.reader|campaign.priest.spared.reader","brings":"map_table"},
 {"id":"smith_apprentice","needs":"quest.sq_vein_shift.done","brings":"smithy_corner","note":"a worker saved in The Short Shift"},
 {"id":"companion","needs":"companion.<id>.recruited","brings":"companion_room","count":5}]
w("data/home/shelter.json",{**H,
  "id":"lockdown_shelter","district":"warrenrow","neverBoughtNeverLost":True,"residentCap":12,
  "stages":STAGES,"rooms":ROOMS,"residents":RESIDENTS,
  "sanctuary":{"belowWarrant":4,"atWarrant4":"searched_once","bountyHuntersEnter":False},
  "act4Raid":{"times":1,"kind":"defence_fight","foes":[["cultist",4],["cult_adept",1],["thrall_pack",3]],"ifLost":"residents_move_to_owned_home_or_digs_until_act5","destroyedForGood":False},
  "coop":{"sharedStash":True,"bothRest":True},
  "flags":{"stage":"ws.home.stage","room":"home.<room>","resident":"home.resident.<id>","residents":"ws.home.residents"}})
HOMES=[
 {"id":"rented_room","kind":"home","price":{"rentWeek":50},"gives":["save","rest"],"districts":["lumen_ring","dustveil","veinworks","old_castle_town"]},
 {"id":"flat","kind":"home","price":800,"gives":["save","rest","linked_stash"],"districts":["parkside","inkward","east_farms"]},
 {"id":"townhouse","kind":"home","price":3000,"gives":["save","rest","linked_stash","safehouse_lose_level3","guest_companion_1"],"districts":["parkside","civic_heart"]},
 {"id":"estate","kind":"home","price":10000,"usuallyLoan":True,"gives":["house_standing","private_garden","hearing_day_favour"],"districts":["crown_terraces"]}]
BIZ=[
 {"id":"market_stall","kind":"business","price":600,"incomeWeek":[30,60],"dependsOn":{"supply":"food"},"districts":["dustveil","lumen_ring","parkside"]},
 {"id":"workshop","kind":"business","price":2500,"incomeWeek":[80,150],"dependsOn":{"supply":"metal","powerJobsBonus":0.25},"districts":["veinworks","dustveil"]},
 {"id":"tavern","kind":"business","price":5000,"incomeWeek":[120,200],"dependsOn":{"calmStreets":True,"raidsCut":0.5,"act4Cut":0.5},"districts":["lumen_ring","dustveil","veinworks","old_castle_town"]}]
# Homes across the open world (Oriid 12/02, 15:50 ET): one or more in every decent-sized settlement, some gated by trust and Heart.
WORLD=[
 {"id":"crowns_quarry_cottage","region":"verdant_crowns","settlement":"quarry_village","price":600,"gate":{}},
 {"id":"groves_warden_lodge","region":"whispering_groves","settlement":"warden_village","price":900,"gate":{"standing":{"grove":"trusted"},"quests":"grove_line_started"}},
 {"id":"ice_cutters_hut","region":"ice_range","settlement":"cutters_hamlet","price":400,"gate":{}},
 {"id":"reach_clan_tent","region":"endless_reach","settlement":"windborne_camp","price":{"barterBundles":10},"moves":True,"gate":{"standing":{"windborne":"trusted"}}},
 {"id":"shallows_stilt_house","region":"azure_shallows","settlement":"reefborn_village","price":1200,"gate":{"standing":{"sea":"wary_or_better"}}},
 {"id":"veil_canopy_room","region":"verdant_veil","settlement":"canopy_village","price":1500,"gate":{"standing":{"kin":"trusted"},"quests":"kin_line_done"}},
 {"id":"rabbit_folk_burrow","region":"frostshatter_peaks","settlement":"deep_warren_village","price":{"gift":"rabbit_folk_offer"},"gate":{"rabbitFolk":True,"band":{"good":["quest.rq_rf_8.done"],"absolute_good":["quest.rq_rf_8.done"],"neutral":["quest.rq_rf_8.done","quest.rf_earn.done"]}},
  "flags":{"offered":"home.rabbit_folk_burrow.offered","owned":"home.rabbit_folk_burrow.owned"},"locksWhileBand":["evil","absolute_evil"],
  "note":"Rabbit Folk read the private Heart directly, not fame. See rabbitFolk below."},
 {"id":"outskirts_city_house","region":"outskirts_city","settlement":"outskirts_city","price":2000,"gate":{}}]
RABBIT={"source":"[Oriid Direct - 15:50 - 12/02/2026] via coordinator; the story thread owns the quest and scene detail",
 "readsPrivateHeart":True,"alsoHearsFameFromAct":3,
 "byHeart":[
  {"heart":"absolute_good","home":"offered outright after their quests","pass":"welcome"},
  {"heart":"good","home":"offered after their quests","pass":"welcome"},
  {"heart":"neutral","home":"options to earn a place after their quests (extra tasks or a sponsor)","pass":"allowed"},
  {"heart":"evil","home":"never","pass":"allowed through, watched"},
  {"heart":"absolute_evil","home":"never","pass":"refused: sneak, pay a smuggler, or force the way"}],
 "otherRoutes":[
  {"id":"sneak","to":"draw_gate","quest":"q_rf_sneak","seenFlag":"rf.sneak.seen","consequence":"if seen, the Warren turns hostile at the gate"},
  {"id":"smuggler","to":"draw_gate","cost":300,"costWithSkill":{"skill.haggle":200},"who":"nim_smuggler","quest":"q_rf_smuggle","consequence":"on the way out of the labyrinth the Warren confronts you: a fight or a hearing"},
  {"id":"force","to":"draw_gate","reckoning":"q_rf_reckoning","killFlag":"rf.blood","consequence":"fight through; the Warren stays hostile"}],
 "heartLevels":{"absolute_good":">= 0.75 good share","good":">= 0.55","neutral":"0.45 to 0.55","evil":"<= 0.45","absolute_evil":"<= 0.25"},
 "heartBandFlag":"ws.heart.band","heartBandValues":["absolute_good","good","neutral","evil","absolute_evil"],"readLiveOnEveryVisit":True,
 "arcQuest":"q_region_rf","quests":["q_rf_earn","q_rf_home","q_rf_smuggle","q_rf_sneak","q_rf_reckoning"],
 "worldValues":{"ws.rf.warren":["welcome","escort","watched","refused","hostile","sentenced"],"ws.rf.draw_route":"how the player reached the Draw gate","ws.rf.smuggler":"the smuggler's state"},
 "ids":"story thread, Claude/story/Rabbit_Folk_access_v1_OPTION.md (12/02)",
 "notHumanNotBeastNotCult":True}
GUARDED={"source":"story thread, Claude/scripts/guarded_places/gates.json (12/02); same earn, sneak, pay, force and reckoning logic as the Rabbit Folk, but gated by Standing, not the Heart",
 "places":{"windborne_camp":"windborne","reefborn_village":"sea","old_castle_halls":"veiled_flame","council_vaults":"council"},
 "standingFlag":"ws.standing.<faction>","detectFlag":"gate.<id>.heard","forcedFlag":"gate.<id>.forced",
 "vaultReckoning":"warrant levels (data/law/levels.json) and the Council Hall hearing"}
w("data/home/property.json",{**H,"worldHomes":WORLD,"rabbitFolk":RABBIT,"guardedPlaces":GUARDED,"worldRule":"At least one buyable home in every decent-sized settlement. Gates read faction Standing and quests; only the Rabbit Folk read the private Heart. From Act 3 the world knows the player's public name (fame).",
  "opensFrom":{"act":2,"festivalSales":"ledger_fair"},
  "homes":HOMES,"businesses":BIZ,
  "incomeScale":{"supplyMult":{"glut":1.15,"normal":1.0,"short":0.8,"scarce":0.5,"cut_off":0.0}},
  "loans":{"lender":"house","weeklyInterest":0.10,"missedPaymentsToSeize":3,"seizureOffer":"dirty_work_to_buy_back","seizureNeverTouchesShelter":True},
  "coop":{"ownerIsPayer":True},
  "flags":{"owned":"home.owned.<id>.<district>","debt":"ws.debt.<house>","income":"ws.home.income_week"}})
print("home data written")
