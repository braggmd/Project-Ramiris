# In-game help and codex entries (coordinator relay 23:25Z, 12/02/2026): the optional Help screen (System > Help) and the codex pages for
# powers, wards, the Compass (Heart-neutral guidance), companions, homes and the economy, so the slice's journal and codex are full.
# Rules: the world teaches (no key names, arrows or glows: Oriid 15:20), the hidden virtue and Heart meters are never shown or named as scores,
# no ending is named, crystal shrine, no blood, UK spelling, powers are rare, Luna owns final wording. Numbers are tokens ({meal}) filled from
# data/economy/prices.json, so a balance change never touches this text.
# Writes text/help.json and text/codex_help.json (the same format as lore/lore_texts.json, kept in text/ so the import sets pick it up), then story/Help_and_codex_v1_OPTION.md.
import json, os, re, shutil
from lib import BAD
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); MIRROR = "/mnt/project-files/v9-plan"
VIOL = []
def check(*texts):
    for t in texts:
        if any(b.search(t) for b in BAD) or re.search(r"\b(blood|lamp[- ]?bearer|lamp shrine|favor|color|button|press)\b", t, re.I): VIOL.append(t)
def load(p):
    t = open(p).read(); return json.loads(re.sub(r'^\s*//.*$', '', t, flags=re.M))

# ---------------------------------------------------------------- help topics (System > Help). Each page is a heading and short lines.
HELP = []
POW = ["pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight"]
ANY_POWER = "|".join("power." + p for p in POW)
COMPS = ["saiya", "rhen", "kaelin", "lirael"]
def topic(id, title, summary, pages, need=None):
    for h, lines in pages:
        for l in lines: assert len(l) <= 160, (id, len(l), l)
    check(title, summary, *[h for h, _ in pages], *[l for _, ls in pages for l in ls])
    HELP.append({"id": id, "title": title, "summary": summary, "pages": [{"heading": h, "text": ls} for h, ls in pages]})
    if need: HELP[-1]["need"] = list(need)   # 12/04: shown in the Guide once every check holds (QuestCheck.Holds)

