# Talk files for the King's ten fingers (Claude/story/Kings_hands_v1_OPTION.md, data kings_hands/kings_hands.json).
# Frame: [Oriid via coordinator - 17:03 - 12/02/2026] ten fingers for two hands, weaker than priests, 3 to 4 at priest level.
# Orren's eye choice is major.47 (Act 4, main=false, pair draw; options good and neither; doing nothing is no pick).
# Flags: king_finger.<id>.<state>. Evil-route fight lines only for the seven fingers who can be fought (Rook, Arden, Fane never are).
# The herald's display name is Tamsin Horne (id stays rook) so she isn't confused with Rook Vane, the Act 1 teen job. Placeholders for Luna.
from lib import *
import lib

# ----- Prologue: the three who die on the Dais -----
conv("kf_rook_dais","Prologue. The herald on the Dais steps before the speech; she dies there an hour later.","a",[
 N("a","Tamsin Horne","Mind the steps. They've been scrubbed for the King and they're slick as fish.",next="b"),
 N("b","Tamsin Horne","When the horn goes, look up at the balcony. Everybody looks at me. I'm only the noise before him.")],
 "Prologue, the Dais (sc_p_02)","Walking near the Dais steps before the speech","Tamsin Horne")
conv("kf_arden_dais","Prologue. The youngest finger, a runner, at the foot of the Dais. Killed shielding the herald.","a",[
 N("a","Pip Arden","Don't tell her I said so, but I've never heard the horn from up close. I've only run messages about it.",options=[
  O("You'll hear it tonight.","b"),
  O("Who are you shielding up there?","c")]),
 N("b","Pip Arden","Loudest thing in the city. I'm going to stand right beside it."),
 N("c","Pip Arden","Tamsin. The herald. She's the right hand's ring finger and I'm its little one. We stand together.")],
 "Prologue, the Dais (sc_p_02)","Talking to the young runner at the foot of the Dais","Pip Arden")
conv("kf_fane_dais","Prologue. A novice of the Veiled Flame in plain clothes in the crowd. Her one knife is left on the Dais stone.","a",[
 N("a","Nell Fane","Step back from the rope. Please. I'm asking nicely because I've been told to.",next="b"),
 N("b","Nell Fane","Me? I'm nobody. A girl in a crowd. Enjoy the Festival.")],
 "Prologue, the crowd by the Dais (sc_p_02)","Pushing towards the rope line before the speech","Nell Fane")
conv("kf_fane_knife","Prologue escape. The player finds Nell's Flechette knife on the Dais stone after Cassius's kills. The first Flechette the player sees.","a",[
 N("a","Narration","A thin knife lies on the stone. Its edge is marked with a small flame. The girl from the crowd is gone, and so is everyone near her.",options=[
  O("Take it.","b",set=["king_finger.fane.knife_taken"]),
  O("Leave it.","c")]),
 N("b","Narration","It's lighter than it looks. It feels like it wants to be thrown somewhere."),
 N("c","Narration","You leave it where she dropped it.")],
 "Prologue escape (sc_p_05)","Passing the Dais stone after the Cult's attack","Narration")

# ----- Act 1: the names stair -----
conv("kf_names_stair","Act 1. The names stair at the Citadel Spine: the herald's horn hangs beside three new names.","a",[
 N("a","Garran Holt","Three new names this year. Tamsin Horne. Pip Arden. And a girl the Flame won't name to me.",options=[
  O("I saw them die.","b",set=["king_finger.names_heard"]),
  O("Who were they?","c",set=["king_finger.names_heard"])]),
 N("b","Garran Holt","Then you saw more than I did. I was on the causeway, counting carts.",next="d"),
 N("c","Garran Holt","Two of ours. The herald and her runner. The King's guard is two hands, five on each. We're seven now.",next="d"),
 N("d","Garran Holt","The horn stays here until someone earns it. It won't be me. My lungs were never that good.")],
 "Act 1, the names stair","Reaching the top of the names stair for the first time","Garran Holt")
conv("kf_holt_yard","Act 1 onward. The drillmaster in the Spine yard: sparring and the Guard's first work orders.","a",[
 N("a","Garran Holt","You've got the look of someone who keeps getting into fights. Want to lose one on purpose, for practice?",options=[
  O("Spar with me.","spar",set=["king_finger.holt.sparred"]),
  O("Any work going?","work"),
  O("Later.","bye")]),
 N("spar","Garran Holt","Feet wider. Wider. Good. Now watch my shoulder, never my mace."),
 N("work","Garran Holt","Always. The board by the gate. Bring them back done and I'll put your name where the Captain sees it."),
 N("bye","Garran Holt","Later's when most people get hurt. Mind yourself.")],
 "Act 1 onward, the Spine yard","Talking to the drillmaster in the yard","Garran Holt")

