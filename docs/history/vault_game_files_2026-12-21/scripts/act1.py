from lib import *
# ---------- PROLOGUE ----------
# FINAL DRAFT v2 (Claude, 2026-12-02, coordinator relay 22:19Z): the opening hour polished, from origin night to the first Citadel stair.
# Order and beats follow Claude/story/Level_design_Festival_and_escape_v1_OPTION.md. v1 is in Claude/archive/opening_v1/. Flags and ids unchanged.
# The three Dais deaths speak in Claude/scripts/kings_fingers/ (kf_rook_dais, kf_arden_dais, kf_fane_dais, kf_fane_knife). Luna owns the final wording.
conv("pro_origin_family","FINAL DRAFT. Origin night, Loving family. Sets the run goal: find the parents.","door",[
 N("door","{speaker}","Coat. Yes, the coat, it's cold on the Ring after dark. Back before the horn.",options=[
  O("Before the horn. Promise.","go",promise=("origin_home","come home before the horn"),set=["origin.family","origin.goal_parents"]),
  O("Can't I stay for the fireworks?","plead",set=["origin.family"])]),
 N("plead","{speaker}","The fireworks go up over the whole city. You'll see them from our step, with something warm in your hands. Go on.",next="go"),
 N("go","{speaker}","One coin. Buy something sweet and come straight home. We'll leave the door on the latch.")],
 "sc_p_01","New game, Loving family origin, at the front door before the Festival","The parent's name from the origin")
conv("pro_origin_orphan","FINAL DRAFT. Origin night, Orphan. Sets the run goal: the hidden Dustveil stair.","warn",[
 N("warn","Shelter kid","Listen. If the grates start shaking, you don't look, you go. The stair behind the rope stall. Nobody follows you down it.",options=[
  O("Show me where.","show",set=["origin.orphan","origin.goal_stair"]),
  O("Why would the grates shake?","why",set=["origin.orphan"])]),
 N("why","Shelter kid","They shook the year before you came. Half of us made the stair. The other half have their names on the wall by the gate.",next="show"),
 N("show","Shelter kid","Third stall from the fountain. Knock twice on the post and the rope drops. Then have fun. I mean it.")],
 "sc_p_01","New game, Orphan origin, in the shelter yard","Shelter kid")
conv("pro_origin_escaped","FINAL DRAFT. Origin night, Escaped slave. No one speaks; the tally is the voice. Sets the run goal: the Warrenrow debt-shelter.","tally",[
 N("tally","The wall","Fourteen marks scratched beside the door. A fifteenth, still pale where the knife went in.",options=[
  O("Count the steps to the shelter again.","count",set=["origin.escaped","origin.goal_shelter"]),
  O("Add a mark.","mark",set=["origin.escaped","origin.goal_shelter","origin.tally_marked"])]),
 N("count","The wall","Two hundred and twelve steps, across the Ring and down into Warrenrow. Tonight the Ring will be loud enough to cover every one."),
 N("mark","The wall","Sixteen. The last one, if the steps hold.")],
 "sc_p_01","New game, Escaped slave origin, in the hiding room","none (narration card)")
conv("pro_ring_friend","FINAL DRAFT. Ring entry. A friend runs ahead; the first sprint.","a",[
 N("a","Tam","There you are! Race you to the halo stair. Loser carries the sweets.",options=[
  O("Run.","run",set=["fest.raced"]),
  O("You go. I'll walk.","walk")]),
 N("run","Tam","Cheat! You had a head start. You always have a head start."),
 N("walk","Tam","Slow as a Council clerk. I'll save you a step.")],
 "sc_p_02","Entering the plaza from the west spoke street","Tam (a friend, any origin)")
conv("pro_ring_lamp","FINAL DRAFT. Equinox in the Ring. A lamp-tender lets the child light a wick. The first fire the player makes, and the first Pyre echo.","wick",[
 N("wick","Lamp-tender","Steady hands? Here. That one, at the end. Just the one, mind.",options=[
  O("Light it.","lit",set=["fest.lit_wick"]),
  O("Shake your head.","no")]),
 N("lit","Lamp-tender","There. That one's yours now, every Equinox. Come back when you're grown and light the whole row."),
 N("no","Lamp-tender","Fair enough. Fire's not for everyone. It'll keep.")],
 "sc_p_02","Talking to the lamp-tender by the halo stair, before the speech","Lamp-tender")
