from lib import *
conv("a3_warren_key","Open Cells and the Warren Key. The vaults open.","key",[
 N("key","{speaker}","Every key opens two doors. One of them you'll wish you hadn't.",options=[
  O("Take the key.","took",set=["warren.key"])]),
 N("took","{speaker}","It's warm, and heavier than it looks.")],
 "sc_3_01","Start of Act 3 at the Aurora Warren; speaker is a Rabbit Folk keeper if ws.rf.state=open, else a Scholar","Warren keeper")
# Pacing fixes P1 and P2 (Acts 3 to 5 pacing audit, 2026-12-03): the walks to Kaelin and Lirael were pure talk, and the act closed on a choice with no fight. Luna owns wording.
conv("a3_scout_groves","A Cult scout squad stops the road to Kaelin. Plays before the fight; the walk to her was pure talk (pacing fix P1).","stop",[
 N("stop","Cult scout","Road's shut. Whoever is up the hill with that shard, the Cult wants her first.",options=[
  O("She isn't yours to take.","loud"),
  O("Then I'll walk through you.","loud")]),
 N("loud","Cult scout","Then we do it loud.")],
 "sc_3_03","On the road to Kaelin in the Whispering Groves, before the scout fight (3 cultists, no ward), once the player has Act 3's open map","Cult scout")
conv("a3_scout_veil","A Cult scout squad on the road to Lirael. Plays before the fight (pacing fix P1).","stop",[
 N("stop","Cult scout","Turn back. The Veil is under our watch now.",options=[
  O("It was never yours to watch.","loud"),
  O("I'm only passing through.","loud")]),
 N("loud","Cult scout","Nobody only passes through.")],
 "sc_3_04","On the road to Lirael in the Verdant Veil, before the scout fight (3 cultists, no ward)","Cult scout")
conv("a3_kaelin_meet","Kaelin Windreed joins.","shard",[
 N("shard","Kaelin Windreed","Do you hear it? No. Of course not. It's a memory, and it's only halfway through.",options=[
  O("Walk with me and hear the rest.","join",set=["companion.kaelin.met","companion.kaelin.recruited","comp.kaelin.state=party"]),
  O("Another time.","later",set=["companion.kaelin.met"])]),
 N("join","Kaelin Windreed","She covers the shard with her hand, then takes it away. All right."),
 N("later","Kaelin Windreed","The Groves aren't going anywhere. Neither am I.")],
 "sc_3_03","In the Whispering Groves when a Whisper Shard plays near the player","Kaelin Windreed")
conv("a3_kaelin_test","Kaelin's test. The Whisper Shard memory. Major choice row 11.","ask",[
 N("ask","Kaelin Windreed","If it's a lie, I'd rather know the whole lie. It'll spread through the grove if it plays long.",options=[
  O("Let it play through.","whole",set=["kaelin.shard_whole"],heart="good",road="lantern",major=11),
  O("Cut it short before it spreads.","cut",set=["kaelin.shard_cut"],road="iron",major=11),
  O("Sell the shard to the Reader's people.","sold",set=["kaelin.shard_sold"],heart="evil",major=11,adult=True)]),
 N("whole","Kaelin Windreed","The memory plays to its end. She cries. You don't ask, and she doesn't say."),
 N("cut","Kaelin Windreed","The chiming stops. She nods. Quicker is sometimes kinder. Sometimes."),
 N("sold","Kaelin Windreed","She hears the coins before she sees them. She covers every shard on her wrist and doesn't look at you again that day.")],
 "sc_3_03","After the Grove Wardens' errand, if companion.kaelin.recruited","Kaelin Windreed")
conv("a3_lirael_meet","Lirael Mossvein joins at Ironroot.","tree",[
 N("tree","Lirael Mossvein","Not one tree in your city. How do you breathe?",options=[
  O("Show me how you keep this place alive.","join",set=["companion.lirael.met","companion.lirael.recruited","comp.lirael.state=party"]),
  O("I manage.","later",set=["companion.lirael.met"])]),
 N("join","Lirael Mossvein","She touches the nearest trunk the way someone touches a doorframe at home. Keep up."),
 N("later","Lirael Mossvein","Badly, by the look of you.")],
 "sc_3_04","At Ironroot Cathedral (Act 2 or 3)","Lirael Mossvein")
