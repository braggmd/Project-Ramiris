# Region side-quest chains beyond the main region steps (coordinator relay 22:43Z, 12/02/2026), two per region, plus the
# past-the-map Rabbit Folk chain and the three secret-gap discoveries (World_map_v1_OPTION.md; systems overworld.json edge.gap.*).
# Directions follow Oriid's map (17:36). Choices only shift gameplay and standing; no ending gates. Flags: rc.<chain>.*. Placeholders for Luna.
from lib import *
import lib
def st(id,comment,who,lines,opts,scene,when):
    """lines: opening lines by `who`; opts: (text, reply_who, reply, set, heart, road)."""
    nodes=[]; n=len(lines)
    for i,l in enumerate(lines):
        nid=f"l{i+1}"
        if i<n-1: nodes.append(N(nid,who,l,next=f"l{i+2}"))
        elif opts: nodes.append(N(nid,who,l,options=[O(t,f"r{j}",set=s or None,heart=h,road=r) for j,(t,rw,rl,s,h,r) in enumerate(opts)]))
        else: nodes.append(N(nid,who,l))
    for j,(t,rw,rl,s,h,r) in enumerate(opts or []): nodes.append(N(f"r{j}",rw,rl))
    conv(id,comment,"l1",nodes,scene,when,who)

# ================= The Verdant Crowns (west) =================
C="Crowns chain: The Observatory's Debt"
st("rc_obs_1","Step 1. The Aetherium astronomers are behind on their rent to a quarry House, which wants the hill for stone.","Astronomer Pell Oakes",
 ["They want to quarry the hill out from under the telescope. Three hundred years of watching the second moon, and they want gravel."],
 [("I'll look at the ledgers.","Astronomer Pell Oakes","Bless you. They're in the dome. Mind the cat. She doesn't like accountants.",["rc.obs.on"],None,None),
  ("What would you pay me?","Astronomer Pell Oakes","A star named after you. It's all we've got. Several of us have stars.",["rc.obs.on","rc.obs.paid"],None,None)],C,"At the Aetherium Observatory, Act 2 onward")
st("rc_obs_2","Step 2. The ledgers show the rent was paid; the quarry House's agent pocketed it.","Narration",
 ["Every month for six years, the rent was paid in full. Every month, the agent's receipt is signed with a different hand. The money went somewhere else."],
 [("Take the receipts to the House.","Narration","The receipts go into your pack. They'll want to see these.",["rc.obs.receipts"],None,None),
  ("Find the agent first.","Narration","His name's on every forged line: Corvin Dask, who lives very well in the quarry village.",["rc.obs.agent"],None,None)],C,"In the Observatory dome")
st("rc_obs_3","Step 3. Corvin Dask, the agent. The end of the chain.","Corvin Dask",
 ["I didn't steal it. I borrowed it from people who weren't using it. Astronomers. What do they need money for, the moon's free."],
 [("Pay it back, all of it, and I'll keep quiet.","Corvin Dask","All of it? ...Fine. Fine! You're a terrible person to owe.",["rc.obs.end=repaid"],"good","lantern"),
  ("Tell the House. Let them deal with you.","Narration","The House takes him away on a cart. The hill stays where it is. For now.",["rc.obs.end=house"],None,"iron"),
  ("Split it with me and the hill goes to the quarry.","Corvin Dask","Now you're talking. The cat'll have to find another dome.",["rc.obs.end=split"],"evil",None)],C,"In the quarry village, after step 2")
C="Crowns chain: The Hill Shrine"
st("rc_shrine_1","Step 1. A colony-era shrine in the western foothills is being stripped for scrap by quarry crews.","Pilgrim",
 ["They're pulling the old shrine apart for the metal. Nobody knows who built it. Doesn't that matter to anyone?"],
 [("It matters to me.","Pilgrim","Then come and look before there's nothing left to look at.",["rc.shrine.on"],None,None)],C,"On the road through the western foothills")
