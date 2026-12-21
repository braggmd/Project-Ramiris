# Region questlines: the remaining chain steps and the local quests (imported by region.py, which writes the folder).
# Source: Claude/story/Region_questlines_v1_OPTION.md. Every line is a placeholder for Luna. Flags: rq.<region>.<n> when a step is done.
from lib import *
def one(id, comment, who, lines, scene, when, opts=None, tail=None):
    """A short talk: lines play in order; optional choice on the last line; tail = {goto: (who, line)}"""
    nodes=[]
    for i,l in enumerate(lines):
        nid=f"n{i}"
        last=i==len(lines)-1
        if last and opts: nodes.append(N(nid,who,l,options=[O(*o[:2],**o[2]) if len(o)>2 else O(*o) for o in opts]))
        else: nodes.append(N(nid,who,l,next=None if last else f"n{i+1}"))
    for k,(w,l) in (tail or {}).items(): nodes.append(N(k,w,l))
    conv(id,comment,"n0",nodes,scene,when,who)
# ================= 1. Verdant Crowns: the Smoke Survey =================
C="Verdant Crowns, Smoke Survey"
one("rq_crowns_2","Crowns step 2 (field puzzle): the cut stair. Pyre burns the root mats; without it, the long ridge path.","Mattis Glen",[
 "Stair's gone. Roots grew through it and the rain did the rest.",
 "There's a ridge path round. It's an hour. Or you could do the thing with your hands I'm pretending not to have seen."],C,"At the cut stair, rq.crowns.1. Sets rq.crowns.2 on the climb")
one("rq_crowns_3","Crowns step 3 (camp or ruin): the first censer, a Cult censer with the wrong smoke. Put it out, or leave it burning and follow where its resin comes from.","Mattis Glen",[
 "That's no shepherd's fire. Look at the smoke. It's the wrong colour, and it sinks instead of rising.",
 "Two of those things standing guard over a pot of smoke. Somebody wants it lit very badly."],C,"At the dead watch-hut, after the two thralls fall",
 opts=[("Put it out.","out",{"set":["rq.crowns.3","rq.crowns.censer_out"]}),("Leave it. Follow the resin.","follow",{"set":["rq.crowns.3","rq.crowns.censer_followed"]})],
 tail={"out":("Mattis Glen","Good. One down. I'll mark it on the map in black."),"follow":("Mattis Glen","Following the resin. Fine. I'll bring the map. The resin carts come from the quarry road.")})
one("rq_crowns_4","Crowns step 4 (vista): the observatory roof. All seven censers point at the city's west gate.","Mattis Glen",[
 "From up here you can see every smoke. Count with me.",
 "Seven. In a line. And the line ends at the old gate.",
 "That's not a survey. That's a road somebody's marking for something big to walk down."],C,"On the observatory roof at dusk, rq.crowns.3. Sets rq.crowns.4 and fills the Crowns map")
one("rq_crowns_5","Crowns step 5 (lore find): the quarry ledgers. Pitch bought under a false name; the name goes on the Chandler's hunt board.","Mattis Glen",[
 "Forty crates of censer resin a month. For a quarry that burns nothing.",
 "Signed M. Saltmarsh. Somebody's having a joke at our expense.",
 "Take the page. Whoever she is, she keeps very tidy books. That'll be how you find her."],C,"At the quarry office, rq.crowns.4. Sets rq.crowns.5, rq.crowns.done and adds the Chandler clue to the hunt board. Mattis becomes a Daymarket map-seller")
one("rq_crowns_kids","Crowns local quest: Scholar children stuck at the observatory, who climbed to see the moon close up.","Scholar child",[
 "We wanted to see the second moon close up. It isn't any closer up here. It's a very bad moon.",
 "Also we can't get down."],"Verdant Crowns local quest","Act 1 on, at the observatory ledge at night",
 opts=[("One at a time. Hold on to me.","carry",{"set":["rq.crowns.kids"],"heart":"good"}),("There's a long path. I'll show you.","path",{"set":["rq.crowns.kids"]})],
 tail={"carry":("Scholar child","You're very slow. Thank you for being very slow."),"path":("Scholar child","This is the longest path in the world. We're going to tell everyone you were brave anyway.")})
