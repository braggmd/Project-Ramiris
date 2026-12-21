# Rabbit Folk access by Heart, and the other ways to the Draw gate [Oriid Direct - 15:50 - 12/02/2026].
# Design note: Claude/story/Rabbit_Folk_access_v1_OPTION.md. Heart bands are the systems thread's (data/home/property.json), read live as ws.heart.band.
from lib import N,O,conv,write
G="ws.heart.band=good|ws.heart.band=absolute_good"
conv("rf_read_good","The Warrenkin gate reads a good heart. Plays before a3_warrenkin when ws.heart.band is good (absolute_good has its own read, rf_read_absolute_good).","smell",[
 N("smell","Narration","She leans close and breathes in slowly, the way you'd smell bread.",next="say"),
 N("say","Elder Irena Havel","The traders said you'd come. They said less than this. You smell like someone who keeps things.")],
 "sc_3_06","Arriving at the Warrenkin gate, heart band good","Elder Irena Havel")
conv("rf_read_absolute_good","The Warrenkin gate reads an absolutely good heart. The home is offered outright once their quests are done (property.json rabbitFolk.byHeart). Plays before a3_warrenkin.","smell",[
 N("smell","Narration","She breathes in, and then again, as if she didn't trust it the first time.",next="ears"),
 N("ears","Elder Irena Havel","Behind her, the Listeners' ears come up one after another down the run, like lamps being lit.",next="say"),
 N("say","Elder Irena Havel","We haven't smelt that since the Corps. Come in. When the work's done there's a door down here with your name on it, if you want one.")],
 "sc_3_06","Arriving at the Warrenkin gate, heart band absolute_good","Elder Irena Havel")
# ---------- The entry: the first time a Rabbit Folk reads the player, in the city (Act 2, the Listening Well) ----------
conv("rf_read_entry","The Heart-reading entry: Hesper at the Listening Well is the first Rabbit Folk to read the player. Teaches that they read the private Heart, which fame doesn't change (Oriid 15:50). Plays once, before a2_listening_well.","sniff",[
 N("sniff","Hesper","She stops halfway through counting coins and breathes in through her nose. Under the hood, something long twitches.",next="ask"),
 N("ask","Hesper","You've been wondering why nobody in Warrenrow ever cheats you. Or why some of them always do.",options=[
  O("What did you just do?","what"),
  O("Who's cheating me?","who")]),
 N("what","Hesper","Smelt you. We all do it. Not your sweat. What you'd do with a lost purse when nobody's looking.",next="fame"),
 N("who","Hesper","The ones who smelt something they didn't like. Don't take it personally. Take it seriously.",next="fame"),
 N("fame","Hesper","Out there they'll call you whatever your deeds sound like. Down here we go by what's under the deeds. You can't talk us round. You can only change.")],
 "sc_2_listening_well","First talk with Hesper at the Listening Well, before a2_listening_well. Sets rf.read.seen","Hesper")
conv("rf_fame","From Act 3 the Rabbit Folk also hear the player's public name (property.json alsoHearsFameFromAct). A Listener notes when fame and Heart disagree. Plays once at the Warrenkin gate or in Warrenrow.","say",[
 N("say","Listener","The traders sing about you now. Badly. Somebody rhymed your name with 'gallows'.",next="match"),
 N("match","Listener","{fame_match}")],
 "Act 3 on","After rf_read_*, the next visit to the Warrenkin gate or Warrenrow. {fame_match}: 'The song and your smell agree. That's rarer than you'd think.' when ws.fame and ws.heart.band point the same way; 'The song says one thing. Your smell says another. We listen to the smell.' when they don't","Listener")
conv("rf_read_neutral","The Warrenkin gate reads a mixed heart. Plays before a3_warrenkin when ws.heart.band is neutral.","smell",[
 N("smell","Narration","She breathes in, and her ears go flat, then lift halfway.",next="say"),
 N("say","Elder Irena Havel","Both. Most people are. You can walk our runs with one of us beside you. A door of your own, you'd have to earn.")],
 "sc_3_06","Arriving at the Warrenkin gate, heart band neutral","Elder Irena Havel")
