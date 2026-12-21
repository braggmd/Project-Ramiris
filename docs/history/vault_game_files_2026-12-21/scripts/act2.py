from lib import *
W={"brin":("Brin Calder","Your boots by the door. Same as mine."),"pell":("Esen Pell","She slides a key across the table. Yours. Don't lose it, I only had two cut."),
 "rook":("Rook Vane","You're on the list of people I lie for. It's a short list."),"tovik":("Tovik Reed","The night door is unlocked when you get home. It stays that way.")}
for key,(name,line) in W.items():
    conv(f"a2_winter_{key}",f"Household Winter. {name} sets a place for the player without asking.","table",[
     N("table",name,line,options=[O("Sit down.","sat",set=["household.winter_seen"],standing={"{household}":1})]),
     N("sat",name,"Supper is late and nobody minds.")],"sc_2_01",f"Start of Act 2 at home, if household.{key}",name)
conv("a2_open_map_warden","The open map. First sight of calcification.","statue",[
 N("statue","Road warden","See that one in the grass? Walked out last spring. Out there, nobody wakes up.",options=[
  O("Who was it?","who"),O("Then I'll be careful.","care")]),
 N("who","Road warden","Tanner's boy. His mother comes out on Sundays and sits with it."),
 N("care","Road warden","Careful's for the city. Out there, be quick.")],
 "sc_2_02","First time the player passes the main gate in Act 2","Road warden")
conv("a2_volt_rhen_door","Stormheart's door. Rhen offers the way.","door",[
 N("door","Rhen Windmane","The first of my line rode for a King in there. She said it makes you do everything twice.",options=[
  O("Come with me.","with",set=["labyrinth.volt.with_rhen"],standing={"nomads":1}),
  O("I'll go alone.","alone",set=["labyrinth.volt.alone"])]),
 N("with","Rhen Windmane","He checks the sky, then grins. Two hours of good weather. Let's not waste them."),
 N("alone","Rhen Windmane","Your funeral. I'll wait with the horses.")],
 "sc_2_03","At the Stormheart entrance, if companion.rhen.met","Rhen Windmane")
conv("a2_aqua_mercy_saiya","Saiya, if present, sees the Drowned Mercy.","see",[
 N("see","Saiya","That's from a lab. I know that black.")],"sc_2_04","When the Drowned Mercy rises, if Saiya is in the party","Saiya")
conv("a2_aqua_mercy_after","After the Drowned Mercy. Major choice row 7: cleansing is good; fighting it down is neither.","after",[
 N("after","The Shallows","The water goes still.",options=[
  O("Watch it sink and rest.","rest",need=["labyrinth.aqua.mercy_cleansed"],heart="good",road="lantern",major=7),
  O("Walk to the last door.","door",need=["!labyrinth.aqua.mercy_cleansed"],major=7)]),
 N("rest","The Shallows","The pale shape settles on the sand. A thin trail of black drifts away toward the city."),
 N("door","The Shallows","Black sludge spreads from the body and runs off with the tide, toward the city.")],
 "sc_2_04","After the Drowned Mercy fight ends","none (narration card)")
conv("a2_thrum_door","Ironroot. A door asks for a gift. Never punished.","door",[
 N("door","Ringing door","Leave what you came with.",options=[
  O("Give what it asks.","give",set=["thrum.gift_given"]),
  O("Keep it and take the long way.","keep")]),
 N("give","Ringing door","The trees bend apart."),
 N("keep","Ringing door","The ringing fades. Somewhere to the left, a longer path opens.")],
 "sc_2_05","At each of the three asking doors in Ironroot (the game swaps what is asked)","Ringing door")
conv("a2_trophy_fence","The trophy fence. The Beasts are puppets, and their horns sell.","fence",[
 N("fence","Noble fence","Horns sell. Nobody asks what they were attached to.",options=[
  O("Where do the horns come from? I'll pay.","pay",set=["cult.shepherd_trace","shepherd.clue_paid"]),
  O("Tell me where, or the Guard hears your name.","threat",set=["cult.shepherd_trace","shepherd.clue_threat"],road="iron"),
  O("The Syndicate owes me one. Call it yours.","favor",need=["household.rook"],set=["cult.shepherd_trace","shepherd.clue_favor"],standing={"undercroft":1},road="lantern")]),
 N("pay","Noble fence","He names a hill beyond the Veinworks and pockets the coin."),
 N("threat","Noble fence","He goes pale and names a hill beyond the Veinworks."),
 N("favor","Noble fence","A favor from below. Fine. Beyond the Veinworks, the hill with the cold door.")],
 "sc_2_06","Missing caravans hub, at the Crown Terraces black market","Noble fence")
