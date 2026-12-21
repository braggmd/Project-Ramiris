# Environmental text for Acts 3 to 5 (coordinator relay 23:25Z, 12/02/2026): signs, notices, notes, plaques, inscriptions for the Ice Dungeon (Hoarfrost),
# the Deep Warren (Draw), the First King's tomb (Dawnlight) and the prison's halls, shop and menu strings, and a journal entry for each quest.
# Same rules as slice_text.py: the world teaches (no key names), crystal shrine, no blood, no virtue or Heart meter named, UK spelling, no ending named.
# Writes text/signs_act3_5.json, shops_act3_5.json, prompts_act3_5.json, journal_act3_5.json and story/Acts3_5_environmental_text_v1_OPTION.md.
import json, os, re, shutil
from lib import BAD
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); MIRROR = "/mnt/project-files/v9-plan"
VIOL = []
def check(*texts):
    for t in texts:
        if any(b.search(t) for b in BAD) or re.search(r"\b(blood|lamp[- ]?bearer|lamp shrine|favor|color)\b", t, re.I): VIOL.append(t)
S = []; LONG = []
def sign(id, scene, kind, where, lines, read="Read", need=None):
    for l in lines:
        if len(l) > 44: LONG.append((id, len(l), l))
    check(*lines)
    d = {"id": id, "scene": scene, "kind": kind, "where": where, "read": read, "text": lines}
    if need: d["need"] = need
    S.append(d)

# --- Act 3: the cells, the vaults, the companions' places, the far north (sc_3_01 to sc_3_13)
sign("sg_3_cells_open", "sc_3_01", "notice", "Every cell gate, new paint over old", ["THE CELLS ARE OPEN", "By order. Passage needs a key."])
sign("sg_3_warren_door", "sc_3_01", "plaque", "The first vault door, Aurora Warren", ["THE FIRST VAULT", "It keeps the key to the rest."])
sign("sg_3_vault_veil", "sc_3_02", "plaque", "The Whispering Veil vault", ["WHISPERING VEIL VAULT", "Mind the voices. They mean well."])
sign("sg_3_vault_sunscar", "sc_3_02", "plaque", "The Sunscar Depths vault", ["SUNSCAR DEPTHS VAULT", "Water is rationed. So is time."])
sign("sg_3_vault_mire", "sc_3_02", "plaque", "The Abyssal Mire vault", ["ABYSSAL MIRE VAULT", "Do not wade after dark."])
sign("sg_3_grammar_page", "sc_3_02", "note", "A page of Field Grammar, torn from a vault shelf", ["Everything answers in pairs.", "Hot and cold. Push and pull. Give and take."], read="Read")
sign("sg_3_groves", "sc_3_03", "sign", "The Whispering Groves, on a leaning post", ["WHISPERING GROVES", "Shards are not for sale."])
sign("sg_3_shard_cord", "sc_3_03", "note", "A shard-cord left on a low branch", ["(six shards, one dark)"], read="Look")
sign("sg_3_heart", "sc_3_04", "sign", "The Verdant Heart, a green door in the roots", ["THE VERDANT HEART", "Grow slowly. Keep one thing alive."])
sign("sg_3_monastery", "sc_3_05", "plaque", "Saiya's monastery gate", ["THE MONASTERY OF THE PIN", "Visitors by appointment."])
sign("sg_3_monastery_2", "sc_3_05", "note", "Pinned to the gate, a second hand", ["No visitors. Please wait for word."], need="comp.saiya.stage>=2")
sign("sg_3_monastery_3", "sc_3_05", "note", "Pinned over the second note", ["Please go. We cannot keep the door."], need="comp.saiya.stage>=3")
sign("sg_3_monastery_4", "sc_3_05", "note", "Nothing is pinned. The gate stands open", ["(the halls are cold; someone left fast)"], read="Look", need="comp.saiya.stage>=4")
sign("sg_3_peaks", "sc_3_06", "sign", "The last post in the Frostshatter Peaks", ["FROSTSHATTER PEAKS", "Last post. Turn back, or go quietly."])
sign("sg_3_warrenkin", "sc_3_06", "inscription", "Carved low at a Warrenkin door, in a neat small hand", ["Come quietly. Leave quietly."], read="Look")
sign("sg_3_draw_gate", "sc_3_07", "inscription", "The burrow mouth of the Deep Warren", ["Ask once. Then listen."])
sign("sg_3_archive", "sc_3_09", "sign", "The Inkward archive's closed stacks", ["CLOSED STACKS", "Council licence only. Wash your hands."])
sign("sg_3_scrap", "sc_3_09", "label", "A glass case in the reading room", ["FIRST KING, PAGE SEVEN (FRAGMENT)", "Do not turn it."], read="Look")
sign("sg_3_oath_cord", "sc_3_10", "note", "A cord, knotted three times, laid on your pack", ["(an oath-knot: pulled once, it holds)"], read="Look")
sign("sg_3_old_castle", "sc_3_12", "sign", "The Old Castle gate", ["THE OLD CASTLE", "The King's house. Visitors by invitation."])
sign("sg_3_katrina_desk", "sc_3_12", "note", "Katrina's desk, under a paperweight", ["W. Come home when you can. K."], read="Look")
sign("sg_3_bell", "sc_3_13", "plaque", "The Citadel bell, on its iron frame", ["THE CITADEL BELL", "Ask the keeper before you touch the lever."])

