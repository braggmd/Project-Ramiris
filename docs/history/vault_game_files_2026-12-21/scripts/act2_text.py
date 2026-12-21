# Environmental text for Act 2 (coordinator relay 23:14Z, 12/02/2026): signs, notices, notes, plaques, labyrinth inscriptions for Volt, Aqua and Thrum,
# shop and menu strings, and a journal entry for each Act 2 quest (the main scenes sc_2_01 to sc_2_14 and the three labyrinths).
# Same rules as slice_text.py: the world teaches (no key names), crystal shrine, no blood, no virtue or Heart meter named, UK spelling.
# Writes text/signs_act2.json, shops_act2.json, prompts_act2.json, journal_act2.json and story/Act2_environmental_text_v1_OPTION.md.
import json, os, re, shutil
from lib import BAD
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); MIRROR = "/mnt/project-files/v9-plan"
def check(*texts):
    for t in texts:
        for b in BAD: assert not b.search(t), t
        assert not re.search(r"\b(blood|lamp[- ]?bearer|lamp shrine|favor|color)\b", t, re.I), t
S = []; LONG = []
def sign(id, scene, kind, where, lines, read="Read", need=None):
    for l in lines:
        if len(l) > 44: LONG.append((id, len(l), l))
    check(*lines)
    d = {"id": id, "scene": scene, "kind": kind, "where": where, "read": read, "text": lines}
    if need: d["need"] = need
    S.append(d)

# --- winter and the household (sc_2_01, sc_2_11)
sign("sg_2_winter", "sc_2_01", "notice", "Every cell gate, in the first snow", ["WINTER NOTICE", "Two cell gates close until the thaw.", "Use the Spine road. Keep your key."])
sign("sg_2_key_tag", "sc_2_01", "label", "The key tag on Esen's table", ["SPARE. Don't lose it. E. P."], need="household=pell")
sign("sg_2_supper", "sc_2_01", "note", "A slate by the stove", ["Supper's late. Nobody minds."], read="Look")
sign("sg_2_house_note", "sc_2_11", "note", "Pushed under the door, wet with sleet", ["Your parent for the Shepherd's map.", "Tonight, at the cold door."])
sign("sg_2_cold_chalk", "sc_2_11", "chalk", "The cold door, on the hillside beyond the Veinworks", ["(a small sheaf, drawn in chalk)", "The door is cold to the touch."], read="Look")

# --- the open map and the roads (sc_2_02, sc_2_06, sc_2_07)
sign("sg_2_warden_post", "sc_2_02", "notice", "A road warden's post at the city's edge", ["ROAD WARDEN. Report statues. Touch none.", "Beyond the wall, travel in daylight."])
sign("sg_2_statue_mitten", "sc_2_02", "note", "A white stone figure beside the road", ["(a child's mitten, tied to its wrist)"], read="Look")
sign("sg_2_statue_ribbon", "sc_2_02", "note", "Another figure further on, kept clean", ["(fresh flowers at its feet)"], read="Look")
sign("sg_2_reach", "sc_2_07", "sign", "A herd post on the Reach", ["THE ENDLESS REACH", "Herd rights are held by the Clans."])
sign("sg_2_white_wall", "sc_2_07", "sign", "A post at the edge of the Reach, weathered grey", ["THE WHITE WALL", "Turn back."])
sign("sg_2_caravans", "sc_2_06", "notice", "The House route board, scrawled over", ["MISSING CARAVANS", "Houses post their losses here.", "Last seen: the hills beyond the Veinworks."])
sign("sg_2_trophies", "sc_2_06", "sign", "The trophy market stall", ["TROPHIES BOUGHT", "Horn, hide and bone. No questions."])

# --- Dustveil, Warrenrow, the Mender's lab (sc_2_08 to sc_2_10)
sign("sg_2_dustveil_cells", "sc_2_08", "sign", "Over a cell door in Dustveil", ["CELL 14. Know your neighbours.", "(a sheaf has been scratched out)"], read="Look")
sign("sg_2_digs", "sc_2_09", "notice", "A boarded-up dig in Warrenrow", ["WARRENROW DIGS", "Closed by order. Do not dig."])
sign("sg_2_well", "sc_2_09", "inscription", "Carved low, near the ground, in a neat small hand", ["Speak once. Listen long."], read="Look")
sign("sg_2_lab_door", "sc_2_10", "plaque", "The door under the Warrenrow digs", ["INFIRMARY, SUBLEVEL 2", "Quiet, please. Patients rest."])
sign("sg_2_lab_tank", "sc_2_10", "label", "A tank in the Mender's lab", ["SPECIMEN 9. Calm. Do not wake."], read="Look")
sign("sg_2_lab_hum", "sc_2_10", "note", "Pinned to the Mender's bedside chart", ["It hurts less than it did.", "(underlined, three times)"], read="Look")

