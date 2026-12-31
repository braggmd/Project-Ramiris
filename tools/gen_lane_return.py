"""What rebuilding a district changes in its lanes and at its counters (Levels/SideStreetsReturn.cs): the closed lane houses that
stand empty until people come back, the families on the day they move in, and prices. Writes data/world/lane_return.json."""
import json, os

# 12/31: the families that come back. A room can be walked into in one house a district at its first stage and one at its second.
# id, district, stage, family, look of the room, then two people: first name, she, what they wear, and what they say
# (the first line of each is for the days they move in).
HOMES = [
 ("wickett", "warrenrow", 1, "Wickett", "candles",
  ("Pernel", True, "lamp_trimmer", ["There's a candle end in the window. I lit it the night we ran, and nobody had taken it.", "We dip by the dozen. Twelve for the shop and one for us.", "The wall's still black on that side. I've hung a shelf over it.", "Sit where you like. That stool's the good one."]),
  ("Gil", False, "dock_porter", ["I carried that bed out on my back, and I've carried it home on my back. We've stopped speaking, the bed and I.", "I said we'd be back by winter. I didn't say which winter."])),
 ("tuttle", "warrenrow", 2, "Tuttle", "oven",
  ("Orrick", False, "bread_seller", ["Don't come in yet, the floor's wet. Come in anyway.", "First loaf went to the people next door. Second one went on the floor. The third's yours.", "You can't smell burning in here any more. It took forty loaves.", "My grandmother baked in this room. She'd say the crust's too soft."]),
  ("Wenna", True, "house_servant", ["I've got the kettle and he's got the keys. We've both been told off already.", "He gets up at three. I get up at three and a half and pretend I didn't hear him."])),
 ("sallow", "dustveil", 1, "Sallow", "rope",
  ("Zadie", True, "stall_keeper", ["The sand got in before we did. I've swept out enough to build another house.", "I plait what the carts need. They break it, I plait it again.", "Leave the door open a crack. The house has been shut long enough.", "I've put the bed where I can see the road. It's only a habit."]),
  ("Ravi", False, "crane_worker", ["We slept under the cart for a year. She keeps telling me I can stand up now.", "There was a lizard living in the oven. We've agreed on hours."])),
 ("quarrie", "dustveil", 2, "Quarrie", "pots",
  ("Bastian", False, "smith", ["Careful. That box is plates, and so is the one you're standing on.", "I dug the clay out of our own cellar. The house has never been so useful.", "If a pot rings, it's sound. If it clacks, I give it to my brother.", "The oven draws better than it used to. I think it missed us."]),
  ("Imke", True, "yard_keeper", ["He packed forty pots and no blankets. Ask him how warm a pot is.", "I count them when he's asleep. It's how I know we're staying."])),
 ("pipkin", "parkside", 1, "Pipkin", "herbs",
  ("Lettice", True, "gardener", ["The rosemary lived! Look at it. Nobody watered it for a year and it's taller than I am.", "Everything on that bench was a weed until somebody was ill.", "I talk to the seedlings. They've very good manners.", "Take a sprig for your coat. It keeps the moths off."]),
  ("Alban", False, "gardener", ["Mind the pots, they've travelled further than most people.", "I built the bed frame round a root that had come up through the floor. She wouldn't let me cut it."])),
 ("dunnock", "parkside", 2, "Dunnock", "hutch",
  ("Humphry", False, "gardener", ["Eleven rabbits went out of this door and twenty-six have come home.", "They've all got names. I've had to start on the names of streets.", "That one bites. That one bites as well, but she's sorry after.", "I sleep better with something chewing in the room."]),
  ("Sabeth", True, "house_servant", ["I said one pair. Look at them.", "The table's ours. The rest of the house is on loan from the rabbits."])),
 ("vesper", "inkward", 1, "Vesper", "books",
  ("Leander", False, "scholar", ["We took the books and left the pans. We ate very badly and very well read.", "There's a gap on that shelf. I know which one it is, and I know who has it.", "I read aloud in the evenings. The wall on that side has started knocking for more.", "Turn the pages from the top corner, please. Thank you."]),
  ("Odessa", True, "clerk", ["He's shelving. We haven't got a bed up and he's shelving.", "I've written our name inside the door frame, in ink that doesn't wash out."])),
 ("thimblett", "inkward", 2, "Thimblett", "music",
  ("Coralie", True, "scholar", ["The neck's cracked, and it still holds a tune. I feel the same.", "I teach the scale in the morning and I forgive it in the evening.", "Stamp on that board. It's a perfect fourth with the stair.", "They burned the big one for heat, at the relief hall. I'd have done it too."]),
  ("Edric", False, "clerk", ["I turn the pages. It's harder than you'd think, she plays ahead.", "Half the lane was silent when we came round the corner. Then she dropped the case."])),
 ("cobbold", "veinworks", 1, "Cobbold", "stone",
  ("Hedda", True, "crane_worker", ["My tools were still on the bench. There was dust on the handles as thick as a glove.", "I cut a name for every house that fills. I'm behind, and I'm glad of it.", "Listen to a stone before you hit it. Then hit it.", "The floor shakes when the lift runs. I'd forgotten I liked that."]),
  ("Marlon", False, "dock_porter", ["That box is stones. So is that one. I married a stonecutter.", "I go down with the second shift. She leaves the lamp low for me."])),
 ("lampitt", "veinworks", 2, "Lampitt", "lamps",
  ("Jory", False, "lamp_trimmer", ["We walked in by the light of somebody else's window. First time in a year I didn't need to carry one.", "Every one of these has been underground longer than I have.", "If it flickers, talk to it. If it hisses, leave.", "I hung one over the door for whoever's late."]),
  ("Tess", True, "yard_keeper", ["He's put up six lamps and no curtains. The whole lane knows what we had for supper.", "I sleep with a scarf over my eyes now. I wouldn't change it."])),
 ("inkpen", "civic_heart", 1, "Inkpen", "post",
  ("Hyacinth", True, "clerk", ["There were nineteen letters under the door. Eighteen of them were asking where we'd gone.", "I sort by street, and then by handwriting. The angry ones lean.", "I answered every one of those letters. It took me a week and I cried at the stamps.", "If you've anything for the hill, leave it on the left."]),
  ("Ambrose", False, "dock_porter", ["The council says the house was never empty. It was in the register the whole time.", "I've carried post up every stair in this quarter. Ours is the worst."])),
 ("strop", "civic_heart", 2, "Strop", "shoes",
  ("Barnabus", False, "smith", ["I walked home in a pair I'd made for a dead man. They fit me beautifully.", "Show me your heels. You run on the left one.", "The guard owes me for six pairs. They come and stand on the other side of the road.", "I put a nail in the door frame for every pair I sell. I had to start a second frame."]),
  ("Philomene", True, "house_servant", ["He measured the children's feet on the road, every month. That's how we knew how long we'd been gone.", "There's always one shoe on the table. I've stopped asking."])),
 ("fairlamb", "crown_terraces", 1, "Fairlamb", "cloth",
  ("Verity", True, "house_servant", ["Somebody had covered the chairs before we left. I don't remember doing it. It must have been me.", "I hem for the big houses. They send it down the back stairs and I send the bill up the front.", "Feel that. It's the good stuff. It's a curtain.", "We dine at the table now, on ordinary days as well."]),
  ("Lucian", False, "clerk", ["I kept the key on a string round my neck. The lock had been changed. We climbed in at the window.", "I used to wear gloves to open that door. I can't think why."])),
 ("glasspool", "crown_terraces", 2, "Glasspool", "glass",
  ("Raphe", False, "smith", ["One pane survived. It's the one with the bubble in it, that I always said I'd change.", "Blow slowly and think of something round.", "That blue is a secret. It's copper. Don't tell them on the hill.", "I'm leaving the bubble where it is."]),
  ("Celestine", True, "house_servant", ["Shoes on, please, until I've found the last of the splinters.", "On clear mornings the whole back wall goes blue. I bring my tea in and stand in it."])),
 ("garrick", "citadel_spine", 1, "Garrick", "barrels",
  ("Bronwen", True, "yard_keeper", ["Every barrel had a hole in it. Swords, by the look of them. What did the barrels do?", "The first brew's for the lane. The second brew's for money.", "Knock on it. If it sounds sorry for itself, it's empty.", "I've put the bar across the door every night for a week. Last night I forgot."]),
  ("Owain", False, "crane_worker", ["I was on the wall the night it went. I haven't been up there since. I can see it from the bed.", "She brews, I roll. It's a marriage."])),
 ("pickersgill", "citadel_spine", 2, "Pickersgill", "locks",
  ("Dorcas", True, "smith", ["Four locks on that door and they came through the wall. I've put one back, for manners.", "I make the key first. Then I make something for it to be right about.", "The guard brings me the ones they can't open. I don't charge for the look on their faces.", "There's a key under the pot outside. Everybody knows. That's rather the idea."]),
  ("Stellan", False, "dock_porter", ["She checked the hinges before she looked at the rooms.", "I can hear the drill yard from here. You'd be surprised how well I sleep."])),
 ("bellwether", "lumen_ring", 1, "Bellwether", "hives",
  ("Clover", True, "gardener", ["They'd swarmed in the bedroom. We've given them the bedroom.", "Don't wave your arms. They'll think you want something.", "Ring honey tastes of lamp flowers. It keeps you up a little.", "I told the bees we were home. You have to tell them things."]),
  ("Tancred", False, "yard_keeper", ["I've been stung on the same thumb since we got in. It feels like a welcome.", "I come in backwards. It's a bee matter."])),
 ("merriweather", "lumen_ring", 2, "Merriweather", "herbs",
  ("Fabian", False, "stall_keeper", ["I put the scales down where they always stood, and there was a clean square in the dust waiting for them.", "A spoon of that for sleep. Two spoons if it's the neighbours.", "People come in for a cough and stay for the chair.", "I used to close at dusk. Now there's somebody to stay open for."]),
  ("Rosamund", True, "house_servant", ["I've aired it, I've scrubbed it, and it still smells of somebody else's year.", "He names the jars and I read them. That's why nobody's been poisoned."])),
]
# everybody else who comes back: a name for each house, and first names for whoever is at its door
SURNAMES = """Applegarth Ashdown Bagshaw Balderston Barlowe Beckwith Birtwistle Blackadder Blenkin Bloomfield Bodkin Bracegirdle Brackenbury Bramhall Brindle Broadbent Buckthorn Bunting Burdock Butterworth
Catchpole Chaffinch Chilcott Clamp Clitheroe Clutterbuck Cobb Cogsworth Copperthwaite Corbishley Cotterill Crabtree Cranmer Crouch Crowther Cudworth Culpepper Dabney Dankworth Dashwood Dewhurst
Dibble Dimmock Dockray Doolittle Drinkwater Duckett Dunthorpe Earwaker Eccles Eddowes Elphick Entwistle Fairweather Fanshawe Farthing Featherstone Fettiplace Fiddler Finnegan Firkin Flaxman
Fossick Fothergill Foxglove Frobisher Fullalove Furnace Gadsby Gallowglass Gathercole Gauntlett Giddings Gladwin Gooseman Gotobed Grindrod Grubb Haddock Halfpenny Hardcastle Hathersage Hawksworth
Hazeldene Heathcote Hebblethwaite Higginbottom Hollyoak Honeyball Hopwood Huckaback Hurdle Ibbotson Inglenook Jagger Jellicoe Jessop Kettlewell Kinchin Kirkbride Knapweed Lackland
Larkspur Lavender Leadbetter Lightbody Lillywhite Littlejohn Longbottom Lovelock Mallory Mapplebeck Marchbanks Maythorn Meadowcroft Micklethwaite Midwinter Mothersole Mudd Murgatroyd Nettlefold
Nightingale Nutter Oakenshaw Oldcastle Onions Osgood Overbury Paddock Paternoster Peabody Pennyfeather Peppercorn Pettigrew Pilkington Plumb Pobjoy Postlethwaite Proudfoot Puddifoot Purslow
Quickfall Quince Ramsbottom Rainbird Ravenscroft Redfern Rickaby Roebuck Rumbelow Sandilands Satterthwaite Scattergood Shackleton Shufflebottom Silverwood Skidmore Slipper Smallbone Snodgrass Spindle
Sprockett Standish Starling Stubbins Summerscale Swallow Sweetapple Tanglewood Thackeray Threadgold Tiplady Tredwell Trickett Turnpenny Twelvetrees Twigg Underhill Uttley Vickery Wagstaff
Wainscot Warboys Weatherhead Whipple Wetherby Widdershins Winterbottom Woodruff Wragg Yarrow Yellowlees""".split()
WOMEN = "Adeline Averil Beatrix Berta Bridie Cecily Clarice Constance Damaris Delia Effie Elspeth Esme Flora Gerda Gwen Hattie Hilde Honora Idony Ingrith Isobel Jessamy Joan Kitty Leonie Linnet Lottie Mabs Marigold Maudie Millicent Myrtle Nesta Olive Orla Peg Petronella Queenie Rhoda Romola Sidony Tabitha Thora Ursula Venetia Willa Winna Yvaine Zora".split()
MEN = "Absolom Alfie Archer Baldwin Barty Benno Caleb Cedric Clem Cuthbert Cyril Denholm Digby Eamon Edgar Elias Ernest Fergus Fitch Gareth Gervase Giles Hamish Hector Hob Ignatius Ivor Jasper Joel Kester Lambert Leopold Lionel Magnus Miles Morris Ned Nestor Obadiah Oscar Pascoe Percy Ralph Roderick Silas Swithin Theo Ulric Wat Wilf".split()
OUT = {
 "status": "DRAFT - Claude 12/31. Shares and prices are one a stage of the district (0 to 3). Made by tools/gen_lane_return.py.",
 "empty": [0.5, 0.32, 0.14, 0.0],
 "price": [1.0, 0.98, 0.95, 0.92],
 "says": {
  "prompt": "Try the door",
  "back": "{0} families are moving back into the lanes.",
  "named": "{0} families are moving back into the lanes, the {1} family among them.",
  "knock": "Knock for the {0} family", "from": "Behind the door, {0}: {1}",
  "price": ["", "Carts have started coming down this street again. Prices have eased a little.",
            "The street's busy, and the counter across the way is open too. Prices are lower.",
            "Every house here is lived in, and the carts come daily. You won't find it cheaper."],
  "nailed": ["The door is nailed shut. Somebody has scratched a date on it, more than a year old.", "Two planks and a rusted chain. Nobody lives here.",
             "You look through the gap. A table is laid for four, and the dust on it is thick.", "Nobody lives here. A child's height is marked on the door frame, up to about your belt."],
  "home": ["We've only just got the boards off. Come back when there's a chair.", "Is this about the noise? We had a year of quiet. We hated it.",
           "One moment! I've got the key somewhere. We've got keys again.", "If you're from next door, thank you for the soup."],
 },
 # said at the door on the day they move in, and later on the step
 "moving": ["Mind the bed. It went out of this door in one piece and it's coming back in four.", "Somebody told us there's a light in every window on the new street. We walked all night to see if it was true.",
            "I left the kettle on that hook when we ran. It's still there. It's still my kettle.", "My mother won't come in yet. She wants to look at it from out here first.",
            "Nine of us in one room at the relief hall. Tonight I'm going to shut a door.",
            "Whoever nailed this up did a good job. I've broken two hammers.", "The key still turns. I stood here and turned it a dozen times.", "Somebody's left bread on the step. We don't even know them yet.",
            "I dreamed it was smaller. It is smaller. I don't care.", "The little one's never seen a stair. She's been up and down it since noon."],
 "step": ["We've been back a while now. I still count the rooms.", "I sweep the step twice a day. It doesn't need it. I do.", "The nails left holes in the frame. I'm leaving them there.",
          "It's loud here these days. I lie awake and I listen to it.", "I used to know every face on this lane. I'm starting again, and I've got to eleven.",
          "I've met four neighbours and borrowed something from each of them. It's how you make sure of people.", "I had a list of what I'd do first. I sat down. That was the list.", "We've got a spare chair. I keep looking at it.",
          "The rain comes in at the back. Our rain, our back.", "I still pack a bag at night. It's a smaller bag every week."],
 "homes": [{"id": i, "district": d, "stage": n, "name": f, "look": look, "people": [{"first": a, "she": she, "job": job, "lines": lines} for a, she, job, lines in (one, two)]} for i, d, n, f, look, one, two in HOMES],
 "names": SURNAMES, "women": WOMEN, "men": MEN,
}
assert len(set(SURNAMES) | {h[3] for h in HOMES}) == len(SURNAMES) + len(HOMES), "a family name twice"
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
json.dump(OUT, open(os.path.join(root, "data/world/lane_return.json"), "w"), indent=1, ensure_ascii=False)
print("lane_return.json")
