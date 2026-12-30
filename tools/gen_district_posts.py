#!/usr/bin/env python3
"""[DRAFT - Claude] 12/30. Writes data/economy/district_posts.json: the work each person of a rebuilt block can take up on
their own street (Systems/DistrictPosts.cs). Numbers live in Constants (Post*), lines are drafts.

post = who: (kind, name, what they say when it opens, what they say once it is grown)
  stall   earns marks each dawn
  beat    keeps the stalls' takings safe, and beaten street packs away for longer
  supply  makes every other post of the district grow faster, stalls earn more and shop prices drop a little
Every district with two people or more needs a stall and one of the other two.
Run: python3 tools/gen_district_posts.py
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

POSTS = {
    # Warrenrow: Tallow Lane
    "dov": ("beat", "a night beat", "I walked this lane for nobody. I can walk it for somebody.", "Two lads carry lanterns behind me now. I only have to look stern."),
    "betka": ("stall", "a bread stall", "Bread on a table, in the open. My mother would have wept.", "I bake twice a day now, and the second lot goes before it cools."),
    "janek": ("supply", "a barrel round", "Give me a morning and nobody on this street carries their own water.", "Three streets send for my barrels. I had to learn to write."),
    "perrin": ("stall", "a candle stall", "Tallow candles, straight wicks. People will see what they are buying by the light of it.", "The inn takes forty candles a week. Forty!"),
    "wilma": ("supply", "a linen round", "Clean linen to every door that needs it. That is half of my trade anyway.", "I have a girl who does the round now. She is better with the stairs."),
    "lise": ("supply", "an errand school", "Reading in the morning, parcels in the afternoon. They will know every door in the city.", "My oldest pupils run the parcels by themselves. They argue about routes in full sentences."),
    # Warrenrow: Hemp Walk
    "ines": ("stall", "a rope stall", "Rope by the arm's length. I will cut it while you wait.", "The harbour buys from me now, and complains about it, which is how you know it's good."),
    "gorran": ("beat", "a cellar beat", "Rats first. After that, whatever else thinks a cellar is free.", "Nothing gets under this street without the ferrets telling me."),
    "minna": ("stall", "a mending stall", "Mending while you wait. Bring the coat and leave the excuses.", "I have two needles going besides mine. We turn a coat in an hour."),
    "tobiah": ("beat", "a lamp beat", "A lit street robs badly. I will see to the lit part.", "I know every lamp from here to the wall, and who stands under it."),
    "odette": ("supply", "a splint cart", "Splints, straps and strong tea, on wheels. Somebody is always falling off something.", "The builders ask for the cart before they ask for the ladder."),
    # Dustveil: Kiln Court
    "aldo": ("stall", "a pot stall", "Bowls at the front. The crooked ones are cheaper and hold the same soup.", "I have sold my crooked bowls to a house with a butler."),
    "sunni": ("stall", "a glass stall", "Panes, cups and a few beads. Mind your elbows.", "Half the new windows in Dustveil are mine. I walk home the long way to see them lit."),
    "corin": ("beat", "a door beat", "I will try every handle on the street after dark. It is what I would do anyway.", "I haven't found an open door in a week. I am almost disappointed."),
    "marta": ("supply", "a letter round", "An order or a complaint, it is all paper. I will carry it the same day it is written.", "People send word before they run out now. It saves a great deal of shouting."),
    "edmer": ("supply", "a water round", "A full cart at dawn and another at noon. The kilns can't work dry.", "I have a second cart and a boy who sings on it. The singing was his idea."),
    # Dustveil: Elbow Row
    "maud": ("stall", "a soup window", "Soup through the window, a mark a bowl. They can bring the bowl back or marry it.", "They queue round the corner. I have had to start being polite."),
    "oswin": ("supply", "a handcart round", "If it has handles I can move it. If it hasn't, give me a minute.", "We are three carts now. I still take the stairs myself."),
    "pia": ("stall", "a corner stage", "One hat, one corner, one fiddle. We will see what the street is worth.", "They ask for songs by name now. One of them is mine."),
    "orlo": ("beat", "a street guard", "Four neighbours with sticks, walking in step. You would be surprised what that stops.", "They drill without me on rest days. I watch from the window and find fault."),
    "yusa": ("stall", "a herb stall", "Dried and labelled, and nothing on the table will kill you.", "The bone-setter over in Warrenrow buys from me. We trade gossip at cost."),
    "dunstan": ("stall", "a boot stall", "Soles by noon. Bring both boots, I have been caught that way before.", "You can hear my nails on every stair in the row."),
    # Inkward: Vellum Court
    "isolde": ("stall", "a paper stall", "Paper by the sheet. Start with one and see what you have to say.", "The clerks at the hall write on my paper. I can tell by how it creases."),
    "linus": ("stall", "a copying desk", "Copies while you wait, and I won't read it. I will, but I won't say.", "I have copied one love letter nine times this month. Nine different hands gave it to me."),
    "severin": ("beat", "a night watch by the clock", "Every quarter, one turn of the court. The clock says so and I obey clocks.", "Four of us now, and never more than a breath late."),
    "bettany": ("supply", "a carrier's map", "I will draw the short ways and the carters will walk them. That is the whole plan.", "The carters fight over my new sheets. Every one saves them a street."),
    "anselm": ("beat", "a roof watch", "I am up there all night with a glass. I may as well look down now and then.", "I whistle when I see trouble and the court wakes up. We have only had two owls."),
    # Parkside: Orchard End
    "ottoline": ("supply", "a fruit round", "Apples to every kitchen that will take them. The trees won't wait for manners.", "The new rows bear next year. I have sold them already."),
    "hugo": ("stall", "a tart stall", "Tarts on the wall by the gate. If the birds let me.", "A lady came from the Crown Terraces for a tart. She came back for six."),
    "florian": ("stall", "a honey stall", "Honey at the gate. The bees have agreed to it.", "Every hive has a name on it now. People ask for honey by hive."),
    "magda": ("stall", "a string stall", "Strings, bows and one viol for people to pick up and put back badly.", "Someone in every street this side is practising. I apologise for the evenings."),
    "rosalind": ("supply", "a sick round", "One basket, every door on the hill, twice a week.", "Fewer days in bed means more hands on the street. I keep a count."),
    "bertram": ("beat", "a wall watch", "I will be sitting on that wall with a chisel anyway. Nobody argues with a chisel.", "I cut a mark for every quiet night. I am running out of wall."),
    # Veinworks: Hammer Yard
    "greta": ("supply", "a day crew", "One board, one crew, and everybody knows by dawn where they are wanted.", "I haven't had to raise my voice since the board went up. I miss it."),
    "rufus": ("supply", "a crane shift", "What comes off the rail goes up by crane and down by your door. No backs broken.", "Two drivers under me. They have the touch, and I will never tell them."),
    "casimir": ("stall", "a crystal stall", "Lamp crystal, cut to fit. Bring the lamp.", "A lamp cut here burns a third longer. The Lumen Ring found out before I told them."),
    "agnes": ("stall", "a canteen window", "Hot plates for whoever is going on shift, and for whoever smells it.", "I feed the yard and two shifts from outside it. The pot never gets cold."),
    "tansy": ("beat", "a yard guard", "I walk round with a hammer. People get thoughtful.", "The riveters take turns at it now. Nothing has walked out of this yard on its own since."),
    # Lumen Ring: Wick Lane
    "nettie": ("supply", "a lamp round", "Wicks, tallow and clean glass, to every door on the round. Nobody should have to sit in the dark because the shop was shut.", "I've a girl on the ladder now. She does the tall ones and I do the talking."),
    "barnaby": ("stall", "a pie cart", "Hot pies, from the end of the lane. Don't ask me what's in them.", "Three scholars asked me what's in them today. I told them. They bought three more."),
    "cosima": ("stall", "a puppet booth", "One show at noon and one at dusk. The hat goes round after, and so does the dragon.", "They bring their own cushions now. The dragon gets fan letters."),
    "ivo": ("beat", "a barrow watch", "I'm up at four with the barrow as it is. I'll look in the doorways while I'm passing.", "Four barrows, four ends of the Ring. We nod when we cross. It's lovely, that nod."),
    "philippa": ("beat", "a bell watch", "Two short rings means trouble. One long one means I've leaned on the rope.", "They come out with pokers when I ring twice now. I've had to stop leaning."),
    # Civic Heart: Ledger Row
    "hester": ("supply", "an order book", "Everybody writes down what they need, and I see that it comes. It's astonishing how few people try that.", "I've ruled a second book. The Hall asked to borrow the first one. I said no."),
    "gideon": ("stall", "a seal stall", "Seals and rings, cut while you stand there. Think about the spelling before you sit down.", "I cut one for a baker with a loaf on it. Now every baker wants a loaf."),
    "lavinia": ("beat", "a door watch", "I know who belongs behind every door on this Row. I'll know who doesn't, too.", "I asked a man if he was lost, very kindly. He gave me the silver back."),
    "osbert": ("stall", "a petition desk", "A mark a page, and I'll take out the swearing for nothing.", "Two of mine were granted this week. I went round to see if they were ill."),
    "thea": ("supply", "a message run", "Give me the parcel and the street. I don't need the number, I'll find the number.", "There are five of us running now. I've still never been passed."),
    # Crown Terraces: Livery Row
    "winifred": ("supply", "a wash round", "Dirty on Monday, clean on Wednesday. I'll fetch it, and I won't remark on it.", "I do the big houses again. They come down here and ask me, now."),
    "jonas": ("supply", "a cart and pair", "Two old horses and a good cart. They like to be useful, and so do I.", "Four horses. I said I'd never name another one. Would you like to know their names?"),
    "clemence": ("stall", "a hem and button stall", "Hems and buttons. I can take in a waist while you're telling me it doesn't need it.", "A lady sat on my own stool and waited her turn. I took my time."),
    "rupert": ("beat", "a doorstep watch", "I stood on a step for eleven years looking at who went by. I may as well do it for us.", "There's one of us on every corner, standing up straight. Nobody tries the handles."),
    "dorothea": ("stall", "a back kitchen", "The door's open and the pot's on. Pay what's on the slate, and wipe your feet.", "The Terraces send their footmen down for my soup. In a covered dish. As if I wouldn't know."),
    # Citadel Spine: Old Guard Close
    "ada": ("stall", "a grinding stall", "Knives, shears and anything with an edge. Bring it blunt, and don't tell me how it got that way.", "I've got the castle kitchen's knives on Tuesdays. A cook's worse than a lancer."),
    "walter": ("beat", "a gate watch", "It hasn't got a gate, that corner. I'll stand where it would be.", "There's six of us, and we've a stool each. You'd not get a cat past."),
    "ingrid": ("supply", "a feather and glue round", "Feathers, glue and straight sticks. You'd be amazed who needs a straight stick.", "I send a boy round with the basket. The goose goes with him. I didn't ask it to."),
    "piers": ("beat", "a drum watch", "I drum the hour, and I look about me while I do it. If I stop in the middle, come running.", "I stopped in the middle to sneeze. Forty people came running."),
    "nora": ("supply", "a bandage round", "Clean linen, twice a week, to anybody who works with something sharp.", "They're washing their hands before I get there. I could weep."),
}

SAYS = {
    "week": "Your streets sent you {marks} marks this week.",
    "week_grown": "Your streets sent you {marks} marks this week, and {opened} by themselves.",
    "week_only": "Your streets have been busy: {opened} by themselves this week.",
    "steward": "{who} runs the street's work in {district} now.",
    "price": "The rounds your people run keep this counter full. It costs a little less here.",
}

if __name__ == "__main__":
    out = {"about": "Work for the people of the rebuilt blocks (Systems/DistrictPosts.cs). Written by tools/gen_district_posts.py; edit that.",
           "draft": True, "says": SAYS,
           "posts": [{"who": w, "kind": k, "name": n, "open": o, "grown": g} for w, (k, n, o, g) in POSTS.items()]}
    path = os.path.join(ROOT, "data", "economy", "district_posts.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")
    print(len(POSTS), "posts")