topic("h_moving", "Moving and climbing", "How you get about. The world teaches the rest.", [
 ("On foot", ["Walk, sprint, jump and crouch. Sprinting costs a little energy. Falling from a height hurts.",
              "As a child you are small and slow, and you cannot fight. You can hide, crawl and climb low."]),
 ("Climbing", ["Ledges you can reach, you can climb. Roofs are quicker than streets if you are not afraid of them.",
               "A rope or a ladder is always safe. A wall with no holds is not a way up yet."]),
 ("Getting lost", ["Ask people. The Journal's Tracked quest points to the place. There is no minimap, and you can hold the map open at any time."]),
])
topic("h_combat", "Fighting", "The blade, the parry and the dodge.", [
 ("The blade", ["A blade is always with you once you are old enough to carry one. It works on everything, slowly on warded foes."]),
 ("Parry and dodge", ["A parry timed well turns a blow aside, opens the foe and fills a meter. A dodge costs energy and gives you space.",
                      "Fighting a crowd is a mistake. Use doors, stairs and the dark."]),
 ("Finishing", ["When the meter is full a finisher is offered on the foe you are watching. It uses the power you know best, and it breaks any ward."]),
])
topic("h_powers", "Powers", "What a power is, and how it grows.", [
 ("Powers are rare", ["Most people in Lucendra use tools and weapons. A power is learned in a King's labyrinth, and a labyrinth teaches one."]),
 ("Casting", ["Every power has four casts: light and heavy, with one hand or two. Casting spends energy, and energy comes back when you are not casting.",
              "Using a power makes it stronger. The more you use it, the more it answers you."]),
 ("Marks and reactions", ["Each power leaves a mark on a foe: burning, chilled, charged, wet, rattled, weighted or dazzled. Marks react with each other.",
                          "Water and lightning are a good pair. So are fire and wet wood. The world shows you the rest."]),
 ("Forks", ["From the third step a power can take one of two forks. Each fork changes what the power is for. You can see them side by side in the Skills tab."]),
])
topic("h_embodiment", "Embodiment", "Holding a power until it floods the body.", [
 ("What it is", ["Hold a power and it spills past your hands and surges through your whole body, its own colour. It lasts as long as you can pay for it.",
                 "It drains energy while it lasts. Let go before you are empty, or you fall out of it spent."]),
 ("How it grows", ["Embodiment deepens with use. A deeper Embodiment is stronger and costs more energy every second. You choose how far to push."]),
])
topic("h_wards", "Wards", "Why some foes shrug off your first power.", [
 ("What a ward is", ["Some Cult adepts and priests carry a ward of one power. A warded foe takes far less damage. Two powers answer each ward."]),
 ("Reading it", ["A ward shows as the colour of its power on the foe. Hold the right power, hit it, and the ward breaks.",
                 "Your blade wears any ward down slowly. A clean parry or a finisher breaks any ward."]),
 ("Three kinds of foe", ["Street foes carry none. Cult adepts carry one ward that does not change. Priests and the beasts of the labyrinths wear a ward that changes when it breaks.",
                         "A changing ward is always answerable by something you hold. It learns the power you use most."]),
])
topic("h_companions", "Companions", "Who walks with you, and what they remember.", [
 ("Joining", ["A companion joins after you have heard them out and passed their test. One walks with you at a time. A second place opens in Act 4."]),
 ("Trust", ["Trust goes from Wary to Steady, Close and Sworn. They watch what you do, and not only what you say.",
            "A gift on a good day helps. A crime they see does not. Anything they did not see counts for half."]),
 ("The oath", ["When trust is high enough a companion can swear to follow you past the end. After that, their soul can be claimed back if they fall."]),
 ("Banter", ["They talk to each other and to you, but never over a fight. If you want quiet, walk on."]),
])
topic("h_homes", "Homes", "Places that are yours to come back to.", [
 ("The shelter", ["The shelter in Warrenrow is yours from the first night. It cannot be bought and it cannot be lost. You rest and save there, and it grows."]),
 ("Other homes", ["Most decent-sized settlements have a home to buy or be given. Some ask for trust, and some for a favour. A rented room costs {rent} marks a week.",
                  "A home keeps your things in one place and lets people stay."]),
 ("Residents", ["The people who live with you have work, moods and needs. They are listed in the Journal under Notes."]),
])
topic("h_economy", "Marks and trade", "How money moves.", [
 ("The mark", ["The mark is the coin of the city. A meal costs {meal} marks, a bed {lodging}, a ride on the rail {rail}. A crystal recharge costs {recharge}."]),
 ("Earning", ["Work orders reset every day, a few in each district. Pay rises with each act. A power used well on the job earns a bonus.",
              "Foes of the Cult leave salvage. Trophies sell best to people who ask no questions."]),
 ("Selling", ["A shop buys at about a third of what it sells for. A fence pays less and asks nothing. The black market pays most for trophies."]),
 ("Prices move", ["Supply changes prices. A glut makes goods cheap. A cut-off road makes them dear, and rare goods vanish. Standing with a faction lowers the price."]),
 ("Debt", ["A lender will front you marks. The interest is weekly, and it adds up. Gambling at a tavern uses marks, the same ones, with a cap on every table."]),
])
topic("h_choices", "Choices", "How the world remembers. Nothing here tells you what to choose.", [
 ("No score", ["The game does not show a score for what you do. The world keeps the account: households, districts, factions and companions all remember."]),
 ("Two roads", ["Mercy and ruthlessness are both real roads. Each opens some doors and closes others. Neither is a trap, and neither is the way you are meant to go."]),
 ("The Compass", ["The Compass in the Codex is a reading of how the city has seen you. It is not a verdict, and it can change."]),
 ("Companions", ["Each companion has their own idea of a good road. They may like you better for the same act, or worse. It is theirs to decide."]),
])
topic("h_saving", "Saving and dying", "You are never out of the game.", [
 ("Saving", ["Rest at any bunk, crystal shrine or home to save. The game also saves quietly at the edge of a new place."]),
 ("Falling", ["If you fall, you return to the last place you rested with your experience. Falling costs no marks. There is no game over."]),
 ("Outside the city", ["Beyond the walls, the dead turn to white stone. Out there, be quick."]),
])
topic("h_coop", "Playing together", "Two on one screen.", [
 ("Joining", ["A second player can join at any safe moment on the same screen. The screen splits when you wander apart and joins again when you meet."]),
 ("Guests", ["A guest is a guest: they help, they share the world, and the story is the host's. Online play goes through Steam's Remote Play Together."]),
 ("Signals", ["The Signals wheel marks a spot, calls your partner or answers them. Emotes wait until the fight is over."]),
 ("Trading", ["Pick Trade on the wheel and your partner can join from close by. Each of you puts things up. The swap happens only when both are ready."]),
 ("Tandem", ["Land a weave on the same foe as your partner at almost the same moment. The two powers meet."]),
])
# ---- 12/04 pass: every system the build added since 12/02 gets a Help topic (coordinator relay 05:09Z)
topic("h_weather", "Weather", "The sky changes the fight.", [
 ("The sky", ["Weather comes in for a few hours at a time. Each part of the land keeps its own skies, and fronts roll in from the west."]),
 ("Wet and dry", ["Rain soaks everyone out in it. A soaked body takes lightning and frost harder, and fire does less to it.",
                  "Wet things have to dry before they burn. In the heat, dry ground catches fast."]),
 ("Fire and wind", ["Rain puts fires out. Wind carries embers downwind, so a fire on a windy day travels.",
                    "In a storm, lightning strikes open ground and can start a fire. The hotter a fire burns, the paler its flame."]),
 ("Cold", ["Snow keeps ice from melting and makes fuel slow to catch. A blizzard can freeze open water and chill you through. A fire warms you again."]),
 ("Seeing and hearing", ["Fog and snow shorten how far foes can see, and so does the dark. Rain and storms hide your footsteps."]),
])
topic("h_weave", "Weaving a power into the blade", "Steel in one hand, a power in the other.", [
 ("The weave", ["With a weapon in one hand and a power in the other, call the power mid-string. The next swing carries it. A weave costs energy.",
                "A weave on the last swing of a string keeps that swing's weight."]),
 ("Learning them", ["Each power has its own weave. You find out what it does the first time you use it."]),
], need=[ANY_POWER])
topic("h_keepers", "Keepers", "The guardians at the heart of each labyrinth.", [
 ("The dais", ["When a Keeper wakes, the old dais behind it wakes too. Each Keeper fights by a rule of its own."]),
 ("Reading the rule", ["Watch what changes in the room when you act. Put the room right and the Keeper weakens. Leave it wrong and the Keeper feeds on it."]),
 ("Not every Keeper", ["Not every Keeper wants a fight. Some want to be heard to the end."]),
])
topic("h_wardens", "Wardens and their captains", "The beasts that think.", [
 ("Wardens", ["Wardens lead the beasts. Unlike the thralls, they keep their minds. They keep their word, and they never run or give in."]),
 ("When one falls", ["When a Warden falls, the smaller beasts may scatter. The Hulks go wild."]),
 ("Captains", ["Three captains will meet you more than once. Each remembers how you fought: whether you struck first, and whether you showed mercy.",
               "A captain grants one mercy at most. The last duel is to the death."]),
], need=["warden.ysgar.met|warden.hessa.met|warden.korrund.met"])
topic("h_works", "The city's works", "Where a fortune can go.", [
 ("Funding", ["From Act 2 the Council Hall keeps a ledger of the city's works. Give any amount toward a work's next stage.",
              "Once a stage is paid, the builders take a few days. Then it stands, with a plaque."]),
 ("What they do", ["Lit streets are calmer at night. Wells put city fires out faster. A market hall brings city prices down.",
                   "The harbour lifts business income and the roads cut fares. Mending makes a fall cost less. The walls hold longer under siege."]),
 ("Patrons", ["Every mark you give counts toward how wealthy the city thinks you are. Fund every work and the city calls you its patron.",
              "All of it together costs about a hundred thousand marks."]),
])
topic("h_trade", "Trade runs", "Buy in the city, sell beyond the wall.", [
 ("Cargo", ["The yard in the Lumen Ring sells cargo at city prices. Load your cart and take it out past the wall. A bigger cart carries more loads."]),
 ("Selling", ["Each Verge trader buys at their own place's prices. Goods that are short there sell high.",
              "A trader in trouble will not trade. Wait until the fight or the fire has passed."]),
 ("Marks outside the wall", ["There is one coin everywhere, but it buys less the farther you are from the wall."]),
])
topic("h_bounties", "The work board and bounties", "Paid fights, posted at dawn.", [
 ("Boards", ["The Guard post by the Ring lists bounties for every region. A waystone's board lists only its own."]),
 ("Taking one", ["Take a bounty, end the fight, then come back to a board to collect. New ones are posted at dawn."]),
])
topic("h_smith", "The smith and your pack", "There is no crafting. There are smiths.", [
 ("Grades", ["Bring what you gathered and the marks to pay, and a smith raises a weapon or a piece of armour one grade.",
             "The grade belongs to the kind of item, so it stays when you change hands."]),
 ("The pack", ["The pack holds everything your hands don't. Wear armour from it, and keep foe parts there to sell."]),
])
topic("h_map", "The map and travel", "The map fills in as you walk.", [
 ("Filling it in", ["The map is blank where you haven't been. A rumour marks a region before you see it. A cartographer's sheet charts a whole region at once."]),
 ("Getting about", ["The rail runs between the districts for {rail} marks. Out in the regions, wake a waystone with your hand and it will remember you."]),
 ("The quest you follow", ["The map shows the quest you are following. A circle means you only know the region. No mark means ask the people."]),
])
topic("h_wild", "Wild creatures", "Not everything out there is your enemy.", [
 ("Leave them be", ["Most beasts of the wild want to be left alone. Rouse one and it fights with its own tricks."]),
 ("Calm and kill", ["Some creatures can be calmed by the right power. Some should never be hunted, and nobody will pay you for them."]),
])
topic("h_rebirth", "Rebirth", "After an ending.", [
 ("Another life", ["At an ending your soul is gathered. The next life begins on the Festival night."]),
 ("What you keep", ["The soul keeps your skills and the powers your endings gave you, with a little coin. The world starts fresh, and nobody remembers but you."]),
 ("Harder each time", ["Each life the foes grow a little harder, and old fights change shape."]),
], need=["ws.ngplus.run>=1"])
topic("h_assists", "Settings and assists", "Yours to change at any time.", [
 ("Difficulty", ["Difficulty can change between fights. No ending or reward depends on it."]),
 ("Seeing", ["Palettes for players who see some hues differently. Attacks and wards can be outlined, and every power has a shape of its own."]),
 ("Hearing", ["Subtitles come in four sizes, with speaker names. Sound captions say what made a noise and where. The Bellwright's beat can show as a ring."]),
 ("Moving and timing", ["Sprinting and aiming can be toggles, and so can crouching. A timing assist gives puzzles more time. The answer stays the same."]),
])

