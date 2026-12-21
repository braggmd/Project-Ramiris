# Acts 2 to 3 connector pass (2026-12-03, story handoff shelved list): Rhen's first-companion lines in the style of Saiya's
# (first_hours.py), connector barks between the Act 2 and Act 3 hub beats, and the board-to-raid hooks.
# Writes scripts/mid_hours/ (talk). Every file is a bark: it plays once when its flag lands and never blocks a quest. DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, conv, write
HERE=os.path.dirname(os.path.abspath(__file__))
def bark(id, comment, who, lines, scene, when, need=None):
    nodes=[N(f"n{i}",who,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,l in enumerate(lines)]
    conv(id,comment,"n0",nodes,scene,when,who,need=need)

# ---------- Rhen in the party (first-companion lines) ----------
RH=[
 ("mh_rh_first_ride","First ride out with Rhen after a2_rhen_meet.",["Keep up. The Reach doesn't wait, and neither do I.","That was a joke. I wait. I just complain."],"sc_2_07","First time travelling with Rhen in the party",[]),
 ("mh_rh_volt_door","At the Stormheart door with Rhen.",["The first of my line came here with a King. She came out. He came out slower."],"sc_2_03","At the Stormheart door, Rhen in the party, first time",[]),
 ("mh_rh_aqua_door","At the Shallows door with Rhen.",["Water. I don't swim. Horses don't either, whatever the coast folk say."],"sc_2_04","At the Shallows door, Rhen in the party, first time",[]),
 ("mh_rh_thrum_door","At Ironroot Cathedral with Rhen.",["Trees that ring. The Khaness would call that an omen.","The Khaness calls rain an omen."],"sc_2_05","At the Ironroot door, Rhen in the party, first time",[]),
 ("mh_rh_board","At a work board with Rhen.",["Pick the one with a horse in it. Or the one with a fight. I'm easy."],"sc_2_07","At any work board with Rhen, first time",["work.board.known"]),
 ("mh_rh_watched","Near a watched settlement with Rhen.",["Those are raiders on the ridge. They count the doors first.","If we go now, they count us too."],"sc_2_07","Within 300 m of a watched settlement, Rhen present, once per settlement",[]),
 ("mh_rh_burned","At a burned settlement with Rhen.",["My Clan buried a camp like this when I was small.","You don't forget the smell. You stop saying so."],"sc_2_07","Entering a burned settlement, Rhen present, once",[]),
 ("mh_rh_herd","When a Thunderhoof herd crosses the road.",["Don't ride through. Wait.","They were here first. They'll be here last."],"sc_2_07","During rd_reach_herd_crossing with Rhen present",[]),
 ("mh_rh_storm","When a Thunderstep storm starts on the Reach.",["Off the high ground. Lightning likes the tall and the proud.","I'm both. Move."],"sc_2_07","First Thunderstep storm with Rhen in the party",[]),
 ("mh_rh_city","First time through the city gate with Rhen.",["Walls. All this stone, and still they're scared of grass.","Don't tell them I said that. Tell them I said it louder."],"sc_2_07","Entering the city with Rhen in the party, once",[]),
 ("mh_rh_tavern","Leaving a tavern with Rhen.",["They sang a Clan song in there. Wrong words, wrong tune.","I tipped them anyway. They meant well."],"sc_2_07","Leaving any tavern with Rhen, first time",[]),
 ("mh_rh_saiya","Rhen and Saiya both in the party, first time.",["She sold me a bridle once. Too much money.","Best bridle I ever owned. Don't tell her."],"sc_2_07","Rhen and Saiya both in the party, first rest",["comp.saiya.state=party"]),
 ("mh_rh_white_wall","In sight of the White Wall with Rhen.",["There it is. The riders went out past that.","One day somebody comes back through it. I'd like to be there."],"sc_2_07","In sight of the edge storm with Rhen, once",[]),
]
for id,c,lines,sc,when,need in RH:
    bark(id,c,"Rhen Windmane",lines,sc,when,need=["comp.rhen.state=party"]+need)

# ---------- Act 2 to Act 3 connectors (between hub beats) ----------
bark("mh_caravan_widow","After the missing caravans hub (sc_2_06): a carter's widow at the House route gate.","Carter's widow",
 ["They brought the cart back. Not him. The cart.","The House sent a clerk with a form. I'll fill it in tomorrow."],
 "sc_2_06","House route gate, after cult.shepherd_trace, once",need=["cult.shepherd_trace"])
bark("mh_trophy_stall","After sc_2_06: a trophy stall that has gone quiet.","Trophy seller",
 ["No more Beast horns. The buyer stopped coming.","Funny thing. The horns never rotted. Not one."],
 "sc_2_06","Crown Terraces black market, after cult.shepherd_trace",need=["cult.shepherd_trace"])
bark("mh_handler_after","After the Handler (sc_2_08): a Dustveil cell guard.","Cell guard",
 ["The one who believed. He's eating again.","He asks for paper. I give him paper. He writes the same letter every day."],
 "sc_2_08","Dustveil cells, after handler.talked_down",need=["handler.talked_down"])
bark("mh_warrenrow_quiet","After the Listening Well (sc_2_09), open path.","Warrenrow porter",
 ["The digs are quiet tonight. Quiet in a good way.","Somebody's been sweeping the steps down there. Not one of us."],
 "sc_2_09","Warrenrow, after rf.state=open",need=["rf.state=open"])
bark("mh_warrenrow_shut","After the Listening Well (sc_2_09), closed path.","Warrenrow porter",
 ["Somebody bricked up the old stair in the digs. Overnight.","Good bricks, too. Better than ours."],
 "sc_2_09","Warrenrow, after rf.state=closed",need=["rf.state=closed"])
bark("mh_wade_rumour","After Who You House (sc_2_11): the household, the morning after.","Katrina",
 ["They're saying a man in black plate stands at the Shepherd's side.","People say all sorts. ...Eat something."],
 "sc_2_11","The household, after wade.rumor, once",need=["wade.rumor"])
bark("mh_crane_line","After the crane line (sc_2_13): a Veinworks foreman.","Veinworks foreman",
 ["The pylons are humming again. You did that, or the storm did.","I'll put it in the log as the storm. The storm doesn't want a raise."],
 "sc_2_13","Veinworks arteries, after quest.main_sc_2_13.done",need=["quest.main_sc_2_13.done"])
bark("mh_spine_after","After the Spine gate holds (sc_2_14).","Spine gate Guard",
 ["The gate held. I didn't think it would.","I'm going home to sleep for a day. Don't tell the sergeant."],
 "sc_2_14","The Spine gate, after quest.main_sc_2_14.done",need=["quest.main_sc_2_14.done"])
bark("mh_cells_open","After Open Cells (sc_3_01): a Scholar at the first vault.","Inkward Scholar",
 ["A key that opens the others. We've waited forty years to say that sentence.","Please don't drop it."],
 "sc_3_01","The first vault, after vault.key",need=["vault.key"])
bark("mh_kaelin_market","After Kaelin joins (sc_3_03): a Groves stall-keeper.","Grove stall-keeper",
 ["The Windreed girl's walking with you now? She used to sit by the chimes all night.","Bring her back sometimes. The chimes miss her."],
 "sc_3_03","Whispering Groves market, after companion.kaelin.recruited",need=["companion.kaelin.recruited"])
bark("mh_lirael_veil","After Lirael joins (sc_3_04): a Verdant Kin warden.","Canopy warden",
 ["Mossvein's gone with you. She never goes with anyone.","Keep her out of the rain. She says she likes it. She lies."],
 "sc_3_04","Verdant Veil canopy, after companion.lirael.recruited",need=["companion.lirael.recruited"])
bark("mh_peaks_road","First time on the road to the Frostshatter Peaks (sc_3_06).","Ice cutter",
 ["The white pass? Nobody goes up the white pass.","Well. Daven does. Daven's mad."],
 "sc_3_06","The ice range, on the road to the white pass, once",need=["ws.act>=3"])
bark("mh_archive_after","After the truth in pieces (sc_3_09): an Inkward copyist.","Inkward copyist",
 ["Half the Charter, in his own hand. I copied it twice. My hands shook both times.","The other half's out there somewhere. They always hide the end."],
 "sc_3_09","Inkward archive, after quest.main_sc_3_09.done",need=["quest.main_sc_3_09.done"])
bark("mh_old_castle_town","Before Wade's thread (sc_3_12): Old Castle Town.","Old Castle Town baker",
 ["There's a man who sits outside the barracks every night in plate and never goes in.","I leave him a roll. In the morning it's gone. I've never seen him eat."],
 "sc_3_12","Old Castle Town, in Act 3, before wade.thread",need=["ws.act>=3","!wade.thread"])

# ---------- board-to-raid hooks (work boards point at live raider camps) ----------
bark("mh_board_raid_watched","At a work board while a settlement nearby is watched.","Board clerk",
 ["Raiders are watching a settlement on this road. Somebody should post a notice.","I just did. It's that one. Nobody's taken it."],
 "sc_2_07","Any outside work board while ws.settle.any.state=watched, once a day",need=["ws.settle.any.state=watched"])
bark("mh_board_raid_burned","At a work board after a settlement burned.","Board clerk",
 ["The stragglers from the burned farm are still out there. The Guard's paying for each.","The rest of the party's in its camp. Nobody's paying for that. Yet."],
 "sc_2_07","Any outside work board while ws.settle.any.state=burned, once a day",need=["ws.settle.any.state=burned"])
bark("mh_board_raid_safe","At a work board after the player wipes a raider party.","Board clerk",
 ["Somebody finished the party out on the road. I took the notice down myself.","Felt good. I might frame it."],
 "sc_2_07","Any outside work board the dawn after ws.settle.any.state=safe, once",need=["ws.settle.any.state=safe"])

write(["/mnt/project-files/v9-plan/scripts/mid_hours",os.path.join(HERE,"mid_hours")],"Acts 2 to 3 connectors and Rhen's first-companion lines: when each plays","PLAY_WHEN.md")
print("mid_hours ok")