# --- the three Act 3 and 5 labyrinths and the second story labyrinth
sign("sg_hoar_gate", "sc_h_01", "inscription", "The frozen doorway, a snowflake cut into the arch", ["(a snowflake, six-armed)", "Cross as you came."])
sign("sg_hoar_r1", "sc_h_01", "inscription", "First Bridge, at the span's far end", ["One at a time."])
sign("sg_hoar_r2", "sc_h_01", "inscription", "The Melt, on a dripping lintel", ["Thaw slowly."])
sign("sg_hoar_r3", "sc_h_01", "inscription", "Fire and Ice, between the braziers", ["Fire and ice keep their promises."])
sign("sg_hoar_r4", "sc_h_01", "inscription", "The Fork, at the split", ["Two ways. Choose once."])
sign("sg_hoar_r5", "sc_h_01", "inscription", "The Hall of Statues, on the first plinth", ["Look at them as you would be looked at."])
sign("sg_hoar_r6", "sc_h_01", "inscription", "The Long Fall, at the lip", ["Fall true."])
sign("sg_hoar_plaque", "sc_h_01", "plaque", "At the bottom, after the Echo has passed", ["He came back for no one."], need="labyrinth.hoarfrost.echo")
sign("sg_draw_r1", "sc_3_07", "inscription", "The Fall, on the shaft wall", ["Down is where you begin."])
sign("sg_draw_r2", "sc_3_07", "inscription", "The Crawl, at knee height", ["Low is not lost."])
sign("sg_draw_r3", "sc_3_07", "inscription", "Asking, over a pair of cupped stone hands", ["Ask. Then wait."])
sign("sg_draw_r4", "sc_3_07", "inscription", "The Bent Hall, on the curving wall", ["Walls bend toward whoever bows."])
sign("sg_draw_r5", "sc_3_07", "inscription", "The Dark, on the first step", ["Light is a thing you lend."])
sign("sg_draw_r6", "sc_3_07", "inscription", "The Weight, over the last door", ["Carry nothing you did not earn."])
sign("sg_dawn_gate", "sc_5_01", "plaque", "The temple floor, over the tomb stair", ["THE FIRST KING'S TOMB", "He sleeps lightly."])
sign("sg_dawn_r1", "sc_5_01", "inscription", "The Long Light, down the length of the nave", ["Walk toward it."])
sign("sg_dawn_r2", "sc_5_01", "inscription", "The Waiting Room, on the bench", ["Wait. Then wait."])
sign("sg_dawn_r3", "sc_5_01", "inscription", "The Open Hand, on a stone palm", ["Hold nothing."])
sign("sg_dawn_r4", "sc_5_01", "inscription", "Making Light, over a cold hearth", ["Make it slowly."])
sign("sg_dawn_r5", "sc_5_01", "inscription", "Every Power, over seven doors", ["All seven answer."])
sign("sg_dawn_r6", "sc_5_01", "inscription", "The Last Step, on the last tread", ["One more."])
sign("sg_dawn_hall", "sc_5_01", "inscription", "The tomb hall, over the empty bier", ["Here he waited."])