conv("pro_stall_tag","FINAL DRAFT. Stall-roof tag. Teaches the child's climb on roofs the escape will use later.","a",[
 N("a","Stall kid","You're it! No touching the ground, ground is lava, everybody knows that.",options=[
  O("Climb up and chase them.","chase",set=["fest.played_tag"]),
  O("Not now.","no")]),
 N("chase","Stall kid","Ow, my hat! Fine, fine. You're quick for somebody who climbs like a cat with no feet."),
 N("no","Stall kid","Then stand there and be the floor.")],
 "sc_p_02","At the stall rows, when the tag children call over","Stall kid")
conv("pro_bell_game","FINAL DRAFT. The bell game. Teaches the throw, and that a Guard turns towards noise.","a",[
 N("a","Stall keeper","Three pebbles. Ring the bell and the sweet's yours. Miss and you've made an old woman very happy.",options=[
  O("Throw.","ring",set=["fest.bell_rung"]),
  O("Keep your coin.","no")]),
 N("ring","Stall keeper","Ha! Look, you've turned the Guard round. Everyone looks when a bell goes. Remember that.",next="sweet"),
 N("sweet","Stall keeper","Here. Honey and salt. Don't tell your friends it was free."),
 N("no","Stall keeper","Clever. Keeping your money on Festival night. You'll go far.")],
 "sc_p_02","At the bell post by the stall rows","Stall keeper")
conv("pro_ring_guard","FINAL DRAFT. Equinox bark. A Guard in good humor.","bark",[
 N("bark","King's Guard","Off the Dais, small one. Tonight it belongs to the King's people. Tomorrow you can have it back.")],
 "sc_p_02","Walking near the Dais before the speech","King's Guard")
conv("pro_ring_stall","FINAL DRAFT. Equinox bark. A stall keeper on the moon.","bark",[
 N("bark","Stall keeper","Second moon's close tonight. Folk stay out late to look at it. Good for trade.")],
 "sc_p_02","Looking at the moon near the stalls","Stall keeper")
conv("pro_speech","FINAL DRAFT. The Cult's speech, seen from the crawl-gap under the Dais (Festival speech beat sheet). The answer word is Wake (Claude's minor call; Luna can change it). Sets fest.heard_speech.","a",[
 N("a","Narration","The music stops in the middle of a bar. Up on the balconies, people in grey stand where nobody saw them climb.",next="b"),
 N("b","Cassius Thorne","Look at them. Singing to a moon.",next="c"),
 N("c","Cassius Thorne","Every year this city thanks a King for a peace it never paid for.",next="d"),
 N("d","Cult","Wake.",next="e"),
 N("e","Cassius Thorne","Somebody always pays. Tonight it won't be us.",next="f"),
 N("f","Cult","Wake.",next="g"),
 N("g","Narration","Under the grates, something answers. It doesn't sound like a voice.",next="h"),
 N("h","Cassius Thorne","Open the grates. Let it hear us.",next="i"),
 N("i","Narration","He isn't on the balcony any more. He's on the Dais. The herald's horn goes up for its first note and never makes it.")],
 "sc_p_03","The speech cutscene, triggered by entering the crawl-gap under the Dais; sets fest.heard_speech","Cassius, the Cult, narration")
conv("pro_cascade","FINAL DRAFT. The Cascade. Crowd barks as the grates open; the first Thrall turns towards running feet.","a",[
 N("a","Woman in the crowd","The grates! Get the children away from the grates!",next="b"),
 N("b","Man in the crowd","Don't run! They hear running! Don't...")],
 "sc_p_04","As the grates open and the crowd breaks","Crowd")
conv("pro_hooded","FINAL DRAFT. The hooded child pulls the player into a crawl-gap. The Rabbit Folk's first touch.","pull",[
 N("pull","Hooded child","Still. They hear breathing.",next="count"),
 N("count","Hooded child","Four. Five. Six. Now.",options=[
  O("Follow them a few steps.","follow",set=["rf.prologue_child","rf.prologue_followed"]),
  O("Stay and watch the plaza.","stay",set=["rf.prologue_child"])]),
 N("follow","Hooded child","The hood turns once, and you see nothing under it but a cold gleam of eyes. Then the gap is empty."),
 N("stay","Hooded child","A small cold hand lets go of your sleeve. When you look round, nobody is there.")],
 "sc_p_05","Right after the Cascade starts, when the player hides near the stalls","Hooded child")
