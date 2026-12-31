"""[DRAFT - Claude] 12/31. The lane houses that can be entered: who lives there, what they say, and the small jobs that start at
their doors (nine at once, five more as their districts fill). Picks two houses in each district out of data/world/side_streets.json (big enough for a room, front on a lane) and
writes data/world/lane_homes.json and the talks data/dialogue/lanejob_*.json. All names and lines are drafts."""
import json, math, os
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
D = json.load(open(os.path.join(ROOT, "data/world/side_streets.json"), encoding="utf-8"))

# id: name, trade, job (what they wear), work corner, lines
FOLK = {
 "mabet": ("Mabet Orrin", "seamstress", "house_servant", "cloth", ["Wipe your feet. I've only just told the floor it's clean.", "My brother lives two lanes over. We wave with lamps.", "I can hear who's passing by their heels. You're new."]),
 "hask": ("Hask Orrin", "ropemaker", "dock_porter", "rope", ["If my sister sent you, I've eaten. If she didn't, I haven't.", "This leg's no good on wet stone, so I pick my days.", "Sit if you like. The rope won't mind."]),
 "ruda": ("Ruda Vell", "potter", "yard_keeper", "pots", ["Don't stamp. There's a shelf drying.", "The wind here puts grit in the glaze. I tell people it's on purpose.", "I sold one to a captain once. He keeps boots in it."]),
 "fenn": ("Fenn Tarry", "spice seller", "stall_keeper", "herbs", ["Sneeze that way, please.", "A pinch of this on beans and you'd swear there was meat in them.", "The road brings me one sack in four these days. I've learned to sell small."]),
 "tibb": ("Tibb Arlow", "beekeeper, retired", "gardener", "hives", ["I gave the bees away. They visit.", "She has her own chair. That one. Not you, the cat.", "Quiet lane, this. I complained about that for years and now I'd fight for it."]),
 "emmet": ("Emmet Rill", "gardener", "gardener", "herbs", ["If you see a black cat on my wall, you didn't.", "I grow beans up the front so nobody sees the paint.", "Old Tibb next lane talks to his cat all day. I think she answers."]),
 "sefa": ("Sefa Inch", "bookbinder", "clerk", "books", ["I read them before I bind them. It's the only pay I've ever asked for twice.", "I sleep with a chair against the door. You would too.", "Mind the glue."]),
 "tolly": ("Tolly Marsh", "instrument maker", "scholar", "music", ["It's meant to sound like that. Give it a year.", "I play at night so the lane knows somebody's up.", "Sefa across the way knocks on the wall when she likes a tune. She's knocked once."]),
 "korrin": ("Korrin Dray", "miner", "crane_worker", "stone", ["I kept one stone from every gallery that let me out again.", "My ears ring. If I shout, that's all it is.", "My girl counts the money now. She's better at it and it scares me."]),
 "juna": ("Juna Dray", "lamp fitter", "lamp_trimmer", "lamps", ["Father thinks I don't know what he owed. I wrote the receipts.", "I moved out so he'd have to cook. He eats at mine.", "This one's for the lower galleries. It'll never see a window."]),
 "amry": ("Amry Stote", "letter clerk", "clerk", "post", ["They let me take work home. That's how they put it.", "Every letter's either too late or bad news. I deliver both.", "I know every name in this quarter and nobody knows mine."]),
 "lorne": ("Lorne Bissel", "cobbler", "smith", "shoes", ["Those soles won't see spring. I'm only saying.", "Thirty years on one bench. It fits me better than my bed.", "They're raising the rents again. You can tell by the paint."]),
 "ilse": ("Brisa Marl", "lady's maid", "house_servant", "cloth", ["I'm off until six. Then I'm invisible again.", "You learn a great deal by holding a coat.", "This is my own cup. Nobody hands it to me."]),
 "crale": ("Osk Crale", "glazier", "smith", "glass", ["Every window on the Terraces is mine, in a way. I can't afford to look through any.", "Bring me the pieces and I'll tell you who threw it.", "Hold it up to the lamp. There, that's what they pay for."]),
 "maren": ("Halda Voss", "guard's widow", "house_servant", "barrels", ["His coat's still on the hook. It keeps the draught off.", "The watch walks by twice a night. They don't look at the door.", "I brew now. It's honest and it's loud, and I like both."]),
 "dask": ("Jorun Tace", "armourer's mate", "smith", "locks", ["If it closes, I can open it. I'm not proud of that.", "Halda up the lane won't ask for help. So I'm telling you.", "Up on the hill they want everything polished. Down here I just want it to shut."]),
 "sib": ("Sib Hallow", "sweeper of the Ring", "yard_keeper", "barrels", ["The good bits go in the box. The rest goes in the river.", "I've swept up two wedding rings and one wedding.", "Look down now and then. That's where everything is."]),
 "jonty": ("Jonty Ferris", "messenger, retired", "dock_porter", "shoes", ["Gate to gate over the roofs in four minutes. Now it's four minutes to the well.", "It's always the landing that gets you. Nobody asks about the landing.", "That tile's loose. Third from the edge. It was loose when I was twelve."]),
}
# their day (Levels/SideStreetsDay.cs): before = nobody has come back to the district yet, morning = on the walk to the square,
# noon = at its food cart, full = every house on the rebuilt blocks is lived in
DAY = {
 "mabet": ("Half the street's empty, so the well's quiet. I'd rather queue.", "Two buckets before nine. One for the floor and one for Hask, if he'd ever ask.", "Broth I didn't make. I'm going to stand here and find fault with it.", "I buy thread on the square now. I used to walk to the Ring for it."),
 "hask": ("There's nobody on the square to sell a man a bowl of anything. I eat rope dust.", "The leg wants a walk before it'll do a day's work. So we go to the well, the two of us.", "Barley broth. Don't tell Mabet it's better than hers. She'd know somebody had asked me.", "Every house lit from here to the corner. I've orders for nine washing lines."),
 "ruda": ("I could fire forty pots. Who would I fire them for? Look at the street.", "I warm my hands at the town oven first. Cold hands make thick pots.", "Beans. The plate's one of mine, see? They've chipped it already.", "I sold six bowls on the square yesterday, and I didn't have to make one joke."),
 "fenn": ("There's no cook on the square, so there's nobody to buy pepper. I season the wind.", "I stand under the awnings and smell who's cooking. It's how I know what to grind.", "Taste that. That's my pepper in there. I'm paying to eat my own pepper.", "The trader on the square takes a twist of saffron a week. I'd have danced, if anyone had been looking."),
 "tibb": ("Nobody's sown the beds on the square. The bees look at me as if I'd done it.", "I come and count who's landed on the beds. That one's from my old hive. I know the walk of her.", "A baked apple. I'll save the core. I won't say who for.", "There's honey on the square again. I bought back a jar of my own bees' work."),
 "emmet": ("The tree on the square drops its leaves and nobody sweeps. I've started doing it at night.", "I have a word with the tree before I have one with anybody else. It doesn't give advice.", "I grew that apple. It's a different apple with honey on it.", "I sell beans by the bag now. People ask for them by my name."),
 "sefa": ("I walk to the board and back at noon. The only new thing on it was the rain.", "Once round by the board while it's light. I count who's about, and then I go home and put the chair back.", "Black tea and a bun, standing up, with people all round me. I'm practising.", "I left the chair by the wall last night. There were voices on the lane until ten. I slept."),
 "tolly": ("I play to six windows and four of them are boards.", "I pin a tune to the board every morning. Somebody's been taking them. I choose to be flattered.", "The tea's terrible. I come for the kettle. It sings a clean fifth.", "They asked me to play on the square. Outdoors! With people in front of it!"),
 "korrin": ("There were forty of us at the trough of a morning once. You had to shout. I still do.", "Head in the trough, first thing. It's the only time the ringing stops.", "Miner's stew. If the spoon falls over, send it back.", "There's a queue at the trough again. I got an elbow in the ribs this morning. Lovely."),
 "juna": ("I light lamps for a street nobody's on. The crystal doesn't mind. I do.", "I check every lamp from here to the trough. Father says I'm checking on him.", "I get two bowls and take him one. He thinks the cook likes him.", "I've run out of dark corners on this street. I'm going to have to find another street."),
 "amry": ("I've letters for nine doors in this quarter that nobody opens. I keep them in a drawer.", "I walk to the statue so I've been somewhere. He never asks if there's any post.", "A clerk's pie. It's folded like an envelope. I always look for the seal.", "The drawer's empty. I took the last of them round myself and stayed for tea at two."),
 "lorne": ("No feet on the street means no work on the bench. I've resoled my own boots twice.", "I sit and look at boots going past the statue. That one's mine. That one should be.", "Pie in one hand and somebody's heel in the other. I've never been so behind. It's wonderful.", "They stopped me on the square to ask when I'm free. I've never been asked that about shoes."),
 "ilse": ("Half the stairs on the hill are dark. You'd think it'd be less work. It's only less company.", "I draw the water before they wake. For ten minutes the fountain's mine.", "Almond cake. On a plate. That I'm holding for myself.", "The trader curtsied to me by mistake. I've thought about it all day."),
 "crale": ("There's more boards than panes on this hill now. Boards don't break. That's all I've got to say for them.", "I set my watch by the clock, and then I check its glass. The glass is right more often.", "You can see the whole square in a cake tin lid if you tilt it. Look. There's you.", "Thirty windows ordered this week. Every one of them's for looking out of."),
 "maren": ("The soldiers' houses are empty behind me. You notice it when you're used to boots.", "Water for the barrels. I carry it full and I don't stop. If I stop I think.", "Soldier's bread. He used to say you could shoe a horse with it. They've started making it softer, and I haven't forgiven them.", "There's children on the lane. One of them asked about the coat, so I told her."),
 "dask": ("I mend plate for a guard with nobody left to guard on this side. It's quiet work.", "I rinse my hands at the trough. It takes longer every year to find them.", "I bring my own knife for the bread. The first day I brought a hammer.", "Somebody wanted a lock today to keep a door open. I had to think about it."),
 "sib": ("There's less to sweep since the lanes emptied. You'd think that'd please me.", "I draw a bucket for the steps and then one for me. The steps go first. They've been walked on.", "Hot chestnuts. Drop the shells if you like. It's me that'll find them.", "I bought something on the square today. First new thing I've had that nobody dropped."),
 "jonty": ("I could do the whole lane in one jump now. There's nobody underneath to shout at me.", "Four minutes to the well. Yesterday it was four and a half. I'm in training.", "I get them to throw me the chestnuts. I still catch everything. It's landing I've given up.", "There are washing lines across the lane again. You can't run under those. I've never been so happy to be in the way."),
}
SHE = {"mabet", "ruda", "sefa", "juna", "amry", "ilse", "maren", "sib"}   # how the others speak of them; the body is picked to match
PAIRS = [("warrenrow", "mabet", "hask"), ("dustveil", "ruda", "fenn"), ("parkside", "tibb", "emmet"), ("inkward", "sefa", "tolly"),
         ("veinworks", "korrin", "juna"), ("civic_heart", "amry", "lorne"), ("crown_terraces", "ilse", "crale"), ("citadel_spine", "maren", "dask"), ("lumen_ring", "sib", "jonty")]

