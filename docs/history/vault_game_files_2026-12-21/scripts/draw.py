# The Deep Warren, the Draw labyrinth, scripted room by room (2026-12-03, coordinator relay 20:23Z).
# Layout: story/Labyrinth_interiors_Thrum_Draw_Dawnlight_v1_OPTION.md (rooms draw_r1..r6). Keeper twist and look: the Keeper Fight Looks page
# (the Last Listener is not a fight: sit and hear her story while the room pulls at you; leaving early is allowed and noticed. An old Rabbit Folk
# Listener in a shawl among candles at the well; violet threads pull loose things and the player's coat).
# Existing talk kept and placed: lab_draw_echo, lab_draw_listener (her story), lab_draw_trial_door (labs.py), bf_last_listener_intro
# (boss_fights.py), bs_keeper_last_listener_* (boss_talk), kt_draw_* (kings_trials). Onboarding cards placed: dp_pull, dp_weave.
# Theme: ask for the way; going alone gets you lost. Never punished, only noticed. Rabbit Folk canon: made by the First King in desperation.
# Writes scripts/deep_warren/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
SC="Draw"
def cards(id,c,lines,when,need=None,speaker=None):
    for _,l in lines: no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)
SAIYA=["comp.saiya.state=party"]; RHEN=["comp.rhen.state=party"]; G="Listener guide"; L="The Last Listener"

# ---------- the approach: the burrow mouth the Warrenkin guard ----------
cards("dw_mouth","The burrow mouth below the Warrenkin's deepest warren, Frostshatter Peaks.",[
 ("Warrenkin elder","You can go down. Nobody stops anyone. But ask before you take a turn, and ask again after."),
 ("Warrenkin elder","The ones who don't ask come up years later, or they don't.")],
 "Reaching the burrow mouth with labyrinth.draw.known, once",need=["labyrinth.draw.known"])
cards("dw_door","The gate: bent-gravity tunnels with no sky at all.",[
 ("Narration","The burrow goes down, then sideways, then down in a direction that isn't down at all. Your stomach notices before you do."),
 ("Wall plaque","ASK.")],
 "At the burrow mouth, first time",need=["labyrinth.draw.known"],speaker="Narration")
# ---------- r1 The Fall: Draw learned by pulling toward the right wall ----------
cards("dw_r1","The Fall. The floor gives way; gravity bends mid-fall; Draw is learned by pulling toward the right wall.",[
 ("Narration","The floor goes. You keep falling until, somewhere in the dark, the fall starts to lean."),
 ("Narration","There's a wall to your right that wants you. You want it back. Something in your chest takes hold of it and pulls.")],
 "Entering draw_r1, first time; grants power.draw",speaker="Narration")
cards("dw_r1_land","The Fall: landing on the right wall, which is now the floor.",[
 ("Narration","You land on the wall. It's the floor now. Your hat, if you had one, is still falling somewhere.")],
 "Landing in draw_r1",speaker="Narration")
cards("dw_r1_wrong","The Fall: pulling toward the wrong wall drops the player back to the top.",[
 ("Narration","The wrong wall. You slide off it and fall upward, back to where you started. The tunnel is very patient.")],
 "The first wrong pull in draw_r1",speaker="Narration")
# ---------- r2 The Crawl: no casting ----------
cards("dw_r2","The Crawl. A low tunnel; the player must crouch and crawl, and cannot cast.",[
 ("Narration","The roof comes down to the height of a table. Then a stool. You go on your elbows, and your powers go quiet, as if they're ducking too."),
 ("Wall plaque","SMALLER.")],
 "Entering draw_r2",speaker="Narration")
cards("dw_r2_saiya","The Crawl with Saiya.",[
 ("Saiya","Lovely. I spent years in a room this size. At least this one goes somewhere.")],
 "Entering draw_r2 with Saiya in the party",need=SAIYA)
cards("dw_r2_rhen","The Crawl with Rhen.",[
 ("Rhen","A rider on his belly in a hole. If my mother could see me she'd laugh herself off her horse.")],
 "Entering draw_r2 with Rhen in the party",need=RHEN)