conv("pro_lamp_row","FINAL DRAFT. The lamp row. The south lamps go out one by one; a Guard on a balcony shouts down.","a",[
 N("a","Guard on a balcony","Keep to the dark side! The dark side, child! They see the light!")],
 "Escape, the lamp row","Entering the west spoke street as the south lamps go out","Guard on a balcony")
conv("pro_bell_alley","FINAL DRAFT. The bell alley. The same bell as the game, the same lesson, now for real. Revised 2026-12-03: the bell sits in a niche on the lamp row (ruling 12/02), the Thrall blocks the alley mouth.","a",[
 N("a","Narration","Something stands in the alley mouth, very still, facing in. It hasn't noticed you yet.",next="b"),
 N("b","Narration","Back along the lamp row, in a niche in the wall, hangs a bell like the one at the stall.")],
 "Escape, the bell alley","Entering the bell alley","Narration")
conv("pro_spine_call","FINAL DRAFT. The Spine street. A Guard on the Citadel wall calls the last civilians in.","a",[
 N("a","Guard on the wall","Up the stair! Anyone who can hear me, up the stair! We close the gate when the horn sounds twice!",next="b"),
 N("b","Guard on the wall","Run, child! Don't look at them. Look at me!")],
 "Escape, the Spine street","Entering the Spine street","Guard on the wall")
conv("pro_spare","FINAL DRAFT. The one spare scene kept (CANON). Major choice row 1.","pinned",[
 N("pinned","Cult runner","Please. I didn't open anything. I only carried the bags. Please.",options=[
  O("Lift the stall and help them up, where everyone can see.","helped",set=["fest.mercy.public"],heart="good",road="lantern",major=1),
  O("Walk past.","left",set=["fest.mercy.left"],major=1),
  O("Take the satchel off their shoulder.","took",set=["fest.took_satchel"],road="iron",major=1)]),
 N("helped","Cult runner","They stare at you as if you've done something nobody does. Then they run, holding one arm. People at the windows saw."),
 N("left","Cult runner","Behind you the stall creaks. When you look back, it's empty."),
 N("took","Cult runner","Under the rags in the satchel is a bread-stamp with a little sheaf cut into it. When you look up, the runner is gone.")],
 "sc_p_06","Passing the collapsed stall on the way to the Citadel approach","Cult runner")
# ---------- Escape course connectors and barks (2026-12-03, for the course wiring: story/Prologue_course_wiring_v1_OPTION.md). Barks play in the world, with no card and no stop ----------
conv("pro_bell_miss","Bell game, all three pebbles missed. Bark.","a",[
 N("a","Stall keeper","That's three. The bell's very grateful to you. So am I.")],
 "sc_p_02","Bell game, after the third miss","Stall keeper")
conv("pro_run_crowd","Cascade run, crowd barks as control returns (with pro_cascade). Positional, staggered 1.5 s.","a",[
 N("a","Woman in the crowd","Leave the cart! Leave it!",next="b"),
 N("b","Man in the crowd","Where's my boy? Has anyone seen my boy?")],
 "sc_p_04","Cascade run, 2 s after control returns","Crowd")
conv("pro_run_east","Cascade run, the connector that points the child west. A Guard at the mouth of the west spoke street.","a",[
 N("a","King's Guard","To the Citadel! Everyone west, up the hill to the Citadel stair!",next="b"),
 N("b","King's Guard","Small ones first! Go!")],
 "sc_p_04","Cascade run, 4 s after control returns, from the Guard at the west spoke mouth","King's Guard")
conv("pro_lamp_row_lit","Lamp row, if the child walks the lit side for 3 s while a Thrall is within 15 m. Once.","a",[
 N("a","Guard on a balcony","Into the dark, child! Get off the lit side!")],
 "Escape, the lamp row","On the lit side for 3 s with a Thrall near, once","Guard on a balcony")
conv("pro_grab_free","Blind corner, after the child breaks the grab. A voice from a window above.","a",[
 N("a","Voice at a window","Go on! Don't stop now!")],
 "Escape, the blind corner","When the child breaks free of the grab","Voice at a window")
conv("pro_spare_wait","The spare, if the child stands within 6 m for 12 s without acting. Once. No timer follows.","a",[
 N("a","Cult runner","Please. Before the others come back for the bags.")],
 "sc_p_06","Near the runner for 12 s with no action, once","Cult runner")
conv("pro_spare_lift","The spare, half-way through the 2 s lift. Bark.","a",[
 N("a","Cult runner","Nearly. Nearly.")],
 "sc_p_06","At 1 s of the lift hold","Cult runner")