conv("a2_rhen_meet","Rhen Windmane joins. He pulls the player out of the storm's skirt.","pull",[
 N("pull","Rhen Windmane","That's the White Wall. Don't. Nobody who walks into it walks out.",options=[
  O("What's past it?","past"),O("Who are you?","who")]),
 N("past","Rhen Windmane","My Clan says riders went out before it closed. They never came back. Ruins, maybe.",next="join"),
 N("who","Rhen Windmane","Rhen. Windborne. The last of a line that used to be long.",next="join"),
 N("join","Rhen Windmane","You need the way into Stormheart. I need the city to see the Clans. Ride with me.",options=[
  O("Ride.","yes",set=["companion.rhen.met","companion.rhen.recruited","comp.rhen.state=party"],standing={"nomads":1}),
  O("Another time.","later",set=["companion.rhen.met"])]),
 N("yes","Rhen Windmane","Good. Ride faster."),
 N("later","Rhen Windmane","The Reach is big. I'll find you.")],
 "sc_2_07","Open map, the first time the player walks into the edge storm's skirt","Rhen Windmane")
conv("a2_rhen_test","Rhen's test, herd rights. Major choice row 10.","ask",[
 N("ask","Rhen Windmane","The city wants our grass. Say it plainly. What do we get?",options=[
  O("Share the herd rights with the Clans.","share",set=["rhen.herd_shared"],standing={"nomads":2},heart="good",road="lantern",major=10),
  O("The city takes them and pays the Clans in credit.","credit",set=["rhen.herd_credit"],standing={"court":1},road="iron",major=10),
  O("The city takes them. The Clans get nothing.","nothing",set=["rhen.herd_taken"],standing={"court":1,"nomads":-3},heart="evil",major=10,adult=True)]),
 N("share","Rhen Windmane","He laughs out loud and slaps your shoulder. The Clans will sing about this, badly."),
 N("credit","Rhen Windmane","Credit. He weighs it. It's a fair price, by city rules. Fine."),
 N("nothing","Rhen Windmane","He looks at you for a long moment, then at the sky. The Reach remembers that kind of thing.")],
 "sc_2_07","After the Clans' camp quest, if companion.rhen.recruited","Rhen Windmane")
conv("a2_handler","Handler in Idealism, Moment 2. Major choice row 5.","talk",[
 N("talk","Cult handler","She fed my sister when the Guard didn't. You'd have joined too.",options=[
  O("Tell me what drew you in.","listen",set=["road.gift2.lantern","handler.talked_down"],road="lantern",heart="good",major=5),
  O("Drag him out and break him where people can watch.","public",set=["road.gift2.iron","handler.broken"],road="iron",major=5),
  O("Break him, then give his sister to the Guard as leverage.","leverage",set=["handler.broken","handler.sister_taken"],heart="evil",major=5,adult=True)]),
 N("listen","Cult handler","Bread. Then names. Then a stamp, a little sheaf. Ysolde Varn's. He cries a bit, and then he tells you everything."),
 N("public","Cult handler","He gives up the bread-stamp's owner in front of the whole cell row. Ysolde Varn."),
 N("leverage","Cult handler","He names Varn. The Guard take the girl anyway, and the handler stops talking for good.")],
 "sc_2_08","In the Dustveil cells, once Varn's letters name him","Cult handler")
conv("a2_listening_well","The Listening Well. Open, Closed or Still Hidden. Major choice row 8.","opening",[
 N("opening","Elder Irena Havel","You owe one of ours a breath.",options=[
  O("I remember the hood.","followed",need=["rf.prologue_followed"]),
  O("Which one?","which",need=["!rf.prologue_followed"])]),
 N("followed","Elder Irena Havel","You followed her. She noticed. She's grown now.",next="pay"),
 N("which","Elder Irena Havel","The one who held your sleeve in the crawl-gap. She was seven.",next="pay"),
 N("pay","Elder Irena Havel","Now you know where we live. What will you pay that breath back with?",options=[
  O("Your secret stays with me.","open",set=["ws.rf.state=open"],heart="good",road="lantern",major=8),
  O("The Guard should know you're down here.","closed",set=["ws.rf.state=closed"],standing={"guard":1},road="iron",major=8),
  O("I'll leave it alone. Forget I came.","hidden",set=["ws.rf.state=still_hidden"],major=8),
  O("There are buyers who'd pay for this map.","sold",set=["ws.rf.state=sold"],heart="evil",major=8,adult=True)]),
 N("open","Elder Irena Havel","Then the Well is open to you. Come down when you need to."),
 N("closed","Elder Irena Havel","She nods slowly. We'll move what we can before they come."),
 N("hidden","Elder Irena Havel","Forgetting is harder than it sounds. Try."),
 N("sold","Elder Irena Havel","She doesn't argue. By morning the tunnel behind her is empty.")],
 "sc_2_09","Under Warrenrow, reaching the Listening Well","Elder Irena Havel")