# --- Act 4: the Counter, the districts, the door, the Overtime road, the second pass
sign("sg_4_counter", "sc_4_01", "note", "Scratched into every bell in the city", ["(a number, and it is dropping)"], read="Look")
sign("sg_4_district_open", "sc_4_02", "notice", "A district gate, held", ["OPEN. Water, bread and a lamp at the gate."], need="district.state=open")
sign("sg_4_district_shut", "sc_4_02", "notice", "A district gate, pushed to", ["SHUT. Ask at the wall. Be quick."], need="district.state=shut")
sign("sg_4_district_lost", "sc_4_02", "notice", "A district gate, chained", ["LOST. Do not go in. We are sorry."], need="district.state=lost")
sign("sg_4_hunt_board", "sc_4_03", "notice", "The Guard's board, six names, some crossed out", ["THE SIX FACES", "Report sightings to any post."])
sign("sg_4_infection", "sc_4_04", "sign", "Chalked across an infected street", ["KEEP OUT. DO NOT TOUCH.", "(someone has drawn a small sheaf)"])
sign("sg_4_edge_wall", "sc_4_05", "sign", "The city's outer wall, where the road ends", ["CITY LIMIT", "Past here, nobody answers."])
sign("sg_4_plaza_door", "sc_4_06", "plaque", "Beside the plaza door", ["THE PLAZA DOOR", "Opened once a year, for the Equinox."])
sign("sg_4_overtime", "sc_4_07", "sign", "The last milestone on the outskirts road", ["OUTSKIRTS ROAD", "No Guard past this stone."])
sign("sg_4_trial_door", "sc_4_09", "inscription", "Each cleared labyrinth, on the gate", ["The door is open again."], read="Look")

# --- Act 5: the tomb, the final gate, the moon (sc_5_02 to sc_5_05). No ending is named, and the gate carries no word.
sign("sg_5_door", "sc_5_02", "plaque", "The door landing, high on the long ramp", ["(no words: a door as tall as the sky)"], read="Look")
sign("sg_5_accounts", "sc_5_03", "note", "Left on the stair, in four hands", ["For after. Whatever after is."], read="Look")
sign("sg_5_gate", "sc_5_04", "inscription", "The final gate, where an arch should have words", ["(the arch is smooth: nobody carved it)"], read="Look")
sign("sg_5_cold_door", "sc_5_04", "chalk", "The cold door, first hall of the moon", ["(a sheaf, drawn in chalk)", "Wake."], read="Look")
sign("sg_5_scaffold", "sc_5_04", "note", "The Cult's scaffold, second hall, on a beam", ["(a thousand names, one under another)"], read="Look")
sign("sg_5_ramp", "sc_5_04", "note", "The long ramp, along the left wall", ["(handprints, going up)"], read="Look")
sign("sg_5_window", "sc_5_05", "note", "The last room, below the window", ["(a stone bench, worn smooth by waiting)"], read="Look")
if LONG or VIOL: print(*LONG, *VIOL, sep='\n'); raise SystemExit('fix these')