conv("a3_lirael_test","Lirael's test. The Veil's Wound. Major choice row 12.","ask",[
 N("ask","Lirael Mossvein","The Wound grows a stride a day. Healing it takes weeks. My people are still in the grove.",options=[
  O("We heal it slowly.","heal",set=["lirael.wound_healed"],heart="good",road="lantern",major=12),
  O("Warn them out, then burn it.","burn",set=["lirael.wound_burned"],road="iron",major=12),
  O("Burn it now.","burn_in",set=["lirael.wound_burned","lirael.grove_burned_inside"],heart="evil",major=12,adult=True)]),
 N("heal","Lirael Mossvein","Good. Growing takes time. So does this."),
 N("burn","Lirael Mossvein","She clears the grove herself, tree by tree. Then she lets you light it."),
 N("burn_in","Lirael Mossvein","She runs into the smoke. Later she finds you. I'll remember you did that.")],
 "sc_3_04","After the Verdant Kin errand, if companion.lirael.recruited","Lirael Mossvein")
conv("a3_saiya_clock","Saiya's monastery clock. Major choice row 13.","warn",[
 N("warn","Saiya","They asked for me by name. They've never done that.",options=[
  O("We go now.","now",set=["saiya.monastery_early"],heart="good",major=13),
  O("Strip the outer halls for supplies first.","loot",set=["saiya.monastery_looted"],major=13),
  O("Sell the monastery's location to the Cult.","sold",set=["saiya.monastery_sold"],heart="evil",major=13,adult=True)]),
 N("now","Saiya","She's already walking. Her hand isn't on the pin."),
 N("loot","Saiya","Fine. Quickly. She counts under her breath the whole time."),
 N("sold","Saiya","You never see her again in the city. Her stall stands empty, with the crescent pin left on the counter.")],
 "sc_3_05","When the monastery clock reaches stage 1 and Saiya finds the player","Saiya")
conv("a3_warrenkin","Frostshatter. The Warrenkin judge the city door. Plays after rf_read_good, rf_read_neutral or rf_read_evil (Claude/scripts/rabbit_folk); never after rf_read_absolute_evil. The door answer sets warmth; access itself is read from the Heart band.","judge",[
 N("judge","Warrenkin elder","The city door. Was it kept, or was it sold?",options=[
  O("Kept. Here is the first half of the Charter.","charter",need=["ws.rf.state=open","lore.charter_half"],set=["warrenkin.trust"]),
  O("Kept.","kept",need=["ws.rf.state=open"],set=["warrenkin.trust"]),
  O("I told the Guard.","told",need=["ws.rf.state=closed"]),
  O("I left it alone.","left",need=["ws.rf.state=still_hidden"]),
  O("It was sold.","sold",need=["ws.rf.state=sold"],set=["warrenkin.watched"])]),
 N("charter","Warrenkin elder","Her ears lift. Then the Deep Warren is yours to walk."),
 N("kept","Warrenkin elder","Then come in. Mind your head."),
 N("told","Warrenkin elder","Then we'll be careful of you. You may still go down."),
 N("left","Warrenkin elder","Leaving a thing alone is a kind of keeping. Go down."),
 N("sold","Warrenkin elder","She doesn't move for a long time. Then we'll watch you the whole way down.")],
 "sc_3_06","Arriving at the Warrenkin camp in Frostshatter","Warrenkin elder")
conv("a3_six_faces","The Six Faces. The hunt is named.","board",[
 N("board","Guard captain","Six faces, no names, and every one of them has been in this city longer than you.",options=[
  O("Give me the board.","hunt",set=["hunt.journal_open"])]),
 N("hunt","Guard captain","Take it. Bring me names. I'll take letters if that's all you can get.")],
 "sc_3_08","At the Gate Ward Office, start of the hunts","Guard captain")
conv("a3_first_king_scrap","The First King Scrap. Why the seal failed.","read",[
 N("read","Scholar","'I have done what I could and I have stopped.' He signed it. Then he crossed out his name.",options=[
  O("Why stop?","why",set=["lore.first_king"]),O("Read it again.","again",set=["lore.first_king"])]),
 N("why","Scholar","Nobody knows. The page after it is blank. Clean, as if he meant to come back."),
 N("again","Scholar","She reads it again, slower. The second time her voice doesn't catch.")],
 "sc_3_09","In the Inkward archive","Scholar")