# kind: carry (rule warm = a clock, rule careful = no blow, dodge or hard landing), round (things to leave where they belong, worked out from a clue), search (shy = it runs), guard (foes at the door), letter
JOBS = {
 "soup": dict(kind="carry", rule="warm", seconds=75, giver="mabet", to="hask", marks=12, thing="pot", name="a pot of soup", tell="Get the soup to {0} while it's warm.", fail="The soup has gone cold.", again="Cold? Give it here. There's more on the crystal.",
   ask=["My brother's leg is bad and he won't say so, which means it's very bad. I've made soup. He'll pretend he's eaten.", "Would you run it over to him? It's no good cold. He puts it on the floor for the mice when it's cold.", "Give me the pot.", "Another time, Mabet."],
   end=["She sent soup. Is it hot? It's hot. How did you come, over the roofs?", "Tell her... no. I'll tell her. I'll put the lamp in the window and wave it twice. That means thank you. She taught it to me when we were small.", ("Eat it while it's warm.", ""), ("Your leg needs looking at.", "")], after="He puts his weight on the good leg and pretends he isn't."),
 "jar": dict(kind="carry", rule="careful", giver="ruda", to="fenn", marks=25, thing="jar", name="a glazed jar", tell="Carry the jar to {0}. No dodging, no hard landings, and don't get hit.", fail="The jar is in pieces.", again="I heard it from here. I made two. I always make two.",
   ask=["Pick that up. Go on. Feel how thin the wall is? Eleven of them went back to mud before that one stood.", "It's for Fenn, for his saffron. I can't carry it. I made it, so my hands shake. No jumping about, and if somebody swings at you, let them hit you somewhere else.", "I'll walk like I'm asleep.", "It'd be safer with somebody else."],
   end=["Is that... turn it. No, let me turn it. Oh, she's done the neck.", "I'll put the last of the good saffron in it. Then I'll leave it in the window, where I can see people see it.", ("She made eleven that failed.", "Eleven! She told me three."), ("What do you use saffron for?", "Mostly I look at it.")], after="He sets it down as if it were asleep."),
 "cat": dict(kind="search", shy=True, giver="tibb", marks=15, thing="cat", name="Duchess the cat", tell="Find Duchess, a black cat, near {1}. Crouch, or she'll bolt.", back="Take Duchess back to {1}.",
   ask=["She didn't come in for her supper. She has never once been late for a meal. Nine years.", "Black, with one white foot. She answers to Duchess, or to nothing. If you run at her she'll be over a wall, so go down low and let her think it was her idea.", "I'll look for her.", "Cats come back, Tibb."],
   end=["There she is. Where have you been, eh? No, don't tell me. I'd worry.", "She's got beans on her. I know whose beans those are. That man's been feeding her, and he looked me in the eye this morning.", ("Maybe she has two homes.", "Then he can have the fleas."), ("She let me carry her.", "She lets you think so. That's how it starts.")], after="She sits down in her chair and looks at you until you move."),
 "scratching": dict(kind="guard", foes=["thrall", "thrall", "thrall", "thrall_hulk"], sneak=True, night=True, giver="sefa", marks=30, tell="Wait by {1} at night. Something comes to scratch at the door.", back="Tell Sefa it's done.",
   ask=["It starts after the bell. First at the bottom of the door, then higher up. I turned the lamp out and it kept going. It isn't looking for light.", "The watch wrote it down. I saw what they wrote. They wrote 'cats'. I bind books, I can read upside down.", "I'll be outside tonight.", "I can't stay for that."],
   end=["I heard it stop. I didn't hear it go away, I heard it stop. That's a different sound.", "I'm going to move the chair. I'll sit in it instead, by the lamp, like a person. Take this. I was saving it for a better lock.", ("They won't be back.", "Others might. But now I know they can be stopped."), ("Tolly says you liked one tune.", "One and a half. Don't tell him.")], after="She has already put the chair back at the table."),
 "collectors": dict(kind="guard", foes=["cultist:raider", "cultist:raider_lead", "cultist:raider"], giver="korrin", marks=35, pay=30, tell="Keep the collectors away from {1}.", back="Tell Korrin they're gone.",
   ask=["There's men coming about money. I paid it. I paid it in spring, and the fellow who took it is dead, and the fellow who's got his book says there's a line still open.", "Thirty marks, that's all it is. It isn't the thirty. If I pay it once more I'll be paying it when I'm buried. Juna doesn't know they're coming.", "Let them come. I'll be at your door.", "Here's thirty marks. Close the line.", "This isn't my fight."],
   end=["I watched from the window. I had the big hammer. I want you to know I had it in my hand.", "The one with the book dropped it in the gutter. I've got it here. I'm going to light the crystal with it and make tea.", ("Tell Juna.", "She'll shout. Yes. All right, I'll tell her."), ("Keep the hammer near.", "It lives by the bed now.")], after="Page by page, it burns blue.",
   paid=["You put it in his hand? Your own money?", "He crossed the line out. I saw him do it. He looked sorry it was over. I'll carry you a stone out of the next gallery, a good one. I don't forget a thing like that."]),
 "notice": dict(kind="letter", giver="amry", to="lorne", marks=15, thing="letter", name="a sealed notice", tell="The notice is for {0}. What happens to it is up to you.",
   ask=["I have to put this under a door, and I've walked past that door four times today. It's an eviction. Lorne Bissel, the cobbler. He did my mother's boots.", "If it isn't delivered they'll dock me. If it's lost on the way, they'll have to write it out again, and that office takes a month to write its own name. I didn't say that.", "Give it to me.", "Carry your own bad news."],
   end=["That's the green seal. I know the green seal. How long do I get?", "", ("Ten days. I'm sorry.", "Better from a face than from under a door. Ten days. I can move a bench in ten days. I'll find a lane that needs shoes."), ("It was lost on the way. (Tear it up.)", "Was it? Then it'll be a month before they find their pens. In a month I'll have the rent, and they can frame it. Give me your boots, sit down.")], after=""),
 "earring": dict(kind="search", giver="ilse", marks=20, thing="earring", name="a pearl earring", tell="Look for a pearl earring in the lane near {1}. It catches the light.", back="Take the earring back to {1}.",
   ask=["I've lost one. It isn't mine. She let me carry the box home to clean them and there was a hole in my pocket, and now there's one pearl, and a pair costs more than I do.", "I came along the lane from the square, and I've been up and down it twice with my eyes on the ground. She counts them at six.", "I'll find it.", "She'll never notice."],
   end=["Oh! Oh, you... don't drop it. Give it here. Two. Look at that, there's two.", "Do you know what I was going to say to her? I'd practised it. I was going to say the wind took it. In a house with no wind in it.", ("Mend the pocket.", "I'm sewing it now. With wire."), ("Would she have turned you out?", "By supper. And been sad about it, which is worse.")], after="She counts them once more, and laughs."),
 "hounds": dict(kind="guard", foes=["thrall_pack", "thrall_pack", "thrall_pack", "thrall_pack"], night=True, giver="maren", marks=30, tell="Be at {1} at night, when the beasts come down the lane.", back="Tell Halda the lane is clear.",
   ask=["Four of them. They come down off the hill road when the bell goes, and they stop at my door. It's the coat, I think. It still smells of him, and he put a spear in one of them.", "I could burn the coat. The watch told me to burn the coat. I'd rather you waited here with me some night and burned the beasts.", "Keep the coat. I'll be here.", "Burn the coat, Halda."],
   end=["He used to come in that door just like you did then. Breathing like that, trying to look as if he'd strolled.", "Sit down a moment. It's only small beer. I'll move the coat to the inside hook. It was never for them anyway.", ("He'd have been proud of you.", "He'd have been cross I let a stranger do it. Then proud."), ("What was his name?", "Aldric. Nobody's asked me that since the funeral.")], after="The coat goes on the inside hook."),
}
JOBS["lost_box"] = dict(kind="round", giver="sib", marks=20, thing="box", name="Sib's box of lost things", tell="Work out where each thing in the box belongs, and leave it there.", back="Take the empty box back to {1}.",
   # where a thing can be left (a yard by its trade, counted from the Ring, or the square), and what is said when it isn't from there
   places=[dict(yard=("washing", 0), name="on the washing line", no="Nothing's missing from this line."), dict(yard=("washing", 1), name="on the washing line", no="Everything here has its twin. And this lane goes somewhere."),
           dict(square="ring_wells", name="at the well", no="The well has nothing to do with it."), dict(yard=("carts", 0), name="by the carts", no="The carter turns it over twice and hands it back.")],
   stops=[dict(name="a wet glove", at=0, clue="A wet glove. It smells of soap, and it was lying in the lane that goes nowhere.", done="You hang the glove on the line beside its twin."),
          dict(name="a brass hook", at=2, clue="A brass hook with bucket rust on it. Somebody must be drawing water with a bent nail.", done="The bucket hangs straight again."),
          dict(name="an axle pin", at=3, clue="An axle pin, worn on one side. Somewhere a wheel is being held on by luck.", done="The pin goes in, and the cart stops leaning.")],
   ask=["Forty people an hour cross the Ring, and every one of them drops something. I sweep up after them. The good bits go in the box.", "I know who most of it belongs to. I can't go myself. If I stop sweeping for an hour, you'd need a boat. Take the box round for me? You'll have to use your head, they're only things. They won't tell you.", "Hand me the box.", "Finders keepers, Sib."],
   end=["It's empty. I've had this box eleven years and I've never seen the bottom. There's a boat painted on it.", "I thought I'd feel lighter. I feel as if I should go out and find something.", ("Keep something of your own in it.", "My lunch. I'll keep my lunch in it, like a lady."), ("One of the carts was leaning.", "I heard it go by this morning. It didn't squeak. I stood there with my broom like a fool.")], after="She puts the box back on its shelf and leaves the lid open.")