# ---------- r3 Asking: the guide at the fork ----------
conv("dw_r3","Asking. A Listener guide sits at a fork. Ask and she points; ignore her and the left fork loops back.","a",[
 N("a","Narration","A fork in the tunnel. Between the two ways, a small Listener in a patched coat is mending a net by touch.",options=[
  O("Which way?","asked",set=["draw_asked_way"]),
  O("Walk past her.","past")]),
 N("asked",G,"Right. Always right, down here. The left one is for people who already know.",next="thanks"),
 N("thanks",G,"I'll be further on. You'll hear me before you see me."),
 N("past","Narration","She doesn't look up. The net keeps moving through her fingers.")],
 SC,"Entering draw_r3","Narration")
cards("dw_r3_loop","Asking: the left fork loops back to the guide.",[
 ("Narration","The tunnel bends round on itself, and here's the fork again. The Listener hasn't moved."),
 (G,"Back so soon? Right's the way. It's always been right.")],
 "Coming back round the left fork in draw_r3",speaker="Narration")
# ---------- r4 The Bent Hall: Draw for movement; the only fight, the Shepherd's hunters and a Warden with a Thrum ward ----------
cards("dw_r4","The Bent Hall. Gravity turns with each room; Draw pulls the player to the new floor. The Shepherd's hunters followed the player in.",[
 ("Narration","A hall built on every side at once. Loose stones hang in the air, drifting toward whichever wall is the floor this minute."),
 ("Narration","Boots behind you. The Shepherd's hunters have come down after you, and a Warden with them, ringing as it walks.")],
 "Entering draw_r4",speaker="Narration")
cards("dw_r4_pull","The Bent Hall: the first pull on a loose stone (dp_pull plays here).",[
 ("Narration","You reach for a drifting stone and it comes to you like a dog called by name. It's heavier than it looked.")],
 "The first Draw pull on a loose prop in draw_r4",speaker="Narration")
cards("dw_r4_floor","The Bent Hall: pulling to a new floor.",[
 ("Narration","The floor turns. You pull toward the new one and land standing, while two hunters land on their heads.")],
 "The first gravity turn in draw_r4",speaker="Narration")
cards("dw_r4_ward","The Bent Hall: the Warden's Thrum ward unravels under Draw.",[
 ("Narration","Draw catches the ringing in its ward and pulls it loose, note by note, until the Warden is standing in silence."),
 ("Shepherd's hunter","It's gone quiet. Why has it gone quiet?")],
 "The first Draw hit on the Warden's Thrum ward",speaker="Narration")
cards("dw_r4_hook","The Bent Hall: a hunter dragged off a far wall (dp_weave fits this fight).",[
 ("Narration","A hunter on the far wall, out of reach. Then very suddenly in reach, and very surprised about it.")],
 "The first Reeling hook in draw_r4",speaker="Narration")
# ---------- r5 The Dark: following footfalls ----------
cards("dw_r5","The Dark. No light; the guide leads by sound. Her footfalls are always enough; Thrum, if held, shows the path too.",[
 ("Narration","The light goes out. All of it, at once. Ahead of you, small feet on stone. Tap. Tap. Then a pause, for you."),
 (G,"I'm here. Follow the feet. Don't hurry.")],
 "Entering draw_r5",speaker="Narration")
cards("dw_r5_lost","The Dark: the player strays from the footfalls.",[
 ("Narration","Silence ahead. You've gone the wrong way, and you know it because nothing is waiting for you."),
 (G,"Over here. Over here. Stop and listen. There you are.")],
 "The first time the player strays in draw_r5",speaker="Narration")
cards("dw_r5_thrum","The Dark: Thrum shows the path, if held.",[
 ("Narration","You ring, and the tunnel draws itself in green for a breath. She's exactly where her feet said she was."),
 (G,"You can see it too? Then come and walk beside me.")],
 "The first Thrum pulse in draw_r5, if power.thrum",need=["power.thrum"],speaker="Narration")
# ---------- r6 The Weight: the big stone takes two; lab_draw_echo plays after ----------
cards("dw_r6","The Weight. Draw lifts small stones to build a stair, but the big stone takes the player and the guide together.",[
 ("Narration","A wall too high to climb. Stones lie everywhere, and Draw lifts the small ones into a stair. It stops short."),
 ("Narration","The last step is one great stone, and it won't come. Not for you alone.")],
 "Entering draw_r6",speaker="Narration")
