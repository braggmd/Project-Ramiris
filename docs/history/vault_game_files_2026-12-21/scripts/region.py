from lib import *
# Region questline openers and the four small major choices. Source: Claude/story/Region_questlines_v1_OPTION.md
conv("rq_crowns_1","Verdant Crowns chain, step 1: Mattis Glen's survey","start",[
 N("start","Mattis Glen","You read the notice? Seven censers on the Crowns, and the map says nobody lives up there.",options=[
  O("I'll walk the survey line with you.","yes",set=["rq.crowns.on"]),
  O("Who's burning them?","who"),
  O("Not now.","no")]),
 N("who","Mattis Glen","That's the question I'm paying for. My eyes are good for a mile. My knees are good for none.",options=[
  O("I'll come.","yes",set=["rq.crowns.on"]),O("Not now.","no")]),
 N("yes","Mattis Glen","The quarry road, then. I count, you climb.",next=None),
 N("no","Mattis Glen","The notice stays up. So does the smoke.")],
 "Verdant Crowns, Smoke Survey","Act 1, after the notice in the Daymarket is read","Mattis Glen")
conv("rq_groves_1","Whispering Groves chain, step 1: Sorrel and the wrong chime","start",[
 N("start","Sorrel","You were on the wall in the storm. Did you hear the one chime that was wrong?",options=[
  O("I heard it.","heard",set=["rq.groves.on"]),
  O("They all sounded the same to me.","same",set=["rq.groves.on"])]),
 N("heard","Sorrel","Then stand in the next storm and point where it comes from. The Matron won't believe me alone."),
 N("same","Sorrel","Then you'll learn. Stand in the next storm with me, and listen until one of them lies.")],
 "Whispering Groves, Chime Road","Acts 1 to 3, at the grove road after the first Chime Storm","Sorrel")
conv("rq_ice_1","Ice range chain, step 1: the quiet camp","start",[
 N("start","Edda Lorn","The cutters' camp hasn't sent smoke for three days. They always send smoke.",options=[
  O("I'll go up.","go",set=["rq.ice.on"]),
  O("Maybe they moved on.","moved")]),
 N("moved","Edda Lorn","With their tools still in the ice? Cutters don't leave tools.",options=[
  O("I'll go up.","go",set=["rq.ice.on"]),O("Then I'll look later.","later")]),
 N("go","Edda Lorn","Take the toll bridge. If it's down, you know how to make another."),
 N("later","Edda Lorn","Later is cold up there.")],
 "Ice range, Frozen Toll","After the Ice Dungeon, if Edda Lorn was freed (otherwise speaker: Ice cutter)","Edda Lorn")
conv("rq_reach_1","Endless Reach chain, step 1: the riderless beast","start",[
 N("start","Stable hand","Clan beast came in at dawn. Saddle on, rider gone, the girth torn through. Nobody here speaks its tongue.",options=[
  O("I'll follow its trail back.","go",set=["rq.reach.on"]),
  O("Send word to the Clans.","word",set=["rq.reach.on"])]),
 N("word","Stable hand","Word takes a week. That rider hasn't got one.",options=[
  O("Then I'll go.","go"),O("Then they'll have to wait.","wait")]),
 N("go","Stable hand","Take the Herd's Highway. Watch the grass. If it laughs, run."),
 N("wait","Stable hand","He strokes the beast's neck and says nothing.")],
 "Endless Reach, Thunder Road","Act 2 on, at the city stable, if the Windborne Door has not played","Stable hand")
conv("rq_sea_1","Azure Expanse chain, step 1: Maren Shoal and the bell","start",[
 N("start","Maren Shoal","Hear it? Low tide, and the bell's ringing under the water again. Fishers say it rings before someone drowns.",options=[
  O("Do you believe them?","believe"),
  O("Let's find it.","go",set=["rq.sea.on"])]),
 N("believe","Maren Shoal","I believe the Legion wants it. That's enough for me.",options=[
  O("Then let's find it first.","go",set=["rq.sea.on"]),O("Find someone else.","no")]),
 N("go","Maren Shoal","I've got the skiff. You've got two good arms. Low tide's short."),
 N("no","Maren Shoal","I'll go alone, then. I always do.")],
 "Azure Expanse, Drowned Bell","Act 2 on, at the city docks at low tide","Maren Shoal")