# --- Preview Chamber, the crane line, the Spine gate (sc_2_12 to sc_2_14)
sign("sg_2_crucible", "sc_2_12", "plaque", "The Crucible chamber's entrance", ["PREVIEW CHAMBER", "It answers in pairs."])
sign("sg_2_crane", "sc_2_13", "sign", "A Veinworks pylon, rust-red", ["CRANE LINE. Pylons carry live charge.", "Do not climb in rain."])
sign("sg_2_artery", "sc_2_13", "plaque", "Engine hall four", ["VEINWORKS. ENGINE HALL 4", "Mind the arteries."])
sign("sg_2_spine", "sc_2_14", "plaque", "The Spine gate", ["THE SPINE GATE", "Civilians first. Then the line."])

# --- the three Act 2 labyrinths: carved by their Kings, short, plain, the virtue never named
sign("sg_volt_gate", "sc_2_03", "inscription", "Stormheart, under Thunder's Crown", ["Everything twice. Nothing rushed."])
sign("sg_volt_board", "sc_2_03", "inscription", "The Order Board's cairn", ["READ BEFORE YOU PRESS."], read="Look")
sign("sg_volt_reset", "sc_2_03", "inscription", "Every reset stone in Stormheart", ["Hold. Start the circuit again."], read="Touch")
sign("sg_aqua_gate", "sc_2_04", "inscription", "The Shallows, at the tide line", ["Mind the wounded."])
sign("sg_aqua_reset", "sc_2_04", "inscription", "Every reset stone in the Shallows", ["Let the water settle."], read="Touch")
sign("sg_thrum_gate", "sc_2_05", "plaque", "Ironroot Cathedral's door", ["IRONROOT CATHEDRAL", "The roots ring when they move."])
sign("sg_thrum_reset", "sc_2_05", "inscription", "Every reset stone in the Cathedral", ["Give. Then begin again."], read="Touch")
if LONG: print(*LONG, sep='\n'); raise SystemExit('long sign lines')

SHOPS = {"strings": {"trophy_pay": "Horn, hide or bone. How much?", "caravan_goods": "Caravan goods, off the cart.", "winter_stock": "Winter stock. Prices are up.", "snow_closed": "Shut for the snow."},
 "shops": [
  {"id": "shop_trophy_fence", "name": "The trophy market", "scene": "sc_2_06", "who": "Noble fence", "kind": "fence", "sells": [],
   "greet": "Horns sell. Nobody asks what they were attached to.", "bought": "Pleasure. You were never here.", "no_funds": "That's not a price, that's a wish."},
  {"id": "shop_reach_post", "name": "Windborne herd post", "scene": "sc_2_07", "who": "Rhen Windmane", "kind": "post", "sells": [{"item": "herbal_salve", "price": 4}],
   "greet": "Feed, rope and salve. The Reach doesn't wait.", "bought": "Ride faster.", "no_funds": "The herd rights aren't free, and neither's salve."},
  {"id": "shop_veinworks_canteen", "name": "The Veinworks canteen", "scene": "sc_2_13", "who": "Vein runner", "kind": "stall", "sells": [{"item": "dustveil_noodles", "price": 2}],
   "greet": "Hot noodles. Don't stand in the arteries.", "bought": "Eat standing. We all do.", "no_funds": "Come back after the shift."},
 ]}
for sh in SHOPS["shops"]: check(*[v for k, v in sh.items() if isinstance(v, str)])
check(*SHOPS["strings"].values())

PROMPTS = {"interact": {"ride": "Ride", "dismount": "Dismount", "tend": "Tend", "listen": "Listen", "sit_down": "Sit down", "draw": "Draw a weapon", "tie": "Tie", "leave_flowers": "Leave flowers"},
 "menus": {"statue_found": "A white stone figure stands here.", "road_unsafe": "Out here, nobody wakes up.", "daylight_travel": "Travel in daylight.", "rhen_joined": "Rhen rides with you.",
           "well_open": "The Well is open to you.", "well_closed": "The Well is closed.", "lab_enter": "A door under the digs.", "chamber_pairs": "It answers in pairs.", "gate_holds": "The gate holds."}}
check(*PROMPTS["interact"].values(), *PROMPTS["menus"].values())

J = {}
def jr(qid, title, goal, start, done, extra=None):
    assert len(goal) <= 120, (qid, goal)
    for t in [start, done] + [e["text"] for e in (extra or [])]: assert len(t) <= 220, (qid, t)
    check(title, goal, start, done, *[e["text"] for e in (extra or [])])
    J[qid] = {"title": title, "goal": goal, "start": start, "done": done, "extra": extra or []}