one("rq_crowns_quarry","Crowns local quest: a quarryman alive under a rockfall. Pyre or tools clear it; the crew remembers either way.","Quarry foreman",[
 "He's under there. I can hear him swearing, so he's alive.",
 "We've been digging since noon. Stone keeps sliding back."],"Verdant Crowns local quest","Act 1 on, at the quarry face. Sets rq.crowns.quarry when he is out; the crew gives a discount on stone and a nod in the Daymarket",
 opts=[("Stand back.","clear"),("Give me a pick.","dig")],
 tail={"clear":("Quarry foreman","He stares at the cleared rock, then at you. Right. We'll say it was the pick."),"dig":("Quarry foreman","Three of us on the big one. On my count. You're stronger than you look.")})
# ================= 2. Whispering Groves: the Chime Road =================
G="Whispering Groves, Chime Road"
one("rq_groves_2","Groves step 2 (field puzzle): the singing hollow. Stand where the notes cross and a Shard surfaces.","Sorrel",[
 "Here it comes. Don't cover your ears. Count the trees as they ring.",
 "There. Where two notes meet and cancel out. Stand in the quiet. The ground will give something up."],G,"In the singing hollow during a Chime Storm, rq.groves.1. Sets rq.groves.2 when the Shard surfaces")
one("rq_groves_3","Groves step 3 (camp or ruin): a First War listening post cut by the Warren Corps. A Shard plays a Listener's warning. The Corps is first named here.","Shard voice",[
 "Post six, to the Corps. Something is digging under the line. Not ours. It doesn't stop for night.",
 "If you hear this, we didn't hold. Tell the King the Corps kept its word."],G,"At the old listening post, rq.groves.2. Sets rq.groves.3 and the codex entry for the Warren Corps")
one("rq_groves_4","Groves step 4 (Cult site): Inkward thieves cracking Shards with Cult tools. Drive them off, or follow them to the Reader's buyer.","Sorrel",[
 "They're breaking them. Every crack, a voice goes out. Somebody's last words, gone for coin."],G,"On the shrine path, rq.groves.3",
 opts=[("Drive them off.","drive",{"set":["rq.groves.4","rq.groves.thieves_off"]}),("Let them run. Follow.","follow",{"set":["rq.groves.4","rq.groves.thieves_followed"]})],
 tail={"drive":("Sorrel","Gather what's whole. Carefully. Like eggs that remember things."),"follow":("Sorrel","They'll run to whoever pays them. I'll stay with the Shards. Bring me a name.")})
one("rq_groves_5","Groves step 5 (region story): the Matron takes the Shards. This is the Grove Wardens' Errand and opens their Test.","Matron Silverwhisper",[
 "Sorrel said a stranger heard the wrong chime. I said strangers hear what they like.",
 "Five Shards. Whole. She lays one hand on them and closes her eyes for a long time.",
 "I was wrong, and I'm old enough to say it quickly. The Wardens have a Test. You've earned the right to fail it."],G,"At the Whispering Shrine, rq.groves.4. Sets rq.groves.5, rq.groves.done and the Grove Wardens' Errand")
one("rq_groves_lost","Groves local quest: a pilgrim following a Shard's voice that sounds like her dead sister, into a Chime Storm.","Pilgrim",[
 "Don't. She's just past those trees. She's calling me. She hasn't called me in nine years."],"Whispering Groves local quest","During a Chime Storm, on the grove road",
 opts=[("It's a Shard. Come with me.","lead",{"set":["rq.groves.lost"],"heart":"good"}),("Go and hear it, then. I'll wait.","hear",{"set":["rq.groves.lost"]})],
 tail={"lead":("Pilgrim","She lets you take her arm. At the road she says quietly that it said her name the way Mother did."),"hear":("Pilgrim","An hour later she comes back soaked, the Shard in both hands. She says she's done listening now, and she looks lighter.")})
one("rq_groves_blight","Groves local quest: a ring of grey trees spreading from a buried Cult censer. Dig it up and the ring stops.","Grove Warden",[
 "Every week the grey's a pace wider. The trees don't fall. They just stop.",
 "Something's under the middle. We can't get near it without our hands going numb."],"Whispering Groves local quest","Acts 2 to 3, at the grey ring. Sets rq.groves.blight when the censer is dug up; the ring greens over a week")