# 12/31: jobs that only open once people have come back (stage = how far the district has to be rebuilt: Systems/CityWorksBlocks.cs)
JOBS["seedlings"] = dict(kind="carry", rule="warm", stage=1, seconds=85, giver="emmet", to="tibb", marks=15, thing="basket", name="a basket of seedlings", tell="Get the seedlings to {0} before their roots dry out.", fail="The roots have dried out.", again="Dry as string. Well, I sowed forty. I know how this goes.",
   ask=["There's people on the street again, so there's going to be people on the square, and those beds have been bare for a year. I've forty seedlings in wet paper.", "Tibb's got the key to the water. We don't speak, on account of the cat. But he'll plant them if they turn up at his door, and they can't be out of the ground for long.", "Give me the basket.", "You could just talk to him, Emmet."],
   end=["Those are Emmet's. He wraps the roots like that, like a parcel for his mother.", "I'll have them in by dark. The bees have been flying to the park and back for one bad clover. They'll think it's a feast day.", ("He'd like to help you plant them.", "Did he say so? No. He sent you. That's him saying so."), ("What about the cat?", "She may visit him on Thursdays. You can tell him I said that.")], after="He sets the basket in the shade and goes to look for his good trowel.",
   yes="Straight there. And keep the paper damp side in.", no="I'd sooner talk to the seedlings.")
