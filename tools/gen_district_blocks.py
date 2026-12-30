#!/usr/bin/env python3
"""[DRAFT - Claude] 12/29. Writes data/economy/district_blocks.json and the talks data/dialogue/wb_*.json: rebuilding a
corrupted city block, Dark Cloud style (Oriid's cards, 12/29: rebuilding districts is the heart of the people simulation;
the King's Restoration mends ordinary damage, but corrupted blocks stay dead until the player clears them and brings
their people back). First block: Tallow Lane in Warrenrow, six fixed plots and six people. Names and lines are drafts.

A plot: dead -> its root is broken -> someone is given the plot -> the next dawn the Restoration raises the house, free ->
the person's trade can be fitted out for marks (a small standing effect, the same keys as the city's works).
Every person has one wish about where they live: tag (a kind of plot), near or away (someone else on the lane).
Run: python3 tools/gen_district_blocks.py
"""
import json, os
import district_blocks_far as far     # Vellum Court, Orchard End, Hammer Yard (12/30)
import district_blocks_heart as heart   # Wick Lane, Ledger Row, Livery Row, Old Guard Close (12/30)
from district_blocks_word import WORD   # what they say when word brought them home (12/30)
import district_blocks_more as more   # Hemp Walk, Kiln Court, Elbow Row and how the districts change (12/30)

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

PLOTS = [  # x along the lane (its mouth is at -x), z across it; next = same side, then straight across
    {"id": "n1", "name": "the north plot at the lane's mouth", "x": -14, "z": -11, "tags": ["mouth"], "next": ["n2", "s1"], "guards": ["thrall"], "wall": "timber", "roof": "thatch"},
    {"id": "n2", "name": "the north plot by the well", "x": 0, "z": -11, "tags": ["well"], "next": ["n1", "n3", "s2"], "guards": ["thrall", "thrall"], "wall": "plaster", "roof": "tile"},
    {"id": "n3", "name": "the north plot at the quiet end", "x": 14, "z": -11, "tags": ["quiet"], "next": ["n2", "s3"], "guards": ["thrall_warden"], "wall": "wood", "roof": "thatch"},
    {"id": "s1", "name": "the south plot at the lane's mouth", "x": -14, "z": 11, "tags": ["mouth"], "next": ["s2", "n1"], "guards": ["thrall"], "wall": "wood", "roof": "tile"},
    {"id": "s2", "name": "the south plot by the well", "x": 0, "z": 11, "tags": ["well"], "next": ["s1", "s3", "n2"], "guards": ["thrall", "thrall"], "wall": "timber", "roof": "slate"},
    {"id": "s3", "name": "the south plot at the quiet end", "x": 14, "z": 11, "tags": ["quiet"], "next": ["s2", "n3"], "guards": ["thrall", "thrall"], "wall": "plaster", "roof": "thatch"},
]