st("rc_shrine_2","Step 2. Under the shrine's floor: an engine core, still faintly warm. The colony's.","Narration",
 ["Under the floor plates is a cylinder of dark metal as tall as a man. It's warm. The needle on its side is trembling."],
 [("Shut it down properly.","Narration","It takes an hour and three tries. When the needle settles, the whole hillside goes quieter, somehow.",["rc.shrine.end=shutdown"],"good",None),
  ("Sell the core to the Veinworks.","Veinworks buyer","Colony metal. You've no idea what this is worth. Neither do I, that's why I'm paying so much.",["rc.shrine.end=sold"],"evil",None),
  ("Leave it buried and seal the floor.","Narration","You put the plates back. Somebody else's problem, in a hundred years.",["rc.shrine.end=sealed"],None,"iron")],C,"Inside the shrine")

# ================= The Whispering Groves (north) =================
C="Groves chain: The Warden's Apprentice"
st("rc_appr_1","Step 1. A Grove Warden apprentice, Fen, has stopped answering the chimes and won't say why.","Matron Silverwhisper",
 ["Fen hasn't rung a single tree in a month. He hears them, I know he does. He just won't answer."],
 [("I'll talk to him.","Matron Silverwhisper","Gently. He's sixteen and thinks he's the first person who ever felt anything.",["rc.appr.on"],None,None)],C,"At the Whispering Shrine")
st("rc_appr_2","Step 2. Fen: a voice in the chimes calls him by his dead brother's name. Lesson three says never answer.","Fen",
 ["It says Tobyn. That's my brother's name. He drowned in the lake. It says it every night, and every night I don't answer, and it's killing me."],
 [("It isn't him. Don't answer it.","Fen","...I know. I know it isn't. I just needed someone else to say it.",["rc.appr.held"],"good",None),
  ("Answer it once. See what it wants.","Fen","He goes into the trees at dusk. He comes back at dawn very quiet, with white dust on his hands.",["rc.appr.answered"],"evil",None)],C,"In the Groves, near the lake")
conv("rc_appr_3","Step 3. The end. What Fen becomes.","a",[
 N("a","Matron Silverwhisper","Well. Let's see what you did with my apprentice.",options=[
  O("He rang the low tree this morning.","w",need=["rc.appr.held"],set=["rc.appr.end=warden"]),
  O("He doesn't ring anything now.","l",need=["rc.appr.answered"],set=["rc.appr.end=lost"])]),
 N("w","Matron Silverwhisper","He did. Everyone heard it. He'll make a Warden."),
 N("l","Matron Silverwhisper","No. He listens to it instead. We'll keep him close. The Groves have room for the lost, too.")],
 C,"Back at the Whispering Shrine","Matron Silverwhisper")
C="Groves chain: The Dam Keepers"
st("rc_dam_1","Step 1. The dam on the great lake feeds the city. Its keepers say someone is opening the sluices at night.","Dam keeper Hanne",
 ["Somebody's letting the lake out at night. A hand's width at a time. Another month and the city's cisterns run dry before harvest."],
 [("I'll watch the sluices tonight.","Dam keeper Hanne","Take the lantern. Don't light it unless you have to.",["rc.dam.on"],None,None)],C,"At the dam on the great lake, north of the city")
st("rc_dam_2","Step 2. At night: Grey Choir cultists opening the sluice, singing low.","Grey Choir singer",
 ["Thirsty city. Thirsty, thirsty. Let it learn what wanting feels like."],
 [("Drive them off and close the sluice.","Narration","The last of them runs singing into the trees. The sluice groans shut.",["rc.dam.closed"],"good",None),
  ("Follow them to their camp.","Narration","They lead you to a gully in the plains to the northeast. The Grey Choir's camp.",["rc.dam.followed","raid.grey_choir.known"],None,"iron")],C,"The sluice gates, at night")
st("rc_dam_3","Step 3. Hanne's thanks, and what the dam remembers.","Dam keeper Hanne",
 ["The First King built this dam, you know. The plaque says so. He wrote: water first, then walls. People forget the order."],
 [("Take her reward.","Dam keeper Hanne","Fresh fish every week you're in the city. It's the only currency a dam keeper has.",["rc.dam.end=done"],None,None)],C,"Back at the dam")

# ================= The Endless Reach (northeast) =================
C="Reach chain: The Ford That Burned"
st("rc_ford_1","Step 1. Kettle Ford has burned three times (raider cycle). Its headwoman wants to stop rebuilding and leave.","Headwoman Oda",
 ["Three times we've built it. Three times the Redcaps burned it. I'm tired. We're all tired. We're going to the city."],
 [("Give me a week. I'll find the Redcaps.","Headwoman Oda","A week. Then we pack.",["rc.ford.on","raid.redcaps.known"],None,None),
  ("Go. The city will take you.","Headwoman Oda","Will it? I hear it's full of people who went to the city.",["rc.ford.on","rc.ford.leaving"],None,None)],C,"At Kettle Ford, while it is burned or rebuilding")