# what the world already taught: reminders drawn from coaching.json, in the characters' own words (no key names)
coach = load(os.path.join(HERE, "text", "coaching.json"))["lines"]
recall = [{"id": k, "verb": v["verb"], "speaker": v["speaker"], "line": v["line"]} for k, v in (coach.items() if isinstance(coach, dict) else coach)]
check(*[r["line"] for r in recall])

# ---------------------------------------------------------------- codex entries (same format as lore/lore_texts.json)
CX = []
NEED = {**{"cx_pw_" + p: ["power." + p] for p in POW},
        **{"cx_comp_" + c: ["companion." + c + ".recruited|companion." + c + ".met"] for c in COMPS},
        "cx_affinity": [ANY_POWER], "cx_embodiment": [ANY_POWER], "cx_marks": [ANY_POWER], "cx_forks": [ANY_POWER],
        "cx_party": ["|".join("companion." + c + ".recruited" for c in COMPS)], "cx_trust": ["|".join("companion." + c + ".recruited" for c in COMPS)],
        "cx_oath": ["|".join("companion." + c + ".oath" for c in COMPS)], "cx_field_grammar": [ANY_POWER]}
def cx(id, title, found, teaches, text, need=None):
    assert len(text) <= 420, (id, len(text))
    check(title, found, teaches, text)
    CX.append({"id": id, "kind": "codex", "title": title, "found": found, "teaches": teaches, "text": text})
    n = need or NEED.get(id)
    if n: CX[-1]["need"] = list(n)   # 12/04: the page opens once every check holds; no need = open from the start