SHOPS = {"strings": {"cell_pass": "Cell pass, please.", "key_only": "By key only.", "ink_closed": "Closed stacks. Council licence.", "barter_only": "No marks here. Trade.", "winter_stock": "Winter stock. Prices are up.", "lockdown_closed": "Shut by order."},
 "shops": [
  {"id": "shop_warren_market", "name": "The Aurora Warren market", "scene": "sc_3_01", "who": "Warren trader", "kind": "stall", "sells": [{"item": "herbal_salve", "price": 4}],
   "greet": "New keys, old locks. What can I do?", "bought": "Mind the step.", "no_funds": "Not on a promise."},
  {"id": "shop_inkward_books", "name": "Inkward books", "scene": "sc_3_09", "who": "Brother Callum Wren", "kind": "stall", "sells": [],
   "greet": "Your handwriting is a disgrace and your questions are excellent.", "bought": "Return it clean.", "no_funds": "Knowledge is cheap. Paper isn't."},
  {"id": "shop_warrenkin_barter", "name": "Warrenkin barter", "scene": "sc_3_06", "who": "Warrenkin trader", "kind": "barter", "sells": [],
   "greet": "No marks. Trade.", "bought": "Fair.", "no_funds": "Not enough to trade."},
  {"id": "shop_district_water", "name": "A district well", "scene": "sc_4_02", "who": "District warden", "kind": "charity", "sells": [{"item": "ring_bread", "price": 0, "limit": "one each"}],
   "greet": "Water first. Then tell me where it hurts.", "bought": "Drink slowly.", "empty": "Dry for now."},
  {"id": "shop_quartermaster", "name": "The Old Castle quartermaster", "scene": "sc_3_12", "who": "Veiled knight", "kind": "service", "sells": [],
   "greet": "State your business. Briefly.", "bought": "Noted.", "no_funds": "That isn't a price."},
 ]}
for sh in SHOPS["shops"]: check(*[v for k, v in sh.items() if isinstance(v, str)])
check(*SHOPS["strings"].values())

PROMPTS = {"interact": {"swear": "Swear", "claim": "Claim", "pull": "Pull", "ring": "Ring", "spare": "Spare", "bind": "Hold", "wait": "Wait", "give_way": "Give way", "plead": "Plead"},
 "menus": {"oath_sworn": "The oath is sworn.", "clock_started": "The Counter has started.", "trial_open": "The door is open again.", "district_open": "Open", "district_shut": "Shut",
           "district_lost": "Lost", "gate_unmarked": "This gate carries no word.", "window_seen": "You have seen the window.", "overtime_start": "The road is open. Ride.",
           "labyrinth_clear": "The labyrinth is clear."}}
check(*PROMPTS["interact"].values(), *PROMPTS["menus"].values())
if VIOL: print(*VIOL, sep='\n'); raise SystemExit('fix these')

J = {}
def jr(qid, title, goal, start, done, extra=None):
    assert len(goal) <= 120, (qid, goal)
    for t in [start, done] + [e["text"] for e in (extra or [])]: assert len(t) <= 220, (qid, len(t), t)
    check(title, goal, start, done, *[e["text"] for e in (extra or [])])
    J[qid] = {"title": title, "goal": goal, "start": start, "done": done, "extra": extra or []}
# Act 3
jr("q_main_sc_3_01", "The Warren key", "Open the first vault and take its key.", "The cells are open by order. The first vault keeps the key to the rest.", "I have the key. It's heavier than it looks.",
   [{"if": "warren.key", "text": "The first vault gave up its key without a fight. That bothers me."}])
jr("q_main_sc_3_02", "The vaults", "Work through the Veil, Sunscar and Mire vaults.", "Three vaults, three keepers of materials. The pages say everything answers in pairs.", "I know the Grammar better than I did. I'm no wiser.")
jr("q_main_sc_3_03", "Kaelin Windreed", "Walk with Kaelin to the shard grove.", "A girl in the Groves hears memories in broken glass. She has a task for me.", "Kaelin walks with me now. She listens to the dark the way I look at it.",
   [{"if": "kaelin.shard_whole", "text": "I let the memory play to its end. She cried, and didn't say why."},
    {"if": "kaelin.shard_cut", "text": "I cut it short before it spread. She nodded. Quicker is sometimes kinder."},
    {"if": "kaelin.shard_sold", "text": "I sold the shard to the Reader's people. I told myself it was a fair price."}])
jr("q_main_sc_3_04", "Lirael Mossvein", "Walk with Lirael to the Verdant Heart.", "A warden in the Veil keeps one green thing alive and wants a second. She is not in a hurry.", "Lirael is with me. She says growing takes time, and so does this.",
   [{"if": "lirael.wound_healed", "text": "We healed the Wound slowly. It took a week and I'd do it again."},
    {"if": "lirael.wound_burned", "text": "We burned the Wound. She ran into the smoke to pull out whoever she could."},
    {"if": "lirael.grove_burned_inside", "text": "I burned it with them still inside. She hasn't said a word about it."}])