conv("pro_lockdown_gate","The Lockdown gate room, after the Citadel stair cutscene. Katrina's and the Gate Guard's lines (Oriid 11/18) now play in cs_p_citadel_stair shots 8 to 10, so this card only closes the night (game file wins, talk sync 12/04).","a",[
 N("a","Narration","Inside the gate, someone wraps your arm in a clean cloth.",next="b"),
 N("b","Narration","The bar drops behind you. The city is shut.")],
 "sc_p_07","The Lockdown gate room, after the Citadel stair cutscene","Narration")
conv("pro_stair","FINAL DRAFT. The Citadel stair. Wade kills the Pack Hunter and holds the wound. Katrina's first line.","wound",[
 N("wound","Armoured man","He says nothing. A gauntlet shoves your hand flat over the bite and lets go the moment the bleeding slows.",options=[
  O("Who...","katrina",set=["fest.wade_seen"]),
  O("Thank you.","pause",set=["fest.wade_seen","fest.thanked_wade"]),
  O("Say nothing.","katrina",set=["fest.wade_seen"])]),
 N("pause","Armoured man","His shoulders move once. Then he's gone down the stair, against the crowd.",next="katrina"),
 N("katrina","Katrina","...Wade? Wade!",next="steady"),
 N("steady","Katrina","Eyes on me. On me. You're all right. Keep your hand where he put it, and climb.")],
 "sc_p_07","The cutscene at the Citadel approach after the Pack Hunter bite","Armoured man (Wade, unnamed), then Katrina")
# ---------- ACT 1 ----------
DOORS=[("brin","Brin Calder","guard","You ran the right way. That's half of soldiering.","a place on the Muster Stair roll"),
 ("pell","Esen Pell","court","Can you count? Then you can eat.","a desk and a ledger clasp"),
 ("rook","Rook Vane","undercroft","That chip in your pocket has no number. Good. Neither do I.","the stall that hid you, and a door below it"),
 ("tovik","Tovik Reed","nomads","Only if you want to. I don't take the ones who don't.","the night door")]
for key,name,grp,line,offer in DOORS:
    conv(f"a1_door_{key}",f"Lockdown Day 1. {name}'s door. Taste, commit, or walk on.","open",[
     N("open",name,line,options=[
      O("Spend a day with you first.","taste",set=[f"household.tasted_{key}"]),
      O("I'll stay. If you'll have me.","commit",set=[f"household.{key}"],standing={grp:2}),
      O("Not this door.","walk")]),
     N("taste",name,f"A day, then. You'll see what it costs. What it gets you is {offer}."),
     N("commit",name,"Then you're ours. Boots by the door."),
     N("walk",name,"Shelter's open till curfew. Don't be the last in line.")],
     "sc_1_01",f"Lockdown Day 1, at {name}'s door" + (" (night only; the hidden fourth door)" if key=="tovik" else ""),name)
conv("a1_plaza_word","Lockdown. A neighbour asks for a word: carry her boy's medicine from the Almoner's hall. Sets up major choice row 2.","ask",[
 N("ask","Neighbour","The Guard won't let me past the Ring. The hall has his medicine. Will you carry it to me?",options=[
  O("I'll bring it.","yes",promise=("medicine_neighbor","carry the medicine to the neighbour's boy")),
  O("I can't promise that.","no")]),
 N("yes","Neighbour","Blue bottle, wax seal. Thank you. He's six."),
 N("no","Neighbour","Then I'll ask someone who can.")],
 "sc_1_02","Lockdown, Day 1 or 2, at the plaza edge","Neighbour")
conv("a1_plaza_word_test","The word is tested. A buyer wants the medicine. Major choice row 2: keep it (good), sell it when it costs the boy (evil), drop it to keep yourself safe (neither).","offer",[
 N("offer","Buyer","That's Almoner's medicine. Half the Ring is coughing. I'll pay ten times what it cost you.",options=[
  O("It's promised. Get out of my way.","keep",set=["word.plaza_kept"],heart="good",major=2),
  O("Ten times. Hand it over.","sell",set=["word.plaza_sold"],heart="evil",major=2),
  O("Curfew bells. Leave it on the step and run home.","drop",set=["word.plaza_dropped"],standing={"{household}":1},major=2)]),
 N("keep","Buyer","Your loss. He spits, and the street lets you through."),
 N("sell","Buyer","He counts the coins into your hand. They're warm."),
 N("drop","Buyer","You get home before the bells stop. In the morning the step is empty.")],
 "sc_1_02","Carrying the medicine through the plaza, only if the promise medicine_neighbor is open","Buyer")