# ----- Act 2: the right hand -----
conv("kf_sterling_meet","Act 2. Aldric Sterling, the right thumb, meets the player after the Guard's work orders add up.","a",[
 N("a","Aldric Sterling","Holt says you finish what you're given. That's rarer than courage. Sit.",next="b"),
 N("b","Aldric Sterling","I command the King's Guard. The other hand I don't command, and you'll meet it sooner or later. When you do, don't tell me about it.",options=[
  O("What other hand?","c"),
  O("Understood.","d",set=["king_finger.sterling.met"])]),
 N("c","Aldric Sterling","The Flame. Ask Dame Vale about it. Then forget I asked.",next="d"),
 N("d","Aldric Sterling","The Beasts are testing the outer wall. Brand rides out at dusk. Go with her if you've the stomach.")],
 "Act 2, the Citadel Spine","After three Guard work orders are done","Aldric Sterling")
conv("kf_brand_wall","Act 2. Sela Brand at the east wall in the Beast assault, when the player arrives in time.","a",[
 N("a","Sela Brand","You came. Good. Stand where the lance can't reach you; it doesn't always ask me first.",next="b"),
 N("b","Sela Brand","A storm hit me when I was nine. It left this much behind. Enough to hold a wall, if somebody watches my back.")],
 "Act 2, the Beast assault, east wall","Reaching the east wall before the breach timer ends","Sela Brand")
conv("kf_brand_late","Act 2. The player reaches the east wall too late. Sela Brand dies; her lance goes to the names stair.","a",[
 N("a","Guard","She held it alone. The lance went quiet just before she did.",next="b"),
 N("b","Guard","Take her name to the stair. Somebody has to, and you're the one standing here.")],
 "Act 2, the Beast assault, east wall","Reaching the east wall after the breach timer ends; sets king_finger.brand.dead","Guard")

# ----- Act 3: the left hand -----
conv("kf_mask_meet","Act 3. Orren Mask, the left index, after the Flame's Test. The Flame's hunter of Cult cells; the ring is visible on his hand.","a",[
 N("a","Orren Mask","Twenty years I've hunted them. I've burned cells, cut throats, read every ledger I could steal. I've never once caught a priest.",options=[
  O("Why not?","b"),
  O("Nice ring.","c",set=["king_finger.mask.ring_seen"])]),
 N("b","Orren Mask","They always move the night before I come. As if somebody tells them. I've stopped trusting anyone but myself.",next="d"),
 N("c","Orren Mask","My grandfather's. He hunted them too. He never caught one either. It runs in the family, apparently.",next="d"),
 N("d","Orren Mask","You've met two of them face to face and walked away. Teach me how, and I'll teach you the knives.")],
 "Act 3, the Old Castle","After the Flame's Test","Orren Mask")
conv("kf_wren_archive","Act 3. Brother Callum Wren, the Flame's archivist, gives the player Field Grammar page .3.","a",[
 N("a","Brother Wren","The Dame says you passed. Then you may read what the First King wrote himself. The plaques were edited.",next="b"),
 N("b","Brother Wren","Page three of his grammar. He left it unfinished. Don't ask me why. I've asked for forty years.",options=[
  O("Take the page.","c",set=["fg.page3"]),
  O("What do the plaques say?","d")]),
 N("d","Brother Wren","That he was never afraid. These letters are mostly about being afraid.",next="c"),
 N("c","Brother Wren","Bring it back clean. I'm too old to copy it again.")],
 "Act 3, the Old Castle archive","After the Flame's Test","Brother Wren")
conv("kf_vale_after_test","Act 3. Dame Ysra Vale, head of the Veiled Flame, after the Test.","a",[
 N("a","Dame Ysra Vale","You stood where most people run. The Flame doesn't thank anyone. Consider this the nearest thing.",next="b"),
 N("b","Dame Ysra Vale","The right hand guards the King you can see. We guard the one you can't. Five of us, now one short.")],
 "Act 3, the Old Castle","After the Flame's Test","Dame Ysra Vale")