JOBS["gallery"] = dict(kind="guard", stage=1, foes=["thrall_pack", "thrall", "thrall_pack", "thrall", "thrall_pack"], night=True, giver="juna", marks=35, tell="Wait by {1} at night. The dead come to the only lit doors on the street.", back="Tell Juna the lamps can stay lit.",
   ask=["I've been putting lamps back on this street for a month. It worked. Folk moved in. And something in the old gallery noticed.", "They come up at night and walk to wherever it's brightest. Last night that was next door, and next door has a baby. So tonight it'll be here. I've put every lamp I own in my window.", "I'll stand by the window.", "Put the lamps out, Juna."],
   end=["Five. I counted the shadows. I'm good at shadows.", "I never put one of them out. I had my hand on the tap the whole time, and I never turned it.", ("The baby slept through it.", "Did it? Then somebody on this street has sense."), ("Your father was at his window.", "With the hammer. I saw. We're going to pretend I didn't.")], after="She takes the lamps out of the window one at a time and hangs them back along the street.",
   yes="After the bell. You won't have trouble finding the house.", no="That's what everybody did last time. It didn't help.")
JOBS["panes"] = dict(kind="carry", rule="careful", stage=2, giver="crale", to="ilse", marks=30, thing="pane", name="a pane of clear glass", tell="Carry the pane to {0}. No dodging, no hard landings, and don't get hit.", fail="The pane is in a thousand pieces.", again="I've swept it up already. I cut a second when you left. I'm not insulted, I'm experienced.",
   ask=["Boards are coming down all over the hill. I've cut more glass this month than in the last three years, and this one isn't on any order.", "Brisa has a board over her back window. She's held coats in front of the best windows in the city, and at home she's got a plank. It's paid for. If she asks who by, you don't know. Keep it upright, and don't let anyone hit you.", "I'll carry it upright.", "I'd drop it, Osk."],
   end=["That's glass. That's his glass, there's no wave in it. Who ordered this?", "It faces a wall. I ought to tell you that. All you can see out of that window is a wall. I'm going to look at it all evening.", ("I was told not to say.", "Then it's Osk. He's the only man on this hill who'd tell you not to say."), ("There's ivy on that wall.", "Is there? Is there really? I've lived behind a plank for a year.")], after="She holds the pane up to the light and looks at you through it.",
   yes="Upright. Like a person. Like a person you respect.", no="So would I, some days. It can wait for steadier hands.")
