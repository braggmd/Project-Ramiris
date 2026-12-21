# The ending cycle: seven real endings, the Unmaking (everyone dies), and the ultimate ending after seven regressions.
# From Oriid's note [Oriid Direct - 16:32 - 12/02/2026], relayed by the coordinator. Design note: Claude/story/Ending_cycle_v1_OPTION.md.
# Builds on endings/ending_places.json (places and acts), endings/world_after.json (world states) and endings/new_game_plus.json.
# The power-per-ending carry: [Oriid via card - 16:35 - 12/02/2026] ("Each ending keeps its own power").
import json, os
END=[
 {"n":1,"id":"ascension","name":"Ascension","place":"stair_of_seven","heart":"good","when":"Best ready (seven King's Trials, Field Grammar 100, the seven own steps) and the player climbs","power":"dawnlight","virtue":"Patience","why":"He waited centuries for someone to finish his sentence; the player finishes it","was":"best, ascender=player"},
 {"n":2,"id":"saiyas_ascension","name":"Saiya's Ascension","place":"stair_of_seven","heart":"good","when":"Best ready and Saiya sworn and mastered; the player gives her the First King's light","power":"aqua","virtue":"Kindness","why":"Saiya's own power, and the kindness of letting someone else carry it","was":"best, ascender=saiya"},
 {"n":3,"id":"the_watch","name":"The Watch","place":"seal_stone","heart":"good","when":"Not Best; Field Grammar at least 60; the player is the vessel","power":"volt","virtue":"Diligence","why":"The vessel keeps watch for ever, as the First King did","was":"good, vessel=player"},
 {"n":4,"id":"the_parting","name":"The Parting","place":"seal_stone","heart":"good","when":"Not Best; Field Grammar at least 60; a sworn companion is the vessel","power":"hoarfrost","virtue":"Chastity","why":"Letting someone you love go without owning them","was":"good, vessel=companion"},
 {"n":5,"id":"redemption","name":"Redemption","place":"black_seam","heart":"evil","when":"An evil run; the player walks in with empty hands","power":"draw","virtue":"Humility","why":"The proud give up the self","was":"redemption"},
 {"n":6,"id":"iron_seal","name":"The Iron Seal","place":"iron_ring","heart":"evil","when":"An evil run; the player pays with a group of strong-willed people","power":"thrum","virtue":"Charity (its sin, Greed)","why":"Taking the strongest for yourself","was":"iron"},
 {"n":7,"id":"damnation","name":"Damnation","place":"tether_line","heart":"evil","when":"An evil run; the player puts out half the city","power":"pyre","virtue":"Temperance (its sin, Gluttony)","why":"Consuming the city to feed one fight","was":"damnation (the player dies; the save ends)"}]
UNMAKING={"n":8,"id":"the_unmaking","name":"The Unmaking","place":None,"heart":"any",
 "when":["At the window room no place can answer: Field Grammar under 60, Best not ready, and the run is not evil. The Celestial stops playing",
         "Or the city is already lost: every Ring district lost in the District Price (Act 4)",
         "Or the seal breaks at full strength (four or more priests alive at the Act 4 seal break) and Overtime is lost"],
 "what":"The Celestial wins. Through the window the green goes black from the edge in. Everyone dies, and reality folds like paper (Oriid 16:23). The player is last",
 "carry":"No power. The next regression starts with ngplus.seen.the_unmaking: the false moon is a little closer in every night sky",
 "warning":"The game warns twice before it can happen: Kaelin (or the Scholars) at the end of Act 3 if Field Grammar is under 40, and the accounts (sc_5_03) read back every lost district"}
ULT={"id":"the_final_king","name":"The Final King","place":"stair_of_seven",
 "unlock":"All seven real endings seen on this profile (ngplus.seen.<id> for each), so the player starts the run holding all seven carried powers",
 "needs":"In that run, Best ready as usual: the powers carry, but the King's Trials, Field Grammar and the seven own steps must be earned again",
 "what":"The seven sockets are already lit when the player arrives. The Celestial knows them. Tiers 1 to 3 as on Best, and at the stalemate Ramiris and the player end it together. The false moon falls apart, the dead zones begin to heal, the edge storm lifts, and the cycle of regression ends: no New Game+ follows this ending",
 "canon":"The Final King from deep lore: inherits every era, carries no single sin, confronts all seven at once. The player is never told they will be the Final King (CANON)",
 "note":"Ascension already ends the Celestial for good [Oriid via card - 16:38 - 12/02/2026]. The Final King goes further: the dead planet begins to heal and the regression ends"}
NG={"carryRule":"Each real ending, the first time it is reached on the profile, adds its power to the carried set. Every later run starts with every carried power at tier 1 (labyrinths still raise tiers and give the King's Trials)",
 "order":"Any order. The story still meets each labyrinth as written: a carried power opens its labyrinth's gate early but its King's Trial still waits for its act",
 "balance":"Foes on a run with carried powers use the Regressor tier (new_game_plus.json); with four or more carried powers, tier 1 Cult foes start warded",
 "temp":"Temp is a state of The Watch and The Parting (priests alive at the seal), not an ending of its own: the Epilogue hunts decide whether the seal settles"}
DATA={"draft":True,"schemaVersion":1,"source":"[Oriid Direct - 16:32 - 12/02/2026] via coordinator; Claude/story/Ending_cycle_v1_OPTION.md","endings":END,"unmaking":UNMAKING,"ultimate":ULT,"ngplus":NG,
 "decided":"[Oriid via card - 16:35 - 12/02/2026]: each ending keeps its own power",
 "heartGate":{"source":"[Oriid Direct - 16:35 - 12/02/2026]","rule":"The ending gates (good run, evil run, Best ready) read only the main story's major choices: saving or sacrificing innocents, sacrificing yourself, acting as a distraction so others get away, fighting those who hurt the weak. Side quests, faction lines, region quests, guarded places and Rabbit Folk access change gameplay and the virtue meters but never the ending gate",
   "weights":"A virtuous act is +1. An anti-virtuous act is -2. Undoing your own good counts double: saving people and then threatening them for payment nets -1 (Oriid's example)",
   "mainFolders":["prologue_act1","act2","act3","act4","act5_epilogue"],"sideFolders":["faction_lines","region_quests","guarded_places","rabbit_folk","side_quests","street_events"],
   "forSystems":"HeartBands.Pick keeps writing heart.<major id> for every major choice; the ending gate sums only the main-folder ids, with anti-virtue at weight 2. The virtue meters and AI director read everything"}}
for d in ["endings","/mnt/project-files/v9-plan/scripts/endings"]:
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/ending_cycle.json","w"),indent=1,ensure_ascii=False)
print(len(END),"endings + unmaking + ultimate")