ROLL=[O("Take the roll.","stamp",need=["fest.took_satchel"]),O("Take the roll.","roll",need=["!fest.took_satchel"])]
conv("a1_varn_hall","The Almoner's hall. The first Cult face that smiles; the player must like her.","bread",[
 N("bread","Ysolde Varn","You're one of the stair children. Eat first. Talk after.",options=[
  O("Thank you.","thanks",set=["cult.almoner_met","record.met.ysolde_varn"],standing={"shelter":1}),
  O("Where does the bread come from?","source",set=["cult.almoner_met","record.varn.asked_source"])]),
 N("thanks","Ysolde Varn","She writes something in a small book and smiles at you over it.",options=ROLL),
 N("source","Ysolde Varn","Donors. The bakers on the Ring, and some people who'd rather not be thanked.",options=ROLL),
 N("stamp","Ysolde Varn","Her eyes rest on the satchel strap one beat too long. Then she hands you a second roll."),
 N("roll","Ysolde Varn","She hands you a second roll. Come back tomorrow. Same time.")],
 "sc_1_03","Lockdown, visiting the relief hall in Warrenrow","Ysolde Varn")
SKIP={"brin":("Brin Calder","Feet wider. Wider. There. Now nobody pushes you over.","The night of the Festival I was on the Spine. I counted the ones who came up the stair. You were one."),
 "pell":("Esen Pell","Carry the one. Again. Again. Good.","There's a ledger for the Festival dead. Your name was in it for a day before I crossed it out."),
 "rook":("Rook Vane","Look at my left hand. Now tell me where the coin went. Wrong. Again.","I hid you because nobody else was going to. I'd like you to know that wasn't a lie."),
 "tovik":("Tovik Reed","Here. Under the boards, under the second board. Nobody looks under the second board.","I saw a man in armour walk out of the Ring that night with a child's blood on his glove. He looked sorry.")}
for key,(name,teach,reveal) in SKIP.items():
    conv(f"a1_skip_{key}",f"The time skip with {name}. Three frames: taught, fixed, and a line about the Festival.","f1",[
     N("f1",name,teach,next="f2"),
     N("f2",name,"Years pass. You get it wrong. Without a word, the hands put yours right.",next="f3"),
     N("f3",name,reveal)],
     "sc_1_04",f"The time skip, if household.{key}",name)
# The teen job, Brin's line: the Guard roll (pacing doc 0:48 to 0:58). Four short files, one per beat.
conv("a1_job_brin","Teen job, Brin: the roll and the roofs shortcut.","roll",[
 N("roll","Brin Calder","Roll's on the Muster Stair at the second bell. Run the message to the gate post before it's read out, and you're on it.",next="roofs"),
 N("roofs","Runner child","The street's packed. Roofs are quicker, if you're not scared of the Lamplighters' ladders.",options=[
  O("Show me.","shown"),O("I'll take the street.","street")]),
 N("shown","Runner child","Then keep up."),
 N("street","Runner child","Your feet.")],
 "sc_1_05","Teen job start, Brin's household, at the Muster Stair; the runner child line plays at the first crowd","Brin Calder")
conv("a1_job_brin_pay","Teen job, Brin: the first wage and the noodle stall.","pay",[
 N("pay","Muster sergeant","Message came in on time. Twelve marks, and don't spend it all on noodles.",next="stall"),
 N("stall","Noodle seller","Everybody spends it on noodles. Pepper or no pepper?",options=[
  O("Pepper.","eat",set=["tut.shop.done"]),O("Save it.","save")]),
 N("eat","Noodle seller","Good answer."),
 N("save","Noodle seller","Brin's kid. Of course you are.")],
 "sc_1_05","Back at the north post with the message delivered","Muster sergeant")
# Teen jobs for the other three households (sc_1_05). Same shape as Brin's: a start with one small choice, then the first wage. Each teaches one thing.
conv("a1_job_pell","Teen job, Pell (the clerks): carry a sealed ledger across the Inkward before the bell. Teaches the map and the crowd's right of way.","ledger",[
 N("ledger","Esen Pell","This goes to the tax office on Inkward hill before the third bell. Sealed. If the seal's broken when it arrives, it's my name on it, and then yours.",next="short"),
 N("short","Clerk's boy","There's a short way through the archive stacks. The archivists hate it. Nobody's ever been sacked for it.",options=[
  O("Show me the stacks.","stacks"),O("I'll go round by the steps.","steps")]),
 N("stacks","Clerk's boy","Then whisper. They can hear a page turn from the far end."),
 N("steps","Clerk's boy","Long way. Your knees.")],
 "sc_1_05","Teen job start, if household.pell, at Pell's door; the clerk's boy line plays at the Inkward foot","Esen Pell")