conv("rf_read_evil","The Warrenkin gate reads an evil heart the world has not caught up with. Plays before a3_warrenkin when ws.heart.band is evil.","smell",[
 N("smell","Narration","She breathes in once and steps back.",next="say"),
 N("say","Elder Irena Havel","The traders call you a hero. Your heart says other things, and it's louder. Walk through. Don't stop. Don't touch anything warm.")],
 "sc_3_06","Arriving at the Warrenkin gate, heart band evil","Elder Irena Havel")
conv("rf_read_absolute_evil","The Warrenkin gate refuses. Plays instead of a3_warrenkin when ws.heart.band is absolute_evil.","smell",[
 N("smell","Narration","She doesn't come close. She doesn't need to. Behind her, every Listener in the run has gone still.",next="no"),
 N("no","Elder Irena Havel","No.",options=[
  O("Then I'll find another way.","other",set=["ws.rf_state=refused"]),
  O("Then I'll go through you.","through",set=["ws.rf_state=hostile","ws.rf.draw_route=force"],heart="evil",major=42,adult=True)]),
 N("other","Elder Irena Havel","Every way down is ours. We'll hear you on all of them."),
 N("through","Elder Irena Havel","She lifts one hand. The dark fills with nets.")],
 "sc_3_06","Arriving at the Warrenkin gate, heart band absolute_evil","Elder Irena Havel")
conv("rf_earn","A neutral heart earns a door. Plays after rf_read_neutral, with Irena's grandson Tobin as guide.","offer",[
 N("offer","Tobin Havel","Grandmother says you can earn a door. There are three ways anybody's done it.",options=[
  O("I'll carry what needs carrying.","carry",set=["rf.earn.carry"]),
  O("Teach me the anchor song.","song",set=["rf.earn.song"]),
  O("Someone here already owes me.","sponsor",need=["scene:pro_hooded"],set=["rf.earn.sponsor"]),
  O("Not now.","later")]),
 N("carry","Tobin Havel","Three of ours died on the high run in the last storm. Bring them home. Nobody's been able to."),
 N("song","Tobin Havel","The anchor stone on the ridge is cracking. Keep it sung through one storm and they'll know your voice."),
 N("sponsor","Tobin Havel","The child from the Festival? She's mine. My sister. She's been asking when you'd come."),
 N("later","Tobin Havel","The offer keeps. We don't.")],
 "sc_3_06","After rf_read_neutral, at the Warrenkin gate","Tobin Havel")
conv("rf_home_good","The burrow, offered outright. Plays after rq_rf_8 when ws.heart.band is good or absolute_good.","offer",[
 N("offer","Elder Irena Havel","There's a burrow by the warm wall. It's been empty since my brother. Nobody will ask you to leave it.",options=[
  O("I'll take it.","take",set=["home.rabbit_folk_burrow.owned"]),
  O("Keep it for me. I'm not done out there.","keep",set=["home.rabbit_folk_burrow.offered"])]),
 N("take","Elder Irena Havel","Shoes off inside. That's the only rule we'll make you keep."),
 N("keep","Elder Irena Havel","It'll keep. So will we.")],
 "sc_3_06","After rq_rf_8, heart band good or absolute_good","Elder Irena Havel")
conv("rf_home_earned","The burrow, earned. Plays after rq_rf_8 and one rf_earn task when ws.heart.band is neutral.","offer",[
 N("offer","Elder Irena Havel","You did the work. That's a door, out on the cold side. The warm wall is for people we're sure of.",options=[
  O("A door is enough.","take",set=["home.rabbit_folk_burrow.owned"]),
  O("Keep it for me.","keep",set=["home.rabbit_folk_burrow.offered"])]),
 N("take","Elder Irena Havel","Then it's yours. Knock before you come in. We do."),
 N("keep","Elder Irena Havel","It'll keep.")],
 "sc_3_06","After rq_rf_8 and quest.rf_earn.done, heart band neutral","Elder Irena Havel")