JOBS["spices"] = dict(kind="round", stage=2, giver="fenn", marks=25, thing="box", name="Fenn's box of orders", tell="Work out who ordered each twist of spice, and leave it with them.", back="Take the empty box back to {1}.",
   places=[dict(yard=72, name="with the brewer", no="The brewer sniffs it and shakes her head."), dict(yard=77, name="by the kiln", no="The potter says that'd be wasted on clay."), dict(square="dust_south", name="with the cook on the square", no="The cook has a sack of that already."), dict(yard=76, name="under the awning", no="They sneeze. It isn't theirs.")],
   stops=[dict(name="a twist of cloves", at=0, clue="Cloves. The order says: for something that sits in the dark for a year and is sold by the cup.", done="The cloves go straight into the barrel."),
          dict(name="a twist of blue", at=1, clue="This one's blue, and Fenn has written DO NOT EAT on it. It goes on before the fire does.", done="The blue goes up on the shelf, out of reach."),
          dict(name="a bag of pepper", at=2, clue="Pepper, a great deal of it. The order says: for people I don't know, out of doors.", done="The pepper goes into the pot, and the queue moves up a step.")],
   ask=["Three orders in one morning. Three! A year ago I'd have framed one of them.", "The trouble is nobody's signed them. They wrote what it's for, and they thought that would do. I can't leave the shop, people might come in. I've waited a year to say that. Would you take them round?", "I'll work it out.", "Ask them to sign next time."],
   end=["Empty! And nobody sent one back. You didn't give the blue to the cook. I did lie awake a little about the blue.", "Do you know what I did while you were out? I wrote a list of what to order. I had to look for the ink.", ("Write DO NOT EAT larger.", "I've made a stamp."), ("The road brings one sack in four.", "Then I'll want eight. I've done the sum and I like it.")], after="Fenn writes a fourth name on the list and underlines it.",
   yes="Read the note, look at the spice, and then think about who'd be mad enough.", no="I will. When I find out who they are.")