conv("rq_veil_1","Verdant Veil chain, step 1: Bryn climbs down","start",[
 N("start","Bryn","The rope road's cut and the trees walked in the night. My village is up there. Can you climb?",options=[
  O("Show me the way.","go",set=["rq.veil.on"]),
  O("Where are the grown-ups?","adults")]),
 N("adults","Bryn","Coughing. All of them. That's why I came down.",options=[
  O("Show me the way.","go",set=["rq.veil.on"]),O("This forest is too much for me yet.","no")]),
 N("go","Bryn","Stay close. When the storm comes the path moves. I read the bark; you keep up."),
 N("no","Bryn","Then I'll find someone else.",next="no2"),
 N("no2","Narration","Bryn is already climbing back up.")],
 "Verdant Veil, Walking Wood","Act 3, on the Veil floor near the canopy villages","Bryn")
conv("rq_ice_5","Major choices row 38: the ice toll","start",[
 N("start","Old Brannoch","Twenty winters I fed their fathers. They owe me ice, and I mean to have it before they go.",options=[
  O("I'll pay his toll from my own goods.","pay",set=["rq.ice.5","ws.ice_toll=paid"],heart="good",major=38),
  O("Settle it between yourselves.","argue",set=["rq.ice.5","ws.ice_toll=argued"],major=38),
  O("I'll take the ice to the city and sell it.","sell",set=["rq.ice.5","ws.ice_toll=sold"],heart="evil",major=38)]),
 N("pay","Old Brannoch","He weighs your goods, then pushes half back. Keep that. I wanted to see who'd pay."),
 N("argue","Old Brannoch","They shout until dark. By morning there's a deal, and nobody likes it."),
 N("sell","Old Brannoch","He watches you load the sled. He doesn't stop you. He doesn't offer tea again.")],
 "Ice range, Frozen Toll step 5","After the Skirler roost is cleared, back at the cutters' camp","Old Brannoch")
conv("rq_reach_deserter","Major choices row 39: the deserter","start",[
 N("start","Deserter","I wore the Guard's coat for six years. Now I herd bison. Please don't say you saw me.",options=[
  O("I didn't see anyone.","keep",set=["ws.reach_deserter=kept"],heart="good",major=39),
  O("I'll have to tell the Guard.","report",set=["ws.reach_deserter=reported"],road="iron",standing={"guard":1},major=39),
  O("There's a bounty on your name.","sell",set=["ws.reach_deserter=sold"],heart="evil",major=39)]),
 N("keep","Deserter","He lets out a breath he's been holding for a year."),
 N("report","Deserter","He nods. He knew someone would. He starts saddling his beast to go and meet them."),
 N("sell","Deserter","His wife is behind him. She heard it. He tells her to go inside.")],
 "Endless Reach local quest","Act 2 on, at a Clan family's camp on the Herd's Highway","Deserter")
conv("rq_sea_4","Major choices row 40: the drowned bell","start",[
 N("start","Legion captain","That bell called our fleet home once. Give it back, and our dead come up to the light.",options=[
  O("Take it. Call them home.","legion",set=["rq.sea.4","ws.sea_bell=legion"],heart="good",major=40),
  O("The Stormcallers will silence it.","silence",set=["rq.sea.4","ws.sea_bell=silenced"],major=40),
  O("The Chandler's people pay well for old bells.","sell",set=["rq.sea.4","ws.sea_bell=sold"],heart="evil",major=40)]),
 N("legion","Legion captain","She rings it once. Across the water, pale shapes rise and stay a while before they sink."),
 N("silence","Legion captain","She spits. The Stormcallers sing over it until the water goes flat."),
 N("sell","Legion captain","She doesn't draw. She just remembers your face.")],
 "Azure Expanse, Drowned Bell step 4","Act 2 on, aboard the Legion's hulk once the bell is raised","Legion captain")
conv("rq_peaks_runner","Major choices row 41: the Warrenkin runner","start",[
 N("start","Warrenkin youth","Take me to the city. I want to see one street. Just one, with the lamps on.",options=[
  O("Come with me. Keep your hood up.","take",set=["ws.peaks_runner=taken"],heart="good",major=41,promise=("peaks_runner","keep the Warrenkin youth hidden in the city")),
  O("Stay here. It's safer.","leave",set=["ws.peaks_runner=left"],major=41),
  O("People would pay to see you.","sell",set=["ws.peaks_runner=sold"],heart="evil",major=41)]),
 N("take","Warrenkin youth","He's quiet the whole way down. At the first lamp, he stops and stares."),
 N("leave","Warrenkin youth","Safer. That's what they say about everything up here."),
 N("sell","Warrenkin youth","He looks at you for a long time, and then he goes back into the dark.")],
 "Frostshatter local quest","Act 3 on, at the Warrenkin's deepest warren, after the gate is open","Warrenkin youth")
import os
import region_steps
write(["/mnt/project-files/v9-plan/scripts/region_quests","/home/user/oriid-s-obsidian-library/Claude/scripts/region_quests"],"Region quest conversations: when each plays","PLAY_WHEN.md")
