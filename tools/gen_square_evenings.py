"""[DRAFT - Claude] 12/31. Before supper people sit down on the benches of the small squares: somebody from a lane house beside
somebody the player brought home to a rebuilt block. Sit with them once and the two become friends. Writes
data/world/square_evenings.json and the talks data/dialogue/sit_*.json. All words are drafts."""
import json, os
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
L = json.load(open(os.path.join(ROOT, "data/world/lane_homes.json"), encoding="utf-8"))
B = json.load(open(os.path.join(ROOT, "data/economy/district_blocks.json"), encoding="utf-8"))["blocks"]
S = json.load(open(os.path.join(ROOT, "data/world/side_streets.json"), encoding="utf-8"))
LANE = {h["id"]: h for h in L["homes"]}
BLOCK = {p["id"]: (b, p) for b in B for p in b["people"]}

# lane person, block person: what they say (a = the lane person, b = the block person), the player's two answers, what follows, later lines, the visit
PAIRS = {
 ("mabet", "minna"): dict(talk=[("a", "You're the one who's opened up on Hemp Walk. I do seams. Two streets off from you, twenty-six years."), ("b", "I know. Half the coats that come to me have your hem in them. I can't get it out without a knife."), ("a", "You're not meant to get it out.")],
   ask=("You two should share a table.", "b", "I've got more cuffs than I have evenings. Bring your thimble. We'll see who's finished first."), no=("I'll leave you to it.", "a", "She'll want my thread next."),
   later=[("b", "She pulled out my whole left sleeve last night. She was right, too."), ("a", "I've told her about the buttons at the river gate. I've never told anyone that.")], visit=("b", "Mind the pins. There's one of us in every chair.")),
 ("hask", "ines"): dict(talk=[("a", "Four strands, that belt of yours. Who taught you four strands?"), ("b", "My mother. Who taught you to stare at people's middles?"), ("a", "Rope did. You lay it left-handed. I thought there was nobody left who laid it left-handed.")],
   ask=("Show each other how it's done.", "a", "My leg won't walk a rope, but my hands will sit and argue about it all night. Come by."), no=("It holds. That's enough.", "b", "Spoken like somebody who's never hung off one."),
   later=[("a", "She's got me doing the left-hand lay. I've sworn at it in front of my sister."), ("b", "He keeps the tail ends of everything. There's a whole wall of tail ends in there.")], visit=("a", "Hold that end. No, tighter. Good. Now don't sneeze.")),
 ("ruda", "aldo"): dict(talk=[("b", "Is it true you make them so thin you can see your hand through the side?"), ("a", "Is it true you make them so thick you can stand on them?"), ("b", "I had a cart go over one once. It kept its lid on.")],
   ask=("Make one between you.", "a", "Thick at the foot and thin at the lip. Oh, that would be a horrible thing to fire. I want to try it."), no=("People need both kinds.", "b", "They need mine first."),
   later=[("b", "We've had nine crack. The tenth rang like a bell and then it cracked."), ("a", "Aldo's kiln is hotter than mine. I haven't said so out loud, and you won't either.")], visit=("a", "Don't touch the one on the sill. It's thinking about it.")),
 ("fenn", "yusa"): dict(talk=[("a", "Smell this and tell me what it's for."), ("b", "It's for a bad stomach."), ("a", "It's for beans! It's been for beans all my life. Give it back.")],
   ask=("Maybe it's for both.", "b", "If you'd put it in the tea and not on the beans, half this row would sleep through. I'll show you. Bring the sack."), no=("I'd eat the beans.", "a", "You see? There's a person with sense."),
   later=[("a", "I sell a twist of it for the stomach now. Same sack. It costs more, because it's medicine."), ("b", "Fenn sent me home with a pepper I don't have a name for. I've been sneezing in Latin.")], visit=("b", "Drink it while it's hot, and don't ask what the green is.")),
 ("tibb", "florian"): dict(talk=[("b", "There's a swarm that won't stay in my hives. Every noon they go over the wall and sit on some old man's sill."), ("a", "Grey ones? A bit slow on the turn?"), ("b", "You know them?"), ("a", "I gave them away in spring. I told them to go. They don't listen.")],
   ask=("Then come and see them.", "b", "Come at noon and sit by the boxes. If they've got you there they might stay home."), no=("Bees do as they like.", "a", "They do. I always liked that about them."),
   later=[("a", "I go up at noon now. We don't do anything. We sit, and they land on us."), ("b", "He hums to them. I tried it when he'd gone home. They didn't care for mine.")], visit=("a", "Mind the cat's chair. She's allowed for you to be here, but she hasn't agreed to it.")),
 ("emmet", "ottoline"): dict(talk=[("b", "You're cutting your beans back too early."), ("a", "I'm cutting them back because they've covered the window."), ("b", "Then move the window."), ("a", "Is she always like this?")],
   ask=("Give her a row and see.", "a", "One row. The one by the drain. If it does better than mine I'll never hear the end of it, will I."), no=("They look fine to me.", "b", "They look fine from there."),
   later=[("a", "Her row's up to my shoulder. I water mine twice a day now, and I do it when nobody's looking."), ("b", "He talks to them. I heard him apologise to a bean.")], visit=("b", "We're having beans. We're having them until autumn.")),
 ("sefa", "isolde"): dict(talk=[("a", "Your paper takes the glue badly."), ("b", "Your glue takes the paper badly."), ("a", "I've a hundred and forty leaves of it at home, and they all want to curl up and die."), ("b", "Which way do they curl?")],
   ask=("Take her a sheet to look at.", "b", "If it's toward the thread I've dried it wrong and I'll owe you a hundred and forty. Put the lamp on. I'll come after supper."), no=("Try a heavier press.", "a", "I've got a chair on it. Then I need the chair for the door."),
   later=[("b", "It was the drying. I've never been so pleased to be wrong, she'd have been unbearable."), ("a", "She knocks twice and then once. So I know it's her, and I don't get up with the scissors.")], visit=("a", "Sit anywhere there isn't a page. So, there.")),
 ("tolly", "anselm"): dict(talk=[("b", "Somebody plays at night. Low, about the third bell. I lose count of the stars every time it stops."), ("a", "I stop when I see your lamp go out. I thought I was keeping you up."), ("b", "I put the lamp out so I can see. I'm still there.")],
   ask=("So you've been company for years.", "a", "Years! Well then. I'll play it through to the end tonight. There is an end. Nobody's ever heard it."), no=("It carries a long way at night.", "b", "Everything does. That's what night's for."),
   later=[("b", "It has an end. It's in the wrong key, and I asked him to play it again."), ("a", "He showed me a star that isn't on the maps. He's named it after a tune, and it's one of mine.")], visit=("b", "Shh. This is the part he gets wrong.")),
 ("korrin", "greta"): dict(talk=[("b", "Dray. You were on the lower galleries the year the props went."), ("a", "I was the one shouting."), ("b", "I was the one who told them it was nothing and to get back to it. I've wanted to say that to you for eleven years.")],
   ask=("Say it, then. He's right here.", "b", "It was my shift, and I was wrong, and you got nine people out. There. That's all of it."), no=("That was a long time ago.", "a", "It's every morning, if you ask my ears."),
   later=[("a", "She came round. We didn't talk about it. She mended my step."), ("b", "He gave me a stone from that gallery. It's on my shelf, where I have to look at it.")], visit=("a", "You'll have to shout, both of you. Shout at once if you like. It's livelier.")),
 ("juna", "casimir"): dict(talk=[("a", "You cut the crystal for the new lamps. It throws light on the ceiling. Nobody works on a ceiling."), ("b", "It's a beautiful cut."), ("a", "It's a beautiful ceiling, now that we can see it.")],
   ask=("Cut one for the floor.", "b", "For the floor. Upside down, then. That's an awful idea, and I've already thought how. Have you got one I can spoil?"), no=("I'd like a lit ceiling.", "b", "Thank you. One person in this city."),
   later=[("a", "First gallery's got them. Somebody found a boot they lost four winters ago."), ("b", "She's sent back seven. The eighth she kept, and she didn't say anything. I nearly wept.")], visit=("b", "She fits them by feel. Watch. Her eyes are shut.")),
 ("amry", "osbert"): dict(talk=[("b", "I write to that office twelve times a month. I always get the same hand back. Very small, leans to the left."), ("a", "That's me."), ("b", "You're the one who puts 'with regret' when they've only told you to put 'no'."), ("a", "They haven't noticed. Please don't tell them.")],
   ask=("Tell him which words work.", "a", "Don't write 'request'. They've a box for requests. Write 'as agreed'. Nobody remembers what they agreed to."), no=("Your secret's safe.", "a", "It's the only one I've got."),
   later=[("b", "Nine granted this month. Nine! I wrote 'as agreed' on every one."), ("a", "I leave the lamp on late, and he comes and reads me the good ones. I'd never heard a good one before.")], visit=("b", "Listen to this one. It's about a goat. It's the finest thing I've ever put my name near.")),
 ("lorne", "thea"): dict(talk=[("a", "Stop there. Lift your foot. No, the other one. How far do you go in those?"), ("b", "Civic Heart to the Ring and back, nine times on a slow day."), ("a", "On that heel? You're walking on the nail, girl. You're walking on the nail!")],
   ask=("Get them mended. I'll wait with you.", "a", "Sit. I've my small hammer. I've always got my small hammer. It'll take as long as it takes and you'll keep quiet."), no=("She seems fast enough.", "b", "Fastest in the quarter. I just don't like stairs."),
   later=[("b", "I did eleven runs yesterday. I went round again because I could."), ("a", "She pays me in gossip. I knew about the bridge before the bridge did.")], visit=("a", "Feet off the rung. I've only just done the rung.")),
 ("ilse", "clemence"): dict(talk=[("a", "Which house?"), ("b", "The one with the blue stair. And you?"), ("a", "The one across from it. We've stood on opposite steps holding umbrellas over other people for six years."), ("b", "You had the yellow gloves!")],
   ask=("Six years, and you never spoke?", "a", "You don't, on the steps. My evening's Thursday. Come at six, when I stop being invisible."), no=("They must have been good gloves.", "a", "They weren't mine."),
   later=[("b", "We've agreed a signal, with the umbrellas. It means 'I'm bored'. We've worn it out already."), ("a", "She poured my tea. I didn't know where to put my hands.")], visit=("b", "Nobody gets up. That's the rule in here. If you want the pot, you reach for it.")),
 ("crale", "rupert"): dict(talk=[("b", "I clean the long windows on the hill. There's one with a bubble in it, low down on the left."), ("a", "The third one. My second year. I've waited nineteen years for somebody to see that."), ("b", "I tell the children it's a fish.")],
   ask=("I'd like to see the fish.", "a", "A fish! I thought it was the worst thing I ever did. Come by the shop, I've a boxful of fish."), no=("Would you ever replace it?", "b", "Don't you dare touch it."),
   later=[("a", "I made a pane with four in it. On purpose. It took me all week to get them bad enough."), ("b", "I took one up to the nursery. Nobody's asked where it came from. There's been a good deal of looking.")], visit=("b", "Hold it up to the lamp. There. That one's a whale.")),
 ("maren", "walter"): dict(talk=[("b", "I had the gate the night your husband went out. He told me to leave it on the latch, he'd not be long."), ("a", "He said that to me about the soup."), ("b", "I left it on the latch till morning. They wrote me up for it. I'd do it again.")],
   ask=("Have you told anyone else that?", "a", "No. Nobody told me either. Come and have a cup of something. You can hang your coat next to his."), no=("I'm sorry. Both of you.", "b", "He was a good one to open a gate for."),
   later=[("a", "Walter comes by. We talk about the soup, mostly. It was a terrible soup."), ("b", "There's two coats on that hook now. I noticed it on my way out, and I had to stop a minute.")], visit=("a", "To the latch. Go on, drink up, it's what we say here.")),
 ("dask", "ada"): dict(talk=[("a", "The new breastplates pinch under the arm."), ("b", "They're meant to be stood in."), ("a", "I've unbent four men out of them this week."), ("b", "Were they running?"), ("a", "They were sitting down.")],
   ask=("Then change the pattern together.", "b", "Bring me one of the bent ones. If I've to be told, I'd sooner be told by somebody with a hammer."), no=("Polish hides a lot.", "a", "It doesn't hide the noise they make."),
   later=[("b", "We moved the strap a thumb's width. A thumb! I've been at this thirty years."), ("a", "Ada lets me sign the inside. Nobody sees it. I know it's there.")], visit=("a", "She's brought work with her. She calls it visiting.")),
 ("sib", "cosima"): dict(talk=[("a", "I sweep up after your shows. There's always an eye."), ("b", "An eye?"), ("a", "Glass. Blue, mostly. I've a jar of them at home. I turned it to the wall, because of the looking."), ("b", "I've had eleven kings go on squinting since spring!")],
   ask=("Bring her the jar.", "a", "I'll carry it with the lid on. You can have them all, so long as I get to see who they go to."), no=("Eleven kings is a lot of kings.", "b", "They don't last. It's the ears."),
   later=[("b", "Every one of them can see again. The old queen's got one blue and one green, and she's better for it."), ("a", "There's a sweeper in the new show. She's got my broom. She hits a king with it.")], visit=("b", "Hold him still, Sib. He blinks when he sees the needle.")),
 ("jonty", "philippa"): dict(talk=[("a", "You rang four late, the winter of the big snow."), ("b", "I rang it when I heard you land on the bell house roof. Every night for nine years, one thump. That night there wasn't any thump."), ("a", "I was in a gutter with my knee the wrong way round."), ("b", "I know that now. I waited as long as I dared.")],
   ask=("You held the bell for him?", "a", "The whole Ring was late to work that day. I heard it from the gutter, and I thought, well, somebody's counting."), no=("It was a bad winter.", "b", "It was a very quiet one, after."),
   later=[("a", "She lets me pull the rope at four. It's all in the shoulders. No landing whatever."), ("b", "He thumps on my floor with his stick when he comes in. Just the once.")], visit=("a", "One more cup, and then she's up those stairs. Two hundred and six. I've sent people up them for less.")),
}
SAYS = {"sit": "Sit with {0} and {1}", "friends": "{0} and {1} are friends now. {1}'s work will come along faster.", "coming": "They're still on their way to the bench."}