PEOPLE = [
    {"id": "dov", "name": "Dov Harrow", "trade": "night watchman", "job": "guard", "seed": 41, "look": "post",
     "at": {"district": "", "x": -27, "z": 3, "says": "at the mouth of Tallow Lane"}, "need": "",
     "wish": {"kind": "tag", "of": "mouth", "says": "Wants a door at the lane's mouth, where he can hear who comes in."},
     "gift": 30, "fit": {"name": "a watch post", "cost": 200, "days": 2, "effect": {"night_crime": 0.95}, "says": "Fewer knives in the streets after dark."},
     "lines": {"wait": "I've slept on worse than cobbles. Give me a plot when you have one.", "home": "Quiet night. I heard every boot on it.",
               "unmet": "It's a good roof. I just can't hear the street from here.", "met": "Nobody walks onto this lane without me knowing."}},
    {"id": "betka", "name": "Betka Rowe", "trade": "baker", "job": "bread_seller", "seed": 12, "look": "oven",
     "at": {"district": "lumen_ring", "x": -92, "z": -40, "says": "in the Lumen Ring, on the side facing Warrenrow"}, "need": "",
     "wish": {"kind": "tag", "of": "well", "says": "Wants to be by the well. Dough drinks more water than people do."},
     "gift": 40, "fit": {"name": "a proper oven", "cost": 300, "days": 2, "effect": {"buy": 0.98}, "says": "Bread gets cheaper, and shop prices follow it."},
     "lines": {"wait": "I can smell the yeast already. Which one is mine?", "home": "Take a heel of the brown. It's still warm.",
               "unmet": "Eleven trips to the well before sunup. I counted.", "met": "Two steps to the well and two steps back. Look at that crust."}},
    {"id": "janek", "name": "Janek Tull", "trade": "cooper", "job": "dockhand", "seed": 27, "look": "barrels",
     "at": {"district": "veinworks", "x": 24, "z": 30, "says": "in the Veinworks, near the cranes"}, "need": "home:betka",
     "wish": {"kind": "tag", "of": "mouth", "says": "Wants the lane's mouth, so a cart can get to his door."},
     "gift": 40, "fit": {"name": "a cooper's yard", "cost": 350, "days": 2, "effect": {"income": 1.03}, "says": "Good barrels mean less spoils. Your businesses earn a little more."},
     "lines": {"wait": "Point me at a plot and I'll bring my own hammer.", "home": "Hear that ring? That's a tight hoop.",
               "unmet": "Rolling barrels the length of the lane. My back has opinions.", "met": "Cart to the door and gone again before the horse gets bored."}},
    {"id": "perrin", "name": "Perrin Sloe", "trade": "candle maker", "job": "servant", "seed": 33, "look": "candles",
     "at": {"district": "dustveil", "x": -26, "z": 24, "says": "in Dustveil, near the relief hall"}, "need": "",
     "wish": {"kind": "away", "of": "betka", "says": "Doesn't want to live beside the baker. Tallow stink gets into bread."},
     "gift": 30, "fit": {"name": "a boiling shed", "cost": 250, "days": 2, "effect": {"fire_douse": 1.05}, "says": "Perrin keeps sand and buckets by the vats. City fires go out sooner."},
     "lines": {"wait": "I'll take any plot that's downwind of somebody patient.", "home": "Mind the vat. It's hotter than it looks.",
               "unmet": "Betka says her rye tastes of candle. She isn't wrong.", "met": "Nobody has complained about the smell in days. I almost miss it."}},
    {"id": "wilma", "name": "Wilma Crake", "trade": "midwife", "job": "servant", "seed": 58, "look": "herbs",
     "at": {"district": "parkside", "x": 28, "z": -22, "says": "in Parkside, by the gardens"}, "need": "",
     "wish": {"kind": "away", "of": "janek", "says": "Doesn't want to live beside the cooper. New mothers need sleep, and he hammers at dawn."},
     "gift": 30, "fit": {"name": "a birthing room", "cost": 300, "days": 2, "effect": {"death_cost": 0.95}, "says": "Somebody on the lane knows how to stop bleeding. A fall in the city costs you less."},
     "lines": {"wait": "Babies won't wait for you to decide, you know.", "home": "Sit down before you fall down. When did you last eat?",
               "unmet": "Hammering before sunrise again. I've had two mothers in tears.", "met": "Listen to that. A sleeping street. I could cry."}},
    {"id": "lise", "name": "Lise Amberly", "trade": "teacher", "job": "scholar", "seed": 64, "look": "books",
     "at": {"district": "inkward", "x": 26, "z": 26, "says": "in Inkward, on the academy side"}, "need": "homes:2",
     "wish": {"kind": "near", "of": "betka", "says": "Wants to live beside the baker. Children learn better with something in their stomachs."},
     "gift": 30, "fit": {"name": "a schoolroom", "cost": 400, "days": 3, "effect": {"lore": 1}, "says": "The lane's children copy old pages for practice. The archive gains one it had lost."},
     "lines": {"wait": "I have nine slates and nowhere to hang them.", "home": "Four of them can write their names now. One can write mine.",
               "unmet": "They fall asleep by midmorning. I don't think it's my teaching.", "met": "Bread first and letters after. It works every time."}},
]

BLOCKS = [{"id": "tallow_lane", "name": "Tallow Lane", "district": "warrenrow", "at": [-216, -225], "yaw": 150, "size": [46, 34],
           "rootHp": 120, "rule": "", "heart": "", "look": "well", "plots": PLOTS, "people": PEOPLE,
           "says": {"dead": "Black root holds this ground. Cut it down or burn it.",
                    "clear": "The root dies and the ground lets go. Somebody could live here again.",
                    "promise": "{who} is coming home. The Restoration will raise the house at dawn.",
                    "home": "The dawn found somebody to rebuild for. {who} is home on {block}.",
                    "swap": "They carry their things across before you've finished asking.",
                    "found": "{who} is on the way back to {block}. Give them a plot.",
                    "fit": "{who} has {fit} now. {says}",
                    "full": "{block} is full. Six lit windows, on ground the city had given up on.",
                    "guard": "The root stirs. Something gets up out of the ground.",
                    "waiting": "Waiting by the well.",
                    "mended": "No root is left on {block}. The King's Restoration came this far last night, for the first time in a year."},
           "changes": {"2": "The lamps on Tallow Lane are lit again.", "3": "The well on Tallow Lane runs clear.",
                       "4": "Washing hangs across Tallow Lane, and there is a stall by the well.", "6": "Every door on Tallow Lane has somebody behind it."}}]


