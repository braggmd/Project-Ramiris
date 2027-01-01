"""[DRAFT - Claude] 12/31. What the named people of the lanes think of their rebuilt district, what the returned families say on their
walk, and nine small stories overheard at the squares' food carts at noon (Levels/SideStreetsTales.cs). Writes data/world/lane_tales.json."""
import json, os

# who: (lean -1..1, what they look at first, wary, coming round, glad). They look at the watch (a night beat walked by a neighbour),
# the trade (every house on the blocks is lived in), the player (what the district has seen them do) or the company (half the blocks lived in).
VIEWS = {
 "mabet": (0, "company", "New faces. I'll know what I think when I've seen their washing.", "Some of the new ones sweep their own step. I've revised one or two opinions.", "I know the name of everybody from here to the corner. I had to buy a second teapot."),
 "hask": (-1, "watch", "They put roofs up and somebody burns them down. I've watched it happen once.", "I left the rope out on the hooks all night. It was there in the morning.", "I said it wouldn't last. I'm glad you never listen to me."),
 "ruda": (0, "trade", "Walls are easy. Show me somebody buying a bowl.", "Two people asked what I charge, and one of them stayed for the answer.", "I've put my price up and nobody blinked. That's what a real street's like."),
 "fenn": (1, "trade", "It smells of wet plaster out there. I'm trying to be hopeful about plaster.", "Somebody on the new street burns their onions. It's a start.", "Stand here at supper time and breathe in. That's a whole street, that is."),
 "tibb": (-1, "company", "I liked it quiet. I'd got used to being the only fool talking out loud.", "There's a child who asks after the cat by name. I've allowed it.", "I'd be lost without the noise now. So would she. She sits on the wall and watches it all go by."),
 "emmet": (0, "player", "They've dug up good soil to stand a house on it. I'm not saying anything.", "They came and asked which way the sun goes. People who ask that can stay.", "There's beans on every sill down there. I gave them the seed. You gave them the sills."),
 "sefa": (-1, "watch", "More houses means more doors, and I'd only just finished counting the ones there were.", "I walked home after dark. It was only from the corner, but I did it slowly.", "I used to listen for footsteps. Now I listen to see whose they are."),
 "tolly": (1, "company", "It's a lovely empty street. You should hear what it does to a low note.", "Somebody shouted 'louder' last night. I've had that written down.", "They know the tunes. They sing them wrong all the way home, and it's the best thing I've ever heard."),
 "korrin": (-1, "trade", "They've rebuilt this quarter before. It lasted until the ore did.", "I heard a hammer this morning and it wasn't in my head. I went and checked.", "My lads would have liked this. I told them so, down at the third gallery."),
 "juna": (0, "watch", "New lamps, new walls, same dark at the end of the lane. Ask me in a month.", "I found one of my lamps polished. I don't know who did it. I went home and cried a bit.", "Go up on the bank at night and look down. I lit a good half of that."),
 "amry": (0, "player", "I've registered nine new households. The register's hopeful. I'm a clerk, I wait.", "Somebody said good morning to me and used my name. I looked behind me.", "You're in the register too, you know. Under 'neighbours'. I put you there myself."),
 "lorne": (-1, "trade", "Fresh paint. That's how it starts, and then it's the rent.", "Nobody's raised anything yet. I check the notices every morning, just in case.", "I was wrong about the paint. I've even bought some."),
 "ilse": (0, "player", "They'll fill it with people who ring for things. You'll see.", "I carried my own shopping past the big gate today, on purpose.", "There are people on this hill now who knock at my door. The front of it."),
 "crale": (1, "company", "All those frames with nothing in them. It's like looking at somebody with their eyes shut.", "Half of it's glazed. When the sun comes round it's enough to make you walk into a wall.", "I go out at dusk to watch them light up, one after another. I clap. Nobody's asked me to stop."),
 "maren": (-1, "watch", "He died for these walls. I'll not cheer because somebody's painted them.", "A lad in the watch took his cap off at my door. He was too young to have known him.", "He'd have stood out here with his pipe and said it'd do. That was a speech, from him."),
 "dask": (0, "watch", "I fitted six locks this week. That tells you what they think of the street.", "Two of them asked for the same lock. They want to share a key. I had to sit down.", "I've not sold a lock in days. I've never been so pleased to be poor."),
 "sib": (1, "company", "It's clean because nobody's here. I'd trade it for a proper mess.", "Orange peel! On the steps! I left it there until noon so I could look at it.", "It takes me till dark to get round it all. I wouldn't give you back a single crumb."),
 "jonty": (0, "player", "New roofs. Steep ones. Nobody asked a runner.", "I walked under the whole row and looked up. I'd do it in five jumps. I would have.", "The young ones ask me which roof to start from. I tell them, and then I tell them how to land."),
 # the families who came back
 "fam_wickett": (1, "company", "We were the first back on this side. It's a lot of dark windows to be first in front of.", "There's a light opposite now. We both pretend we aren't waving.", "I sold out of candles on a dry night. They're buying them to sit up and talk."),
 "fam_tuttle": (0, "trade", "Twelve loaves and I took nine home. We've had a lot of toast.", "There was a queue this morning. It was two people, and one of them was my wife.", "They're at the door before I've got my apron on. My grandmother said it'd come back. She said it about everything, mind."),
 "fam_sallow": (-1, "watch", "We've packed twice since we came. I unpack it again before Ravi sees.", "I moved the bed. You can't see the road from it now.", "I sold the cart. I didn't think I'd ever say that to anybody."),
 "fam_quarrie": (0, "trade", "A potter two lanes from a potter. We'll see which one of us starves.", "She does bowls, so I've gone over to jugs. We've not said a word about it. It's going very well.", "Every table down there's got something of mine on it. I look in at the windows. I ought to stop."),
 "fam_pipkin": (1, "company", "The ground's sour where the fire was. You've to be patient with it, and I'm telling myself that as well.", "There's sorrel up along the new wall. Nobody planted it. It just heard.", "They come to me for coughs, and stay to talk about their knees. I've never known so many knees. I love it."),
 "fam_dunnock": (0, "player", "The rabbits won't go out the front yet. I trust their judgement.", "Three of them went as far as the gate. I shouldn't make too much of it.", "They sleep in the road. In the road! With their feet in the air!"),
 "fam_vesper": (0, "watch", "One reads about towns that were rebuilt. One notices how short those chapters are.", "I lent a book to a man I'd met once. I believe that's what they call confidence.", "I've begun writing it down, all this. You're in the second chapter. You come out of it well."),
 "fam_thimblett": (1, "company", "It echoes. I've been using it for the slow pieces.", "Someone down the lane has a pipe and no idea. I'm delighted.", "Four pupils, and one of them can count. It's practically an orchestra."),
 "fam_cobbold": (0, "company", "I've cut two names. There's a very long wall left.", "The wall's filling. I've had to make the letters smaller.", "I've run out of wall. Somebody's going to have to build me another house."),
 "fam_lampitt": (0, "watch", "I leave one lit and I sit up with it. Tess thinks I'm working.", "I slept through. The lamp was still going when I woke, and so was the street.", "I turned the lamp out last night, for the first time since we ran. It wasn't dark. There were all the others."),
 "fam_inkpen": (0, "player", "I've written 'returned' next to our names. In pencil.", "I've gone over it in ink. Ambrose says it still smudges if you worry at it.", "There was a letter for us today with the right address on it, and nobody was cross."),
 "fam_strop": (0, "trade", "Boots with a lot of road in them. That's all I've seen since we got back.", "Somebody ordered slippers. You don't order slippers if you're leaving.", "Dancing shoes! I had to look up how."),
 "fam_fairlamb": (-1, "player", "They nod to us now. They nodded before, too, and then they locked the gate.", "The gate was open this morning. I walked through it twice.", "I had two of the big houses to supper in my kitchen. They sat on boxes. They asked to come again."),
 "fam_glasspool": (0, "trade", "I'm all orders and no sand. It's always one or the other, up here.", "I've blown eight panes and dropped one. The street heard. They cheered.", "I made something with no use at all today, just for the colour. I sold it before it was cold."),
 "fam_garrick": (-1, "watch", "I've brewed for it, I've not drunk to it. The wall went once.", "Owain walked as far as the wall and looked at it. He said it needs work. That's him being cheerful.", "He's up there most evenings now, with a mug and half the street. They're telling him where the stones go."),
 "fam_pickersgill": (0, "watch", "I test every door on the way home. Mine, and then the neighbours', in case they forgot.", "I forgot to test one. I stood in bed thinking about it, and then I lay down again.", "I'm making a key as long as my arm for the end of the street. It doesn't fit anything. It's for the look of it."),
 "fam_bellwether": (1, "player", "The bees are nervous of the new ones. I've been introducing them a house at a time.", "They've started going over to the new street and back. They come home yellow.", "Every sill down there's got something in flower. It tastes different this year. It tastes like more people."),
 "fam_merriweather": (0, "company", "I sell a great deal for sleeping. That tells you how they are.", "Fewer for sleeping this week. More for indigestion. I call that progress.", "I've a whole shelf of sleeping draught nobody wants. I couldn't be happier. I may have to drink it myself."),
}
# what the returned families say on their own walk: at the square in the morning, at the cart at noon, at the counter
WALK = {
 "wickett": "I come down for the broth and stay for Mabet. Don't tell her. She thinks it's the broth.", "tuttle": "I've been up since three. This is my evening, this is.",
 "sallow": "I still walk on the side with the doorways. You can take the road out of a person very slowly.", "quarrie": "I'm looking at who's got a chipped plate. It's how I find customers.",
 "pipkin": "There's thyme between those stones. I'm walking round it, and so are you, if you please.", "dunnock": "I'm after greens. Whatever's going soft. They're not proud.",
 "vesper": "I came out without a book. It's very strange. There's a great deal going on.", "thimblett": "That well rope squeaks in A. I walk past it to tune up.",
 "cobbold": "I like to look at the paving with my dinner. Somebody did that corner in a hurry.", "lampitt": "I'm counting lamps. Eleven, and one that wants a word with me.",
 "inkpen": "I bring the late post down with me and eat with one hand.", "strop": "I'm not staring. I'm working. That man's walking on somebody else's heels.",
 "fairlamb": "One used to send down for it. It's so much hotter if you fetch it yourself.", "glasspool": "I like it here when the sun comes round. Every puddle's a window.",
 "garrick": "I come and see what they're drinking. Then I go home and make it better.", "pickersgill": "Somebody's left their gate on the latch. I'm walking up and down until they come back.",
 "bellwether": "I've a bee in my sleeve. She wanted to see the square. Stand on that side.", "merriweather": "I listen for coughs. You'd be surprised how well you can judge a cough from here.",
}
# one a district: the family of its first stage and a lane neighbour, standing together at the food cart at noon. Four parts, one a day at most, and
# only when somebody is there to hear it. thing = what is there to be seen afterwards; hint = said at home while there is more to hear.
TALES = {
 "warrenrow": ("mabet", "pot", "She's got a pot that isn't hers. She takes it up with Mabet at the cart every noon.", [
   ["f:I've still got your pot.", "l:What pot?", "f:The blue one. I ran with it. It's been to the relief hall and back.", "l:I've been looking for that pot for a year."],
   ["l:You scrubbed it.", "f:I cooked in it for thirty people. I had to scrub it.", "l:There's a dent.", "f:That's from the night we ran. I'm not sorry about the dent."],
   ["l:I made soup in it last night. It came out enough for thirty.", "f:It does that now.", "l:Hask ate four bowls and went quiet.", "f:Bring it down here. We'll find the other twenty-nine."],
   ["f:Somebody asked me whose pot that is.", "l:What did you say?", "f:I said it belongs to the street.", "l:It's my pot, Pernel.", "f:I know. That's why I've put it by the cart, where you can see it."]],
   "They're down to the bottom of it by one o'clock every day. It's still my pot.", "Thirty bowls again today. Mabet counts them back in."),
 "dustveil": ("ruda", "lizard", "Ask her about the lizard. She'll be at the cart at noon, having it out with Ruda.", [
   ["l:Is it you that's lost a lizard?", "f:We haven't lost him. He goes out.", "l:He goes out to my kiln. He's asleep in the good bowl.", "f:He's only ever had an oven. He'll think he's gone up in the world."],
   ["f:Ravi wants him back.", "l:He can have him when the bowl's cool.", "f:He's made a ladder.", "l:Who has, the lizard?", "f:Ravi. For the lizard."],
   ["l:I opened the kiln and there were eggs in it.", "f:He's a she.", "l:I haven't fired a pot in two days. I've been ruined by a lizard.", "f:Ravi cried. I never told you that."],
   ["l:Nine of them. They've gone up every wall in the lane.", "f:There isn't a fly left between here and the corner.", "l:I made you something. It's nothing. It's a lizard.", "f:Ruda! You've given her my nose."]],
   "I've had four orders for that lizard. All of them want their own nose on it.", "They come in at night and sleep along the shelf, all nine. Ravi says goodnight to each."),
 "parkside": ("emmet", "marrow", "It's war over the marrows. They compare them at the cart at noon, the pair of them.", [
   ["f:What do you feed that marrow?", "l:Nothing. I talk to it.", "f:Mine's bigger.", "l:Yours grew in a ruin for a year with nobody watching. That's cheating."],
   ["l:I measured yours last night.", "f:In the dark?", "l:With a string. Don't look at me like that.", "f:I'm only looking because I measured yours the night before."],
   ["f:Something's eaten the end off mine.", "l:Mine too.", "f:Was it Tibb's cat?", "l:Cats don't eat marrow.", "f:Then one of us has a very low opinion of the other."],
   ["l:It was a hedgehog. I sat up for it.", "f:Did you chase it off?", "l:I gave it the rest of mine.", "f:Then mine wins.", "l:Yours wins. I've made it a ribbon."]],
   "She's kept the ribbon on. Next year I'm growing two, one for me and one for the hedgehog.", "People stop and look at it. I say it was nothing. It was a year and a half."),
 "inkward": ("sefa", "book", "He's found the gap in his shelf. He goes and talks to Sefa about it, at the cart, at noon.", [
   ["f:You bind books, I believe.", "l:I do.", "f:Has anyone brought you one with a burnt corner, and a fern pressed at page ninety?", "l:Why would you ask me that?"],
   ["l:I found it in the road the week you left.", "f:And you kept it.", "l:I was going to give it back. Then nobody came back.", "f:Did you read it?", "l:Eleven times."],
   ["f:You've written in the margins.", "l:I was on my own. He was the only one talking.", "f:You're very hard on him in chapter four.", "l:He deserved it."],
   ["f:I've answered your notes. Keep it until you've answered mine.", "l:There's no room left in the margins.", "f:I've had pages sewn in.", "l:Who by? That's dreadful sewing.", "f:By me."]],
   "It's on the stand by the cart. Anybody can write in it now. Somebody's drawn a duck.", "She's found a flaw in my argument on page twelve. I haven't slept. It's marvellous."),
 "veinworks": ("korrin", "stone", "She's stuck on a stone. Korrin wants a name on it. They're at the cart at noon, shouting.", [
   ["l:I said, are you cutting names?", "f:One for every house that fills. You needn't shout, Korrin.", "l:I'm not shouting. What about the ones that won't fill?", "f:Give me a name, then."],
   ["l:Dov Harl. Third gallery. He had a whistle, you could hear it over the drills.", "f:Is he owed a stone?", "l:He's owed four months' pay. I'd settle for a stone."],
   ["f:How do you spell Harl?", "l:I never saw it written. He signed with the whistle.", "f:I can't cut a whistle.", "l:You're the stonecutter."],
   ["f:Stand there. Put your hand on it.", "l:You've put a hole through it.", "f:Wait for the wind.", "l:I can hear that. Hedda, I can hear it."]],
   "I stand by it when it blows. It's him to the life. He's flat on the top note, he always was.", "I've cut four hundred names and that's the only one that ever answered."),
 "civic_heart": ("amry", "doors", "There's a letter they can't deliver. She and Amry go over it at the cart, every noon.", [
   ["l:You've had a letter that isn't yours.", "f:I've had nineteen.", "l:This one only says 'the house with the yellow door'.", "f:There isn't a yellow door in the quarter."],
   ["f:I asked the old ones on the stair. There was a yellow door once.", "l:Which house?", "f:They each say a different one. Two of them have stopped speaking over it."],
   ["l:We could open it.", "f:We're post, Amry. We don't open things.", "l:I held it up to the lamp.", "f:And?", "l:It says 'keep the door yellow and I'll find my way home'."],
   ["f:You've got paint on your cuff.", "l:So have you.", "f:How many did you do?", "l:Six.", "f:I did the rest. Whoever it is, they can't miss us now."]],
   "Somebody came through yesterday and stood looking at the doors. Then they sat down on a step. I took them the letter.", "The council's written to ask who authorised the yellow. I've filed it under 'later'."),
 "crown_terraces": ("ilse", "bunting", "She's got hold of a curtain she shouldn't have. Brisa's in on it. They whisper at the cart at noon.", [
   ["l:That's her ladyship's curtain you're wearing.", "f:It was. She sent it down to be let out.", "l:And?", "f:I let it out."],
   ["l:She was asking about the curtain.", "f:What did you tell her?", "l:That it's at the cleaner's.", "f:There isn't a cleaner's.", "l:No. She'd have to ask somebody, to find that out."],
   ["f:There was enough left over for a pair of sleeves.", "l:I can't wear those up the hill.", "f:Who looks at you, up the hill?", "l:Nobody.", "f:Well, then."],
   ["l:She stopped me on the stair. 'What a beautiful colour,' she said. 'Where did you get it?'", "f:What did you say?", "l:I said a friend made it for me.", "f:That's the first true thing she's been told this year."]],
   "There was still some over, so we hung it across the square. She drove under it and said how festive.", "She's sent down the other curtain. I believe she knows. I believe she's enjoying it."),
 "citadel_spine": ("maren", "cask", "She's found out Halda brews as well. They circle each other round the cart at noon.", [
   ["f:They say you brew.", "l:I do.", "f:So do I.", "l:There's only the one lane.", "f:I had noticed."],
   ["l:I tried yours.", "f:And?", "l:It's got a good head on it.", "f:You're being polite.", "l:It's thin.", "f:Yours took the varnish off my table."],
   ["l:You didn't bar your door last night. I saw as I went by.", "f:I forgot. It was the first time.", "l:I stood there a while. I don't know why.", "f:I do. Owain watches out for you from the window. He always has a mug ready."],
   ["f:Half of yours and half of mine. Taste it.", "l:It isn't thin.", "f:And I've still got a table. What do we call it?", "l:He'd have called it the Long Watch.", "f:Then that's what goes on the cask."]],
   "The lads coming off the wall stop for a cup of it. I tell them who it's named for, and they stay for another.", "We argue about whose half is better. I hope we never find out."),
 "lumen_ring": ("jonty", "satchel", "The bees have gone up on a roof, and Jonty's looking at it. She's down at the cart at noon, keeping an eye on him.", [
   ["f:My bees have gone up on a roof.", "l:Which one?", "f:That one.", "l:I've landed on that one. It's steeper than it looks."],
   ["f:You're not going up there with that knee.", "l:I never said I was.", "f:You've got your old shoes on.", "l:They're comfortable."],
   ["l:I got as far as the gutter.", "f:I saw. The whole lane saw.", "l:I'd forgotten how much sky there is.", "f:Tancred says you were singing."],
   ["f:They've come down by themselves. They've moved into your messenger's bag.", "l:Gate to gate in four minutes, that bag used to do.", "f:I can get them out.", "l:Leave them be. It's the most it's been used in years."]],
   "They've got my bag and I've got honey. I'd call that a fair delivery.", "It's hanging on the square. He tells people it's still faster than the post."),
}
SAYS = {"greet": ["There you are!", "Mind how you go.", "Come and sit with us, one of these evenings.", "I was just talking about you."], "paid": "Put your purse away. {0} has paid for yours.", "prompt": "Look at it", "carry": "{0} and {1} have their heads together at the food cart. Their voices carry across the square.",
 "pot": "A big blue pot with a dent in its side. It's still warm.", "lizard": "A clay lizard on a post. It has somebody's nose.", "marrow": "A marrow as long as your arm, with a ribbon round it.",
 "book": "The margins are full, in two different hands. Somebody has drawn a duck.", "stone": "DOV HARL, THIRD GALLERY. The wind comes through the hole in it and whistles, a little flat.",
 "doors": "", "bunting": "", "cask": "THE LONG WATCH, it says on the cask, in two people's handwriting.", "satchel": "A messenger's bag on a hook. It hums."}
OUT = {"status": "DRAFT - Claude 12/31. Made by tools/gen_lane_tales.py.",
 "views": {k: {"lean": v[0], "looks": v[1], "says": list(v[2:])} for k, v in VIEWS.items()}, "walk": WALK,
 "tales": {d: {"lane": t[0], "thing": t[1], "hint": t[2], "parts": t[3], "after": {"lane": t[4], "fam": t[5]}} for d, t in TALES.items()}, "says": SAYS}
if __name__ == "__main__":
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
    json.dump(OUT, open(os.path.join(root, "data/world/lane_tales.json"), "w"), indent=1, ensure_ascii=False); print("lane_tales.json")