# powers: found when learned. Each says what it is for, its mark, and its world verb. No ultimate is named before tier 5.
cx("cx_pw_pyre", "Pyre", "Learned in the Lamp Cellars", "What fire is for", "Pressure and damage over time. A burning foe loses nerve sooner, and a pack breaks. Heat opens things: a stuck hinge, a lock, a wall of ice. Fire spreads, and it does not ask permission.")
cx("cx_pw_hoarfrost", "Hoarfrost", "Learned in the Ice Dungeon", "What frost is for", "Control. A chilled foe slows and a frozen one stops, and a heavy blow shatters it. Water becomes a bridge or a ramp. It reaches further when it is paired with water.")
cx("cx_pw_volt", "Volt", "Learned in Stormheart", "What lightning is for", "Chaining and stun. A charged foe passes the charge on. Dead machines wake, and shock gates open. Standing in water is a poor idea, and so is standing near someone who is.")
cx("cx_pw_aqua", "Aqua", "Learned in the Azure Shallows", "What water is for", "Support and healing. Water heals, and it carries other powers. It fills cisterns and puts out fires. A wet foe takes lightning harder and cold harder still.")
cx("cx_pw_thrum", "Thrum", "Learned in Ironroot Cathedral", "What sound is for", "Area push and sound. A rattled foe drops its guard. A chord cracks a wall, rings a bell and finds hollow ground behind a door. It is the loudest power, and it can be made quiet.")
cx("cx_pw_draw", "Draw", "Learned in the Deep Warren", "What weight is for", "Precise control of one thing. A weighted foe falls where you aim it. A hook pulls you to a ledge. It is a quiet power, and it rewards patience.")
cx("cx_pw_dawnlight", "Dawnlight", "Learned in the First King's tomb", "What light is for", "Movement and reveal. Light finds what hides: a path, a trap, a person. In time it lets you glide. It is the last of the seven to be found.")
cx("cx_powers_rare", "Powers are rare", "Act 1, when you first see someone use a tool instead", "Why most people have none", "Most people in Lucendra live and work without a power. They have tools and long habit. A power is something a labyrinth gives, and a labyrinth gives one.")
cx("cx_affinity", "Affinity", "Act 1, the first time a power answers you faster", "Powers grow from use", "A power grows the more you use it. There is no menu where you pick an upgrade. You become good at the thing you keep doing, and the others lag.")
cx("cx_embodiment", "Embodiment", "Act 1, the first Embodiment in the Lamp Cellars", "The power poured into the body", "Embodiment is a power let loose across the whole body. It looks like the power's own light, and it lasts as long as you can pay for it. It grows with use, and the cost grows with it.")
cx("cx_marks", "Marks", "Act 1, the first foe you mark", "Marks and reactions", "A power leaves a mark on a foe: burning, chilled, charged, wet, rattled, weighted or dazzled. Marks react. A wet foe takes lightning harder. A burning foe near pitch is a bigger problem for everyone.")
cx("cx_forks", "Forks", "The third step of any power", "Two ways to use one power", "From the third step a power can take a fork. Each fork changes what the power is for. They are not stronger or weaker. They are different.")
cx("cx_field_grammar", "Field Grammar", "Act 3, the first fragment", "Total power", "Field Grammar is the record of everything you have learned about how the powers answer each other. It comes in ten pieces. A full set is worth more than any single power.")
# wards
cx("cx_wards", "Wards", "Act 1, the first Cult adept you cannot hurt", "Why a power fails", "A ward is a shell of one power around a Cult adept or priest. A warded foe takes far less damage. Two powers answer each ward. Your blade wears any ward down, and a finisher breaks it.")
cx("cx_ward_answers", "What answers a ward", "Act 2, when you break your first ward", "The answers", "Pyre is answered by Aqua and Hoarfrost. Hoarfrost by Pyre and Thrum. Volt by Aqua and Draw. Aqua by Hoarfrost and Volt. Thrum by Draw and Dawnlight. Draw by Thrum and Volt. Dawnlight by Draw and Pyre.")
cx("cx_ward_tiers", "Three kinds of foe", "Act 2, the first priest", "Wards that change", "Street foes carry no ward. Cult adepts carry one ward that never changes. Priests and the beasts of labyrinths wear a ward that returns, changed, each time it breaks. It always leaves an answer you hold.")
# the Compass, Heart-neutral
cx("cx_compass", "The Compass", "Act 1, after your first choice that others see", "How you are read", "The Compass is a reading of how the city has seen you. It is made from what people saw and heard, so it is only as good as their eyes. It is not a score and it is not a verdict. It can change.")
cx("cx_two_roads", "Two roads", "Act 1, after your first hard choice", "Mercy and ruthlessness", "Mercy and ruthlessness are both real roads. Each opens some doors and closes others. People walk both. Nobody who has walked far on either would tell you the other is wrong to start on.")
cx("cx_standing", "Standing", "Act 1, when a faction first notices you", "How groups treat you", "Each group keeps its own account of you: Hostile, Wary, Known, Trusted, Sworn. It changes what they sell and which doors open. It does not carry across to other groups.")
cx("cx_wanted", "The Wanted levels", "Act 1, the first time a Guard looks twice", "Law and the street", "The law watches in five levels, from Noticed to Bounty. A crime nobody sees is not a crime. A witness is not always the Guard. Fines can be paid, and a night in the cells can be served.")
# companions
cx("cx_party", "Companions", "Act 2, the first companion who joins", "The party", "One companion walks with you at a time. A second place opens in Act 4. A companion joins after you have heard them out and passed their test. They leave if they are asked to stay and are not.")
cx("cx_trust", "Trust", "Act 2, the first trust that moves", "Wary to Sworn", "A companion's trust runs from Wary through Steady and Close to Sworn. What they see you do moves it. What they did not see counts for half. A gift on a good day helps, and a crime in front of them hurts.")
cx("cx_oath", "The oath", "Act 3, the first companion's oath", "What an oath means", "When trust is high enough a companion can swear to follow you beyond the end. After the oath, if they fall, their soul can be claimed back. That is a promise, and it is also a debt.")
cx("cx_comp_saiya", "Saiya", "Act 1, her cart near the Ring", "A merchant with her own counsel", "A wandering merchant who sells to anyone and trusts almost no one. Everything on her cart is overpriced, and she will not say where she is from. She is steadier than she looks.")
cx("cx_comp_rhen", "Rhen Windmane", "Act 2, the edge storm's skirt", "A rider of the Endless Reach", "A Windborne rider of the Reach and the last of a long line. He pulls travellers out of the storm and calls it the White Wall. He wants the city to see that the Clans are not a footnote.")
cx("cx_comp_kaelin", "Kaelin Windreed", "Act 3, the Whispering Groves", "A listener to memory", "A Grove Warden who can hear what the Whisper Shards remember, all of it, when others hear scraps. She wants the whole truth of the First King, and she fears it is a lie.")
cx("cx_comp_lirael", "Lirael Mossvein", "Act 3, Ironroot Cathedral", "A keeper of the forest", "A Verdant Kin keeper whose people tend the moving trees. She keeps things alive and has little patience for waste. The Veil is hurt, and she means to see it mended.")
# homes
cx("cx_shelter", "The shelter", "Act 1, lockdown day one", "A home that cannot be lost", "The shelter in Warrenrow opens its door on the first night of the lockdown. It cannot be bought and it cannot be lost. It grows with the people in it, and the people who live there remember who opened the door.")
cx("cx_homes", "Homes of your own", "Act 2, the first home you are offered", "Where you can stay", "Most decent-sized settlements have a home. Some can be bought, some are rented by the week, and some are given. The price is often trust. A home keeps your things and lets other people stay.")
cx("cx_residents", "Residents", "Act 2, the first person who moves in", "Who lives with you", "People who live with you have work, moods and needs of their own. They bring in a little and cost a little. They also remember who gave them a roof.")
# economy
cx("cx_mark", "The mark", "Act 1, your first wage", "The coin of the city", "The mark is the coin of Lucendra and the cities around it. Outlying groups may want goods or work instead, and a fair bundle of both is worth about sixty marks.")
cx("cx_work", "Work orders", "Act 1, the first job board", "How money comes in", "Each district posts a few jobs a day, some small and some large. The pay rises with the act, and it resets every morning. Using a power on the job earns a little more.")
cx("cx_supply", "Supply", "Act 2, the first price that jumps", "Why prices move", "Goods move from glut to normal, short, scarce and cut off. A cut-off road makes goods dear and rare ones vanish. Standing with a faction makes them a little cheaper.")
cx("cx_barter", "Barter", "Act 3, the Warrenkin", "When marks are not wanted", "Some groups have no use for marks. A fair bundle is worth about sixty. A crystal, charged, is worth about twenty-five. Ask what they need before you ask what they will take.")
cx("cx_debt", "Debt", "Act 2, the first lender", "What borrowing costs", "A lender fronts you marks, up to a limit that grows each act. The interest is weekly and it adds up. A lender who never asks for it back has a reason.")
cx("cx_blackmarket", "The black market", "Act 2, the trophy fence", "What sells quietly", "Horns, hides and bone sell best to people who ask nothing. A fence pays about a fifth of what a thing is worth. A black market pays a good deal more for trophies. The Guard knows all this.")
cx("cx_crystal", "Crystal and the shrines", "Act 1, the first crystal shrine", "How the city rests", "Crystal holds a charge and gives it back. A crystal shrine heals and restores, and clears a little of what the day left on you. A recharge is cheap. Shrines are quiet places, and the city likes them that way.")
cx("cx_gambling", "Cards and dice", "Act 2, a tavern", "Play for marks", "Sevens and Bones are played for marks, with a cap on every table. Winning pays marks and nothing else. There is no way to buy a win, and no real money anywhere in the game.")
# 12/04 pass: new systems
cx("cx_weather", "Weather", "Your first rain outside the wall", "What the sky does to a fight", "Rain soaks, and a soaked thing must dry before it burns. Wind carries fire. Snow keeps ice whole and makes fuel slow. Heat makes everything catch. A storm throws lightning at open ground, and a clever hand can borrow it.")
cx("cx_weave", "Weaving", "The first time a power rides your blade", "Steel and a power together", "A swordsman with a power in the other hand can pour it into the next swing. Every power weaves differently. The old masters say a weave is a sentence, and the finisher is its last word.", need=[ANY_POWER])
cx("cx_keepers", "Keepers", "The first Keeper's dais wakes", "Guardians with rules", "Each labyrinth has a Keeper, and each Keeper keeps a rule of its own. The dais behind it wakes when it does and goes dark when it falls. The room is always the first clue.", need=["|".join("labyrinth." + p for p in POW)])
cx("cx_wardens", "Wardens", "The first Warden who speaks to you", "The beasts that think", "Wardens are the beasts' leaders and the only ones that keep their minds. They despise the city. They keep their word. No Warden has ever run from a fight or surrendered in one.", need=["warden.ysgar.met|warden.hessa.met|warden.korrund.met"])
cx("cx_captains", "The captains", "Meeting a captain twice", "Rivals who keep count", "Ysgar, Hessa and Korrund lead the Wardens' hosts. Each keeps a record of you and speaks to you by it: whether you struck first, and whether mercy passed between you.", need=["warden.ysgar.met|warden.hessa.met|warden.korrund.met"])
cx("cx_works", "The city's works", "Act 2, the Council Hall ledger", "Money that builds", "Eight works wait on the Council Hall ledger, each built in stages, from street lamps to the city walls. A paid stage stands in a few days, with a plaque for the giver.")
cx("cx_patron", "Patron of the city", "Every work standing", "What the city owes you", "Every work stands. The clerks call you patron now, and the city will remember the name on its plaques after it has forgotten the rest.", need=["works.patron"])
cx("cx_trade_runs", "Trade runs", "Act 2, the yard in the Lumen Ring", "Carts and prices", "Cargo bought in the city sells for more where it is short. The roads are not safe, and a trader with a fight on their doorstep will not deal. A bigger cart is the first thing a good run should buy.")
cx("cx_verge_marks", "Marks outside the wall", "Your first sale in the Verge", "Why coin is weaker out there", "The mark is good everywhere, but it buys less the farther it travels from the wall. Out in the far regions people would sooner have goods or work than coin.")
cx("cx_bounties", "Bounties", "Act 2, the Guard post by the Ring", "Paid fights", "The Guard posts paid fights against beasts and Cult watches. Each region's waystone keeps its own board. A bounty pays the same whether the foe dies or is driven off.")
cx("cx_smith", "Smiths and grades", "Act 1, the first smith", "Better gear without crafting", "Nobody in Lucendra forges their own. Bring a smith what you gathered and the marks to pay, and a weapon or armour goes up a grade. A grade stays with that kind of item, whoever holds it.")
cx("cx_waystones", "Waystones", "The first waystone you wake", "Stones that remember", "The old stones of the regions wake under a hand and remember it. Each keeps its region's board. Travellers leave them alone. Mostly the beasts do too.")
cx("cx_fauna", "Charged creatures", "The Azure Expanse", "The sea's own", "The creatures of the Azure coast carry a charge of their own. Each fights in its own way, and each has a power that answers it. The sky whale is never hunted.", need=["fauna.seen.reef_warden|fauna.seen.sky_whale|fauna.seen.azure_drake|fauna.seen.abyssal_siren"])
cx("cx_tandem", "Tandem", "Two players, one foe", "When two powers meet", "When two people weave into the same foe at almost the same moment, the powers meet and make something neither could alone. Every pair of powers makes its own.", need=["tandem.seen|coop.two"])
cx("cx_rebirth", "Rebirth", "After an ending", "Another life", "The soul is gathered at the end and wakes again on the Festival night. It keeps what it learned and the powers its endings gave it. The city starts fresh and remembers nothing. The foes are a little harder each time.", need=["ws.ngplus.run>=1"])
if VIOL: print(*VIOL, sep='\n'); raise SystemExit('fix these')

