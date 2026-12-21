# Companion arcs for the final act, as dialogue files. Design: Claude/story/Companion_arcs_v1_OPTION.md (Turn beats), Claude/story/Final_boss_Celestial_v1_OPTION.md,
# Claude/story/Level_design_moon_prison_v1_OPTION.md. Every line is a placeholder for Luna. Endings are acts at places, never chosen in talk [Oriid Direct - 15:50 - 12/02/2026]:
# nothing here sets an ending. Companions only advise.
from lib import *
import lib
# ---------- The eve: the night before the gate (after the accounts, sc_5_03) ----------
conv("a5c_saiya_eve","The eve. Saiya, if sworn. Her last word before the gate. Sets the colour of her window line.","start",[
 N("start","Saiya","I priced everything I owned tonight. It came to a cart and two old powers I don't have anymore.",next="ask"),
 N("ask","Saiya","If you get to the top of whatever's up there, and I can climb it for you, will you let me?",options=[
  O("If it comes to that, it's yours.","yes",set=["companion.saiya.last_word=offered"],heart="good"),
  O("No. I'm not trading you for anything.","no",set=["companion.saiya.last_word=kept"]),
  O("We'll see who's standing.","see",set=["companion.saiya.last_word=open"])]),
 N("yes","Saiya","Good. Then I can sleep. Don't tell Rhen I said that."),
 N("no","Saiya","That's a very bad price. You'd make an awful merchant.",next="no2"),
 N("no2","Saiya","Thank you."),
 N("see","Saiya","Fair. I never close a deal the night before either.")],
 "sc_5_03","After the accounts, before the gate, if companion.saiya.oath and Saiya is alive. At the household door or wherever the player sleeps","Saiya")
conv("a5c_rhen_eve","The eve. Rhen, if sworn. The rider's custom before a long ride.","start",[
 N("start","Rhen Windmane","On the Reach, the night before a long ride, you tell someone where to leave your saddle.",next="ask"),
 N("ask","Rhen Windmane","Mine goes to my sister's boy. Where does yours go?",options=[
  O("My family's door.","home",set=["companion.rhen.last_word=home"]),
  O("I'm coming back for it.","back",set=["companion.rhen.last_word=back"]),
  O("Burn it. Nobody should carry what I've done.","burn",set=["companion.rhen.last_word=burn"],need=["heart.evil_run"])]),
 N("home","Rhen Windmane","Good. A saddle should go where someone will grease it."),
 N("back","Rhen Windmane","That's what my grandmother said. She came back too. Took her forty years."),
 N("burn","Rhen Windmane","He's quiet a long time. Then I'll carry it. Somebody should know what it weighed.")],
 "sc_5_03","After the accounts, before the gate, if companion.rhen.oath and Rhen is alive","Rhen Windmane")
conv("a5c_kaelin_eve","The eve. Kaelin, if sworn. She has stopped hearing the shards since the tomb.","start",[
 N("start","Kaelin Windreed","Since the tomb the shards have gone quiet. All of them at once. I think they're listening for something.",next="ask"),
 N("ask","Kaelin Windreed","If I hear it first, up there, do you want me to tell you? Even if it's bad?",options=[
  O("Tell me everything.","all",set=["companion.kaelin.last_word=all"]),
  O("Only if it helps.","help",set=["companion.kaelin.last_word=help"]),
  O("Keep it. You've carried enough of other people's voices.","keep",set=["companion.kaelin.last_word=keep"],heart="good")]),
 N("all","Kaelin Windreed","All right. I'll say it plain. You won't like how plain."),
 N("help","Kaelin Windreed","That's what the First King said to his scribes. Then he stopped letting them write."),
 N("keep","Kaelin Windreed","She laughs, surprised. Nobody's ever offered me that.")],
 "sc_5_03","After the accounts, before the gate, if companion.kaelin.oath and Kaelin is alive","Kaelin Windreed")
conv("a5c_lirael_eve","The eve. Lirael, if sworn. She brought seed from the grove.","start",[
 N("start","Lirael Mossvein","I brought seed from the grove. I don't know why. Nothing grows where we're going.",next="ask"),
 N("ask","Lirael Mossvein","Hold some? If one of us doesn't come back, the other plants it.",options=[
  O("Take the seed.","take",set=["companion.lirael.last_word=seed","item.grove_seed"]),
  O("You hold it. You're the one who knows how.","hold",set=["companion.lirael.last_word=hers"]),
  O("Seeds won't help up there.","cold",set=["companion.lirael.last_word=cold"])]),
 N("take","Lirael Mossvein","Not too deep. A finger's length. And talk to it, the first week."),
 N("hold","Lirael Mossvein","Then I'll come back. That's the deal now."),
 N("cold","Lirael Mossvein","No. They help after.")],
 "sc_5_03","After the accounts, before the gate, if companion.lirael.oath and Lirael is alive and not companion.lirael.left","Lirael Mossvein")