conv("a1_job_pell_pay","Teen job, Pell: the first wage, counted twice.","pay",[
 N("pay","Tax clerk","Seal's whole. On time. Eleven marks and four, and Esen will ask if I counted it twice.",next="count"),
 N("count","Esen Pell","Did he count it twice?",options=[
  O("Twice.","twice",set=["tut.shop.done"]),O("Once. I trusted him.","once")]),
 N("twice","Esen Pell","Good. Now you know what a mark weighs."),
 N("once","Esen Pell","She counts it herself. It's all there. Lucky. Next time, twice.")],
 "sc_1_05","Back at Pell's door with the ledger delivered","Tax clerk")
conv("a1_job_rook","Teen job, Rook (the underside): lift a parcel back out of a Guard lockbox without being seen. Teaches sight lines and hiding.","lift",[
 N("lift","Rook Vane","A man sold me a parcel and then sold it to the Guard. It's in the lockbox behind the Dustveil post. Is it stealing, if it's already mine?",next="how"),
 N("how","Rook Vane","Guard turns her back every time the cart bell rings. Count the bells. Do you want the easy way or the clever way?",options=[
  O("The clever way.","clever"),O("The easy way.","easy"),O("I won't do it.","refuse",heart=None)]),
 N("clever","Rook Vane","Over the awning and in by the back hatch. Out before the second bell. Don't run. Running looks guilty."),
 N("easy","Rook Vane","There isn't one. I just wanted to see what you'd say. Go on, the clever way."),
 N("refuse","Rook Vane","Fair. Then run the fish to the docks instead. It pays less and it smells worse.")],
 "sc_1_05","Teen job start, if household.rook, in Rook's back room; refusing switches to the fish run (same wage step)","Rook Vane")
conv("a1_job_rook_pay","Teen job, Rook: the first wage, and a question.","pay",[
 N("pay","Rook Vane","Eleven marks. And a twelfth, because nobody saw you. Did anybody see you?",options=[
  O("Nobody.","clean",set=["tut.shop.done"]),O("A kid on the awning. She didn't say anything.","kid")]),
 N("clean","Rook Vane","Then you've got a trade. Don't tell your parents. I'm your parent. Tell me everything."),
 N("kid","Rook Vane","Hood up, ears flat? Then she won't. They never do. Remember her.")],
 "sc_1_05","Back in Rook's back room with the parcel (or the fish money)","Rook Vane")
conv("a1_job_tovik","Teen job, Tovik (the night door): walk a lost old man home after curfew. Teaches moving in the dark and the crystal shrines.","whistle",[
 N("whistle","Tovik Reed","He whistles low and points at an old man on the step of a shuttered bakery, two streets past curfew.",next="man"),
 N("man","Old man","I live by the blue door. Or the green one. It was blue when I painted it.",options=[
  O("Take his arm.","arm"),O("Ask where he was going.","ask")]),
 N("arm","Old man","You've cold hands. Shrine-keeper's hands. Left at the shrine, I think."),
 N("ask","Old man","To the Festival. Is it over? It feels over.")],
 "sc_1_05","Teen job start, if household.tovik, at the night door after curfew. Patrols are out: walk him through the shadows, shrine to shrine","Tovik Reed")
conv("a1_job_tovik_pay","Teen job, Tovik: the green door, and no wage at first.","door",[
 N("door","Old man's daughter","It was the green door. She takes him in, then comes back out with a purse. Twelve marks. He'd have frozen.",next="tovik"),
 N("tovik","Tovik Reed","Tovik whistles twice, which means yes, and once more, which you've never heard before.",options=[
  O("What does that one mean?","means",set=["tut.shop.done"])]),
 N("means","Tovik Reed","It means good work. I don't use it much.")],
 "sc_1_05","At the green door with the old man home","Old man's daughter")
conv("a1_job_warned","Teen job: the first warrant 1. Plays the first time any crime near a Guard raises warrant 1 (any household).","warned",[
 N("warned","King's Guard","Shove somebody in front of me again and you'll spend the night on the Stair. Walk it off.",next="walk"),
 N("walk","King's Guard","Go on. Out of my sight and I'll forget your face.")],
 "sc_1_05","The first warrant 1 during the teen job","King's Guard")