conv("kf_hesk_jail","Act 3 or 4. Hesk the jailer speaks only to prisoners; the player hears him only from inside a cell.","a",[
 N("a","Hesk","Prisoner. Eat. The bread's fine. I baked it.",options=[
  O("You're the jailer?","b"),
  O("Let me out.","c")]),
 N("b","Hesk","Left hand's ring finger. I hold what's put in my hand and I don't let go.",next="c"),
 N("c","Hesk","Your sentence ends when it ends. Eat.")],
 "Act 3 or 4, the jail island","While the player is jailed","Hesk")

# ----- Act 4: Orren's eye (major.47) -----
conv("kf_mask_eye","Act 4. The player learns from the Reader's ledger or the Shepherd's kill board that Orren's signet ring is one of Cassius's eyes. Major choice 47.","a",[
 N("a","Narration","The page lists every move the Flame made in twenty years, each one a night early. Beside each line, the same small seal: a signet ring. Orren's grandfather's.",options=[
  O("Tell Orren.","tell",set=["king_finger.mask.told"],heart="good",major=47),
  O("Keep it quiet. Feed the Cult false moves through the ring.","use",set=["king_finger.mask.ring_used"],road="iron",major=47),
  O("Close the ledger.","quiet")]),
 N("tell","Narration","You go to the Old Castle with the page.",next="tell2"),
 N("tell2","Orren Mask","Twenty years. Every cell I burned was already empty. Every one.",next="tell3"),
 N("tell3","Orren Mask","He watched through my own hand. My grandfather's hand before mine.",next="tell4"),
 N("tell4","Narration","He sets the ring on the anvil and brings the hammer down once. Something under the metal hisses like water on a stove.",next="tell5"),
 N("tell5","Orren Mask","I'll be at the gate when you go up. Don't look at me like that. I'll be the one man there they can't see coming."),
 N("use","Narration","You leave the ring on his hand. Tonight Orren will plan a raid on the Ashwharf, and you'll make sure he talks about it near the ring. The raid will be somewhere else.",next="use2"),
 N("use2","Narration","He'll never know he was a lure. It may save the Flame."),
 N("quiet","Narration","You close it. Somebody else will have to tell him, or nobody will.")],
 "Act 4, after the Reader's ledger or the Shepherd's kill board","Reading the eye page (needs king_finger.mask alive and the ledger or kill board taken)","Narration")
conv("kf_mask_feed","Act 4, Iron road. The player plants a false move by the ring; the Cult strikes an empty warehouse.","a",[
 N("a","Orren Mask","They hit the Ashwharf store last night. Empty. For once they were the ones a night early, and wrong.",next="b"),
 N("b","Orren Mask","First time in twenty years I've been ahead of them. I don't know what changed. Maybe me.")],
 "Act 4, the Old Castle","The morning after the false move (needs king_finger.mask.ring_used)","Orren Mask")
conv("kf_mask_gate","Act 4. Orren at the moon gate after he broke the ring.","a",[
 N("a","Orren Mask","Bare hand. Feels wrong. Feels mine.",next="b"),
 N("b","Orren Mask","Go up. I'll keep their eyes off your back. Whatever eyes they've got left.")],
 "Act 4, the moon gate","Before the gate opens (needs king_finger.mask.told)","Orren Mask")
conv("kf_mask_death","Act 4, the Seal Break. Orren never learned of the ring; the Cult knew the Flame's plan and was waiting.","a",[
 N("a","Dame Ysra Vale","They were in the stair before we were. They knew the hour. They knew the door.",next="b"),
 N("b","Dame Ysra Vale","Orren went in first. He always goes in first. Went.")],
 "Act 4, the Seal Break","After the Seal Break if the eye was neither told nor used; sets king_finger.mask.dead","Dame Ysra Vale")

# ----- Act 4: the rest of the hands -----
conv("kf_sterling_stair","Act 4. Aldric Sterling holds the Citadel stair while the Spine stands.","a",[
 N("a","Aldric Sterling","The Spine still stands, so I still stand. Go past me. Nothing else will.")],
 "Act 4, the Citadel stair","Passing the stair if the Spine survived the District Price","Aldric Sterling")
conv("kf_sterling_fall","Act 4. The Spine fell in the District Price; Aldric falls on the stair.","a",[
 N("a","Aldric Sterling","They paid for the Spine with the Spine. Tell Holt the yard is his.",next="b"),
 N("b","Narration","He sets his shield against the wall as if he'll want it in the morning.")],
 "Act 4, the Citadel stair","Passing the stair if the Spine fell in the District Price; sets king_finger.sterling.dead","Aldric Sterling")
