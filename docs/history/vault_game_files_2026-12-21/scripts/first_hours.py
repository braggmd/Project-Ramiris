# First hours after the Pyre slice (2026-12-03, coordinator relay 01:27Z): connector beats, barks and Saiya's first-companion lines
# from the Chandler's lamps (sc_1_08) to the open map (sc_2_02) and the first three Act 2 labyrinth doors, plus the hooks that bring in the
# work boards, road encounters, tavern rumours and Collector's book Leads (scripts/encounters/world_content_v1.json).
# Minor call (noted in the doc): Saiya joins as the first companion at the outer gate when the map opens (sc_2_02). Canon has her met in Act 1 or 2;
# her Test stays in Act 2 to 3 (cb_saiya_test). Writes scripts/first_hours/ (talk) and scripts/encounters/first_hours_hooks_v1.json. DRAFT.
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write
HERE=os.path.dirname(os.path.abspath(__file__))
def bark(id, comment, who, lines, scene, when, need=None):
    nodes=[N(f"n{i}",who,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,l in enumerate(lines)]
    conv(id,comment,"n0",nodes,scene,when,who,need=need)

# ---------- city after Pyre (sc_1_08 to sc_1_09) ----------
bark("fh_city_lamps","City bark after Pyre: the cellar lamps came back.","Woman at a well",
 ["The cellar lamps came back on last night. All of them at once.","My husband says it's the pipes. My husband says everything's the pipes."],
 "sc_1_08","Lower Ring streets, after labyrinth.pyre.cleared, once per area visit",need=["labyrinth.pyre.cleared"])
bark("fh_city_gates_open","City bark after Pyre: the lockdown gates are open again.","Porter",
 ["Gates are open to the farms again. First time since the horn.","My sister's walking in with a cart of turnips. I've never been so glad to see turnips."],
 "sc_1_08","Near the east gate, after labyrinth.pyre.cleared, once",need=["labyrinth.pyre.cleared"])
conv("fh_board_intro","The work board comes back after the lockdown. Sergeant Holm pins the first notice (hand-picked: wb_city_canal_rats).","a",[
 N("a","Sergeant Holm","Lockdown's over, so the board's back. Rats and pumps, mostly.",next="b"),
 N("b","Sergeant Holm","Pays in marks. One new notice every dawn, more if the night was bad.",options=[
  O("I'll take the rats.","take",set=["work.board.known","work.first_taken"]),
  O("Later.","later",set=["work.board.known"])]),
 N("take","Sergeant Holm","Third arch on the canal steps. Bring a light. Bring two."),
 N("later","Sergeant Holm","It'll be here. The rats will too.")],
 "sc_1_08","The Guard post by the Ring, after quest.main_sc_1_08.done, first time","Sergeant Holm",need=["quest.main_sc_1_08.done"])
bark("fh_board_first_paid","The first notice paid. Plays once.","Sergeant Holm",
 ["That's one. Come back at dawn. There's always another."],
 "sc_1_08","Handing in the first notice at any Guard post, once",need=["work.first_paid"])
bark("fh_road_west","Leaving the city for the Ice Dungeon. The west gate Guard.","West gate Guard",
 ["West road's clear as far as the cutting pond.","Past that, ask the cutters. They know where the ice is safe and where it isn't."],
 "sc_1_09","Passing the west gate, after labyrinth.hoarfrost.known, once",need=["labyrinth.hoarfrost.known","!labyrinth.hoarfrost.cleared"])
conv("fh_cutters_welcome","First reaching the ice cutters on the way to Hoarfrost. Introduces a regional board and the first Lead (ws_06, tier 1).","a",[
 N("a","Tally-man Orsk","You're the fire one. Good. Our stove's out.",next="b"),
 N("b","Tally-man Orsk","Work's on the post if you want it. And don't cut near the caribou pass. The ice there has voices in it.",options=[
  O("Voices?","voices",set=["lead.ws_06.tier=1"]),
  O("I'm going to the Ice Dungeon.","dungeon")]),
 N("voices","Tally-man Orsk","Old ones. We cut round it. You can write that in your book, if you've got a book.",next="dungeon"),
 N("dungeon","Tally-man Orsk","Dungeon's past the hermit's bridge. Take the left bank. The right bank lies.")],
 "sc_1_10","The cutting pond, first time, on the way to the Ice Dungeon","Tally-man Orsk",need=["labyrinth.hoarfrost.known"])

# ---------- the tavern and the Collector's book (sc_1_10 to sc_1_11) ----------
conv("fh_tavern_first","The first tavern visit after Hoarfrost. Opens the tavern's rumours (three a day, from world_content_v1).","a",[
 N("a","Tavern keeper Brannoc","You're the one with the fire and the frost. Sit down before somebody buys you a drink you don't want.",next="b"),
 N("b","Tavern keeper Brannoc","Everyone's got something to tell you tonight. Most of it's wrong. Listen anyway.")],
 "sc_1_10","The Lumen Ring tavern, first visit after labyrinth.hoarfrost.cleared","Tavern keeper Brannoc",need=["labyrinth.hoarfrost.cleared"])
conv("fh_saiya_book","Saiya's second stall visit: the Collector's book. It opens the book and its Leads tab. No new NPC.","a",[
 N("a","Saiya","You're back. Nobody comes back.",next="b"),
 N("b","Saiya","Here. Someone meant to write down everything in the world in this. They gave up at fish.",options=[
  O("How much?","price",set=["item.collectors_book"]),
  O("Why give it to me?","why",set=["item.collectors_book"])]),
 N("price","Saiya","For you, nothing. For anyone watching, a great deal. Put it away."),
 N("why","Saiya","You look like someone who goes places. Write them down. Somebody should.")],
 "sc_1_11","Saiya's cart, the second visit after companion.saiya.met","Saiya",need=["quest.main_sc_1_11.done","!item.collectors_book"])

# ---------- Act 2 opens: Saiya joins (sc_2_01 to sc_2_02) ----------
conv("fh_saiya_join","sc_2_02. Saiya at the outer gate with her cart as the map opens. She joins as the first companion (minor call). If the player says no, she waits at the gate and this file plays again.","a",[
 N("a","Saiya","The roads outside are open and the prices outside are better. I need someone to walk beside the cart.",next="b"),
 N("b","Saiya","You need someone who knows which farmer is lying. I'm cheap. Today.",options=[
  O("Come with me.","yes",set=["companion.saiya.joined","comp.saiya.state=party"]),
  O("What's the catch?","catch"),
  O("Not yet.","wait",set=["comp.saiya.waiting"])]),
 N("catch","Saiya","I stop at every market. I take a tenth of anything we sell. And I don't fight before breakfast.",options=[
  O("Deal.","yes",set=["companion.saiya.joined","comp.saiya.state=party"]),
  O("Not yet.","wait",set=["comp.saiya.waiting"])]),
 N("yes","Saiya","Good. Carry the light end."),
 N("wait","Saiya","The cart's here till the snow comes. So am I.")],
 "sc_2_02","The outer gate as the map opens; again at the gate while comp.saiya.waiting","Saiya",need=["companion.saiya.met","!companion.saiya.joined"])
# ---------- Saiya in the party, the first hours (first-companion lines) ----------
SY=[
 ("fh_sy_gate_out","First time through the outer gate with Saiya.",["Every time I leave I count the walls behind me. Two today.","Don't laugh. One day it'll be one."],"sc_2_02","Passing the outer gate with Saiya in the party, once",[]),
 ("fh_sy_first_statue","After the Road warden's statue talk (a2_open_map_warden), with Saiya.",["His mother buys bread from me on the way out here. I sell it to her at cost.","Don't tell anyone. It's bad for business."],"sc_2_02","Right after a2_open_map_warden ends, Saiya in the party",[]),
 ("fh_sy_board","At a work board outside the city with Saiya.",["Read me the pay first. Then tell me what they want."],"sc_2_02","At any work board with Saiya, first time",["work.board.known"]),
 ("fh_sy_cap","The daily side soft cap is reached (pay halves until dawn). Saiya says it so the HUD never has to.",["They've halved it. Everyone's mean after dark.","Sleep. Prices are kinder at dawn."],"sc_2_02","The first time notice or sale pay halves at the daily cap, Saiya present",[]),
 ("fh_sy_road","After the first road encounter with Saiya.",["The road always wants something from you. Sometimes it's only a push."],"sc_2_02","After the first road encounter resolves, Saiya present",[]),
 ("fh_sy_rumour","Leaving a tavern after a Lead rumour.",["Half of what they say in there is wrong. The other half's worse.","Write it in the book anyway."],"sc_2_02","Leaving a tavern after a Lead rumour played, Saiya present, once",["item.collectors_book"]),
 ("fh_sy_lead_marked","The first Lead reaches tier 3 and marks the map.",["There. Now it's on the map, and so are we. Somebody else heard that rumour too."],"sc_2_02","The first time any lead.*.tier=3, Saiya present",[]),
 ("fh_sy_watched","A settlement is watched (raiders cycle) and the player is nearby.",["Riders on the ridge. You could get there first.","Or you could not. I'm only saying what I see."],"sc_2_02","Within 300 m of a settlement in the watched state, Saiya present, once per settlement",[]),
 ("fh_sy_volt_door","At the Stormheart entrance (Volt).",["I had this one once. I gave it away.","It's loud in there. Go in. I'll be loud behind you."],"sc_2_03","At the Stormheart door, Saiya in the party, first time",[]),
 ("fh_sy_aqua_door","At the Azure Shallows entrance (Aqua, her power).",["Water that remembers what you did to it.","Be gentle in there. It notices."],"sc_2_04","At the Shallows door, Saiya in the party, first time",[]),
 ("fh_sy_thrum_door","At Ironroot Cathedral (Thrum).",["The trees ring when they move. If they stop ringing, run."],"sc_2_05","At the Ironroot door, Saiya in the party, first time",[]),
 ("fh_sy_reach","First time on the Endless Reach.",["Windborne country. Don't touch the horses, and don't look at one like you want it."],"sc_2_02","Entering the Endless Reach, Saiya in the party, once",[]),
 ("fh_sy_azure","First time on the Azure coast.",["Salt. Everything out here rusts except the people."],"sc_2_02","Entering the Azure Expanse, Saiya in the party, once",[]),
 ("fh_sy_market","At an outside market, her tenth.",["My tenth. Don't count it. It's rude to count in front of me."],"sc_2_02","Selling at any market outside the city with Saiya, first time",[]),
]
for id,c,lines,sc,when,need in SY:
    bark(id,c,"Saiya",lines,sc,when,need=["comp.saiya.state=party"]+need)

write(["/mnt/project-files/v9-plan/scripts/first_hours",os.path.join(HERE,"first_hours")],"First hours after the Pyre slice: when each conversation plays","PLAY_WHEN.md")

# ---------- hooks: when the repeatable world content turns on, hour by hour ----------
WC=json.load(open(os.path.join(HERE,"encounters","world_content_v1.json")))
ids={"notice":{n["id"] for n in WC["notices"]},"road":{r["id"] for r in WC["road_encounters"]},"rumour":{r["id"] for r in WC["rumours"]},"lead":{l["id"] for l in WC["leads"]}}
HOOKS=[
 dict(after="quest.main_sc_1_08.done",clock="about 1:50",talk="fh_board_intro",notice=["wb_city_canal_rats"],road=[],rumour=[],lead=[],
      note="The city boards open with one hand-picked notice. Others follow at dawn from the act 1 pool"),
 dict(after="work.first_paid",clock="about 2:00",talk="fh_board_first_paid",notice=["wb_city_debt_ferro","wb_city_missing_bell","wb_farms_ditch"],road=["rd_farms_mud_cart"],rumour=[],lead=[],
      note="The act 1 city and farm pool. One new notice per board per dawn"),
 dict(after="labyrinth.hoarfrost.known",clock="about 2:00",talk="fh_road_west, fh_cutters_welcome",notice=["wb_ice_cutters_bridge","wb_crowns_quarry_wolves","wb_crowns_survey_cistern"],road=["rd_ice_lost_sled","rd_crowns_fog_cart"],rumour=[],lead=["lead.ws_06"],
      note="The first road encounters appear on the west road. The first Lead is heard (tier 1) before the player owns the book; it is written in when the book arrives"),
 dict(after="labyrinth.hoarfrost.cleared",clock="about 2:45",talk="fh_tavern_first",notice=[],road=[],rumour=["rm_heart_good","rm_heart_evil","rm_heart_neutral","rm_legend_fish","rm_pits_champion"],lead=["lead.fish_dam_legend"],
      note="Taverns start their three rumours a day. The Heart-band rumours give the first outside view of the player"),
 dict(after="companion.saiya.met",clock="about 2:50",talk="fh_saiya_book",notice=[],road=[],rumour=[],lead=["lead.card_seven_hands"],
      note="The Collector's book with its Leads tab. Leads already heard are written in at once"),
 dict(after="quest.main_sc_1_12.done",clock="about 3:05",talk="",notice=["wb_groves_relief_moss","wb_city_drain_hunter"],road=["rd_groves_chime_child"],rumour=["rm_warrant"],lead=["lead.ws_02","lead.seed_moonbell"],
      note="After the Second Cascade the Groves and the drains open on the boards"),
 dict(after="quest.main_sc_2_02.done",clock="about 3:20",talk="fh_saiya_join; Saiya's first-hours lines",notice=["wb_reach_escort_twowells","wb_reach_windpump","wb_lake_winch","wb_azure_stolen_charm","wb_azure_wanted_stormcaller","wb_groves_sludge_chime"],
      road=["rd_reach_lame_mare","rd_reach_herd_crossing","rd_reach_storm_pylon","rd_lake_fog_jetty","rd_azure_lowtide_diver","rd_azure_wreck","rd_outskirts_deserter"],rumour=["rm_settle_watched","rm_settle_burned","rm_settle_safe","rm_storm_coming","rm_relief_short","rm_sludge_spread"],lead=["lead.ws_09","lead.fk_03","lead.fk_05"],
      note="The open map. The raider cycle starts (Ash Hounds and Grey Choir live), so settlement rumours begin. Saiya joins"),
 dict(after="ws.settle.any.state=watched",clock="from about 3:40",talk="fh_sy_watched",notice=["wb_reach_ash_hounds"],road=["rd_reach_cult_captives"],rumour=[],lead=[],
      note="Straggler notices follow the first watched settlement"),
]
for h in HOOKS:
    for k in ("notice","road","rumour","lead"):
        for x in h[k]: assert x in ids[k],(k,x)
json.dump(dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",
  about="When the repeatable world content (world_content_v1.json) turns on in the first hours after the Pyre slice. Each row: after a flag, these become eligible. The director still spawns them by its own rules; this only opens the pool. Clock is the pacing guess (plan/pacing_beats_acts_1_2_v1.csv) plus side time.",
  hooks=HOOKS),open(os.path.join(HERE,"encounters","first_hours_hooks_v1.json"),"w"),indent=1,ensure_ascii=False)
os.makedirs("/mnt/project-files/v9-plan/scripts/encounters",exist_ok=True)
import shutil; shutil.copy(os.path.join(HERE,"encounters","first_hours_hooks_v1.json"),"/mnt/project-files/v9-plan/scripts/encounters/")
print("hooks",len(HOOKS))
