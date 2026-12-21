# City side-quest chains: the Lumen Ring, Inkward and the Old Castle town (coordinator relay 22:36Z, 12/02/2026).
# Each chain is 4 steps, with good, evil and neither choices. Choices only shift gameplay and standing; none gate endings
# (Oriid 16:32: endings are gated by main-story major choices only). Flags: chain.<id>.*. Placeholders for Luna.
from lib import *
import lib

# ===== Lumen Ring: The Patient Lender (follows sq_lumen_arcade) =====
conv("ch_lender_1","Lumen Ring chain, step 1. The arcade stall-keepers all owe Osric Penhallow, who never presses for payment.","a",[
 N("a","Arcade stall-keeper","He never asks for it back. Not once in six years. He just smiles and writes it down.",options=[
  O("What does he want, then?","b",set=["chain.lender.on"]),
  O("Sounds like a kind man.","c",set=["chain.lender.on"])]),
 N("b","Arcade stall-keeper","That's the question, isn't it. Nobody's patient for six years for nothing.",next="d"),
 N("c","Arcade stall-keeper","Kind men don't keep ledgers that thick.",next="d"),
 N("d","Arcade stall-keeper","He keeps a back room behind the cloth stall. Nobody's been in it.")],
 "Lumen Ring chain: The Patient Lender","Acts 2 to 3, after sq_lumen_arcade","Arcade stall-keeper")
conv("ch_lender_2","Step 2. The back room: deeds to every arcade stall, bought from a Council clerk, each signed over at a debt's value.","a",[
 N("a","Narration","The back room is neat as a chapel. A box holds forty deeds, one for every stall in the arcade, each signed by a Council clerk and dated the day its owner first borrowed.",options=[
  O("Take the deeds.","take",set=["chain.lender.deeds"]),
  O("Copy them and leave everything as it was.","copy",set=["chain.lender.copied"])]),
 N("take","Narration","Forty stalls' worth of paper, and it weighs almost nothing."),
 N("copy","Narration","He'll never know you were here. Somebody should know what he's doing, though.")],
 "Lumen Ring chain: The Patient Lender","Sneaking into the back room behind the cloth stall","Narration")
conv("ch_lender_3","Step 3. Osric explains: the Crown Terraces want the arcade for a promenade, and he's the one who sells it to them.","a",[
 N("a","Osric Penhallow","Ah. You've been in my room. Sit down, I'm not angry. I'm never angry, it's very bad for business.",next="b"),
 N("b","Osric Penhallow","The Solari want a promenade where the arcade stands. When the stalls are mine, the stalls are theirs. Everyone's paid. Nobody's hurt, exactly.",options=[
  O("Those people built that arcade.","c"),
  O("What's my share?","d")]),
 N("c","Osric Penhallow","And they'll be paid for it. In debt forgiven. It's more than most people get.",next="e"),
 N("d","Osric Penhallow","Now there's a sensible question. A fifth, for discretion.",next="e"),
 N("e","Osric Penhallow","Think about it. I'm patient. You may have heard.")],
 "Lumen Ring chain: The Patient Lender","Talking to Osric at the arcade after step 2","Osric Penhallow")
conv("ch_lender_4","Step 4. The end of the lender.","a",[
 N("a","Narration","The arcade's lamps are being lit for the evening. Forty stalls, and forty people who don't know what's in Osric's box.",options=[
  O("Burn the deeds in the arcade fountain, in front of everyone.","burn",need=["chain.lender.deeds"],set=["chain.lender.end=burned"],heart="good",road="lantern"),
  O("Take the copies to the Council. Let the hearing sort it.","council",set=["chain.lender.end=council"],road="iron"),
  O("Take your fifth. The stall-keepers will manage.","share",set=["chain.lender.end=share"],heart="evil")]),
 N("burn","Narration","The whole arcade watches the paper go up. Somebody starts clapping, and then nobody can stop. The Guard will want a word with you. They can wait."),
 N("council","Narration","The hearing takes four months. Osric's clerk is dismissed. Osric isn't. Half the stalls are still standing when it's done."),
 N("share","Osric Penhallow","Splendid. The promenade opens in spring. You must come, I'll save you a bench.")],
 "Lumen Ring chain: The Patient Lender","Returning to the arcade at dusk after step 3","Narration")