# ---------------------------------------------------------------- write
def dump(path, obj, comment, mirror):
    s = "{\n  // [DRAFT - Claude] " + comment + "\n" + json.dumps(obj, indent=1, ensure_ascii=False)[1:] + "\n"
    open(path, "w").write(s)
    if os.path.isdir(os.path.dirname(mirror)): shutil.copy(path, mirror)
dump(os.path.join(HERE, "text", "help.json"),
     {"schemaVersion": 1, "status": "DRAFT", "draft": True,
      "about": "The optional Help screen (System, Help): short pages by topic, plus a recall list of what the world has already taught. No key names. Tokens in braces come from data/economy/prices.json: {meal}, {lodging}, {rail}, {recharge}, {rent}.",
      "source": "Claude/scripts/help_codex.py (story thread)", "tokens": {"meal": "services.meal", "lodging": "services.lodging", "rail": "services.railFare", "recharge": "services.crystalRecharge", "rent": "services.homeRentWeek"},
      "topics": HELP, "recall": recall},
     "The in-game Help screen.", MIRROR + "/scripts/text/help.json")
dump(os.path.join(HERE, "text", "codex_help.json"),
     {"draft": True, "status": "OPTION, DRAFT placeholder texts",
      "about": "Codex pages for powers, wards, the Compass, companions, homes and the economy. Same format as lore_texts.json. 'found' says when the page unlocks.",
      "texts": CX},
     "Codex pages: powers, wards, Heart-neutral guidance, companions, homes, economy.", MIRROR + "/scripts/text/codex_help.json")