# ================= 3. The ice range: the Frozen Toll =================
I="Ice range, Frozen Toll"
one("rq_ice_2","Ice step 2 (field puzzle): the snapped rope bridge. Hoarfrost bridges the gaps in short pieces.","Edda Lorn",[
 "Rope's cut clean. Not frayed. Somebody wanted this bridge down.",
 "You did it in the dungeon. Short pieces, quick steps. Don't stop in the middle."],I,"At the toll bridge, rq.ice.1 (speaker: Ice cutter if Edda wasn't freed). Sets rq.ice.2 across")
one("rq_ice_3","Ice step 3 (people on the road): Old Brannoch has the cutters. He took them in from the Skirlers, and wants an old toll of ice paid.","Old Brannoch",[
 "They're mine now. Fed and warm, the ungrateful lot.",
 "Their fathers cut my ice for twenty winters and never paid the toll. I'll keep the sons till someone does.",
 "And I'll keep them till that flock in the cliff is gone, toll or no toll. Those birds aren't natural."],I,"At the hermit's cave, rq.ice.2. Sets rq.ice.3")
one("rq_ice_4","Ice step 4 (hunt): the Skirler roost, strung by the Chandler. Clear it and the cutters can go home.","Ice cutter",[
 "There's censers strung in the roost. Little ones. Somebody's keeping the flock drunk on smoke."],I,"At the Skirler roost, rq.ice.3. After the roost is cleared, sets rq.ice.4 and a Chandler clue")
one("rq_ice_statue","Ice local quest: a calcified climber halfway up a face. His family wants his last words; the Scholars can read them from a Shard in his pack.","Climber's sister",[
 "He's still up there. White as chalk. We can see him from the hut on a clear day.",
 "There's a Shard in his pack. He always carried one. Bring it down and the Scholars can tell us what he said."],"Ice range local quest","After the Ice Dungeon, at the cutters' hamlet. Sets rq.ice.statue when the Shard is handed to a Scholar")
one("rq_ice_springs","Ice local quest: hot springs that thaw a hidden path in daytime only.","Ice cutter",[
 "The springs steam at noon. Ice on the far wall goes soft for an hour.",
 "My grandfather swore there was a door behind it. He also swore at the weather, so."],"Ice range local quest","After the Ice Dungeon, at the hot springs. The path opens between the 11th and 13th hour. Sets rq.ice.springs inside")
# ================= 4. Endless Reach: the Thunder Road =================
R="Endless Reach, Thunder Road"
one("rq_reach_2","Reach step 2 (field puzzle): the Scarred Basin. Storm-charged craters power a dead pylon that opens a ruin door.","Hollis Dray",[
 "When the Thunderstep comes through, the craters light up like bowls of fire.",
 "That pylon hasn't moved since before my grandmother. Wonder what it'd do with a bellyful of storm."],R,"At the Scarred Basin, rq.reach.1. Sets rq.reach.2 when the ruin door opens")
one("rq_reach_3","Reach step 3 (lore find): a First War relay station. The Fifth King's engineers came to fix the seal's weak point, and stopped. Ties to Stormheart's Echo.","Relay log",[
 "Day nine. Weak point found. Repairs need two more crews and a season.",
 "Day ten. The King says it can wait. We go home tomorrow.",
 "There are no more days in the log."],R,"In the basin ruin, rq.reach.2. Sets rq.reach.3 and a Field Grammar fragment")
one("rq_reach_4","Reach step 4 (Cult site): the Shepherd's pens. Stolen Clan beasts and corpse puppets in cages. Free the beasts. The convoy route is on the gate log.","Hollis Dray",[
 "Those are Clan brands. Every one. They'll have been missing a month at least.",
 "Open the pens. They'll find their own way home. Beasts are better at that than people."],R,"At the Shepherd's pens, rq.reach.3. Sets rq.reach.4, freed beasts, and the Shepherd's convoy clue")