jr("q_main_sc_3_05", "Saiya's clock", "Reach the monastery before the door closes.", "A note on Saiya's gate: visitors by appointment. Under it, another hand. The notes will get shorter.", "I did what I could. The pin turns at her collar.",
   [{"if": "saiya.monastery_early", "text": "We went at once. The monastery stood."},
    {"if": "saiya.monastery_looted", "text": "I stripped the outer halls first. She counted under her breath the whole time."},
    {"if": "saiya.monastery_sold", "text": "I sold the monastery's place to the Cult. I'm the kind of person who did that."}])
jr("q_main_sc_3_06", "The Frostshatter Peaks", "Go to the farthest place in the game. Be quiet.", "The Warrenkin remember whether the city's door was kept or sold. I'm going to find out which.", "They told me what they remember. It was short.",
   [{"if": "warrenkin.trust", "text": "They remembered the door was kept. They gave me half of something old."},
    {"if": "warrenkin.watched", "text": "They remembered the door was sold. They watched me until I left."}])
jr("q_main_sc_3_09", "The truth in pieces", "Read the Sentence and the First King's fragment.", "The Inkward archive keeps a sentence and a torn page. I'm going to read both.", "I read it twice. It doesn't say what I wanted it to say.",
   [{"if": "lore.first_king", "text": "The First King's fragment stops where it hurts. I read it again."}])
jr("q_main_sc_3_10", "The oaths", "Hear what each companion would swear.", "One by one, they've each offered something. A cord, knotted three times.", "Where I fall, they come. It isn't a small thing to be promised.",
   [{"if": "companion.saiya.oath", "text": "Saiya swore it first. She looked embarrassed to have done it."},
    {"if": "companion.rhen.oath", "text": "Rhen swore it loudly. He meant it more quietly."}])
jr("q_main_sc_3_11", "The cells", "See to the cells, one house at a time.", "The Houses, the Vein Court and the cadets all want something from me.", "Some of it I did right. Some of it I did quickly.")
jr("q_main_sc_3_12", "Wade's thread", "Find what holds Wade, before the bell.", "Katrina keeps a note under a paperweight: come home when you can. I'm going to find out what he is.", "I know the name the Cult holds him with. What I do with it is still mine.",
   [{"if": "wade.thread_told", "text": "I told her he's still in there. I said I'd bring him back."},
    {"if": "wade.thread_kept", "text": "I'm keeping his name out of this until it's safe."},
    {"if": "wade.thread_used", "text": "I know the name the Cult holds him with. I'm going to use it."}])
jr("q_main_sc_3_13", "The Vow", "Pull the lever.", "The bell-keeper says the lever answers, and it answers for the whole city.", "I made the Vow. It's done, and the bell rang.",
   [{"if": "ws.vow=shelter", "text": "For the people: keep them safe, even if it costs time."},
    {"if": "ws.vow=strike", "text": "For time: find the priests before the clock runs out."}])
# labyrinths
jr("q_lab_hoarfrost", "The Ice Dungeon", "Cross as you came.", "A frozen doorway with a snowflake cut into the arch. The first bridge is narrow.", "At the bottom there was a plaque. He came back for no one.",
   [{"if": "labyrinth.hoarfrost.echo", "text": "Two figures of light walked in step. Only one of them walked out."}])
jr("q_lab_draw", "The Deep Warren", "Ask once. Then listen.", "A burrow mouth in the Peaks. The Warrenkin carved the first words, low, where I'd see them if I knelt.", "The Warren listens. It heard what I asked, and what I didn't.")
jr("q_lab_dawnlight", "The First King's tomb", "Walk toward the light.", "Under the north-west temple, a long nave and a bench for waiting. He sleeps lightly.", "Seven doors answered. He waited here, and now so have I.")
# Act 4
jr("q_main_sc_4_01", "The Counter starts", "Listen to what the Rabbit Folk hear.", "A number is scratched into every bell, and it is dropping. The Rabbit Folk heard it first.", "The Counter has started. They stopped talking to me about it.",
   [{"if": "clock.on", "text": "They told me what they were singing. I wish they hadn't."}])