def beat(who, *lines, a="", b="", end=""):
    """One talk: paragraphs, then two answers that lead to the same last line."""
    n = [{"id": f"n{i}", "who": who, "line": l} for i, l in enumerate(lines)]
    for i in range(len(n) - 1): n[i]["next"] = f"n{i+1}"
    n[-1]["options"] = [{"text": a, "goto": "z"}, {"text": b, "goto": "z"}]
    n.append({"id": "z", "who": who, "line": end})
    return n


W = {p["id"]: f'{p["name"]}, {p["trade"]}' for p in PEOPLE}
TALKS = {
    "wb_dov_lost": beat(W["dov"],
        "Stop there. This is Tallow Lane, what's left of it. Black root came up through the floors one night and I got people out. I've stood here since, so nobody wanders in.",
        "You'll be thinking the King's Restoration should have mended it. So did I. I sat up for eleven dawns. It mends what's broken. It won't touch what's corrupted, and it won't raise a house nobody is coming home to.",
        "Break the root on a plot and that ground is clean. Find the person and tell me who lives where. The dawn will do the rest. Betka the baker went to the Lumen Ring. The others scattered further.",
        a="I'll break the roots and find them.", b="You stayed here alone the whole time?",
        end="It's my lane. I'd like a door on it again, one day. Near the mouth, so I can hear who comes in."),
    "wb_dov_home": beat(W["dov"],
        "I woke up under a roof. I lay there an hour listening to it not leak.",
        "Go easy on the others when you choose their plots. They'll tell you any house is fine. They all have one thing they want, and they're all too tired to say it twice.",
        a="I'll listen for it.", b="And your one thing?",
        end="A door near the mouth. But a door is a door. I won't make a speech about it."),
    "wb_dov_met": beat(W["dov"],
        "I heard a cutpurse change his mind last night. He got as far as my window. Then he remembered somewhere else to be.",
        "Here. The old watch paid me a bonus once and I never spent it. I was saving it for a good reason.",
        a="Keep the lane safe, Dov.", b="You've earned it more than I have.",
        end="Go on. Somebody on this lane has to sleep, and it isn't going to be me."),
    "wb_dov_full": beat(W["dov"],
        "Six doors. I walked it twice last night to be sure. Six lamps in six windows, and somebody snoring behind the third one.",
        "People in Warrenrow have started coming down here to look. They think the Restoration changed its mind about us. I tell them it was waiting for a reason, and somebody went out and found six.",
        "There are other dead blocks in this city. I don't know who is standing at the mouth of them.",
        a="Then I'll go and see.", b="Tonight I just want to sit by the well.",
        end="Either way, you've a seat on this lane. Betka has already put your name on a loaf."),
    "wb_betka_lost": beat(W["betka"],
        "Two marks a loaf, and I know it's bad. It's somebody else's oven and somebody else's flour. I had my own on Tallow Lane. Did Dov send you? Is that old fool still standing there?",
        "I left the dough rising the night the root came up. I think about it more than I think about the house.",
        a="Your lane can come back. Come home.", b="Dov is still there. He's waiting for you.",
        end="Then I'm done selling this. Give me any plot. If there's one by the well I won't say no, dough drinks more than people do."),
    "wb_betka_home": beat(W["betka"],
        "I went to bed next to a hole in the ground and I woke up in a kitchen. My kitchen. There's a dent in the table where my sister dropped the kettle. How does it know about the dent?",
        "The first batch is for the lane. Dov had four. Don't tell him I counted.",
        a="It smells like a home.", b="The Restoration remembers what people do.",
        end="Then it had better remember my good pan. A proper oven would let me feed the whole street, if you ever have marks to spare."),
    "wb_betka_met": beat(W["betka"],
        "Do you know what it is to have the well right there? I used to have shoulders like a dockhand from the carrying. I'm going to lose my shoulders and I'm delighted.",
        "I put a little aside from the morning's sales. It's yours. Take it before I spend it on currants.",
        a="Thank you, Betka.", b="Spend it on currants.",
        end="I bought the currants too. Come by tomorrow, early."),
    "wb_janek_no": beat(W["janek"],
        "Tallow Lane? I cleared out with one hammer and a wet shirt. I haul crates for the cranes now and I hate every crate.",
        "I'm not going back to sit in the dark with Dov. A street needs bread before it needs barrels. Tell me Betka is baking there again and I'll carry my own tools down.",
        a="I'll bring her home first.", b="Barrels first would be faster.",
        end="You've never tried to work beside an empty street. Bread first."),
    "wb_janek_lost": beat(W["janek"],
        "A crane man came past with a loaf under his arm. I knew that crust from across the yard. She's back, isn't she?",
        "I told the foreman what I thought of his crates. So I'll be needing that plot now.",
        a="Come home, Janek.", b="What did you tell the foreman?",
        end="Something I can't take back. Put me near the mouth if you can. A cart won't turn halfway down that lane."),
    "wb_janek_home": beat(W["janek"],
        "Same crooked doorframe. I hung it crooked myself, nineteen years ago, and I swore I'd fix it. The dawn put it back crooked.",
        "I'm leaving it. You can tell a man lives here.",
        a="It suits the place.", b="I could straighten it for you.",
        end="Touch it and I'll put you in a barrel. If you want to spend marks, I could use a real yard."),
    "wb_janek_met": beat(W["janek"],
        "Loaded a cart this morning in the time it takes to swear at one. Straight out the door and off down the street.",
        "First week's profit. Half of it's yours, since half of the walking used to be mine.",
        a="Fair is fair.", b="Put it back into the yard.",
        end="Already did, with my half. Go on, take it."),
    "wb_perrin_lost": beat(W["perrin"],
        "If it's about the smell, I've already moved twice this month. Dustveil has a nose on it for a place that sells fish heads.",
        "On Tallow Lane nobody minded. Well, Betka minded. But she minded kindly. That whole lane was named for what I do, did you know that?",
        a="The lane is waking up. Come and light it.", b="Do you want to go back?",
        end="I do. Just put a house or two between me and the bread. For her sake."),
    "wb_perrin_home": beat(W["perrin"],
        "The vats were full. Clean tallow, still soft. It gave me back a day's work I'd forgotten I'd done.",
        "I've put a candle in my window. It's an old custom here. One for each of us who isn't home yet.",
        a="How many are you still burning?", b="That's a lot of candles.",
        end="Fewer than last week. That's the only number I care about."),
    "wb_perrin_met": beat(W["perrin"],
        "Betka brought me a loaf this morning. She sniffed it first, in front of me. Then she smiled.",
        "I've been short of friends and long on candles for a good while. Take this. I'd only spend it on wick.",
        a="I'm glad you came home.", b="She really sniffed it?",
        end="Twice. It was the best morning I've had in a year."),
    "wb_wilma_lost": beat(W["wilma"],
        "You're favouring one side. Old hurt or new one? Never mind, I'll look at it later. You came about Tallow Lane. Everyone with that face comes about somewhere they lost.",
        "I delivered half of that lane. I've been catching babies in Parkside for people who ask what my rates are. Nobody on the lane ever asked my rates.",
        a="They'll need you there again.", b="What did they give you instead?",
        end="Soup, mostly. I'll come. Keep me off the cooper's wall, that's all. He hammers at dawn and new mothers throw things."),
    "wb_wilma_home": beat(W["wilma"],
        "My herbs came back dried and tied. I tie them left over right. The dawn ties left over right.",
        "It frightens me a little, that something knows my hands that well. Then I think it only knows because somebody came and fetched me.",
        a="It needed you here to do it.", b="Does it frighten you enough to leave?",
        end="Leave? I've two women due before the month is out. Sit down. Let me see that side."),
    "wb_wilma_met": beat(W["wilma"],
        "A girl was born last night, a little before the bell. She slept through till morning and so did her mother. Do you know how rare that is?",
        "They wanted to pay me and I said pay the one who picked the plot. So here.",
        a="What did they name her?", b="Give it back to the mother.",
        end="They named her Dawn. I told them it was a bit obvious. They were very tired."),
    "wb_lise_no": beat(W["lise"],
        "I taught letters on Tallow Lane, in my own front room. Nine children. I know where seven of them sleep now.",
        "I won't ask them to walk down a dark street to a single lit window. Bring two households home first. Then there's a lane, and I can tell their parents so.",
        a="Two households. I'll be back.", b="And the other two children?",
        end="I'm still asking. I ask everybody. Now I've asked you."),
    "wb_lise_lost": beat(W["lise"],
        "There are lamps on Tallow Lane. A boy told me so. He spelled it on his slate to prove he'd seen it, and he got every letter right.",
        "I've packed the slates. I had them packed before you turned the corner, if I'm honest.",
        a="Then come home, Lise.", b="How did he spell Tallow?",
        end="Two Ls. I nearly wept. If I can be next door to Betka, do it. They listen better when they've eaten."),
    "wb_lise_home": beat(W["lise"],
        "Eight came this morning. Eight. One of the two I couldn't find was sleeping in a cooper's cart in the Veinworks. He heard there was a school.",
        "The last slate is hanging by the door. I'm leaving it up.",
        a="She'll see it.", b="Who does it belong to?",
        end="Her name is Oda. She can't spell it yet. I'd like to be there when she can."),
    "wb_lise_met": beat(W["lise"],
        "Betka passes rolls through the window at midmorning. We've stopped calling it a break. It's arithmetic. How many rolls and how many children, and who had two.",
        "The parents took up a collection. I don't need it, I have a school. It should go to whoever made the lane possible.",
        a="Thank you, Lise.", b="Buy more slates with it.",
        end="I did think of that. There's enough for both."),
}