conv("rf_home_lapsed","An owned burrow while the heart has turned. Plays on reaching the burrow when home.rabbit_folk_burrow.owned and ws.heart.band is evil or absolute_evil. The burrow reopens when the band climbs back.","door",[
 N("door","Tobin Havel","Your burrow's kept. Swept, even. You can't sleep in it until you smell like yourself again.")],
 "Any","Reaching the burrow after the heart band falls to evil","Tobin Havel")
conv("rf_smuggler","Nim, a fringe runner who lives on the human side and hides her ears under a hood. Takes the player to the Draw gate. Plays in Warrenrow or at the Peaks' foot.","offer",[
 N("offer","Nim","They won't let you in, will they. I can hear it on you from here. Three hundred marks and I know a run they've forgotten.",options=[
  O("Three hundred. Done.","paid",set=["rf.smuggler.paid","ws.rf.draw_route=smuggler"]),
  O("Two hundred, and I don't tell them your name.","haggled",need=["skill.haggle"],set=["rf.smuggler.paid","ws.rf.draw_route=smuggler"]),
  O("You'll take me for nothing, or I tell the Warren what you do.","threat",set=["rf.smuggler.paid","rf.smuggler.threatened","ws.rf.draw_route=smuggler"],heart="evil"),
  O("No.","no")]),
 N("paid","Nim","They'll know when the deep opens. They always know. I won't be anywhere near it when you come out."),
 N("haggled","Nim","Fine. And I'd keep my name out of your mouth anyway. They'll ask."),
 N("threat","Nim","Her ears go flat under the hood. She takes you anyway. She doesn't speak again."),
 N("no","Nim","Then good luck with the front door.")],
 "Act 3 to 5","Warrenrow or the Peaks' foot, after ws.rf_state=refused (or any time, for a player who wants to avoid the Warren)","Nim")
conv("rf_sneak_heard","A Listener hears a sneaking player. Plays if the player is detected on the Warren's outer runs. The player can still run for the Draw gate.","heard",[
 N("heard","Listener","Heard you. Heard your heart three runs back.",next="call"),
 N("call","Narration","She doesn't shout. She knocks twice on the stone, and every wall answers.")],
 "Act 3 to 5","Detected while sneaking through the Warren's outer runs","Listener")
conv("rf_reckoning","The Warren waits at the burrow mouth when the player comes out of the Deep Warren by a way they were not given. Plays on leaving the Draw labyrinth if rf.sneak.seen or rf.smuggler.paid. Major choice row 42.","wait",[
 N("wait","Elder Irena Havel","The deep rang when you opened it. It always does. You walked our dark without asking.",next="pell"),
 N("pell","Narration","Behind her stand the Listeners who heard you. If Nim brought you, she is there too, held by two of them, hood off.",options=[
  O("Hear me out.","hear",need=["!ws.heart.band=absolute_evil"],heart="good",major=42),
  O("It was my doing. Let her go.","free",need=["rf.smuggler.paid"],set=["ws.rf.smuggler=spared","ws.rf_state=sentenced"],heart="good",major=42),
  O("She took my money. Do what you like with her.","sell",need=["rf.smuggler.paid"],set=["ws.rf.smuggler=exiled","ws.rf_state=watched"],heart="evil",major=42),
  O("Draw your weapon.","fight",set=["ws.rf_state=hostile","rf.reckoning.fight"],heart="evil",major=42),
  O("Run.","run",set=["ws.rf_state=hostile","rf.reckoning.ran"])]),
 N("hear","Elder Irena Havel","She listens with her eyes shut. When you're done, she opens them.",next="sentence"),
 N("sentence","Elder Irena Havel","Hold the old tunnels with us when the Cult comes. No pay, no thanks. Then we'll talk about doors.",options=[
  O("I'll hold them.","serve",set=["ws.rf_state=sentenced","rf.sentence.tunnels"]),
  O("No.","fight")]),
 N("serve","Elder Irena Havel","Nim goes free. She doesn't look at you."),
 N("free","Elder Irena Havel","Then you carry it. The tunnels, when the Cult comes. Nim, go home."),
 N("sell","Nim","She doesn't fight them. She just watches you the whole way out."),
 N("fight","Elder Irena Havel","Nets first. Then the dark. Nets first. Then the dark. Gone is enough for us."),
 N("run","Elder Irena Havel","She lets you go. Every run behind you is closing.")],
 "Act 3 to 5","Leaving the Draw labyrinth after a sneak that was heard, or by Nim's run","Elder Irena Havel")