jr("q_main_sc_4_02", "District price", "Choose which district to shield first.", "Each district is in one state: open, shut or lost. I can't hold them all.", "The first wall is up. I'll know what it cost when I see who's behind it.",
   [{"if": "ws.shield_first=poor", "text": "I shielded the poorest district. They had nothing else."},
    {"if": "ws.shield_first=route", "text": "I held the key route. If it falls, they all fall."},
    {"if": "ws.shield_first=sold", "text": "I shielded whoever paid the Guard most. I'm not proud of that."}])
jr("q_main_sc_4_03", "The Six Faces", "Find every living priest before the end.", "Six names on the Guard's board, some crossed out. Each is found a different way.", "I know where they are. I know how long I have.")
jr("q_main_sc_4_04", "Unknown pressure", "Stop the infection at the street.", "It spreads from the core, house to house. Somebody has drawn a small sheaf on the wall.", "The street is quiet. I did what I thought best.",
   [{"if": "ws.infected=cleansed", "text": "It took all night. By dawn the street was grey and quiet and alive."},
    {"if": "ws.infected=burned_after", "text": "I cleared the houses and burned the street. The infection stopped at the firebreak."},
    {"if": "ws.infected=burned_with", "text": "I burned it with them inside. It was quick."}])
jr("q_main_sc_4_05", "The edge", "Choose what you do at the edge of the city.", "At the outer wall a prisoner begs, and an envoy waits to make a trade.", "I did what I did at the edge. There is no road back from here.",
   [{"if": "edge.prisoner_refused", "text": "I told the prisoner no. They would live through it."},
    {"if": "edge.walked", "text": "I walked away from both of them."},
    {"if": "edge.traded_innocent", "text": "I gave the envoy a name. It wasn't mine to give."}])
jr("q_main_sc_4_06", "The plaza door", "Stand at the door.", "The plaza door was opened for the Equinox every year. Tonight it opens from the other side.", "The moon split along a white line. Wade stood where he stood.",
   [{"if": "ws.wade_branch=good", "text": "I gave Wade my hand and took him home."},
    {"if": "ws.wade_branch=ugly", "text": "I let him walk away."},
    {"if": "ws.wade_branch=bad", "text": "I finished the duel."},
    {"if": "ws.wade_branch=killed", "text": "He yielded. I killed him anyway."}])
jr("q_main_sc_4_07", "Overtime", "Ride the outskirts road.", "Past the last milestone there's no Guard. He reaches for souls where death counts.", "The ride is over. I'm not sure who won.",
   [{"if": "overtime", "text": "I rode."}])
jr("q_main_sc_4_08", "The late key", "Go back into the cleared labyrinths.", "The door is open again in every labyrinth I cleared.", "Two layers each: the King's trial, then mine. I know them both.")
# Act 5
jr("q_main_sc_5_02", "The door", "Face the man who opened it.", "The door at the top of the long ramp is as tall as the sky.", "It's done at the door. I don't want to say how.")
jr("q_main_sc_5_03", "The accounts", "Hear them read back.", "On the stair, four hands left a note: for after, whatever after is.", "They read it all back to me: who lived, what I learned, what I left.",
   [{"if": "companion.saiya.oath", "text": "Saiya read hers last. She held the pin the whole time."}])
jr("q_main_sc_5_04", "The final gate", "Go through the gate.", "A smooth arch nobody carved. It leads somewhere I haven't been.", "Three halls. A cold door, a scaffold, a long ramp, and handprints going up.")
jr("q_main_sc_5_05", "The last room", "Choose where you stand.", "A bench worn smooth by waiting, and a window the size of a wall.", "I looked. I don't want to talk about what I saw.")

if VIOL: print(*VIOL, sep='\n'); raise SystemExit('fix these')
def dump(name, about, body):
    out = {"schemaVersion": 1, "status": "DRAFT", "draft": True, "about": about, "source": "Claude/scripts/act3_5_text.py (story thread)"}
    out.update(body)
    p = os.path.join(HERE, "text", name + ".json")
    open(p, "w").write("{\n  // [DRAFT - Claude] " + about + "\n" + json.dumps(out, indent=1, ensure_ascii=False)[1:] + "\n")
    if os.path.isdir(MIRROR + "/scripts/text"): shutil.copy(p, MIRROR + "/scripts/text/")