st("rc_ford_2","Step 2. The Redcaps are human. Their leader, Corran Red, has a sister in Kettle Ford.","Corran Red",
 ["My sister lives in the Ford. Course I know. Why do you think I only burn the barns?"],
 [("Then stop burning them.","Corran Red","And eat what? Grass? The Clans won't trade with men like us.",["rc.ford.talked"],None,None),
  ("Fight him.","Corran Red","Ha! Fine. Fine, you've earned it.",["rc.ford.fought"],None,None)],C,"The Redcaps' camp")
st("rc_ford_3","Step 3. The end of the Ford.","Headwoman Oda",
 ["Well? Do we pack?"],
 [("Corran's band farms the Ford for a share. No more fires.","Headwoman Oda","My brother-in-law, farming. Gods help us. ...Fine. We stay.",["rc.ford.end=peace","raid.redcaps.ended"],"good","lantern"),
  ("The Redcaps are gone. All of them.","Headwoman Oda","Gone. Good. Don't tell me how.",["rc.ford.end=cleared","raid.redcaps.ended"],None,"iron"),
  ("Pay the Redcaps to burn someone else's ford.","Corran Red","Ashby Cross it is. Nothing personal. Pleasure doing business.",["rc.ford.end=moved"],"evil",None)],C,"Back at Kettle Ford")
C="Reach chain: The Thunder Foal"
st("rc_foal_1","Step 1. A Windborne foal was born in a Thunderstep storm and sparks when it runs. The Clan wants it gone; the Tallow Men want it.","Khaness Stormrider",
 ["A storm-born foal is bad luck. Every Clan knows it. But the Tallow Men are offering grain for it, and grain is good luck."],
 [("Let me see the foal.","Khaness Stormrider","She bites. Mind your fingers, and your hair. Especially your hair.",["rc.foal.on"],None,None)],C,"At a Windborne camp")
st("rc_foal_2","Step 2. The foal, Spark. Calm with the player. The Tallow Men want her to power a substation.","Narration",
 ["The foal sniffs your hand, and a small blue spark jumps between you. She doesn't seem to mind."],
 [("Ride her out to Thunder's Crown and set her free.","Narration","She runs into the storm and doesn't look back. The lightning seems to like her.",["rc.foal.end=free"],"good",None),
  ("Keep her. She's yours now.","Narration","She follows you home. The city's stables are going to have opinions.",["rc.foal.end=kept"],None,None),
  ("Sell her to the Tallow Men.","Wick-boss Harl","Lovely. She'll light a street for a year. Then we'll need another.",["rc.foal.end=sold"],"evil",None)],C,"The camp's horse lines")

# ================= The Azure coast (south, down the river) =================
C="Azure chain: The River Mouth"
st("rc_mouth_1","Step 1. The city's river meets the sea at the Reefborn village. Something upriver is poisoning the koi.","Net-mender Isa",
 ["The water comes down black some mornings. Black as the sludge in the stories. The koi go belly up by noon."],
 [("I'll walk the river up.","Net-mender Isa","Follow the dead fish. They know where it started.",["rc.mouth.on"],None,None)],C,"At the Reefborn village where the river meets the sea")
st("rc_mouth_2","Step 2. A Mender's outflow pipe hidden in the riverbank: hybrid lab runoff.","Narration",
 ["A pipe as wide as a barrel comes out of the bank, half hidden by reeds. Black runs out of it in slow coughs, and you can hear humming somewhere inside."],
 [("Block it and follow the humming.","Narration","Behind the pipe, a lab. The Mender's.",["rc.mouth.blocked","hunt.mender.clue_river"],"good",None),
  ("Block it and walk away.","Narration","The river runs clear by evening. Whatever was humming stops too.",["rc.mouth.blocked"],None,None)],C,"Upriver, in the reeds")
st("rc_mouth_3","Step 3. The koi come back.","Net-mender Isa",
 ["They're back. Not many. Enough. My grandmother says the bell rang last night. Once, which is the good one."],[],C,"Back at the river mouth, three days after step 2")