def talk(tid, a, b, p):
    who = {"a": a, "b": b}; n = len(p["talk"]); nodes = [{"id": f"n{i}", "who": who[w], "line": t, **({"next": f"n{i+1}"} if i + 1 < n else {})} for i, (w, t) in enumerate(p["talk"])]
    nodes[-1]["options"] = [{"text": p["ask"][0], "goto": "y", "set": [f"lanes.friends.{tid[4:]}"]}, {"text": p["no"][0], "goto": "z"}]
    nodes += [{"id": "y", "who": who[p["ask"][1]], "line": p["ask"][2]}, {"id": "z", "who": who[p["no"][1]], "line": p["no"][2]}]
    with open(os.path.join(ROOT, "data/dialogue", tid + ".json"), "w", encoding="utf-8") as f: json.dump({"id": tid, "draft": True, "start": "n0", "nodes": nodes}, f, indent=1, ensure_ascii=False); f.write("\n")


def main():
    out = []; used = {}
    for i, ((a, b), p) in enumerate(PAIRS.items()):
        block, who = BLOCK[b]; h = S["houses"][LANE[a]["house"]]; assert h["district"] == block["district"], (a, b)
        near = sorted((q for q in S["squares"] if q["district"] == h["district"]), key=lambda q: (q["x"] - h["x"]) ** 2 + (q["z"] - h["z"]) ** 2)
        sq = near[0]["id"]; bench = used.get(sq, 0); used[sq] = bench + 1
        talk(f"sit_{a}_{b}", LANE[a]["name"], who["name"], p)
        out.append({"id": f"{a}_{b}", "lane": a, "block": block["id"], "who": b, "square": sq, "bench": bench * 2 % 4, "turn": i % 2,
                    "later": [[a if w == "a" else b, t] for w, t in p["later"]], "visit": [a if p["visit"][0] == "a" else b, p["visit"][1]]})
    with open(os.path.join(ROOT, "data/world/square_evenings.json"), "w", encoding="utf-8") as f:
        json.dump({"status": "DRAFT - Claude 12/31, written by tools/gen_square_evenings.py", "pairs": out, "says": SAYS}, f, indent=1, ensure_ascii=False); f.write("\n")
    print(len(out), "pairs on", len(used), "squares:", {k: v for k, v in used.items()})


if __name__ == "__main__": main()