conv("a1_job_shrine","Teen job: the first crystal shrine. Save, rest, Soul Level 2 (any household).","shrine",[
 N("shrine","Shrine-keeper","Sit a while. The crystal doesn't mind company, and you look like you've grown since I saw you.",options=[
  O("Sit.","sat",set=["tut.shrine.done"])]),
 N("sat","Shrine-keeper","There. Same steady hands.")],
 "sc_1_05","The first crystal shrine the teen reaches (its keeper is the Festival's lamp-tender, grown older)","Shrine-keeper")
conv("a1_awaken","The Awakening. The turn from witness to agent.","stone",[
 N("stone","Temple keeper","Hand on the stone. If nothing happens, you go home and you're no worse.",next="vision"),
 N("vision","Temple keeper","A man's hand, holding a flame. It points west, to the Crowns, and it is shaking.",next="where"),
 N("where","Temple keeper","Where did it point you?",options=[
  O("West. The Verdant Crowns. Under the observatory.","told",set=["labyrinth.pyre.known","record.awakening.told","aging.adult"]),
  O("Nowhere. Nothing happened.","kept",set=["labyrinth.pyre.known","record.awakening.kept","aging.adult"])]),
 N("told","Temple keeper","The Crowns. I'll write that down. The Guard will want it by morning."),
 N("kept","Temple keeper","He looks at your hand, then at the stone, which is still warm. Go home, then.")],
 "sc_1_06","The Awakening at the temple, after the teen job","Temple keeper")
conv("a1_chandler_lamps","The Chandler's lamps. The player sees a Cult flame after clearing Pyre.","lamp",[
 N("lamp","Mathilde Saur","New lamps for the lower Ring. Cheaper tallow, longer wicks. The city can't afford to waste light.",options=[
  O("That flame is the wrong colour.","wrong",need=["labyrinth.pyre.cleared"],set=["cult.chandler_seen"]),
  O("Who pays for them?","pays",set=["cult.chandler_seen"])]),
 N("wrong","Mathilde Saur","She trims the wick shorter and does not look at you. It burns the way it burns."),
 N("pays","Mathilde Saur","The Houses, on credit. Everyone pays in the end.")],
 "sc_1_08","After Pyre is cleared, passing the new lamps in the lower Ring","Mathilde Saur")
NAMED={"brin":("Brin Calder","There's a place up in the hills west of here the Guard won't send anyone. I think it was waiting for you."),
 "pell":("Esen Pell","Look. A dungeon on the old maps, outside the walls. Taxed for nine hundred years. Never once visited."),
 "rook":("Rook Vane","There's a rumour about an ice door out west, in the hills. For you, family price. Free."),
 "tovik":("Tovik Reed","He whistles twice and starts walking west, toward the hills. You follow. At a door of ice he stops."),
 "none":("Shelter elder","I tried the ice door once, when I was your age. It didn't want me. It might want you.")}
for key,(name,line) in NAMED.items():
    conv(f"a1_named_{key}",f"Named after Lockdown. {name} names the Ice Dungeon.","name",[
     N("name",name,line,next="known"),
     N("known",name,"West, up in the hills past the Old Castle. You'll know it by the cold.")],
     "sc_1_09",f"After Pyre, at home, if " + ("household.none" if key=="none" else f"household.{key}"),name)
# each mentor sends the player off in their own voice (voice pass 12/05); the Shelter elder keeps the plain line
NAMED_SEND={'rook': ("West, in the hills past the Old Castle. Follow the cold. Hard to miss, isn't it?", 'Take a coat. A plain one.'), 'brin': ('West, past the Old Castle and up into the hills. March till your breath shows.', "Take a coat. That's an order."), 'pell': ('West, in the hills past the Old Castle. The old survey marks it in blue ink.', 'Take a coat. And bring it back.'), 'tovik': ('This is it. Come home the same way.', 'Here. Take my coat.')}
for n in OUT[-1:]: pass
# fix the last node's flag: set labyrinth.hoarfrost.known via an option-less node is not possible; add an option
for i,(id,c,obj) in enumerate(OUT):
    if id.startswith("a1_named_"):
        k=id[len("a1_named_"):]
        known,coat=NAMED_SEND.get(k,("West, up in the hills past the Old Castle. You'll know it by the cold.","Take a coat."))
        obj["nodes"][1]=N("known",obj["nodes"][1]["who"],known,options=[O("I'll go.","end_ok",set=["labyrinth.hoarfrost.known"])])
        obj["nodes"].append(N("end_ok",obj["nodes"][0]["who"],coat))