one("rq_reach_5","Reach step 5 (hunt): the Thunderhoof herd bull, maddened by a Cult censer in the grass. Calm it or bring it down.","Rhen Windmane",[
 "Something's in the grass by his feet. A censer. He's been breathing that smoke for days.",
 "Put it out and he might come back to himself. Might."],R,"At the herd bull's ground, rq.reach.4 (speaker: Hollis Dray if Rhen isn't with the player)",
 opts=[("Put out the censer. Calm him.","calm",{"set":["rq.reach.5","rq.reach.bull_calmed"],"heart":"good"}),("He's too far gone. Bring him down.","down",{"set":["rq.reach.5","rq.reach.bull_down"]})],
 tail={"calm":("Rhen Windmane","He stands there shaking. Then he turns, and the whole herd turns with him."),"down":("Rhen Windmane","The herd waits a long time by him. Then they move again. They always do.")})
one("rq_reach_6","Reach step 6 (vista): Thunder's Crown in a storm. The whole Reach fills the map; Stormheart's pylon ring shows below.","Hollis Dray",[
 "My father said you could see the edge of the world from the Crown. You can't. You can see further than you'd like.",
 "That ring of pylons down there. Those weren't built by anyone I've ever met."],R,"On Thunder's Crown during a storm, rq.reach.5. Sets rq.reach.6, rq.reach.done; fills the Reach map. Hollis becomes a road trader")
one("rq_reach_birds","Reach local quest: a Thunderbird nest on a lightning tree. Keep the Skirlers off it through one storm.","Clan child",[
 "The big bird only lays when the storms come. The grey ones come for the eggs every time.",
 "If you keep them off till the storm's done, the chicks will know your smell for ever."],"Endless Reach local quest","Act 2 on, at the lightning tree before a storm. Sets rq.reach.birds if the nest survives the storm")
# ================= 5. Azure Expanse: the Drowned Bell =================
S="Azure Expanse, Drowned Bell"
one("rq_sea_2","Sea step 2 (field puzzle): a low-tide cave. Aqua holds the water back; without it, wait for the lowest tide.","Maren Shoal",[
 "The cave only shows at the bottom of the tide. We'll have about as long as it takes to sing a short song.",
 "Unless the water will lend you a hand. Then we've got as long as you can hold your breath, in a manner of speaking."],S,"At the Shallows reef cave, rq.sea.1. Sets rq.sea.2 inside")
one("rq_sea_3","Sea step 3 (camp or ruin): a drowned First War chapel. The bell's rope is tied to a body in old fleet uniform. The Legion's tale is true.","Maren Shoal",[
 "The uniform. That's the old fleet. That's the King's colours.",
 "My grandmother said the Legion were sailors who'd done something unforgivable. She never said what.",
 "He tied himself to the bell rope. So it would ring when he went down."],S,"In the sunken chapel, rq.sea.2. Sets rq.sea.3 and the codex entry for the King's fleet")
one("rq_sea_5","Sea step 5 (hunt): an Azure Drake sick with the Mender's sludge follows the bell. Aqua cleanses it; without Aqua, drive it off.","Maren Shoal",[
 "It's been following us since the hulk. It's sick. Look at the black in its gills.",
 "It's not hunting us. It's hunting the sound. It thinks the bell is someone calling."],S,"In the Veils, rq.sea.4",
 opts=[("Cleanse it.","clean",{"need":["power.aqua"],"set":["rq.sea.5","rq.sea.drake_clean"],"heart":"good"}),("Drive it off.","off",{"set":["rq.sea.5","rq.sea.drake_off"]})],
 tail={"clean":("Maren Shoal","The black runs out of it like ink in rain. It dives, and doesn't come back up."),"off":("Maren Shoal","It goes. The next bell will bring it back.")})
one("rq_sea_koi","Sea local quest: Luminous Koi light a safe channel at night. A Reefborn child counts them every year, and this year there are fewer.","Reefborn child",[
 "Last year a hundred and twelve. This year sixty. Something's eating them, or something's scaring them.",
 "Will you come out at night and count with me? You have to be quiet. They hate talkers."],"Azure Expanse local quest","Act 2 on, at the Reefborn jetty at dusk. Sets rq.sea.koi when the Cult censer on the channel floor is found")