# ===== Inkward: The Closed Stacks =====
conv("ch_stacks_1","Inkward chain, step 1. The librarian says someone gets into the closed stacks at night.","a",[
 N("a","Librarian","Someone's been in the closed stacks. Pages moved, candle wax on the Field Grammar shelf. The doors are still locked.",options=[
  O("I'll sit up tonight and watch.","b",set=["chain.stacks.on"]),
  O("Locked doors don't stop much.","c",set=["chain.stacks.on"])]),
 N("b","Librarian","Bring something warm. The stacks are cold, and the ghosts are mostly students."),
 N("c","Librarian","Then you're already more use than the night porter.")],
 "Inkward chain: The Closed Stacks","Inkward library, Act 2 onward (after ambient amb_inkward_dawn_1)","Librarian")
conv("ch_stacks_2","Step 2. At night: Tessaly Moor, a scholarship student, copying Field Grammar pages by candle.","a",[
 N("a","Tessaly Moor","Don't. Please. If they find me here they'll take my place, and my mother sold her loom for it.",next="b"),
 N("b","Tessaly Moor","A man pays me a mark a page. He's very polite. He says the pages want to be read by someone who'll finish them.",options=[
  O("Who is he?","c"),
  O("Give me the copies.","d",set=["chain.stacks.copies"])]),
 N("c","Tessaly Moor","He reads with his lips moving. He has ink on every fingertip. That's all I know.",next="d0"),
 N("d0","Tessaly Moor","Are you going to tell?",options=[O("Give me the copies.","d",set=["chain.stacks.copies"])]),
 N("d","Tessaly Moor","Here. All of them. He meets me at the Inkward foot on the first bell, every third night.")],
 "Inkward chain: The Closed Stacks","The closed stacks, at night","Tessaly Moor")
conv("ch_stacks_3","Step 3. The handover at the Inkward foot. The buyer is one of the Reader's copyists.","a",[
 N("a","Copyist","You're not the girl. Never mind. Pages are pages.",options=[
  O("Hand him blank pages and follow him.","follow",set=["chain.stacks.followed"]),
  O("Hand him the real pages for his marks.","sell",need=["chain.stacks.copies"],set=["chain.stacks.sold"],heart="evil"),
  O("Grab him.","grab",set=["chain.stacks.grabbed"])]),
 N("follow","Narration","He walks a long way without looking back, down into the old cisterns, to a door with a reading lens painted on it."),
 N("sell","Copyist","Six marks. The Reader thanks you. He thanks everyone, eventually."),
 N("grab","Copyist","He doesn't fight. He just keeps mouthing the words on the page, even while the Guard drags him off.")],
 "Inkward chain: The Closed Stacks","The Inkward foot, first bell, every third night","Copyist")
conv("ch_stacks_4","Step 4. What becomes of Tessaly.","a",[
 N("a","Librarian","So. Who's been in my stacks?",options=[
  O("A student in debt. Let me pay it and she'll stop.","pay",set=["chain.stacks.end=paid"],heart="good",road="lantern"),
  O("Tessaly Moor. She was selling pages to the Cult.","tell",set=["chain.stacks.end=told"],road="iron"),
  O("Nobody. It's handled.","quiet",set=["chain.stacks.end=quiet"])]),
 N("pay","Librarian","Thirty marks and she keeps her place. You're either very kind or very odd. Inkward has room for both.",next="pay2"),
 N("pay2","Tessaly Moor","I'll pay you back. Every coin. In pages, if you want them. Clean ones."),
 N("tell","Librarian","She'll lose her place. It's the rule. Her mother will have to buy another loom, I suppose."),
 N("quiet","Librarian","Handled. I hate that word. Fine. Keep your secrets, they're cheaper than mine.")],
 "Inkward chain: The Closed Stacks","Back at the library after step 3","Librarian")