# Burnt winter hay (elements thread, Verge chemistry patch 0005: ws.rf.hay.burned = stacks lost, 0-4). 2026-12-04. Desperation canon:
# lost feed lands hard. Plays once on the next visit to the burrow mouth after a fire. Options set rf.hay.<file>.told so each plays once;
# ws.rf.hay.owed=1 marks a promise to bring feed (for the quests thread, if they want a delivery task).
HAY_DONE=["rf.hay.lost.told"]
conv("rf_hay_lost","Some of the Warren's winter hay has burned (1 to 3 stacks). Tobin at the burrow mouth. Plays once, the next visit after the fire.","ash",[
 N("ash","Narration","A black patch by the burrow mouth where a stack of hay stood. Two kits rake the ash for anything that didn't burn.",next="count"),
 N("count","Tobin Havel","That was a month of feed. We counted it twice. We count everything twice.",next="smoke"),
 N("smoke","Tobin Havel","Smoke carries in the runs. Every Listener heard it go up.",options=[
  O("That fire was mine. I'll make it right.","own",set=HAY_DONE+["ws.rf.hay.owed=1"],heart="good"),
  O("It wasn't me.","deny",set=HAY_DONE),
  O("It's only hay.","scorn",set=HAY_DONE+["rf.hay.scorned"],heart="evil")]),
 N("own","Tobin Havel","Then bring feed up the valley before the snow does. Sorry doesn't fill a belly."),
 N("deny","Tobin Havel","Maybe it wasn't. The hay's still ash."),
 N("scorn","Tobin Havel","Only hay. Say that to a kit in the second month of snow.")],
 "Act 3 to 5","Next visit to the burrow mouth after ws.rf.hay.burned reaches 1 to 3 (file need)","Tobin Havel",
 need=["ws.rf.hay.burned=1|ws.rf.hay.burned=2|ws.rf.hay.burned=3","!rf.hay.lost.told"])
GONE_DONE=["rf.hay.gone.told"]
conv("rf_hay_gone","All four stacks of the Warren's winter hay have burned. Elder Irena at the burrow mouth, the Warren out behind her. Plays once, the next visit after the last stack goes.","ash",[
 N("ash","Narration","All four stacks are ash. The whole Warren is out at the burrow mouth, and nobody speaks.",next="winter"),
 N("winter","Elder Irena Havel","Four stacks. That was the winter.",next="cull"),
 N("cull","Elder Irena Havel","When the feed runs out, the old ones stop eating first. I will be first. Then we choose among the kits.",next="smell"),
 N("smell","Elder Irena Havel","Remember the smell of it. We will.",options=[
  O("I'll bring feed. All of it, before the snow.","own",set=GONE_DONE+["ws.rf.hay.owed=4"],heart="good"),
  O("It wasn't me.","deny",set=GONE_DONE),
  O("Say nothing.","silent",set=GONE_DONE+["rf.hay.scorned"])]),
 N("own","Elder Irena Havel","Then go now. Every day you stand here talking, someone here eats less."),
 N("deny","Elder Irena Havel","The fire doesn't care who. Neither will the snow."),
 N("silent","Narration","She waits. Then she turns her back on you, and the Warren turns with her.")],
 "Act 3 to 5","Next visit to the burrow mouth after ws.rf.hay.burned reaches 4 (file need). Plays instead of rf_hay_lost","Elder Irena Havel",
 need=["ws.rf.hay.burned=4","!rf.hay.gone.told"])
write(["/mnt/project-files/v9-plan/scripts/rabbit_folk","/home/user/oriid-s-obsidian-library/Claude/scripts/rabbit_folk"],"Rabbit Folk access: when each conversation plays","PLAY_WHEN.md")