OATH={"saiya":("Saiya","If I'm lost, come and get me. I hate waiting."),"rhen":("Rhen Windmane","Ride where I ride. And if I fall, come and get me."),
 "kaelin":("Kaelin Windreed","Hear me when I can't speak."),"lirael":("Lirael Mossvein","Keep one green thing alive for me. And come for me, if I fall.")}
# Luna's voice sheet (12/03 wording pass): one companion, one vocabulary, so the two replies are each companion's own.
OSW={"saiya":"Done. No refunds. I mean it this time.","rhen":"Then it's a knot. Clan knots don't slip.",
 "kaelin":"I'll keep the sound of you saying that. It's how I keep things.","lirael":"Then it's planted. Don't dig it up to check on it."}
OLATER={"saiya":"Fine. The offer stands. It doesn't go up.","rhen":"Then I'll ask again when the weather's better.",
 "kaelin":"Then say it when it's yours to say. I'll know the difference.","lirael":"Not every seed takes the first spring. Ask me again."}
for key,(name,line) in OATH.items():
    conv(f"a3_oath_{key}",f"The companion oath, {name}. Major choice row 24: swearing is tagged when the promise is kept or broken, by code.","ask",[
     N("ask",name,line,options=[
      O("Where you fall, I'll come for you.","sworn",set=[f"companion.{key}.oath"],promise=(f"oath_{key}",f"come for {name.split()[0]} wherever they fall"),major=24),
      O("Not yet.","later",major=24)]),
     N("sworn",name,OSW[key]),
     N("later",name,OLATER[key])],
     "sc_3_10",f"When {name}'s loyalty passes the oath line",name)
conv("a3_wade_thread","Wade's thread. Katrina asks. Major choice row 14.","ask",[
 N("ask","Katrina","He held your hand on that stair. I need to know if that was him or habit.",options=[
  O("You thanked him. He told me, once.","told_line",need=["fest.thanked_wade"]),
  O("I'll find out.","find",need=["!fest.thanked_wade"])]),
 N("told_line","Katrina","She hears it and has to sit down. Then find out. Please.",next="end_of_thread"),
 N("find","Katrina","Then find out. Please.",next="end_of_thread"),
 N("end_of_thread","Katrina","Days later. What did you find?",options=[
  O("He's still in there. I'll bring him back to you.","home",set=["wade.thread","wade.thread_told"],heart="good",road="lantern",major=14),
  O("I'll keep his name out of this until it's over.","quiet",set=["wade.thread","wade.thread_kept"],road="iron",major=14),
  O("I know the name the Cult holds him with. I'll use it.","use",set=["wade.thread","wade.thread_used"],heart="evil",major=14,adult=True)]),
 N("home","Katrina","She straightens the papers on her desk, very carefully, and doesn't let go of them."),
 N("quiet","Katrina","All right. Tell me when you can."),
 N("use","Katrina","She looks at you like a stranger. You'd do that to him?")],
 "sc_3_12","At the Gate Ward Office in Act 3; must finish before the bell","Katrina")
conv("a3_old_castle_invite","The Old Castle invite. The Veiled Flame, for true Warriors.","blink",[
 N("blink","Veiled knight","You were seen at the gate. The King's house has a back door. Use it once.",options=[
  O("When?","go",set=["veiled_flame.invited"]),O("I'll pass.","pass")]),
 N("go","Veiled knight","Tonight. Come alone. She is gone before you can ask who sent her."),
 N("pass","Veiled knight","Then the door forgets you.")],
 "sc_3_12a","After the Almoner's First Face, if the player is Known with the Guard (moved from the Vestal, cut by Oriid's card 17:07)","Veiled knight")
conv("a3_bell_push_pre","The Cult pushes the bell plaza stair before the Vow (pacing fix P2). The player holds the stair for three waves, then the bell is rung.","warn",[
 N("warn","Bell-keeper","They came up the plaza stair while you were reading. I can hold the rope. I can't hold the stair.",options=[
  O("Ring when I say. Not before.","hold",set=["bell.push_started"]),
  O("Stay behind me. I'll take the stair.","behind",set=["bell.push_started"])]),
 N("hold","Bell-keeper","Three pushes, and then they run out of people to send. Count them."),
 N("behind","Bell-keeper","I'll be right here. Behind the rope, behind you.")],
 "sc_3_13","At the Citadel bell, before the Vow: the plaza push starts here","Bell-keeper")