JOBS["fresh_paint"] = dict(kind="guard", stage=3, foes=["cultist:raider", "cultist:raider_lead", "cultist:raider", "cultist:raider"], giver="dask", marks=45, tell="Keep the men with the bars away from {1}.", back="Tell Jorun they won't be back.",
   ask=["Every house on the close has people in it now. Pots and blankets. Somebody's silver spoon. You know who hears about that before the watch does?", "They came by at noon with bars under their coats and read the locks. They'll start with mine, because I'm the one who makes them. If they get through my door, they'll have the pattern for every door on the street.", "They won't get to the door.", "That's a job for the watch."],
   end=["I heard one of them say it was a good lock. He was lying on his back at the time, but he said it.", "I've been up and down this street fitting bolts for a month. Tonight I'm going to tell people to leave them open for an hour and sit on their steps. I want to see it.", ("Change the pattern anyway.", "Already done. I was doing it while you were busy."), ("Would the watch have come?", "By morning. With a book to write it in.")], after="He tries the lock twice, and leaves the door open.",
   yes="They'll come down the lane like men with somewhere to be. That's how you'll know.", no="The watch is two men and a lantern. But I'll tell them you said so.")
SAYS = {"out": "Nobody's in. {0} has gone down to the square.", "asleep": "The lamp is out. Whoever lives here is asleep.", "talk": "Talk to {0}", "job": "{0} has something on their mind", "eat": "Eat with {0}", "ate": "You share {0}'s table for a while.",
        "one": "You're already busy with something in the lanes: {0}", "guest": "{0}: The door was open, so you came in. Well. That's what it's for.", "took": "You have {0}.", "wait": "They come after dark. Be here then.",
        "come": "Somebody's coming down the lane.", "scratch": "Something is scratching at the door.", "left": "You went too far away. They've done what they came for and gone. They'll be back.", "won": "The lane is quiet again.", "bolt": "She's off over the wall. Go lower.", "paid": "Paid. The line is closed.", "leave": "Leave {0} {1}", "next": "Next out of the box: {0}", "still": "{0}: Still got something in there? Let me see. {1}"}


