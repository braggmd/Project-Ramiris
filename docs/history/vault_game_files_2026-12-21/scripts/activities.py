# The three side quests hooked to the side activities (systems: Claude/systems/Side_activities_v1_OPTION.md).
# A fishmonger's rare-fish order (fishing), a card shark tied to the Cult (Sevens), a garden gift to the Rabbit Folk (the rooftop garden).
# None is needed for any ending. Flags sq.<id>.*. Placeholders for Luna.
from lib import *
import lib

# ----- 1. The fishmonger's order: fishing -----
conv("sq_fish_order","Side quest, fishing. Old Marra Dunne at the harbour wall wants a glass-eye pike from the Ring cistern, to settle a forty-year bet with her late husband.","a",[
 N("a","Marra Dunne","My Piers swore there was a glass-eye pike in the Ring cistern. I swore there wasn't. Forty years we argued, and then he went and died before either of us won.",options=[
  O("I'll fish the cistern for you.","b",set=["sq.fish_order.on"]),
  O("Why does it matter now?","why")]),
 N("why","Marra Dunne","Because if it's there, he was right, and I'd like to tell him so. People should get told when they're right. Even late.",next="b2"),
 N("b2","Marra Dunne","Well? Your rod's not going to cast itself.",options=[
  O("I'll fish the cistern for you.","b",set=["sq.fish_order.on"]),
  O("Not today.","no")]),
 N("b","Marra Dunne","Night, he said. After rain. With bread, because Piers never owned a worm in his life."),
 N("no","Marra Dunne","Then the bet stands. It's stood this long.")],
 "Side quest: the fishmonger's order","At Marra's stall on the harbour wall, once the player owns a rod","Marra Dunne")
conv("sq_fish_order_done","Side quest, fishing. The player has caught the glass-eye pike.","a",[
 N("a","Marra Dunne","Oh. Oh, look at its eyes. You can see straight through to its supper.",options=[
  O("Give it to her.","give",set=["sq.fish_order.given"],heart="good"),
  O("The Crown Terraces cook offered triple for it.","sell",set=["sq.fish_order.sold"])]),
 N("give","Marra Dunne","He was right. The old goat was right. I'll tell him at the canal tonight, and then I'll cook it, and I won't share.",next="give2"),
 N("give2","Marra Dunne","Take this. His knife. It's the best fish-knife in the city, and he'd want it used by someone who found his pike."),
 N("sell","Marra Dunne","Triple. Course it is. Go on, then. I know what it looked like. That's most of it.")],
 "Side quest: the fishmonger's order","Bringing the glass-eye pike to Marra","Marra Dunne")

# ----- 2. The card shark: Sevens -----
conv("sq_card_shark","Side quest, Sevens. Dace Ollery never loses at the Dustveil tavern. His losers end up owing him, and their debts go to the Almoner's hall.","a",[
 N("a","Tavern keeper","See the man by the stove? Dace. Plays Sevens every night, wins every night. Anyone who can't pay, he takes their name and lets them walk.",next="b"),
 N("b","Tavern keeper","Funny thing. Those names end up in the Almoner's book. Bread first, and later something else.",options=[
  O("Deal me in against him.","c",set=["sq.card_shark.on"]),
  O("Not my business.","no")]),
 N("c","Tavern keeper","Watch his seventh card. He never plays it till the end."),
 N("no","Tavern keeper","It's nobody's business. That's how he likes it.")],
 "Side quest: the card shark","At the Dustveil tavern, once the player knows Sevens (Act 2 onward)","Tavern keeper")
conv("sq_card_shark_won","Side quest, Sevens. The player beats Dace. His tally of debtors' names is under the table, marked with a sheaf.","a",[
 N("a","Dace Ollery","Nobody beats me at Sevens. Nobody. Who taught you?",next="b"),
 N("b","Narration","When he stands, a folded tally falls from his coat: thirty names, each with a little sheaf beside it.",options=[
  O("Burn the tally. Every name walks free.","burn",set=["sq.card_shark.burned"],heart="good"),
  O("Hand Dace and the tally to the Guard.","guard",set=["sq.card_shark.guard"]),
  O("Keep the tally. Those debts are yours now.","keep",set=["sq.card_shark.kept"],heart="evil")]),
 N("burn","Dace Ollery","You've no idea who you've just robbed. Neither have I, honestly. I only ever met their runner."),
 N("guard","Tavern keeper","The Guard'll have him by morning. The names they'll keep, of course. The Guard never throws a list away."),
 N("keep","Dace Ollery","Ha. Now you're one of us. Welcome to the table.")],
 "Side quest: the card shark","After beating Dace at Sevens","Dace Ollery")

# ----- 3. The garden gift: the rooftop garden -----
conv("sq_rabbit_garden","Side quest, the garden. Hesper of the Rabbit Folk gives the player a moonbell seed; a moonbell in bloom is a guest-gift among her people.","a",[
 N("a","Hesper","Your kind takes. It's not a fault. Rivers take, too.",next="b"),
 N("b","Hesper","This is a moonbell seed. Grow it under your own roof and bring me the bloom. Then my elders will know you can wait for something.",options=[
  O("I'll grow it.","c",set=["sq.rabbit_garden.on"]),
  O("What if it dies?","d")]),
 N("d","Hesper","Then bring me that, and we will know you tried. It's still a gift. Only a smaller one.",next="c"),
 N("c","Hesper","Shade. Night water. Do not touch it while it sleeps.")],
 "Side quest: the garden gift","Talking to Hesper after the Rabbit Folk entry, if the player owns a home with a garden","Hesper")
conv("sq_rabbit_garden_done","Side quest, the garden. The player brings the moonbell in bloom, or a dead one.","a",[
 N("a","Hesper","You came back. Show me.",options=[
  O("Give her the bloom.","bloom",need=["garden.moonbell.bloomed"],set=["sq.rabbit_garden.given","rf.garden_gift"],heart="good"),
  O("Show her the dead seedling.","dead",set=["sq.rabbit_garden.tried","rf.garden_gift_small"])]),
 N("bloom","Hesper","It rings. Listen. Most of your kind never hear it ring.",next="bloom2"),
 N("bloom2","Hesper","The elders will hear of this. Come to the well. There is a door there you have not been shown."),
 N("dead","Hesper","You watered it in the sun. Everyone does, the first time. We will remember that you came back.")],
 "Side quest: the garden gift","Bringing the moonbell to Hesper","Hesper")

lib.write(["side_activities","/mnt/project-files/v9-plan/scripts/side_activities"],"Side-activity quests: when each conversation plays","PLAY_WHEN.md")