conv("kf_brand_overtime","Act 4. Sela Brand rides the Overtime run with Rhen, if she lived through Act 2.","a",[
 N("a","Sela Brand","Rhen says Clan horses are faster than ours. Rhen has never seen my horse.",next="b"),
 N("b","Rhen Windmane","Your horse isn't here. Get on.")],
 "Act 4, the Overtime run","Start of the race (needs Sela alive)","Sela Brand, then Rhen Windmane")
conv("kf_hesk_open","Act 4. The player asks Hesk to open the jail so its prisoners can fight for their districts.","a",[
 N("a","Hesk","You're not a prisoner. I don't talk to you.",options=[
  O("I'll talk. Open the cells. Let them fight for their streets.","b",set=["king_finger.hesk.jail_opened"],heart="good"),
  O("Keep them locked.","c")]),
 N("b","Hesk","...Everyone in here is somebody's neighbour. Fine. Hold what's put in your hand. That's all I ever did.",next="d"),
 N("d","Hesk","Keys. Don't lose them. I'll want them back."),
 N("c","Hesk","Good. That's my job.")],
 "Act 4, the jail island","Talking to Hesk while the districts burn","Hesk")
conv("kf_wren_seal_break","Act 4, the Seal Break. Brother Wren dies if any priest lives.","a",[
 N("a","Brother Wren","The letters. Under the third shelf. He was so afraid, child. Tell them he was afraid.")],
 "Act 4, the Seal Break","At the Seal Break if any priest lives; sets king_finger.wren.dead","Brother Wren")

# ----- Act 5 and the Epilogue -----
conv("kf_vale_iron_seal","Iron Seal ending. Dame Ysra kneels to the player and offers the Flame.","a",[
 N("a","Dame Ysra Vale","The Flame served a King nobody saw. It can serve one everybody fears. I'd rather the second, honestly.",next="b"),
 N("b","Narration","She kneels, and the Flechette knives in her belt turn their marks towards you.")],
 "Epilogue, Iron Seal","Iron Seal ending","Dame Ysra Vale")
conv("kf_vale_good","Good ending. Dame Ysra returns the Flechette to the King's vault.","a",[
 N("a","Dame Ysra Vale","Back where they started. If the Flame's done its work, it can rest for once.",next="b"),
 N("b","Dame Ysra Vale","Don't tell anyone I said rest. They'll make me take some.")],
 "Epilogue, the King's vault","Any good ending with Ysra alive","Dame Ysra Vale")
conv("kf_wren_inkward","Epilogue. Brother Wren teaches at Inkward if no priest lived.","a",[
 N("a","Brother Wren","Page three. Again. Your handwriting is a disgrace and your questions are excellent.")],
 "Epilogue, Inkward","Any ending where no priest lives","Brother Wren")
conv("kf_holt_retire","Epilogue. Garran Holt retires from the yard.","a",[
 N("a","Garran Holt","Somebody younger can blow the whistle. I'm going to sit by the water and lose to fish.")],
 "Epilogue, the Spine yard","Any ending except Damnation","Garran Holt")

# ----- Evil route: before a finger fight -----
EVIL=[("sterling","Aldric Sterling","I hold the stair. You know that. You've known it since Holt sent you to me."),
 ("brand","Sela Brand","I held a wall for you once. I'll hold one against you. It's the same wall."),
 ("holt","Garran Holt","Feet wider. Watch my shoulder. I taught you that, so I know you'll look."),
 ("vale","Dame Ysra Vale","The Flame guards the King nobody sees. Today that means guarding him from you."),
 ("mask","Orren Mask","Twenty years hunting the wrong people. Good. Now I've found the right one."),
 ("wren","Brother Wren","I'm an old man with a stick. Go round me, if you've any shame left."),
 ("hesk","Hesk","You're a prisoner now. You just don't know it yet.")]
for i,n,l in EVIL:
    conv(f"kf_{i}_evil_pre",f"Evil route. {n} before the fight (data/progression/king_fingers.json).","a",[N("a",n,l)],
         "Evil route, a finger fight",f"Before fighting king_finger.{i} (evil route only)",n)

lib.write(["kings_fingers","/mnt/project-files/v9-plan/scripts/kings_fingers"],"The King's ten fingers: where and when each talk plays","PLAY_WHEN.md")