def lane_front(h):
    a = math.radians(h["yaw"]); f = (math.sin(a), math.cos(a)); p = (h["x"] + f[0] * h["d"] / 2, h["z"] + f[1] * h["d"] / 2); best = (1e9, None)
    for l in D["lanes"]:
        for u, v in zip(l["points"], l["points"][1:]):
            dx, dz = v[0] - u[0], v[1] - u[1]; t = max(0, min(1, ((p[0] - u[0]) * dx + (p[1] - u[1]) * dz) / (dx * dx + dz * dz))); q = (u[0] + dx * t, u[1] + dz * t)
            best = min(best, (math.hypot(q[0] - p[0], q[1] - p[1]), (q, f)), key=lambda x: x[0])
    d, (q, f) = best; go = ((q[0] - p[0]) / max(d, 1e-6), (q[1] - p[1]) / max(d, 1e-6))
    return d if go[0] * f[0] + go[1] * f[1] > 0.9 else 99.0


def pick(district):
    can = [(i, h) for i, h in enumerate(D["houses"]) if h["district"] == district and 9.1 <= h["w"] and h["d"] >= 8.4 and 3 < lane_front(h) < 5.2]
    best = None
    for i, a in can:
        for j, b in can:
            if i == j: continue
            r = math.hypot(a["x"] - b["x"], a["z"] - b["z"]); score = abs(r - 95) + sum(max(0, 10 - k["w"]) * 40 + max(0, k["w"] - 11.5) * 3 for k in (a, b))
            if best is None or score < best[0]: best = (score, i, j, r)
    if best is None: raise SystemExit("no pair of houses in " + district)
    return best


def talk(tid, who, ask):
    out = {"id": tid, "draft": True, "start": "n0", "nodes": ask}
    with open(os.path.join(ROOT, "data/dialogue", tid + ".json"), "w", encoding="utf-8") as f: json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")