conv("a2_mender_sickbed","The Mender's sickbed. The Cult's kindest voice.","tend",[
 N("tend","Baltasar Ondrák","It hurts less than it did. That is all medicine is.",options=[
  O("What was it?","what",set=["cult.mender_lab"]),
  O("Draw a weapon.","blade",set=["cult.mender_lab"],road="iron")]),
 N("what","Baltasar Ondrák","A wolf, once. Cold for a thousand years. I gave it a shape. He hums, and steps backward into the tank, and is gone."),
 N("blade","Baltasar Ondrák","He doesn't flinch. Not in here. He steps back into the tank and the black closes over him.")],
 "sc_2_10","In the Mender's lab under the Warrenrow digs","Baltasar Ondrák")
conv("a2_who_you_house","Who You House. A ransom note for a parent. Major choice row 6.","note",[
 N("note","Ransom note","Your parent for the Shepherd's map. Tonight, at the cold door.",options=[
  O("Pay what they ask and bring them home.","paid",set=["house.ransom_paid","household.parent_saved"],heart="good",road="lantern",major=6),
  O("Refuse the deal. Go and get them.","rescue",set=["house.rescued","household.parent_saved"],heart="good",road="iron",major=6),
  O("Offer the Cult a better lead instead.","deal",set=["house.traded_lead","household.parent_saved"],major=6),
  O("Offer them another family's hiding place.","traded",set=["house.traded_family","household.parent_saved"],heart="evil",major=6,adult=True)]),
 N("paid","Ransom note","The map changes hands. By midnight the parent is home, shaking and alive."),
 N("rescue","Ransom note","The cold door is guarded. You go in anyway."),
 N("deal","Ransom note","The Cult takes the lead. Somewhere a cell will be raided by morning. The parent comes home."),
 N("traded","Ransom note","The parent comes home. Two streets over, a door is kicked in before dawn.")],
 "sc_2_11","Finding the note at home; must be answered the same day","Ransom note")
conv("a2_katrina_rumor","Katrina hears where Wade stands now.","rumor",[
 N("rumor","Katrina","They say Wade stands beside the beast-man now. At the cold door.",options=[
  O("I saw him there.","saw",need=["house.rescued"],set=["wade.rumor"]),
  O("He saved me once.","saved",need=["fest.thanked_wade"],set=["wade.rumor"]),
  O("I'm sorry.","sorry",set=["wade.rumor"])]),
 N("saw","Katrina","She straightens the papers on her desk, twice. Did he look at you?"),
 N("saved","Katrina","I know. I was there. I keep thinking about that."),
 N("sorry","Katrina","Don't be. Just tell me if you see him.")],
 "sc_2_11","At the Gate Ward Office after Who You House","Katrina")
conv("a2_preview_scholar","Preview Chamber bark.","bark",[N("bark","Scholar","It answers in pairs. Hot and cold. Push and pull. Don't argue with it.")],
 "sc_2_12","Entering the Preview Chamber","Scholar")
conv("a2_crane_runner","The crane line bark.","bark",[N("bark","Vein runner","The pylons still hold charge. Use theirs if you haven't got your own.")],
 "sc_2_13","Start of the crane line","Vein runner")
conv("a2_choke3_moment","Choke 3, the Spine gate, Moment 3. Major choice row 9.","kessel",[
 N("kessel","Radomir Kessel","They're not monsters. They're my flock. Go home.",next="gate"),
 N("gate","{speaker}","Civilians are still coming up the road. The Beasts are right behind them.",options=[
  O("Hold the line and cover the evacuation.","cover",set=["road.gift3.lantern"],road="lantern",major=9),
  O("Counter-charge into the flock.","charge",set=["road.gift3.iron"],road="iron",major=9),
  O("Close the gate now, with them still outside.","close",set=["choke3.gate_closed_early"],heart="evil",major=9,adult=True)]),
 N("cover","{speaker}","The last cart rolls through. The gate holds."),
 N("charge","{speaker}","The flock breaks against you. The gate holds."),
 N("close","{speaker}","The gate holds. The road outside goes quiet.")],
 "sc_2_14","Choke 3 at the Spine gate, when the Beasts reach the road","The commanding Guard officer, or Rhen if present")
write(["/mnt/project-files/v9-plan/scripts/act2","/home/user/oriid-s-obsidian-library/Claude/scripts/act2"],"Act 2: when each conversation plays","PLAY_WHEN.md")