jr("q_main_sc_2_01", "Household winter", "Get through the winter with the people who took you in.",
   "Winter closes two cell gates. We'll be shut in together until the thaw.",
   "Supper is late, and nobody minds. I think this is what a house is.")
jr("q_main_sc_2_02", "The open map", "Go beyond the wall. Be quick out there.",
   "Beyond the wall the roads are quiet, and there are white stone figures in the grass.",
   "The road warden told me the careful ones stay in the city. Out here I should be quick.",
   [{"if": "place=statue", "text": "One of the figures had a child's mitten tied to its wrist. Somebody still comes."}])
jr("q_main_sc_2_06", "Missing caravans", "Find out who is raiding the House routes and who buys the horns.",
   "The House route board is full of losses. Beasts took them, and somebody is selling the horns.",
   "A fence at the trophy market named a hill beyond the Veinworks. It has a cold door.",
   [{"if": "shepherd.clue_paid", "text": "I paid for the name of the hill. He pocketed the coin."},
    {"if": "shepherd.clue_threat", "text": "I told him the Guard would hear his name. He went pale."},
    {"if": "shepherd.clue_favor", "text": "I called in a favour from the Syndicate. He didn't argue."}])
jr("q_main_sc_2_07", "Rhen Windmane", "Meet Rhen on the Reach.",
   "A rider pulled me back from the White Wall. He says the Clans want to be seen.",
   "Rhen rides with me now. I still don't know what the Clans will get from the city.",
   [{"if": "companion.rhen.recruited", "text": "I said I'd ride. He said to ride faster."}])
jr("q_main_sc_2_08", "The handler", "Follow Varn's letters to a believer in Dustveil.",
   "Varn's letters name a handler in the Dustveil cells. He says she fed his sister when nobody did.",
   "I know where the bread-stamp comes from. I know who it costs.",
   [{"if": "handler.talked_down", "text": "I listened. He told me everything."},
    {"if": "handler.broken", "text": "I broke him. He named Varn, and the Guard took the girl anyway."}])
jr("q_main_sc_2_09", "The Listening Well", "Decide what you owe the hooded child's people.",
   "An elder in Warrenrow says I owe one of theirs a breath. I know whose.",
   "The Well has an answer for me. I'll know if it was the right one in the morning.",
   [{"if": "ws.rf.state=open", "text": "The Well is open to me. I'm to come down when I need to."},
    {"if": "ws.rf.state=closed", "text": "They'll move what they can before the Guard comes. I couldn't stop that."},
    {"if": "ws.rf.state=still_hidden", "text": "I'm to forget. It's harder than it sounds."},
    {"if": "ws.rf.state=sold", "text": "I sold the map. By morning the tunnel was empty."}])
jr("q_main_sc_2_10", "The Mender's lab", "Go down under the Warrenrow digs.",
   "There's a lab under the digs, and a man who says it hurts less than it did.",
   "He gave a wolf a shape. Then he stepped back into the tank.")
jr("q_main_sc_2_11", "Who you house", "Bring your parent home. Choose how.",
   "A note under the door. My parent, for the Shepherd's map, tonight, at the cold door.",
   "My parent is home. I'll know what it cost when the morning comes.",
   [{"if": "house.ransom_paid", "text": "I paid what they asked. The parent came home shaking and alive."},
    {"if": "house.rescued", "text": "I went in at the cold door. The parent walked out with me."},
    {"if": "house.traded_lead", "text": "A cell will be raided by morning, and I put it there."},
    {"if": "house.traded_family", "text": "My parent is home. Two streets over, a door was kicked in before dawn."}])
jr("q_main_sc_2_12", "The Preview Chamber", "Answer in pairs.",
   "A chamber under the Crucible. It answers in pairs: hot and cold, push and pull.",
   "I did it under pressure. I didn't argue with it.")
jr("q_main_sc_2_13", "The crane line", "Use the pylons.",
   "The pylons along the crane line still hold charge. A runner told me to use theirs.",
   "I'm still in one piece. The pylons are warm.")
jr("q_main_sc_2_14", "The Spine gate", "Hold the gate while the road empties.",
   "Civilians are coming up the road and the Beasts are right behind them. Kessel stood at the back.",
   "The gate held. I'm not sure what it cost.",
   [{"if": "road.gift3.lantern", "text": "I covered the last cart through."},
    {"if": "road.gift3.iron", "text": "I charged into the flock. They broke."},
    {"if": "choke3.gate_closed_early", "text": "I closed the gate with them still outside."}])