# ===== The Old Castle town: The King Nobody Sees =====
conv("ch_king_1","Old Castle chain, step 1. A pilgrim girl, Wenna, has walked from the Reach with a petition for the King himself.","a",[
 N("a","Wenna","Is the King in? I've got this for him. From my whole village. Raiders burned us three times this year.",options=[
  O("Nobody sees the King. Give it here, I'll try.","b",set=["chain.king.on","chain.king.petition"]),
  O("Take it to the Council Hall. That's where things get done.","c",set=["chain.king.on"])]),
 N("b","Wenna","You'll give it to him? To him, yourself? Swear."),
 N("c","Wenna","The Council lost the last one. I want the King.")],
 "Old Castle chain: The King Nobody Sees","Old Castle town, Act 2 onward","Wenna")
conv("ch_king_2","Step 2. The gate of the Old Castle. A Flame knight in plain clothes turns the petition away.","a",[
 N("a","Gate knight","The King takes no petitions. The King has taken no petitions for fourteen years.",options=[
  O("Then who reads them?","b"),
  O("Let me in, or I'll find another way.","c",set=["chain.king.pushed"])]),
 N("b","Gate knight","Nobody. They're kept. All of them. Ask Brother Wren, if you're the sort the back door knows.",next="d"),
 N("c","Gate knight","People who say that usually do. Try the back door. Don't tell anyone I said so.",next="d"),
 N("d","Gate knight","Now go away. Politely, if you can.")],
 "Old Castle chain: The King Nobody Sees","At the Old Castle gate with the petition","Gate knight")
conv("ch_king_3","Step 3. Brother Wren shows the petition room: fourteen years of petitions, kept and unread. The King is very old.","a",[
 N("a","Brother Wren","Eleven years. Every one kept, none read. He can't read them now. His eyes went, and then rather more than his eyes.",next="b"),
 N("b","Brother Wren","He's old. That's all. He was the kindest young man this castle ever had, and now he sits in the high rooms and listens to the trees ring in his head.",options=[
  O("Can I see him?","c",need=["veiled_flame.test_passed"]),
  O("Then who governs?","d")]),
 N("c","Brother Wren","For a minute. Read it to him slowly. He'll like the sound of a voice that isn't mine."),
 N("d","Brother Wren","The Council, mostly. The Flame, quietly. And the habit of nine hundred years, which does more than both.")],
 "Old Castle chain: The King Nobody Sees","The Old Castle archive (needs veiled_flame.invited)","Brother Wren")
conv("ch_king_4","Step 4. What the player brings back to Wenna.","a",[
 N("a","Wenna","Well? Did he read it? What did he say?",options=[
  O("I read it to him myself. Then I asked the Guard to ride out.","read",need=["chain.king.petition"],set=["chain.king.end=read"],heart="good",road="lantern"),
  O("Take it to the Council Hall. I'll come with you.","council",set=["chain.king.end=council"],road="iron"),
  O("He said yes. Pay for the seal and I'll fetch it in writing.","forge",set=["chain.king.end=forged"],heart="evil")]),
 N("read","Wenna","He held it? Himself? ...Then I don't care if it helps. I walked here for that.",next="read2"),
 N("read2","Narration","A week later, a Guard patrol rides out toward the Reach. Sela Brand leads it, if she lives."),
 N("council","Wenna","The Council, then. If you come, maybe they won't lose it this time."),
 N("forge","Wenna","She pays everything she has for a forged seal and walks home happy. The raiders come again in spring.")],
 "Old Castle chain: The King Nobody Sees","Back in the Old Castle town after step 2 or 3","Wenna")

lib.write(["city_chains","/mnt/project-files/v9-plan/scripts/city_chains"],"City side-quest chains: when each conversation plays","PLAY_WHEN.md")