more.KILN["says"] = {k: v.replace(" on {block}", " in {block}") for k, v in more.KILN["says"].items()}   # a court is lived in
far.VELLUM["says"] = {k: v.replace(" on {block}", " in {block}") for k, v in far.VELLUM["says"].items()}
far.HAMMER["says"] = {k: v.replace(" on {block}", " in {block}") for k, v in far.HAMMER["says"].items()}
heart.CLOSE["says"] = {k: v.replace(" on {block}", " in {block}") for k, v in heart.CLOSE["says"].items()}
BLOCKS += more.BLOCKS + far.BLOCKS + heart.BLOCKS
DISTRICTS = more.DISTRICTS + far.DISTRICTS + heart.DISTRICTS
WHO = {p["id"]: f'{p["name"]}, {p["trade"]}' for b in BLOCKS for p in b["people"]}
for tid, (lines, a, b, end) in {**more.T, **far.T, **heart.T}.items(): TALKS["wb_" + tid] = beat(WHO[tid.split("_")[0]], *lines, a=a, b=b, end=end)

for who, (line, a, b, end) in WORD.items(): TALKS[f"wb_{who}_word"] = beat(WHO[who], line, a=a, b=b, end=end)
for b in BLOCKS:   # word of the street: who has come by themselves waits by the lantern at its mouth
    b["says"].update(word="Word of {block} got round in the night. By the lantern at its mouth: {who}.", here="Waiting by the lantern at the mouth of the street.",
                     page_word="Word of the street gets round at night. Some will come to the lantern at its mouth by themselves. Or go out and find them today.")