jr("q_lab_volt", "Stormheart", "Walk the circuits. Don't rush.",
   "Under Thunder's Crown, a door that remembers a rider. Rhen says it makes you do everything twice.",
   "A young King tested every switch twice, and a Windborne rider walked beside him. I'm not sure how that ends.")
jr("q_lab_aqua", "The Shallows", "Heal what the tide gave back.",
   "In the Shallows the water is dark and a pale shape lies beneath it. Black runs from five sores along its side.",
   "It isn't angry. It's hurting. Whatever the sores were, the tide took them.")
jr("q_lab_thrum", "Ironroot Cathedral", "Give what the room asks.",
   "A door that rings: leave what you came with. The trees bend apart when I do.",
   "The last ring died away, and the tree was quiet for the first time in nine hundred years.")

def dump(name, about, body):
    out = {"schemaVersion": 1, "status": "DRAFT", "draft": True, "about": about, "source": "Claude/scripts/act2_text.py (story thread)"}
    out.update(body)
    p = os.path.join(HERE, "text", name + ".json")
    open(p, "w").write("{\n  // [DRAFT - Claude] " + about + "\n" + json.dumps(out, indent=1, ensure_ascii=False)[1:] + "\n")
    if os.path.isdir(MIRROR + "/scripts/text"): shutil.copy(p, MIRROR + "/scripts/text/")
dump("signs_act2", "Signs, notices, notes, plaques and labyrinth inscriptions for Act 2 (winter, the open map, Dustveil, Warrenrow, the Veinworks, the Spine gate, Volt, Aqua and Thrum). Each text line is 44 characters or fewer.", {"signs": S})
dump("shops_act2", "Shop and service strings for Act 2.", SHOPS)
dump("prompts_act2", "HUD and menu strings Act 2 needs beyond ui.json and prompts.json.", PROMPTS)
dump("journal_act2", "One journal entry set per Act 2 quest. Same format as journal.json.", {"quests": J})

kinds = {}
for s in S: kinds[s["kind"]] = kinds.get(s["kind"], 0) + 1
rows = ["| Id | Scene | Kind | Where | Text |", "|---|---|---|---|---|"] + [f"| `{s['id']}` | {s['scene']} | {s['kind']} | {s['where']} | {' / '.join(s['text'])} |" for s in S]
doc = f"""POSITION Act 2 environmental text v1 (Claude): OPTION, paper only. The signs, notices, notes, plaques, labyrinth inscriptions (Volt, Aqua, Thrum), shop and menu strings, and a journal entry for each Act 2 quest. Same rules as the slice set. Luna owns final wording. Only Oriid approves.

# Act 2 environmental text v1 (DRAFT)

Claude · 2026-12-02. Data: `Claude/scripts/text/signs_act2.json`, `shops_act2.json`, `prompts_act2.json`, `journal_act2.json`. Generated by `Claude/scripts/act2_text.py`. The slice set is `Claude/story/Slice_environmental_text_v1_OPTION.md`.

| Table | Count |
|---|---|
| `signs_act2.json` | {len(S)} ({", ".join(f"{v} {k}" for k, v in sorted(kinds.items()))}) |
| `shops_act2.json` | {len(SHOPS['shops'])} shops, {len(SHOPS['strings'])} shared strings |
| `prompts_act2.json` | {len(PROMPTS['interact'])} verbs, {len(PROMPTS['menus'])} menu strings |
| `journal_act2.json` | {len(J)} quests (11 main scenes and the three labyrinths) |

## Notes for systems and the game thread

1. Journal extras wait only on flags the talk already sets (`handler.talked_down`, `ws.rf.state=...`, `house.*`, `road.gift3.*`, `choke3.gate_closed_early`, `shepherd.clue_*`, `companion.rhen.recruited`). The one exception is `place=statue`: the game fires it the first time the player stands beside a white stone figure.
2. The Heart meter is never named in any entry. An entry says what the player did, not what it counted for.
3. `shop_reach_post` sells the herbal salve at 4 marks as a stand-in price. Systems owns prices.
4. Labyrinth inscriptions are short and never name their virtue: "Everything twice. Nothing rushed." (Volt), "Mind the wounded." (Aqua), "Give. Then begin again." (Thrum).

## All signs

{chr(10).join(rows)}
"""
open(os.path.join(ROOT, "story", "Act2_environmental_text_v1_OPTION.md"), "w").write(doc)
if os.path.isdir(MIRROR + "/story"): shutil.copy(os.path.join(ROOT, "story", "Act2_environmental_text_v1_OPTION.md"), MIRROR + "/story/")
print(len(S), "signs", len(SHOPS["shops"]), "shops", len(J), "journal sets")
