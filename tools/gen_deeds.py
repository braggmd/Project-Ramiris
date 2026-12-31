#!/usr/bin/env python3
"""[DRAFT - Claude] 12/30. Writes data/world/deeds.json: what each district remembers of the player and what it says about
it (Systems/Deeds.cs). Numbers are PROTOTYPE, lines are drafts.

kinds.<id>:
  bad      true: a deed people hold against whoever did it. Unsolved ones raise the district's nerves, and all of them are
           put down to the player once they are caught at another in the same district.
  opinion  what the district thinks of the player for it, once it knows (points; one fades each dawn)
  nerves   how much an unsolved one puts the district on edge (points; one fades each dawn)
  city     true: the rest of the city hears of it a day later
  crime    true: companions in the party think less of the player (they were there, whoever else was)
  heart    [power, weight] a virtue act for it
  known / secret / guardKnown / guardSecret   street lines; old: once it is stale news; pair: overheard, two people
crimes: law crime id -> kind. bands: lines by how the district feels. people: tier 2 people's own words per kind.
Run: python3 tools/gen_deeds.py
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

KINDS = {
    "breakin_guardhouse": {
        "bad": True, "opinion": -2, "nerves": 2, "city": True,
        "known": ["You're the one who fought under the guardhouse. We heard it through the floor.",
                  "Steel ringing in the guardhouse cellar, and then you walk out of it. People talk."],
        "guardKnown": ["That noise in our cellar was you. The sergeant says leave it, so I'm leaving it.",
                       "Next time you want to see our cellar, knock."],
        "secret": ["Somebody got into the guardhouse cellar. The guardhouse! And nobody heard a thing.",
                   "They say a whole cellar was turned over with the watch asleep upstairs."],
        "guardSecret": ["Someone walked through our cellar and we never saw a face. I check the grate twice a night now.",
                        "Did you see anyone by the guardhouse drain? No. Nobody ever does."],
        "pair": [["Someone got in under the guardhouse.", "Past the Guard? Then what are my shutters for?"],
                 ["Nobody saw who it was.", "Somebody small, I heard. Or somebody very patient."]],
        "old": ["You're the cellar one. My boy still asks how you got out."],
    },
    "breakin_soup_hall": {
        "bad": True, "opinion": -4, "nerves": 2, "city": False,
        "known": ["You drew steel in the soup hall. There were children at those tables.",
                  "My mother spilled her bowl running from you. She waited an hour for that bowl."],
        "guardKnown": ["A fight in a soup hall. Of all the places in this city."],
        "secret": ["Something went missing from the soup hall. Nobody will say what it was.",
                   "The hall bolts its back door now. Someone came and went like smoke."],
        "guardSecret": ["The soup hall wants a guard on the back door. For soup. What was in there?"],
        "pair": [["The hall's counting its shelves again.", "Who steals from a soup hall?"],
                 ["They came in through the roof.", "Then they weren't there for the soup."]],
        "old": ["I remember you from the soup hall. I eat near the door these days."],
    },
    "breakin_vein_warehouse": {
        "bad": True, "opinion": -3, "nerves": 2, "city": False,
        "known": ["You're the one who fought in Veyra's warehouse. Half the night shift hasn't been back since.",
                  "I load for House Veyra. You owe me a night's pay and a new hook."],
        "guardKnown": ["House Veyra wants to know why you were in its warehouse. I told them I'd ask if I ever caught up with you."],
        "secret": ["Somebody had the lid off a crate at Veyra's. They put it back, too. It was on the wrong way round.",
                   "The Veyra porters count each other at the door now. Someone was in there who wasn't hired."],
        "guardSecret": ["House Veyra says nothing was taken. Then why did they send for us twice?"],
        "pair": [["Someone got into the Veyra stores.", "Past the night shift? They don't even let me look in."],
                 ["What was in the crates?", "Ask that louder and you'll find out who's paying them."]],
        "old": ["You're the warehouse one. They've put a new board over that loft because of you."],
    },
    "breakin_vein_tally": {
        "bad": True, "opinion": -3, "nerves": 2, "city": False,
        "known": ["There was a fight in the tally house and you were in the middle of it. My wages get counted in there.",
                  "You broke into the tally house. The clerks had ink up the walls."],
        "guardKnown": ["The clerks picked you out before I'd finished asking. They're good with details."],
        "secret": ["Someone's been at the books in the tally house. The clerks won't say which one.",
                   "The tally house was locked all night, and somebody still read the cart book."],
        "guardSecret": ["A crystal lock on the yard door, and somebody was still upstairs. I don't know what I'm meant to guard."],
        "pair": [["The clerks are going through the cart book page by page.", "Then somebody else got to it first."],
                 ["Somebody was in the counting room.", "And they left the money? That's what scares me."]],
        "old": ["The clerks still go quiet when you walk past the tally house."],
    },
    # 12/30: the jobs (Story/CampaignJobs.cs) and the street duels (Levels/StreetDuels.cs): the crews' own houses, so the street is on the player's side
    "breakin_weigh_house": {
        "bad": False, "opinion": 1, "nerves": 0, "city": False,
        "known": ["You cleaned out the weigh-house. My flour weighs what it weighs again, so thank you."],
        "guardKnown": ["The weigh-house says you robbed it. It also says a sack of oats weighs more than I do, so I lost the note."],
        "secret": ["The toll box went missing from the weigh-house. I've never seen a queue so cheerful."],
        "guardSecret": ["They want us to find a toll box. Nobody will tell me what was in it."],
        "pair": [["Somebody robbed the weigh-house.", "About time it went the other way."]],
        "old": ["You're the toll box one. I still tell people about that morning."],
    },
    "breakin_dye_yard": {
        "bad": False, "opinion": 1, "nerves": 0, "city": False,
        "known": ["You took the foremen's wages out of the dye yard. My sister worked there a year and never saw any."],
        "guardKnown": ["The dyers' foremen described you. They described your coat better than your face."],
        "secret": ["Somebody walked out of the dye yard with the wage box, and they were wearing the yard's own coat."],
        "guardSecret": ["I'm to look for a stranger in a grey coat. Have you seen this district?"],
        "pair": [["The dye yard lost its wage box.", "Whose wages? They never paid me."]],
        "old": ["Whenever I see a grey coat now I look twice, in case it's you."],
    },
    "breakin_pens": {
        "bad": False, "opinion": 2, "nerves": 0, "city": False,
        "known": ["You broke the crew at the beast pens. I can walk my children home past there now."],
        "guardKnown": ["You went into the pens on purpose? I've had men ask for a transfer to avoid that street."],
        "secret": ["It's quiet at the beast pens. Somebody took the crew's money, and nobody hires what they can't feed."],
        "guardSecret": ["Someone emptied the strongbox next to a live Hulk. I'd like to meet them, from a distance."],
        "pair": [["I didn't hear the pens last night.", "Nobody did. I slept."]],
        "old": ["We still call it the pens. There's nothing in them now, thanks to you."],
    },
    "breakin_tally_house": {
        "bad": False, "opinion": 5, "nerves": 0, "city": True,
        "known": ["You burned the Tally. My father's debt was in there, and his father's.",
                  "They came to collect yesterday and couldn't say how much. I shut the door on them. That was your doing."],
        "guardKnown": ["I know what you did at the Counting house. I was in that book too, so I know nothing."],
        "secret": ["The Tally's gone. Every debt in Warrenrow, and nobody can say who owes what.",
                   "Somebody walked out of the Counting house with the book under an arm. I hope they burned it."],
        "guardSecret": ["The Counting house wants its book back. It can't tell me what was in it without blushing."],
        "pair": [["How much did you owe?", "I've forgotten. So have they."]],
        "old": ["I bought shoes this month. That's what the Tally was to me."],
    },
    "breakin_horn_loft": {
        "bad": False, "opinion": 1, "nerves": 0, "city": False,
        "known": ["You went into the horn yard and took the money. It still smells in there, but it's a poorer smell."],
        "guardKnown": ["The horn yard wants you arrested. I asked for a list of what they sell, and they went home."],
        "secret": ["The horn yard's been robbed. My window looks right at it and I didn't see a thing, which is what I told them too."],
        "guardSecret": ["Somebody got into the horn yard. I've been in there on duty, so I'm not in a hurry to look."],
        "pair": [["They robbed the horn yard.", "Good. My dog won't walk past it."]],
        "old": ["The horn yard pays its men on time now. I think you frightened them."],
    },
    "breakin_toll_house": {
        "bad": False, "opinion": 2, "nerves": 0, "city": False,
        "known": ["You took the seals off the toll house wall. Two carts got in this morning that I'd given up on."],
        "guardKnown": ["The toll house says you stole its roads. I've written that down exactly as they said it."],
        "secret": ["Somebody took the road seals. The collector's standing out there telling carts to stop, and they aren't stopping."],
        "guardSecret": ["We're looking for a set of road seals. Between us, I hope they went in the river."],
        "pair": [["Is the north road open?", "It is if nobody can prove it's shut."]],
        "old": ["We had salt all week. I still thank you for that when I cook."],
    },
    "breakin_cold_pens": {
        "bad": False, "opinion": 3, "nerves": 2, "city": False,
        "known": ["You went into that hill for one of your own and you came out with them. I'd want you living on my street.", "I saw the tracks. Two sets going in, and yours was the only one that came out holding somebody up."],
        "guardKnown": ["There's a hill on my round I've been told not to look at. I hear you looked at it."],
        "secret": ["The carts that go out to the hill came back empty today. The men with them looked worse than the horses.", "Something got loose behind the Veinworks last night. We could hear it from the pump."],
        "guardSecret": ["Somebody opened that hill from the inside. I don't know what was in there, and I've asked to not be told."],
        "pair": [["Did you hear it last night?", "I heard it. I put the cupboard against the door."]],
        "old": ["Nobody's carts go out to the hill now. The snow's covered the ruts."],
    },
    "breakin_buyers_rooms": {
        "bad": False, "opinion": 3, "nerves": 0, "city": False,
        "known": ["You walked off with the buyer's own book. He's been in the street all morning asking who can write.", "So it was you who got into the buyer's house. I sweep that step. I'd have left you the key."],
        "guardKnown": ["The buyer named you to my captain. My captain asked him what was in the book, and he remembered an appointment."],
        "secret": ["The buyer's lost his book. He won't say what was in it, and he's asked everybody whether they've read it."],
        "guardSecret": ["He pays for four guards of his own, and he's asking us how it happened."],
        "pair": [["Who'd steal an account book?", "Somebody who wanted to know who was paying."]],
        "old": ["There's a new brass plate on the buyer's door. It's bolted on this time."],
    },
    "roads_told": {
        "bad": False, "opinion": 4, "nerves": 0, "city": False,
        "known": ["I read the pages at the pump. My cousin's road was on there, with a price next to it.", "They're still reading that book out loud at the pump. They've got to spring, and people are getting angrier."],
        "guardKnown": ["Somebody pinned up a list of who paid to shut which road. I've been told to take it down. I'm a slow walker."],
        "secret": [],
        "guardSecret": [],
        "pair": [["Did you see the pages at the pump?", "I can't read. I made my boy read it to me twice."]],
        "old": ["The pages at the pump fell to bits in the rain, but we all know them by now."],
    },
    "book_sold": {
        "bad": False, "opinion": -3, "nerves": 0, "city": False,
        "known": ["You had his book in your hands and you sold it back to him. I heard what he paid, too."],
        "guardKnown": ["You and the buyer have an arrangement, I hear. It's no crime. My wife had a word for it, though."],
        "secret": [],
        "guardSecret": [],
        "pair": [["They say the cloak sold him the book back.", "Well, that's what horns do. They go to whoever pays."]],
        "old": ["I remember you. You're the one who sold the book back."],
    },
    "lane_help": {
        "bad": False, "opinion": 1, "nerves": 0, "city": False,
        "known": ["You stopped in the lane to help. Most people find something to look at on the other side.",
                  "I heard someone gave a hand in the lanes. The description had your boots in it."],
        "guardKnown": ["Somebody on my round says you were useful. I wrote it down, since it doesn't come up often."],
        "secret": [], "guardSecret": [], "pair": [["Who was that helping in the lane?", "I don't know, but I hope they live near here."]],
        "old": ["You're the one who helps in the lanes. My aunt lights her window for you now."],
    },
    "duel_won": {
        "bad": False, "opinion": 1, "nerves": 0, "city": True,
        "known": ["I saw you win that duel. I'd put money on you, if I had any left.",
                  "You called one of the crews out and walked away from it. People noticed."],
        "guardKnown": ["Duelling in the street is a fine. I got there late, so I didn't see one."],
        "secret": [], "guardSecret": [], "pair": [["Did you see that duel?", "I saw the end. It was a good end."]],
        "old": ["You're the duellist. My boy has been practising with a broom."],
    },
    "shadow_kill": {
        "bad": False, "opinion": 0, "nerves": 0, "city": True,
        "known": ["You drop them before they can turn around. I'm glad you're on our side of it."],
        "secret": ["They found one of those things dead in the lane. It never even turned round.",
                   "Something is hunting them at night. I sleep better for it, and I feel strange saying so."],
        "guardSecret": ["Another one down with a single cut from behind. Whoever does it saves us the walk."],
        "pair": [["One cut, from behind.", "I hope whoever did it lives on our street."],
                 ["The Cult walks in fours now.", "Good. Let them be the ones looking over a shoulder."]],
        "old": ["It's been quieter since somebody started picking them off in the dark."],
    },
    "guard_down": {
        "bad": True, "opinion": -5, "nerves": 3, "city": True,
        "known": ["You put a guard on the stones. He got up again at dawn, and he remembers your face.",
                  "The Restoration mends a guard. It doesn't make his wife forget the night she waited."],
        "guardKnown": ["My friend woke up at dawn with your face in his head. So we all have it now.",
                       "You cut down one of ours. He came back. We noticed anyway."],
        "secret": ["There's a guard down in the lane. He'll be up at dawn, and then we'll hear who it was."],
        "guardSecret": ["One of ours is stone cold till dawn. When he wakes I'm going to ask him for a name."],
        "pair": [["He'll wake at dawn, won't he?", "He will. And whoever did it had better be a long way off."]],
        "old": ["The guards still say your name like a bad tooth."],
    },
    "theft": {
        "bad": True, "opinion": -2, "nerves": 1, "city": False, "crime": True, "heart": ["thrum", -1],
        "known": ["Hands off the counter, thank you. We know about you.",
                  "Count your buttons when that one walks by. I did."],
        "guardKnown": ["Empty your sleeves for me one day. I've a list."],
        "secret": ["Another stall came up short. Nobody saw a hand.",
                   "I had nine of these this morning. I can count, you know."],
        "guardSecret": ["We've a thief on this street. If you see somebody who looks bored, tell me."],
        "pair": [["I was one short again.", "Lock it at night. I lock everything at night."]],
        "old": ["I had something stolen once. You were in the street that day, as I remember it."],
    },
    "fight": {
        "bad": True, "opinion": -2, "nerves": 1, "city": False, "crime": True,
        "known": ["You swung on people in the open street. We were standing right there.",
                  "Please don't draw that here again. This street had only just calmed down."],
        "guardKnown": ["Keep the blade where it is. You've used up your one mistake on this street."],
        "secret": ["Somebody took a beating round the corner and won't say from whom."],
        "guardSecret": ["Fists in an alley, and nobody knows a name. Nobody ever knows a name."],
        "pair": [["Did you see who started it?", "I saw my own two feet, going the other way."]],
        "old": ["You had a fight here a while back. I still cross over when I see you. Sorry."],
    },
    "killing": {
        "bad": True, "opinion": -8, "nerves": 4, "city": True, "crime": True, "killing": True, "heart": ["dawnlight", -2],
        "known": ["They came back at dawn and told us who did it. How do you walk down this street?",
                  "You killed someone here. The Restoration gave them back. It wasn't for your sake."],
        "guardKnown": ["You killed somebody on my street. I'm waiting for you to give me a reason."],
        "secret": ["Someone was killed on this street. They woke up at dawn and couldn't stop shaking."],
        "guardSecret": ["We've had a killing. Nobody saw it. You'll understand if I walk behind you a while."],
        "pair": [["They woke at dawn, same as always.", "Would you call that the same? She won't go outdoors."]],
        "old": ["People come back from the dead in this city. What people think of you takes longer."],
    },
    "fire": {
        "bad": True, "opinion": -5, "nerves": 3, "city": True, "crime": True,
        "known": ["You set that fire. I can still smell it in my coat.",
                  "The dawn mended the wall you burned. My father's chair stayed ash."],
        "guardKnown": ["If I see so much as a spark near you, you're in the river."],
        "secret": ["That fire started in two places at once. You tell me what that means."],
        "guardSecret": ["Someone lit that. I've got the whole street smelling its own sleeves."],
        "pair": [["Two places at once, they said.", "Then somebody lit it. I'm keeping a bucket by the bed."]],
        "old": ["I still keep a bucket by my bed. I expect you know why."],
    },
    "damage": {
        "bad": True, "opinion": -1, "nerves": 1, "city": False,
        "known": ["You broke that, so don't look at it as if you're surprised."],
        "guardKnown": ["The dawn mends walls. I'd still like you to stop testing it."],
        "secret": ["Somebody's been smashing things up again. Bored, I suppose."],
        "guardSecret": ["Broken again. If you find out who, I'll buy you supper."],
        "pair": [["It'll be mended by morning.", "That's what they count on."]],
        "old": ["You're hard on doors, I remember."],
    },
    "taken_in": {
        "bad": False, "opinion": -1, "nerves": 0, "city": False,
        "known": ["Weren't you the one the watch carried out of here by the collar?",
                  "The watch put you out in the street, I hear. It happens to the best families."],
        "guardKnown": ["You again. Shall we do it the short way this time?"],
        "secret": [], "guardSecret": [], "pair": [],
        "old": ["You got walked out by the watch once. I laughed. Sorry."],
    },
}

CRIMES = {
    "pickpocket": "theft", "theft": "theft", "lockpick": "theft",
    "assault": "fight", "tavern_brawl": "fight", "power_on_people": "fight",
    "kill_citizen": "killing", "kill_house_member": "killing", "kill_guard": "guard_down",
    "arson": "fire", "break_prop": "damage", "break_rebuilt": "damage",
}

BANDS = {
    "trusted": {"any": ["Go on, take one. You've done more for this street than the Council has.",
                        "My door's open to you. I mean that, it sticks and I can't close it.",
                        "There are lights in windows here that were dark for a year. We know who to thank."],
                "guard": ["Nobody on this street has a bad word for you. I did ask."]},
    "warm": {"any": ["You've been good to this street. It gets noticed.",
                     "There's bread baking where nobody lived a season ago. You had a hand in that."],
             "guard": ["You're all right by this street, so you're all right by me."]},
    "wary": {"any": ["We've had enough trouble here lately, and you were near most of it.",
                     "I'm sure you've somewhere else to be."],
             "guard": ["I know what this street says about you. I'm listening to it."]},
    "shut": {"any": ["Don't stop here. Please.",
                     "I've nothing to say to you, and the whole street will say it with me."],
             "guard": ["This street wants you gone. Give me an excuse."]},
    "edge": {"any": ["Bolt your door tonight. Things keep happening and nobody ever sees who.",
                     "They've started calling them the Quiet Hand. I don't like that it has a name."],
             "guard": ["Extra watch tonight. Somebody on this street is very good at being nobody."]},
}

PEOPLE = {
    "Dace": {
        "breakin_guardhouse:known": "I share a wall with that cellar. You fight loudly, did anyone ever tell you?",
        "breakin_guardhouse:secret": "Someone went through our cellar like a draught. I've been a guard nine years and I'd shake their hand. Then I'd arrest them.",
        "guard_down:known": "He's up and walking. He asked me what you had against him. I said I'd ask you.",
        "theft:known": "I'd like it if I didn't have to write your name again this week.",
    },
    "Old Marn": {
        "breakin_guardhouse:secret": "The Guard bought every loaf I had this morning. Up all night, looking for somebody. They couldn't tell me who.",
        "theft:known": "Seven rolls on the tray. I'm telling you the number so we both know it.",
        "fire:known": "I work with fire every day of my life. I've never once been careless with it.",
        "homes": "Betka Rowe's oven is going again, over on the lane. I taught her that crust. Take a roll. Take two.",
    },
    "Hesper": {
        "breakin_guardhouse:secret": "Two lamps out by the guardhouse that night, and I trimmed them both myself. Somebody likes the dark.",
        "shadow_kill:secret": "I found one of them under my lamp at dawn. It still had its hood up. Whoever it was, they were quick.",
        "homes": "They want lamps on Tallow Lane again. I'd stopped carrying the ladder that way.",
    },
    "Widow Ansel": {
        "fight:known": "I've buried one fool who swung first. Mind yourself.",
        "breakin_soup_hall:known": "My sister eats at that hall. She came home hungry because of you.",
        "homes": "You found them homes. I'd have said it couldn't be done, and I'd have said it to your face.",
    },
}

SAYS = {
    "trusted": "{place} speaks well of you now.",
    "warm": "{place} is warming to you.",
    "neutral": "{place} has stopped talking about you.",
    "wary": "{place} is wary of you.",
    "shut": "{place} has turned its back on you.",
    "edge": "{place} is on edge. Nobody knows it was you.",
    "pinned": "{place} has worked out what else you did there.",
    "look_away": "{who} saw that, and looked the other way.",
    "refuse": "{who} won't unpack in {place} while the street talks about you like this. Let it settle, or give people something better to say.",
    "came_back": "{who} heard about the lane and walked back to {block} alone.",
    "price_low": "This street thinks well of you, and the prices show it.",
    "price_high": "This street doesn't trust you, and the prices show it.",
}


def main():
    out = {"status": "[DRAFT - Claude] 12/30, written by tools/gen_deeds.py: edit the script",
           "kinds": KINDS, "crimes": CRIMES, "bands": BANDS, "people": PEOPLE, "says": SAYS}
    with open(os.path.join(ROOT, "data/world/deeds.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1, ensure_ascii=False)
        f.write("\n")


if __name__ == "__main__":
    main()