def quest(b, start, steps, title):
    """One quest a block, data/quests/q_<block>.json: the same four steps as q_tallow_lane (hand written), plus the block's own."""
    f = f"works.block.{b['id']}.first."
    goals = {"cut": f"Break a root on one of the dead houses in {b['name']}, with a blade or with fire.", "find": f"Find somebody who used to live {'in' if b['name'].endswith(('Court', 'Yard', 'Close')) else 'on'} {b['name']}, or sleep on it and see who comes to the lantern at its mouth.",
             "night": f"Break a root in {b['name']} after dark, when they come up out of the ground.", "pair": f"Break two twin roots on {b['name']}, one soon after the other.",
             "crew": f"Give all five plots in {b['name']} to the crew.", "lit": f"Break a root at the mouth of {b['name']}, where the light still reaches.", "deed": "Pay the lender for the ground, at the stake.", "stand": f"Cut a root in {b['name']}, and stand over it until it dies.",
             "signed": f"Give somebody in {b['name']} exactly what they asked for, and see the house stand after the next dawn." if b["name"].endswith(("Court", "Yard", "Close")) else f"Give somebody on {b['name']} exactly what they asked for, and see the house stand after the next dawn.",
             "yard": "See the whole yard stand after the next dawn.",
             "give": "Give them the cleared plot, at the stake in front of it.", "home": "See the house stand after the next dawn.",
             "heart": "Kill the root behind the kiln, so the others stop healing.", "mended": f"Clear every root off {b['name']}, and hold the ground until dawn.",
             "full": f"Give away every plot in {b['name']}, and see the houses stand."}
    done = {"cut": f + "clear", "night": f + "clear", "pair": f + "clear", "lit": f + "clear", "deed": f + "deed", "stand": f + "clear", "signed": f + "home", "crew": f + "crew", "yard": f + "together", "find": f + "found", "give": f + "promise|" + f + "home", "home": f + "home", "heart": f + "heart", "mended": f"works.block.{b['id']}.mended", "full": f"works.block.{b['id']}.full"}
    return {"id": "q_" + b["id"], "draft": True, "kind": "district", "title": title, "acts": list("12345"), "where": b["id"], "heard": [], "start": [f"{f}clear|{f}found|" + start], "talk": [],
            "steps": [{"id": s, "goal": goals[s], "done": [done[s]]} for s in steps], "done_sets": [f"quest.{b['id']}.done"], "reward": {"xp": "S"}, "bot": {"main": "do", "evil": "skip"}}