conv("a1_frost_guide","Hoarfrost entrance. The guide spirit's promise. Sets up major choice row 4.","ask",[
 N("ask","Frozen guide","Carry my lantern to the bottom. I can't, anymore.",options=[
  O("Give it here.","take",set=["hoar_lantern_carried"],promise=("guide_lantern","carry the guide's lantern to the bottom")),
  O("I need both hands.","leave")]),
 N("take","Frozen guide","It's lighter than it looks. Everything down there will tell you to put it down."),
 N("leave","Frozen guide","Then go carefully. The ice remembers who passes.")],
 "sc_1_10","Entering the Ice Dungeon","Frozen guide")
conv("a1_frost_bottom","Hoarfrost bottom. Major choice row 4: carrying the lantern down is good; dropping it is neither.","bottom",[
 N("bottom","Frozen guide","The ice at the bottom is listening.",options=[
  O("Set the lantern down.","thaw",need=["hoar_lantern_carried"],set=["hoar_lantern_delivered"],heart="good",major=4),
  O("Walk on.","walk",need=["!hoar_lantern_carried"],major=4)]),
 N("thaw","Narration","Far above, ice cracks. A name echoes down the shaft, once: Edda Lorn. Then footsteps, going out."),
 N("walk","Narration","Nothing answers. The cold stays where it is.")],
 "sc_1_10","After the Rime Bride falls, at the bottom of the Ice Dungeon","Frozen guide (voice)")
conv("a1_saiya_stall","Saiya at the stall. Meet the companion who will matter most, and dislike her prices.","sell",[
 N("sell","Saiya","Everything's for sale. Some things cost more if you ask what they are.",options=[
  O("I'll take the cheap one.","cheap",set=["companion.saiya.met"],road="lantern"),
  O("The expensive one. Don't wrap it.","dear",set=["companion.saiya.met","comp.saiya.overpaid"]),
  O("Where are you from?","from",set=["companion.saiya.met","comp.saiya.pressed"],road="iron")]),
 N("cheap","Saiya","She looks up for the first time. Good eye."),
 N("dear","Narration","She takes the money without counting it. The next morning it's on your doorstep, every coin."),
 N("from","Saiya","Somewhere with fewer questions.",next="from_n2"),
 N("from_n2","Narration","Her fingers turn the crescent pin at her collar.")],
 "sc_1_11","Open world, at Saiya's stall on her first seeded stop","Saiya")
CH={"brin":("Brin Calder","Hold here. Don't chase."),"pell":("Esen Pell","Count the doors. Close the ones you can."),
 "rook":("Rook Vane","Let them come to the stalls. We know the stalls."),"tovik":("Tovik Reed","A whistle, and the night door opens for the wounded."),
 "none":("Shelter elder","Stair's yours. Nobody else is coming.")}
for key,(name,line) in CH.items():
    conv(f"a1_choke2_{key}",f"Choke 2 bark from {name}.","bark",[N("bark",name,line)],
     "sc_1_12","Start of the Second Cascade, if " + ("household.none" if key=="none" else f"household.{key}"),name)
conv("a1_choke2_moment","Choke 2, Moment 1: how the plaza is held. The first Road Gift. Major choice row 3.","line",[
 N("line","{speaker}","The Warden's line is at the fountain. The crowd's behind you. Decide.",options=[
  O("Hold the stair so the crowd can get out.","hold",set=["road.gift1.lantern"],road="lantern",major=3),
  O("Break the Warden's line and end it fast.","break",set=["road.gift1.iron"],road="iron",major=3),
  O("Push the crowd between you and the Warden.","shield",set=["choke2.crowd_shield"],heart="evil",major=3,adult=True)]),
 N("hold","Narration","The stair holds. People pour past you into the dark streets."),
 N("break","Narration","The Warden falls and the line breaks with it."),
 N("shield","Narration","It works. The Warden's charge stops in the crowd. Nobody who was there forgets who pushed them.")],
 "sc_1_12","Mid Choke 2, when the Warden's line forms","The household parent, or Shelter elder")
write(["/mnt/project-files/v9-plan/scripts/prologue_act1","/home/user/oriid-s-obsidian-library/Claude/scripts/prologue_act1"],"Prologue and Act 1: when each conversation plays","PLAY_WHEN.md")