C="Azure chain: The Stormcaller's Ransom"
st("rc_storm_1","Step 1. Stormcaller pirates have taken a Reefborn diver and want a ransom in Focusing Blooms.","Diver's mother",
 ["They took Jory off the reef. They want forty Blooms. There aren't forty Blooms in the whole Shallows this season."],
 [("I'll bring him back.","Diver's mother","With or without the Blooms. Please.",["rc.storm.on"],None,None)],C,"At the Reefborn village")
st("rc_storm_2","Step 2. The Stormcaller captain, Vasha Gale, on her ship in the Veils.","Vasha Gale",
 ["Forty Blooms, or the boy dives for us. He's good. Better than anyone I've got."],
 [("Pay the ransom.","Vasha Gale","Forty. Exactly forty. You must have stripped the reef bare. Here's your boy.",["rc.storm.end=paid"],None,None),
  ("Fight for him.","Vasha Gale","Ha! All right, landwalker. If you win, he walks. If I win, so do you. Off the plank.",["rc.storm.end=fought"],None,"iron"),
  ("Offer to dive for her instead.","Vasha Gale","You? ...Oh, I like you. One dive, to the Graveyard's edge. Then he goes home.",["rc.storm.end=traded"],"good",None)],C,"Aboard the Stormcaller ship in the Veils")

# ================= The Verdant Veil (east) =================
C="Veil chain: The Healer's Silence"
st("rc_heal_1","Step 1. The canopy village healer, Wenn, has stopped saying the coughing is better, because every time she says it, it comes back worse.","Healer Sorrel",
 ["Don't say it's getting better. Don't. Something's listening for it. I've stopped saying anything at all."],
 [("Show me who's sick.","Healer Sorrel","Everyone, a little. The children most.",["rc.heal.on"],None,None)],C,"In the canopy village")
st("rc_heal_2","Step 2. The cough comes from a Cult relic hung in the village's oldest tree: one of the lesser eyes' copies, listening.","Narration",
 ["High in the oldest tree hangs a little cage of grey wire with a bell in it. It doesn't ring. It listens. Every time somebody below says something hopeful, it twitches."],
 [("Cut it down and bury it.","Narration","It stops twitching when the earth covers it. That night, for the first time, somebody coughs and nobody else does.",["rc.heal.end=buried"],"good",None),
  ("Cut it down and keep it.","Narration","It twitches in your pack, listening. It isn't listening to the village any more. It's listening to you.",["rc.heal.end=kept"],"evil",None)],C,"In the oldest tree")
C="Veil chain: The Path That Moved"
st("rc_path_1","Step 1. A Kin scout, Ash, is lost: the trees moved and the bark-letters lie.","Kin scout",
 ["Ash went out three days ago. The trees moved twice since. The bark says she's this way. The bark says that every time, and it's wrong every time."],
 [("I'll find her.","Kin scout","Read the moss. Moss can't lie, it's too slow.",["rc.path.on"],None,None)],C,"On the Veil floor")
st("rc_path_2","Step 2. Ash, found, refusing to come back: the moving trees showed her the Veil's Wound spreading.","Ash",
 ["I saw it. The Wound. It's three times the size the elders say. If I go back, they'll tell me I'm wrong and I'll have to pretend."],
 [("Come back and tell them. I'll stand with you.","Ash","...You'd stand in front of Elder Thornwhisper? Nobody stands in front of Thornwhisper.",["rc.path.end=told"],"good","lantern"),
  ("Show me where. We'll mark it ourselves.","Ash","Then the map'll be right, at least. Elders can catch up.",["rc.path.end=mapped"],None,"iron")],C,"Deep in the Veil")

# ================= The Rabbit Folk: the Unmarked Road (far southeast, past the map) =================
C="Rabbit Folk chain: The Unmarked Road"
st("rf_road_1","Step 1. Hesper says her people's real home is past the edge of the map, far to the southeast, where the storm breaks on the Peaks.","Hesper",
 ["The well under your city is only our door. Our house is where your maps stop. Past the Peaks, where the storm breaks on the stone and leaves a gap."],
 [("Show me.","Hesper","No. Find it. That's the only way we'll know you can.",["rf.road.on"],None,None),
  ("Why tell me at all?","Hesper","Because one of ours owes you a breath. Or you owe us one. I forget which. It's the same thing.",["rf.road.on"],None,None)],C,"At the Listening Well, after rf.state=open")