n_pages = sum(len(t["pages"]) for t in HELP)
rows = ["| Id | Title | Found | Teaches |", "|---|---|---|---|"] + [f"| `{c['id']}` | {c['title']} | {c['found']} | {c['teaches']} |" for c in CX]
doc = f"""POSITION Help and codex v1 (Claude): OPTION, paper only. The in-game Help screen and the codex pages the slice's journal was missing: powers, wards, the Compass (Heart-neutral guidance), companions, homes and the economy. Written to Oriid's coaching rule (the world teaches, no key names) and to the hidden-meter rule (no score for what you choose). Luna owns final wording. Only Oriid approves.

# Help and codex v1 (DRAFT)

Claude · 2026-12-02. Data: `Claude/scripts/text/help.json` and `Claude/scripts/text/codex_help.json`. Generated by `Claude/scripts/help_codex.py`.

## What there is

| Table | Count |
|---|---|
| Help topics (System, Help) | {len(HELP)} topics, {n_pages} pages: moving, fighting, powers, Embodiment, wards, companions, homes, marks and trade, choices, saving, playing together |
| Help recall list | {len(recall)} reminders of what the world already taught, in the characters' own words |
| Codex pages | {len(CX)}: 7 powers and 6 power-system pages, 3 on wards, 4 on the Compass and the law, 7 on companions and the party, 3 on homes, 8 on the economy, the crystal shrines and cards |

## Rules the text follows

- **Heart-neutral guidance.** No page says which road is right. "Choices" says there is no score, that both roads are real, and that each companion judges for themselves. The Compass page says it is a reading of how people saw you, not a verdict. The hidden virtue and Heart meters are never named as scores.
- **The world teaches.** Help is optional reference. It has no key names, arrows or glow talk. Tutorials stay in the world. The recall list only repeats the in-fiction line the player already heard.
- **Spoiler guard.** Power pages unlock when the power is learned. The Dawnlight page is the last. Wade, the Celestial and every ending are absent. The companion pages say only what the first meeting shows.
- **Numbers are tokens.** Prices appear as `{{meal}}`, `{{lodging}}`, `{{rail}}`, `{{recharge}}` and `{{rent}}`, filled from `data/economy/prices.json`. A few codex lines carry stable rounded figures (sixty marks for a barter bundle, a fifth for a fence, about a third in a shop). Re-check them when systems changes the table.

## For the game thread

1. Add a Help entry to the System tab, reading `help.json`. The Help screen has no text on any control.
2. Load `codex_help.json` alongside the codex texts. Ids start `cx_`, so they do not clash with the existing ones.
3. Unlock each page when its `found` line happens. Most are a first-time event the game already knows.

## All codex pages

{chr(10).join(rows)}
"""
open(os.path.join(ROOT, "story", "Help_and_codex_v1_OPTION.md"), "w").write(doc)
if os.path.isdir(MIRROR + "/story"): shutil.copy(os.path.join(ROOT, "story", "Help_and_codex_v1_OPTION.md"), MIRROR + "/story/")
print(len(HELP), "topics", n_pages, "pages", len(recall), "recall", len(CX), "codex")