one("rq_sea_whale","Sea local quest: a Sky-Whale beached on a sandbar. Aqua or the tide floats it back; the Stormcallers bless the player either way.","Stormcaller",[
 "We don't touch the sky-whales. Bad luck for a year.",
 "But nobody said anything about you."],"Azure Expanse local quest","Act 2 on, at the sandbar. Sets rq.sea.whale when it floats; Stormcaller standing up one step")
# ================= 6. Verdant Veil: the Walking Wood =================
V="Verdant Veil, Walking Wood"
one("rq_veil_2","Veil step 2 (field puzzle): re-tie the cut rope roads in the canopy. Hoarfrost freezes a swinging line; Volt runs a dead lift.","Bryn",[
 "That's our rope road. Somebody cut it on purpose. See the knife marks?",
 "Don't look down. That's what Gran says. I always look down."],V,"In the canopy, rq.veil.1. Sets rq.veil.2 when the road is tied")
one("rq_veil_3","Veil step 3 (people on the road): the canopy village is sick and coughing black. Elder Thornwhisper asks for a clean spring. This is the Verdant Kin Door.","Elder Thornwhisper",[
 "Bryn brought a stranger. Bryn brings home every stray.",
 "Our people are coughing black. The spring tastes of iron and old smoke.",
 "Find where it's fouled. Then we'll talk about whether you're a stray."],V,"In the canopy village, rq.veil.2. Sets rq.veil.3 and the Verdant Kin Door")
one("rq_veil_4","Veil step 4 (Cult site): the Veil's Wound. Binders guard a sludge pipe from the Warrenrow digs. Cut the pipe.","Bryn",[
 "That's not a root. Roots don't go clank.",
 "It comes all the way from the city. Somebody's been pouring their bad into our forest."],V,"At the Veil's Wound, rq.veil.3. Sets rq.veil.4 when the pipe is cut, and the Mender clue")
one("rq_veil_5","Veil step 5 (region story): the Wound stops growing for a while. Lirael's test (Major choices row 12) is here if she is with the player.","Elder Thornwhisper",[
 "The grey has stopped spreading. It has stopped. It has not gone. The forest will take a long while to believe it.",
 "You're not a stray. Bryn was right. Bryn is always right, it's very tiring."],V,"At the Wound's edge, rq.veil.4. Sets rq.veil.5, rq.veil.done, the Veil waystone and clean water for the canopy villages. Lirael's test plays after this if she is present")
one("rq_veil_seed","Veil local quest: a seed-keeper's last seed of a tree that grew before the war. Plant it in the right light.","Seed-keeper",[
 "Last one. Before the war there were forests of them. They need dusk light, and only dusk.",
 "Plant it where the sun comes through at day's end and nowhere else. If you get it wrong, there's no second seed."],"Verdant Veil local quest","Act 3 on, in a canopy village. Sets rq.veil.seed when planted in a dusk gap")
one("rq_veil_stone","Veil local quest: a calcified Kin scout. The Kin want the player to carry the stone home, which is heavy and slow.","Kin scout's brother",[
 "She went white out past the edge. We can't leave her there with the moss.",
 "She's heavy. She was always heavy, she ate like three. Will you carry her home?"],"Verdant Veil local quest","Act 3 on, on the forest floor. The player walks at half speed with no casting while carrying. Sets rq.veil.stone at the village")
# ================= 7. Frostshatter Peaks: the anchor stone =================
one("rq_peaks_anchor","Peaks local quest: a cracked anchor stone of the edge storm. The Warrenkin keep it sealed with an old song. Learn it with Thrum, or carry stone to patch it.","Warrenkin singer",[
 "Hear that whine? That's the storm getting in through the crack.",
 "We sing it shut every night. Our voices are getting old. Will you learn the song, or carry us stone?"],"Frostshatter local quest","Act 3 on, at the anchor stone above the deepest warren",
 opts=[("Teach me the song.","song",{"need":["power.thrum"],"set":["rq.peaks.anchor"]}),("I'll carry stone.","stone",{"set":["rq.peaks.anchor"]})],
 tail={"song":("Warrenkin singer","You've got the note. You've got it! Sing it from the bottom of your chest."),"stone":("Warrenkin singer","Three loads from the scree. Mind the wind. It wants you off the mountain.")})