st("rf_road_2","Step 2. The storm gap. The map ends; the player walks on into the unmarked.","Narration",
 ["Your map has nothing past this ridge. The storm should be here: glass dust, the white wall. Instead the Peaks have broken it, and through the break there's a valley the map has never heard of.",
  "Your map doesn't draw it. Only the ground you walk shows up, a little at a time, like ink soaking through a page."],[],C,"Crossing the edge.gap.rabbit_folk point (sets edge.gap.rabbit_folk in code)")
st("rf_road_3","Step 3. The valley. Rabbit Folk children see the player first, and vanish.","Narration",
 ["Terraced fields on the valley walls. Doors in the hillside, round as wells. Three children with long ears look up from a stream, and then there are no children, only the stream."],[],C,"Entering the hidden valley")
st("rf_road_4","Step 4. Elder Irena Havel, at home for the first time in the player's sight.","Elder Irena Havel",
 ["You walked past the end of the world to knock on our door. Most people think the world ends where their maps do.",
  "Sit. Eat. Tomorrow someone will show you the burrow mouth. Today you're a guest, and guests are allowed to be tired."],
 [("Thank you.","Elder Irena Havel","Thank Hesper. She bet two jars of honey you'd come. I bet one that you wouldn't. I'm glad to lose.",["rf.road.end=guest"],"good",None),
  ("I came for the labyrinth.","Elder Irena Havel","I know. Everyone does. Eat anyway.",["rf.road.end=errand"],None,None)],C,"The Elder's hall in the hidden valley")

# ================= Secret gap 2: the drowned fleet past the reef =================
C="Secret gap: The Drowned Fleet"
st("gap_fleet_1","The diver's bell. Following the old fleet's bell past the reef line, where the map's sea ends.","Narration",
 ["The bell under the water rings twice. It's coming from past the reef line, where your map's blue simply stops.",
  "You dive past the last of the coral. The water goes from green to blue to something darker, and your map draws nothing at all."],[],C,"Diving past the reef line on a night the bell rings twice (edge.gap.reef)")
st("gap_fleet_2","The fleet. A colony fleet sunk in rows on the dark seabed, intact, white-stoned crews at their stations.","Narration",
 ["Ships. Dozens of them, in rows, the way they were moored. Their crews are still at the rails, white stone, looking up.",
  "On the flagship's bell, the colony's crest, and a date nine hundred years old: the day of the offering."],
 [("Ring the flagship's bell once.","Narration","It rings once. Far away, up on the surface, the Reefborn will say it was the good one.",["gap.fleet.rung"],"good",None),
  ("Take the bell.","Narration","It comes away from its mount easily, as if it had been waiting. The water around you goes very still.",["gap.fleet.taken"],"evil",None),
  ("Leave it as it is.","Narration","You leave them at their rails, looking up.",["gap.fleet.left"],None,None)],C,"On the drowned fleet's seabed")

# ================= Secret gap 3: the western pass behind the Observatory =================
C="Secret gap: The Colony Road"
st("gap_pass_1","The rockfall. The map shows the old colony road ending at a rockfall behind the Observatory. A goat path goes over it.","Narration",
 ["The map says the road ends here, at a wall of fallen stone. A goat path says otherwise.",
  "On the far side the road carries on, paved in something that isn't stone, straight as a ruler into mountains your map has never drawn."],[],C,"Climbing the rockfall behind the Observatory (edge.gap.west_pass)")
st("gap_pass_2","The way-station. A colony way-station in the high pass, its last log still on the desk (found documents, colony group).","Narration",
 ["A building of smooth grey panels, half buried in snow. Inside, a desk, a chair, and a cup frozen solid with something still in it.",
  "On the desk a log is open at its last page. Past the window the pass goes on, into the edge storm's white. This is as far as anyone went."],
 [("Read the last page.","Station log","Day 1. Orders from the Council: all engines to full for the Jubilee. Strange weather in the east. Day 2. The sky is doing a thing. Day 3. ",["gap.pass.read"],None,None)],C,"Inside the way-station in the high pass")

lib.write(["region_chains","/mnt/project-files/v9-plan/scripts/region_chains"],"Region side-quest chains and secret gaps: when each conversation plays","PLAY_WHEN.md")