conv("a5c_wade_gate","The gate. Wade, Good branch only. He never speaks (canon). Narration card.","stand",[
 N("stand","Narration","Wade is already at the gate when you arrive. He has cleaned his sword. He does not go through.",next="turn"),
 N("turn","Narration","He sets his back to the arch and faces the city. Whatever comes up the road behind you will have to pass him first.")],
 "sc_5_04","At the final gate, if ws.wade_branch=good and companion.wade.oath. He stays outside: the moon is for those who can pass the gate","none (narration card)")
# ---------- The tomb: Kaelin's Turn (sc_5_01). Ties to Pride/Humility as the First King's pair [Oriid via card - 16:25 - 12/02/2026] ----------
conv("a5c_kaelin_tomb","Kaelin's Turn at the First King's tomb: why he stopped writing. Pride is his own sin (Oriid, card 16:25 ET); he could not pass his own trial (Oriid 16:23).","hear",[
 N("hear","Kaelin Windreed","There's a voice under his. Quieter. He's saying it to himself.",next="what"),
 N("what","Kaelin Windreed","He knew the seal wouldn't hold forever. He knew someone would have to go further than he could.",next="why"),
 N("why","Kaelin Windreed","He stopped writing because I think every page he wrote said he was the last King anyone would need. He couldn't make himself write anything else.",options=[
  O("He was proud.","proud"),O("He was afraid.","afraid"),O("Is he still listening?","listen")]),
 N("proud","Kaelin Windreed","He knew it, too. That's the Draw labyrinth. He built himself a place where pride doesn't fit through the door."),
 N("afraid","Kaelin Windreed","Of being only a man. Yes. I think that's the same thing, for a King."),
 N("listen","Kaelin Windreed","No. He's waiting for the end of his sentence. That part's ours.")],
 "sc_5_01","In the tomb after the First King's Echo fades, if Kaelin is with the player","Kaelin Windreed")
# ---------- The halls: one bark each (sc_5_04) ----------
for cid,who,line in [("saiya","Saiya","These walls are breathing. I'd like to go back to overpricing things."),
  ("rhen","Rhen Windmane","No wind. Not even a draught. I don't trust a place with no weather."),
  ("kaelin","Kaelin Windreed","There are voices in the iron. Cult voices. They worked here for centuries and they were happy."),
  ("lirael","Lirael Mossvein","The sludge in the walls is the same as the Wound in the Veil. This is where it starts.")]:
    conv(f"a5c_{cid}_hall",f"The Cult's scaffold, first sight of the sludge. {who}, if with the player.","l",[N("l",who,line)],
     "sc_5_04",f"Entering moon_hall2 (the Cult's scaffold), if {cid} is with the player","%s"%who)
# ---------- The window room: advice, never a choice (sc_5_05) ----------
ADV={"saiya":("Saiya",{
   "stair":"Seven sockets. Seven prices. Somebody has to be able to pay all of them, and then two more.",
   "stone":"The First King's hands wore that smooth. That's what a seal costs. Somebody stands still for ever.",
   "ring":"Cassius made that. Don't go near it. I mean it.",
   "it":"It's watching me. It made me, a little. Through them. It wants to know if I'm still its."}),
 "rhen":("Rhen Windmane",{
   "stair":"Looks like a ride you only make once. My grandmother would have liked it.",
   "stone":"A post to tie yourself to. Good for a storm. Bad if the storm never ends.",
   "ring":"Iron and teeth. The Clans had a word for a ring like that. It meant a pen.",
   "it":"I've seen a Thunderhoof bull look at a man like that. Right before it decided he was a game."}),
 "kaelin":("Kaelin Windreed",{
   "stair":"The shards are humming. All seven notes. They want you up there.",
   "stone":"It's the loudest thing in the room. Not the voice. The waiting.",
   "ring":"I can hear what it was made to hold. Please don't make me say it.",
   "it":"It isn't one voice. It's thousands, and they all agree. That's what's wrong with it."}),
 "lirael":("Lirael Mossvein",{
   "stair":"Every step is a different ground. Somebody planted those.",
   "stone":"I could hold it. I hold the Veil every day. It's only longer.",
   "ring":"That's a root that eats. I burn those out in the Veil.",
   "it":"It's bored. That's the frightening part. It's bored, and we're the only thing here."})}