def main():
    homes = []
    for district, a, b in PAIRS:
        _, i, j, r = pick(district); print(f"{district}: houses {i} and {j}, {r:.0f} m apart")
        for who, no in ((a, i), (b, j)):
            n, trade, job, look, lines = FOLK[who]
            homes.append({"id": who, "house": no, "name": n, "trade": trade, "job": job, "look": look, "she": who in SHE, "lines": lines, "day": dict(zip(("before", "morning", "noon", "full"), DAY[who]))})
    jobs = []
    for jid, q in JOBS.items():
        giver = FOLK[q["giver"]][0]; to = FOLK[q["to"]][0] if "to" in q else giver; f = "lanes.job." + jid
        opts = [{"text": q["ask"][2], "goto": "y", "set": [f + ".yes"]}]
        if q["kind"] == "guard" and "pay" in q: opts.append({"text": q["ask"][3], "goto": "p", "set": [f + ".pay"]})
        opts.append({"text": q["ask"][-1], "goto": "z"}); who = giver.split()[0]
        nodes = [{"id": "n0", "who": giver, "line": q["ask"][0], "next": "n1"}, {"id": "n1", "who": giver, "line": q["ask"][1], "options": opts},
                 {"id": "y", "who": giver, "line": {"soup": "Straight there, now. And say I said it's only leftovers.", "jar": "Slowly. Slower than that.", "cat": "Try the walls first. She likes to be above people.", "scratching": "After the bell, then. I'll be awake. I'm always awake.", "collectors": "They'll come from both ends. They do that so you can't choose a way to run.", "notice": "I never gave you anything. I want that to be true whatever you do.", "earring": "It's small and it's white. I'm sorry, that's all I can tell you.", "hounds": "When the bell goes. I'll leave a lamp in the window so you can see them.", "lost_box": "One thing at a time, and look at it properly first."}.get(jid) or q["yes"]},
                 {"id": "z", "who": giver, "line": {"soup": "Well, it'll keep an hour.", "jar": "Then it sits on the shelf and frightens me.", "cat": "Nine years. Not once.", "scratching": "No. Nobody can. I'll put the chair back.", "collectors": "No. It's mine. I know it is.", "notice": "That's what I'm paid for.", "earring": "She counts them, though.", "hounds": "You sound like the watch.", "lost_box": "That's what the last one said. He dropped a button on his way out."}.get(jid) or q["no"]}]
        if "pay" in q: nodes.append({"id": "p", "who": giver, "line": q["paid"][0], "next": "p2"}); nodes.append({"id": "p2", "who": giver, "line": q["paid"][1]})
        talk(f"lanejob_{jid}_ask", giver, nodes)
        e = q["end"]
        if q["kind"] == "letter":
            nodes = [{"id": "n0", "who": to, "line": e[0], "options": [{"text": e[2][0], "goto": "a", "set": [f + ".kept"]}, {"text": e[3][0], "goto": "b", "set": [f + ".torn"]}]}, {"id": "a", "who": to, "line": e[2][1]}, {"id": "b", "who": to, "line": e[3][1]}]
        else:
            nodes = [{"id": "n0", "who": to, "line": e[0], "next": "n1"}, {"id": "n1", "who": to, "line": e[1], "options": [{"text": e[2][0], "goto": "a" if e[2][1] else "w"}, {"text": e[3][0], "goto": "b" if e[3][1] else "w"}]}]
            for k, x in (("a", e[2]), ("b", e[3])):
                if x[1]: nodes.append({"id": k, "who": to, "line": x[1], "next": "w"})
            nodes.append({"id": "w", "who": "Narration", "line": q["after"]})
        talk(f"lanejob_{jid}_end", to, nodes)
        row = {"id": jid, **{k: v for k, v in q.items() if k not in ("ask", "end", "after", "paid", "yes", "no")}}
        if "places" in q:   # a yard named by its trade becomes its number, nearest the Ring first
            home = next(d for d, a, b in PAIRS if q["giver"] in (a, b))
            row["places"] = [{**p, "yard": sorted((i for i, y in enumerate(D["yards"]) if y["district"] == home and y["kind"] == p["yard"][0]), key=lambda i: math.hypot(D["yards"][i]["x"], D["yards"][i]["z"]))[p["yard"][1]]} if isinstance(p.get("yard"), tuple) else p for p in q["places"]]
        jobs.append(row)
    with open(os.path.join(ROOT, "data/world/lane_homes.json"), "w", encoding="utf-8") as f:
        json.dump({"status": "DRAFT - Claude 12/31, written by tools/gen_lane_homes.py", "homes": homes, "jobs": jobs, "says": SAYS}, f, indent=1, ensure_ascii=False); f.write("\n")


if __name__ == "__main__":
    main()