QUESTS = [  # each leads on from the last: Tallow Lane's third home, then Hemp Walk's or Tallow Lane's last, then the kiln
    quest(more.HEMP, "works.block.tallow_lane.grown.3", ["cut", "find", "give", "home", "mended"], "Ground that creeps"),
    quest(more.KILN, "works.block.tallow_lane.full|works.block.hemp_walk.grown.3", ["heart", "find", "give", "home", "mended"], "The root behind the kiln"),
    quest(more.ELBOW, "works.block.kiln_court.grown.2", ["cut", "find", "give", "home", "full"], "Six into five"),
    quest(far.VELLUM, "works.district.dustveil.1|works.district.warrenrow.2", ["night", "find", "give", "home", "mended"], "What comes up after dark"),
    quest(far.ORCHARD, "works.block.vellum_court.grown.2|works.district.dustveil.2", ["pair", "find", "give", "home", "mended"], "Both sides of the lane"),
    quest(far.HAMMER, "works.block.vellum_court.grown.3|works.block.orchard_end.grown.3", ["cut", "find", "crew", "yard"], "All of us or none"),
    quest(heart.WICK, "works.block.tallow_lane.grown.2", ["lit", "find", "give", "home", "full"], "One window at a time"),
    quest(heart.LEDGER, "works.block.wick_lane.grown.3|works.block.kiln_court.grown.3", ["cut", "find", "signed", "full"], "Until everybody is satisfied"),
    quest(heart.LIVERY, "works.block.ledger_row.grown.2|works.block.vellum_court.grown.3", ["cut", "find", "deed", "give", "home", "full"], "The gentleman with the tags"),
    quest(heart.CLOSE, "works.block.livery_row.grown.2|works.block.hammer_yard.full", ["stand", "find", "give", "home", "mended"], "Twenty breaths"),
]


def main():
    doc = {"about": "Corrupted city blocks the player clears and refills (tools/gen_district_blocks.py; Systems/CityWorksBlocks.cs). [DRAFT - Claude]", "draft": True, "districts": DISTRICTS, "blocks": BLOCKS}
    with open(os.path.join(ROOT, "data/economy/district_blocks.json"), "w", encoding="utf-8") as f:
        json.dump(doc, f, ensure_ascii=False, indent=1); f.write("\n")
    for tid, nodes in TALKS.items():
        d = {"id": tid, "draft": True, "start": "n0", "nodes": nodes}
        with open(os.path.join(ROOT, f"data/dialogue/{tid}.json"), "w", encoding="utf-8") as f:
            f.write(json.dumps(d, ensure_ascii=False, indent=2) + "\n")
    for q in QUESTS:
        with open(os.path.join(ROOT, f"data/quests/{q['id']}.json"), "w", encoding="utf-8") as f:
            f.write("{\n  // [DRAFT - Claude] 12/30, written by tools/gen_district_blocks.py. Edit the tool.\n" + json.dumps(q, ensure_ascii=False, indent=2)[2:] + "\n")
    print(f"{len(BLOCKS)} blocks, {len(QUESTS)} quests, {len(TALKS)} talks")


if __name__ == "__main__":
    main()