for cid,(who,a) in ADV.items():
    conv(f"a5c_{cid}_window",f"The window room. {who} answers questions about the places. Advice only: no option here starts or sets an ending.","ask",[
     N("ask",who,{"rhen":"Say it. I'm not going anywhere.","lirael":"Say it. Take your time. I'm taking mine."}.get(cid,"Say it. I'm listening."),options=[O("The stair?","stair"),O("The white stone?","stone"),O("That iron ring?","ring"),O("The thing behind the light?","it"),O("Nothing. Just stay close.","close")]),
     N("stair",who,a["stair"],next="ask"),N("stone",who,a["stone"],next="ask"),N("ring",who,a["ring"],next="ask"),N("it",who,a["it"],next="ask"),
     N("close",who,{"lirael":"I'm here. Roots hold.","rhen":"I'm here. Ride on.","saiya":"I'm here. Mind the stair."}.get(cid,"I'm here."))],
     "sc_5_05",f"Talk to {cid} in the window room after a5_moon, any time before a commit. Repeats","%s"%who)
# ---------- After the stopped time (Best, tiers 2 and 3). They saw a blink ----------
for cid,who,line in [("saiya","Saiya","You blinked. You were standing there and then you were somewhere else for a breath, and you came back old. What did you do?"),
  ("rhen","Rhen Windmane","The whole sky jumped. Look out there. Half the Reach is a hole and I never felt the weather turn."),
  ("kaelin","Kaelin Windreed","The voices stopped for a moment. All of them. Then there was a new one, and she was kind."),
  ("lirael","Lirael Mossvein","Something touched every root on the planet at once. Something that loves them.")]:
    conv(f"a5c_{cid}_after",f"Best only, the player ascended: back in the window room after tier 3 and Ramiris. {who} was in stopped time and saw only a blink.","l",[N("l",who,line)],
     "sc_5_05",f"After the Celestial's tier 3 ends and the player returns to the window room, on Best with ending.ascender=player, if {cid} is present","%s"%who)
# ---------- After the stopped time, when Ramiris wore their shape or the player's (ws.ramiris.shape) ----------
SELF={"saiya":("Saiya","Somebody wore my face up there. I could feel it from here, like a coat on the wrong hook.","Was she nicer than me? Don't answer. She was. She doesn't have to make a living."),
 "kaelin":("Kaelin Windreed","There was a new voice, and it was mine. I've never heard my own voice from outside.","It said something kind to you. I'll learn to say it myself. Give me time."),
 "lirael":("Lirael Mossvein","Every root on the world touched me at once and said my name. Then it went up to you.","Whatever she was, she borrowed me. I'd lend it again.")}
for cid,(who,a,b) in SELF.items():
    conv(f"a5c_{cid}_after_self",f"Best only: Ramiris took {who}'s shape (ws.ramiris.shape={cid}, romance.{cid}). {who} felt it in stopped time. Plays instead of a5c_{cid}_after.","a",[N("a",who,a,next="b"),N("b",who,b)],
     "sc_5_05",f"After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape={cid}, if {cid} is present (replaces a5c_{cid}_after)","%s"%who)
for cid,who,line in [("saiya","Saiya","For a blink there were two of you. The other one was taller and made of light. I'd have charged her double."),
  ("rhen","Rhen Windmane","I saw you twice. One of you was standing in the sky. I'm going to need a drink."),
  ("kaelin","Kaelin Windreed","The new voice sounded like you. Like you might sound when you're old and afraid of nothing."),
  ("lirael","Lirael Mossvein","The roots knew your shape. They've never touched you. They knew it anyway.")]:
    conv(f"a5c_{cid}_after_you",f"Best only: Ramiris took the player's shape (ws.ramiris.shape=player). {who} saw a blink with two of them. Plays instead of a5c_{cid}_after.","l",[N("l",who,line)],
     "sc_5_05",f"After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=player, if {cid} is present (replaces a5c_{cid}_after)","%s"%who)
# ---------- The vessel and the ascender: the companion who stays behind on Saiya's Best ----------
conv("a5c_saiya_ascend_after","Best, Saiya ascended: the player in stopped time sees nothing. One blink, then she is gone and the sky is torn.","blink",[
 N("blink","Narration","You blink. The membrane is dark. Saiya's cart pin lies on the top step.",next="sky"),
 N("sky","Narration","Through the glass, a long tear runs across the planet's sky, and far below, at the edge of the green, a new scar on the Endless Reach is still settling.",next="pin"),
 N("pin","Narration","The pin is warm.")],
 "sc_5_05","Best with ending.ascender=saiya, after her climb (a5_stair_saiya): the player sees the blink. Gives item.saiya_pin","none (narration card)")
lib.write(["act5_companions","/mnt/project-files/v9-plan/scripts/act5_companions"],"Act 5 companions: when each conversation plays","PLAY_WHEN.md")