conv("a3_bell_push_post","The plaza push is held (pacing fix P2). Plays after the third wave, then a3_vow follows.","held",[
 N("held","Bell-keeper","That was the last of them. My hands won't stop shaking. Give me a moment, and then we ring it.")],
 "sc_3_13","After the third wave on the plaza stair is down, before the Vow","Bell-keeper")
conv("a3_vow","Pull the Lever, Moment 4, the Vow. Major choice row 25: never good or evil.","bell",[
 N("bell","Bell-keeper","Ring it and you can't take it back. What are you ringing it for?",options=[
  O("For the people. Keep them safe, even if it costs time.","shelter",set=["ws.vow=shelter"],road="lantern",major=25),
  O("For time. Find the priests before the clock runs down.","strike",set=["ws.vow=strike"],road="iron",major=25)]),
 N("shelter","Bell-keeper","The Shelter Vow. You ring it low and slow, and the whole city hears."),
 N("strike","Bell-keeper","The Strike Vow. You ring it fast, and the whole city hears.")],
 "sc_3_13","At the Citadel bell, when the player starts Act 4","Bell-keeper")
# Priest stands and endings
P=[("varn","Ysolde Varn","Everyone here has a name. Do you want to hear them, or the sum?",15,
    ("Pay their debts. All of them.","paid","Her ledger is worth nothing now. Her people walk out of the hall."),
    ("Keep the ledger. These people answer to new hands now.","kept","The ledger is yours. Her people look at you and wait."),
    ("Keep the ledger and own every name in it.","owned","Every debt in the lower lattice is yours to call."),"shelter"),
 ("kessel","Radomir Kessel","I fed them when nobody else would. Tell me who you feed.",16,
    ("Open the pens. Let the lines go slack.","freed","The strung things fall where they stand. The pens go quiet."),
    ("The pens are a convoy asset now.","asset","The pens go under guard. Somebody has to feed them."),
    ("Sell the pens back to the Cult.","sold","Kessel's buyers are already at the gate."),"undercroft"),
 ("ondrak","Baltasar Ondrák","I made them better than I found them. I can prove it.",17,
    ("Cleanse the sludge.","cleansed","The tanks run clear, one by one."),
    ("Take the formula and lock it away.","locked","The pages go into a box no one will open."),
    ("Take the formula. Field his hybrids.","fielded","His creatures turn their heads toward you and wait for orders."),"shelter"),
 ("ruhl","Konstantin Ruhl","You've read three pages of this. I've read all of it. Sit down.",18,
    ("Return the clauses to the archive.","returned","The stolen pages go home, one shelf at a time."),
    ("Seal them in the Scholars' vault.","sealed","The vault shuts on them."),
    ("Keep the clauses. You'll break seals yourself.","kept","The clauses are yours. They read differently in your hand."),"court"),
 ("saur","Mathilde Saur","The city burns more than it earns. Somebody has to keep the books.",19,
    ("Restore the true mains.","relit","Her rationing breaks, and power comes back to the lower Ring."),
    ("Seize the crystal mains.","seized","Every crystal line in the city answers to you now."),
    ("Keep her rationing. It's useful.","kept","The city stays dim, and now the savings are yours."),"court")]
for key,name,line,row,(gt,gid,gl),(it,iid,il),(et,eid,el),grp in P:
    conv(f"a3_stand_{key}",f"{name}'s Stand. Major choice row {row}.","stand",[
     N("stand",name,line,next="after"),
     N("after","Narration","The fight is over. What is left is the choice.",options=[
      O(gt,gid,set=[f"cult.{key}.stand_lantern"],heart="good",road="lantern",major=row),
      O(it,iid,set=[f"cult.{key}.stand_iron"],road="iron",major=row),
      O(et,eid,set=[f"cult.{key}.stand_dark"],heart="evil",major=row,adult=True)]),
     N(gid,"Narration",gl),N(iid,"Narration",il),N(eid,"Narration",el)]  # outcomes are narration (voice pass 12/05),
     "sc_3_08",f"At {name}'s Stand, once the boss phase ends",name)
write(["/mnt/project-files/v9-plan/scripts/act3","/home/user/oriid-s-obsidian-library/Claude/scripts/act3"],"Act 3: when each conversation plays","PLAY_WHEN.md")