conv("dw_r6_together","The Weight: asking the guide to help with the big stone.","a",[
 N("a",G,"That one? That one's for two. Always has been.",options=[
  O("Will you help?","help",set=["draw_lifted_together"]),
  O("Let me try again.","again")]),
 N("again","Narration","You pull until your teeth ache. The stone rocks once and settles back.",next="a"),
 N("help",G,"On my breath. One. And.",next="up"),
 N("up","Narration","Her small hands on the stone beside yours. It comes up off the floor like it was waiting to be asked.")],
 SC,"At the big stone in draw_r6","Listener guide")
# ---------- the Last Listener: bf_last_listener_intro, then lab_draw_listener with these between its lines ----------
cards("dw_ll_look","The well: an old Listener in a shawl among candles.",[
 ("Narration","Dozens of candles stand round the well in cups and jars. She sits in the middle in a shawl older than the city."),
 ("Narration","Violet threads run out of the dark and touch everything loose. The candle flames lean toward them.")],
 "After bf_last_listener_intro, before lab_draw_listener",speaker="Narration")
cards("dw_ll_coat","The well: the dark pulls at the player's coat while she talks.",[
 ("Narration","Something takes hold of your coat and tugs it gently toward the dark. You could stand up. She keeps talking.")],
 "During lab_draw_listener, after its third line",speaker="Narration")
cards("dw_ll_candles","The well: the threads pull candles away one at a time.",[
 ("Narration","A candle slides away across the stone and goes out somewhere you can't see. Then another. The circle gets smaller."),
 (L,"Don't mind them. They're only listening.")],
 "During lab_draw_listener, after its sixth line",speaker="Narration")
cards("dw_ll_stay","The well: the player stays to the end.",[
 ("Narration","When she stops, the threads let go of your coat all at once. The candles that are left stand straight up."),
 (L,"You stayed. Most don't. He didn't, the last time.")],
 "At the end of lab_draw_listener; sets labyrinth.draw.keeper",speaker="Narration")
cards("dw_ll_left","The well: the player gets up and leaves before the end (draw_listener_left_early). Allowed; noticed.",[
 ("Narration","You stand. She stops mid-word and looks up at you. She looks surprised more than anything."),
 (L,"Ah. Well. Here, then. Take the rest. It's written down, it just isn't said."),
 ("Narration","She puts a folded page in your hand and goes back to her candles.")],
 "Standing up during lab_draw_listener; sets draw_listener_left_early and labyrinth.draw.keeper",speaker="Narration")
# ---------- after the well: the way out ----------
cards("dw_exit","The way out: the guide walks the player up.",[
 ("Narration","The guide is waiting at the top of the well. She walks you all the way up without a word, a step ahead in the dark."),
 (G,"Going up's easier. You know the way now. You just let me show it anyway.")],
 "Leaving the well after labyrinth.draw.keeper",need=["labyrinth.draw.keeper"],speaker="Narration")
conv("dw_elder","Back at the burrow mouth with the Warrenkin elder.","a",[
 N("a","Warrenkin elder","She told you, then. The whole of it?",options=[
  O("The whole of it.","whole",need=["!draw_listener_left_early"]),
  O("Most of it. I left before the end.","most",need=["draw_listener_left_early"]),
  O("She told me about the King.","king")]),
 N("whole","Warrenkin elder","Then there are two people up here who know it. That's twice as many as yesterday.",next="end"),
 N("most","Warrenkin elder","Most is more than anyone in your city has carried. Read the rest when you're ready.",next="end"),
 N("king","Warrenkin elder","He knelt to us. People forget that part. We don't.",next="end"),
 N("end","Warrenkin elder","The Charter's half of a promise. You've got both halves now. Mind what you do with it.")],
 SC,"Back at the burrow mouth after labyrinth.draw.cleared","Warrenkin elder",need=["labyrinth.draw.cleared"])
write(["/mnt/project-files/v9-plan/scripts/deep_warren",os.path.join(HERE,"deep_warren")],"The Deep Warren (Draw), room by room: when each plays","PLAY_WHEN.md")