dump("signs_act3_5", "Signs, notices, notes, plaques and labyrinth inscriptions for Acts 3 to 5 (the cells and vaults, the companions' places, the Ice Dungeon, the Deep Warren, the First King's tomb, the districts, the door, the final gate and the moon). Each text line is 44 characters or fewer.", {"signs": S})
dump("shops_act3_5", "Shop and service strings for Acts 3 to 5.", SHOPS)
dump("prompts_act3_5", "HUD and menu strings Acts 3 to 5 need beyond ui.json.", PROMPTS)
dump("journal_act3_5", "One journal entry set per quest in Acts 3 to 5, plus the Ice Dungeon, the Deep Warren and the tomb. Same format as journal.json.", {"quests": J})

kinds = {}
for s in S: kinds[s["kind"]] = kinds.get(s["kind"], 0) + 1
rows = ["| Id | Scene | Kind | Where | Text |", "|---|---|---|---|---|"] + [f"| `{s['id']}` | {s['scene']} | {s['kind']} | {s['where']} | {' / '.join(s['text'])} |" for s in S]
doc = f"""POSITION Acts 3 to 5 environmental text v1 (Claude): OPTION, paper only. The signs, notices, notes, plaques and labyrinth inscriptions (the Ice Dungeon, the Deep Warren, the First King's tomb), shop and menu strings, and a journal entry for each quest from Act 3 to the last room. No ending is named, and the final gate carries no word. Luna owns final wording. Only Oriid approves.

# Acts 3 to 5 environmental text v1 (DRAFT)

Claude · 2026-12-02. Data: `Claude/scripts/text/signs_act3_5.json`, `shops_act3_5.json`, `prompts_act3_5.json`, `journal_act3_5.json`. Generated by `Claude/scripts/act3_5_text.py`. Earlier sets: `Slice_environmental_text_v1_OPTION.md` and `Act2_environmental_text_v1_OPTION.md`.

| Table | Count |
|---|---|
| `signs_act3_5.json` | {len(S)} ({", ".join(f"{v} {k}" for k, v in sorted(kinds.items()))}) |
| `shops_act3_5.json` | {len(SHOPS['shops'])} shops, {len(SHOPS['strings'])} shared strings |
| `prompts_act3_5.json` | {len(PROMPTS['interact'])} verbs, {len(PROMPTS['menus'])} menu strings |
| `journal_act3_5.json` | {len(J)} quests |

## Notes

1. **Journal extras** wait only on flags the talk already sets (`kaelin.shard_*`, `lirael.wound_*`, `saiya.monastery_*`, `wade.thread_*`, `ws.vow=...`, `ws.shield_first=...`, `ws.infected=...`, `ws.wade_branch=...`, `edge.*`, `companion.<id>.oath`). Three `need` tokens are new and set by code: `comp.saiya.stage>=2|3|4` (Saiya's four warning stages) and `district.state=open|shut|lost`.
2. **No ending is named** anywhere, and the last gate, the window and the ending places carry no words. The journal for the last two quests says only that the player looked.
3. **Labyrinth inscriptions** hint at each virtue and never name it (Hoarfrost: "Cross as you came"; Draw: "Ask once. Then listen"; Dawnlight: "Wait. Then wait."). The Hoarfrost plaque, "He came back for no one", is the one already in the level notes.
4. **The Ice Dungeon** is scene `sc_h_01` here because it has no main scene in the breakdown. The game thread may re-tag it.

## All signs

{chr(10).join(rows)}
"""
open(os.path.join(ROOT, "story", "Acts3_5_environmental_text_v1_OPTION.md"), "w").write(doc)
if os.path.isdir(MIRROR + "/story"): shutil.copy(os.path.join(ROOT, "story", "Acts3_5_environmental_text_v1_OPTION.md"), MIRROR + "/story/")
print(len(S), "signs", len(SHOPS["shops"]), "shops", len(J), "journal sets")
