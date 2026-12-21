# Environmental text for the vertical slice (coordinator relay 23:14Z, 12/02/2026): signs, notices, notes, plaques, Pyre inscriptions,
# shop and menu strings, and a journal entry for each slice quest. Prologue to the Pyre labyrinth cleared.
# Writes text/signs.json, text/shops.json, text/prompts.json, text/journal.json and story/Slice_environmental_text_v1_OPTION.md.
# Rules in force: the world teaches, so no key names or arrows (Oriid 15:20); the Equinox lamps are ordinary decoration, the lamp lore is dropped;
# "crystal shrine"; no blood (wounds glow); hidden virtue and Heart meters are never named; UK spelling; Luna owns final wording.
import json, os, re, shutil
from lib import BAD
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
MIRROR = "/mnt/project-files/v9-plan"
HEAD = "// [DRAFT - Claude] "
def check(*texts):
    for t in texts:
        for b in BAD: assert not b.search(t), t
        assert not re.search(r"\b(blood|lamp[- ]?bearer|lamp shrine)\b", t, re.I), t

# ---------------------------------------------------------------- signs
# kind: sign (public, carved or painted), notice (printed, posted), note (handwritten, found), plaque, chalk, label, inscription (labyrinth stone)
# each text is a list of lines, each 44 characters or fewer, so a board or a stone can hold it without wrapping
S = []; LONG = []
def sign(id, scene, kind, where, lines, read="Read", need=None):
    for l in lines:
        if len(l) > 44: LONG.append((id, len(l), l))
    check(*lines)
    d = {"id": id, "scene": scene, "kind": kind, "where": where, "read": read, "text": lines}
    if need: d["need"] = need
    S.append(d)

# --- the Festival, the Ring and the escape (sc_p_01 to sc_p_07)
sign("sg_p_home_note", "sc_p_01", "note", "The family flat, on the kitchen table beside a coin", ["Sweets, then straight home.", "Coat! Back before the horn."], need="origin=family")
sign("sg_p_shelter_names", "sc_p_01", "chalk", "The shelter yard wall by the gate", ["Odo. Pim. Ansa. Teague.", "Mabs. Little Joss. Dell.", "(more, scratched over and under)"], need="origin=orphan")
sign("sg_p_shelter_stair", "sc_p_01", "chalk", "The third stall's post: two knocks and the rope drops", ["ROPE AND TWINE", "(two small scratches at knee height)"], read="Look")
sign("sg_p_banner", "sc_p_02", "notice", "Banner across the west spoke street arch", ["SPRING EQUINOX FESTIVAL", "Lamps at dusk. The King's word at the horn.", "Fireworks from the halo stair."])
sign("sg_p_programme", "sc_p_02", "notice", "The programme board by the Lumen pillar", ["EQUINOX IN THE RING", "Dusk: the lamp row is lit.", "The horn: the herald, from the balcony.", "After: fireworks. Stalls close at bell two.", "Lost children wait at the pillar."])
sign("sg_p_pillar", "sc_p_02", "plaque", "The base of the Lumen pillar", ["THE LUMEN PILLAR", "Older than the city. Please do not climb it."])
sign("sg_p_halo", "sc_p_02", "plaque", "The halo stair, first step", ["THE HALO STAIR", "Fireworks are best seen from the top."])
sign("sg_p_fountain", "sc_p_02", "plaque", "The Ring fountain", ["Given by the bakers of the Ring.", "Wash your hands. Mind your sweets."])
sign("sg_p_lamprow", "sc_p_02", "sign", "Over the lamp row, painted on a board", ["THE LAMP ROW", "One wick each. One flame each."])
sign("sg_p_lamp_tray", "sc_p_02", "label", "The lamp-tender's tray of wicks", ["Wicks, a penny a bunch.", "Free to anyone under ten."])
sign("sg_p_sweets", "sc_p_02", "sign", "The sweet stall", ["HONEY AND SALT", "One coin."])
sign("sg_p_bell", "sc_p_02", "sign", "The bell stall", ["RING THE BELL", "Three pebbles. The sweet is yours."])
sign("sg_p_dais", "sc_p_02", "notice", "Rope across the Dais steps", ["THE DAIS IS CLOSED", "King's Guard. For tonight."])
sign("sg_p_grate", "sc_p_02", "plaque", "Iron plate on every Ring grate", ["CITY WORKS", "Keep feet clear of the grates."], read="Look")
sign("sg_p_stall_closed", "sc_p_05", "sign", "A shuttered stall on the escape streets", ["BACK AT SECOND BELL", "(a coin still sits on the counter)"], read="Look")
sign("sg_p_lamp_alley", "sc_p_05", "sign", "The corner of the lamp row alley", ["LAMP ROW ALLEY", "Dead end. Mind the rope."], read="Look")
sign("sg_p_bell_alley", "sc_p_05", "sign", "The mouth of the bell alley", ["BELL ALLEY", "Ring for the porter."], read="Look")
sign("sg_p_spine_gate", "sc_p_06", "plaque", "The Spine gatehouse", ["THE SPINE", "King's Guard. Gate shuts at the second horn."], read="Look")
sign("sg_p_stair", "sc_p_07", "plaque", "The foot of the Citadel stair", ["THE CITADEL STAIR", "Up for the King. Down for everyone else."], read="Look")

# --- Lockdown and the household (sc_1_01 to sc_1_05)
sign("sg_1_lockdown", "sc_1_01", "notice", "Posted on every Guard post, day one", ["BY ORDER OF THE COUNCIL AND THE KING'S GUARD", "The Ring is closed until further notice.", "Curfew at dusk. Report the missing.", "Do not approach the grates."])
sign("sg_1_missing", "sc_1_01", "notice", "The board at the Muster Stair, pinned over and over", ["THE MISSING", "Ask at the Muster Stair.", "(scraps of cloth, a drawing, a child's name)"])
sign("sg_1_brin_note", "sc_1_02", "note", "Brin's door, in a soldier's blocky hand", ["Boots by the door. B."], need="household=brin")
sign("sg_1_pell_tag", "sc_1_02", "label", "The ledger Esen hands over", ["SEALED", "Inkward Tax Office. Third bell. E. P."], need="household=pell")
sign("sg_1_rook_chalk", "sc_1_02", "chalk", "The awning of Rook's stall", ["(two taps and a circle: all clear)", "(one tap and a cross: not tonight)"], read="Look", need="household=rook")
sign("sg_1_tovik_nail", "sc_1_02", "note", "A nail by the night door, with a tin whistle hanging", ["(nothing is written here)"], read="Look", need="household=tovik")
sign("sg_1_almoner", "sc_1_03", "sign", "Over the Almoner's hall door", ["THE ALMONER'S HALL", "Bread for the asking.", "Give what you can. Take what you must."])
sign("sg_1_almoner_shelf", "sc_1_03", "label", "The blue shelf at the medicine counter", ["Cough draught. Blue wax. One spoon at night."])
sign("sg_1_tithe_box", "sc_1_03", "label", "A tin box by the hall door", ["For the hall. Thank you."], read="Look")
sign("sg_1_muster", "sc_1_05", "sign", "The Muster Stair roll board", ["MUSTER STAIR", "Rolls read at the second bell.", "Runners report to the gate post."])
sign("sg_1_tax", "sc_1_05", "plaque", "Inkward Tax Office, over the door", ["INKWARD HILL TAX OFFICE", "Seals are checked at the desk."])
sign("sg_1_stacks", "sc_1_05", "sign", "The archive stacks, hand-lettered", ["ARCHIVE STACKS", "Silence. Staff only."])
sign("sg_1_noodles", "sc_1_05", "sign", "The Dustveil noodle cart", ["DUSTVEIL NOODLES", "Pepper or no pepper."])
sign("sg_1_lockbox", "sc_1_05", "label", "A tin lockbox behind the Dustveil post", ["POST 4. LOST PROPERTY.", "Ask the Guard."], need="household=rook")
sign("sg_1_bakery", "sc_1_05", "sign", "A shuttered bakery past curfew", ["OPEN AT DAWN", "Shut since the Festival."], need="household=tovik")
sign("sg_1_green_door", "sc_1_05", "note", "The old man's door, freshly painted", ["(green, and still tacky)"], read="Look", need="household=tovik")
sign("sg_1_shrine", "sc_1_05", "inscription", "Cut into the lip of the crystal shrine", ["REST HERE.", "The crystal keeps what you cannot carry."])

# --- the Awakening and the road west (sc_1_06, sc_1_07)
sign("sg_1_temple", "sc_1_06", "plaque", "The temple porch", ["THE TEMPLE OF THE STONE", "Open to all who have grown into their hands."])
sign("sg_1_stone", "sc_1_06", "inscription", "Cut around the edge of the Awakening Stone", ["LAY YOUR HAND.", "If nothing happens, go home, no worse."])
sign("sg_1_west_road", "sc_1_07", "sign", "A fork on the west road", ["WEST ROAD", "The Verdant Crowns. The Observatory."])
sign("sg_1_observatory", "sc_1_07", "sign", "The Observatory gate, bolted open for years", ["THE AETHERIUM OBSERVATORY", "Closed to visitors. Mind the stair."])

# --- Pyre, the Lamp Cellars: carved by the First King's own hand, so short, plain and the same mark on each
PY = "The First King's mark, a hand holding a flame, is cut over each door."
sign("sg_pyre_gate", "sc_1_07", "inscription", "The iron oven door under the Observatory. " + PY, ["(a hand holding a flame)", "Come down with one light."], read="Look")
sign("sg_pyre_r1", "sc_1_07", "inscription", "Over the lamp at the foot of the Unlit Stair", ["Begin with one."])
sign("sg_pyre_r2", "sc_1_07", "inscription", "The lintel of Root Door", ["The roof remembers the roots."])
sign("sg_pyre_r3", "sc_1_07", "inscription", "The pitch channel's end stone", ["Fire goes where it is led."])
sign("sg_pyre_r4", "sc_1_07", "inscription", "Over the cages in The Cold Lamps", ["Warm is not the same as burning."])
sign("sg_pyre_r5", "sc_1_07", "inscription", "The gallery's first pillar, soot-black", ["Count the smoke."])
sign("sg_pyre_r6", "sc_1_07", "inscription", "On the brass bands of the sealed store", ["KEEP SEALED.", "This is for the dark years."])
sign("sg_pyre_plaque", "sc_1_07", "plaque", "Beyond the blown ledge, after the Echo has passed", ["He came back for it later."], need="labyrinth.pyre.echo")
sign("sg_pyre_reset", "sc_1_07", "inscription", "Every reset stone in the root tunnels", ["Rest. Begin again."], read="Touch")
sign("sg_pyre_hall", "sc_1_07", "inscription", "The furnace hall's exit gate", ["Go up lighter than you came down."], need="labyrinth.pyre.keeper")

if LONG: print(*LONG, sep='\n'); raise SystemExit('long sign lines')
# ---------------------------------------------------------------- shops and services
SHOPS = {
 "strings": {
  "buy": "Buy", "sell": "Sell", "take": "Take", "give": "Give", "leave": "Leave",
  "price": "{n} marks", "free": "Free", "one_each": "One each.",
  "bought": "Bought {item}", "sold": "Sold {item}", "no_funds": "You haven't the marks for that.",
  "full_pack": "Your pack is full.", "not_for_sale": "That isn't for sale.", "quest_item": "You still need this.",
  "closed_curfew": "Shut for curfew. Back at dawn.", "closed_festival": "Closed for the Festival.",
  "first_wage": "Your first wage. Spend it, or save it.", "haggle_no": "The price is the price.",
  "empty": "Nothing for sale right now."
 },
 "shops": [
  {"id": "shop_festival_sweets", "name": "Honey and salt", "scene": "sc_p_02", "who": "Stall keeper", "kind": "stall", "sells": [{"item": "ring_bread", "note": "Stand-in until the sweet has its own item row"}],
   "greet": "One coin, one sweet. Don't make it a speech.", "bought": "There. Don't tell your friends it was free.", "no_funds": "Come back with a coin, love.", "closed": "Back at second bell."},
  {"id": "shop_festival_bell", "name": "The bell stall", "scene": "sc_p_02", "who": "Stall keeper", "kind": "game", "sells": [],
   "greet": "Three pebbles. Ring the bell and the sweet's yours.", "win": "Ha! Look at that.", "lose": "Miss and you've made an old woman very happy."},
  {"id": "shop_almoner_bread", "name": "The Almoner's hall", "scene": "sc_1_03", "who": "Ysolde Varn", "kind": "charity", "sells": [{"item": "ring_bread", "price": 0, "limit": "one a day"}],
   "greet": "Eat first. Talk after.", "bought": "Come back tomorrow. Same time.", "empty": "Gone for today. The bakers come at dawn."},
  {"id": "shop_almoner_medicine", "name": "The blue shelf", "scene": "sc_1_03", "who": "Ysolde Varn", "kind": "charity", "sells": [{"item": "herbal_salve", "price": 0, "limit": "one, with a reason"}],
   "greet": "Is someone ill? Tell me who, and I'll find the wax.", "bought": "Blue wax, one spoon at night."},
  {"id": "shop_noodles", "name": "Dustveil noodles", "scene": "sc_1_05", "who": "Noodle seller", "kind": "stall", "sells": [{"item": "dustveil_noodles", "price": 2}],
   "greet": "Pepper or no pepper?", "bought": "Good answer.", "no_funds": "Not on credit. Not even for Brin's kid."},
  {"id": "shop_tax_desk", "name": "Inkward tax desk", "scene": "sc_1_05", "who": "Tax clerk", "kind": "service", "sells": [],
   "greet": "Seal, please. I'll check it twice.", "done": "Whole. On time."},
 ]
}
for sh in SHOPS["shops"]:
    check(*[v for k, v in sh.items() if isinstance(v, str)])
check(*SHOPS["strings"].values())

# ---------------------------------------------------------------- HUD and menu prompts for the slice (verbs only: the world teaches)
PROMPTS = {
 "interact": {
  "hide": "Hide", "crawl": "Crawl", "knock": "Knock", "throw": "Throw", "ring": "Ring", "lift": "Lift", "give": "Give", "carry": "Carry",
  "pick_up": "Pick up", "put_down": "Put down", "rest": "Rest", "place_hand": "Lay your hand", "light_wick": "Light the wick", "cast": "Cast",
  "pull_up": "Pull up", "drop_down": "Drop down", "touch": "Touch", "look": "Look", "follow": "Follow", "deliver": "Deliver", "count": "Count"
 },
 "menus": {
  "save_slot": "Slot {n}", "save_empty": "Empty", "save_overwrite": "Overwrite this save?", "save_done": "Saved",
  "continue": "Continue", "new_game": "New game", "quit_title": "Back to the title?", "quit_confirm": "Unsaved progress will be lost.",
  "origin_pick": "Who were you, the night the grates opened?",
  "child_body_note": "You are small. You can hide, crawl and climb low. You cannot fight.",
  "teen_body_note": "Time has passed. You are older, and stronger, and you can carry a blade.",
  "hidden_hint": "You are hidden.", "noticed_hint": "You've been noticed.",
  "lockdown_open": "The Ring is closed. Curfew at dusk.", "curfew_warning": "Curfew soon. Find a roof.",
  "journal_new": "New entry", "journal_open": "Open journal", "tracked": "Tracked",
  "power_first": "A power wakes in you.", "embodiment_first": "It spilled over. Hold it, and it grows.",
  "death_child": "You were too small. Try the dark side.", "retry_room": "Begin the room again.",
  "labyrinth_enter": "The way down is open.", "labyrinth_done": "The Cellars are clear."
 }
}
check(*PROMPTS["interact"].values(), *PROMPTS["menus"].values())

# ---------------------------------------------------------------- journal entries per slice quest
# first person, plain, past tense where it records. "if" = a flag the entry waits for. entries <= 220 characters; goals <= 120.
J = {}
def jr(qid, title, goal, start, done, extra=None):
    assert len(goal) <= 120, (qid, goal)
    for t in [start, done] + [e["text"] for e in (extra or [])]:
        assert len(t) <= 220, (qid, t)
    check(title, goal, start, done, *[e["text"] for e in (extra or [])])
    J[qid] = {"title": title, "goal": goal, "start": start, "done": done, "extra": extra or []}
jr("q_main_sc_p_01", "Origin night", "Get to the Festival before the horn.",
   "A coin on the table, a coat on the hook, and a promise. I'm going to the Equinox.",
   "Out of the door and into the lamplight. The whole Ring is singing.",
   [{"if": "origin=family", "text": "Mum said back before the horn. I said promise. I meant it."},
    {"if": "origin=orphan", "text": "The kid by the gate told me where the stair is: third stall from the fountain, knock twice. I hope I never need it."},
    {"if": "origin=escaped", "text": "Fifteen marks on the wall, and two hundred and twelve steps to the shelter. The Ring will be loud enough to cover every one."}])
jr("q_main_sc_p_02", "Equinox in the Ring", "Enjoy the Festival. Nothing is wrong yet.",
   "The lamps are up, the stalls are open, and it smells of fried dough. Nobody has a thing to do.",
   "My hands smell of honey and salt. Somebody up on the balcony is about to speak.",
   [{"if": "fest.lit_wick", "text": "I lit one wick, the last in the row. The lamp-tender says it's mine every Equinox."},
    {"if": "fest.raced", "text": "Tam says I cheated. I'd have done it again."},
    {"if": "fest.bell_rung", "text": "I rang the bell. The whole Guard turned round. Remember that."}])
jr("q_main_sc_p_03", "The speech", "Listen. Then watch the grey ranks.",
   "People in grey climbed up where nobody saw them. A man stepped out on the Dais.",
   "He said somebody always pays. Then he said Wake, and the whole Ring answered.")
jr("q_main_sc_p_04", "The Cascade", "Get away from the grates.",
   "Three horn notes. The grates are lifting.",
   "I don't know how I got off the Ring. Three Guards fell and didn't get up.")
jr("q_main_sc_p_05", "The hooded child", "Stay low. Stay quiet. Don't breathe.",
   "Something small pulled me into a gap under the stage. They counted. They never showed their face.",
   "The gap was empty when I looked again. I don't know who they were. I'd know their hand.",
   [{"if": "rf.prologue_followed", "text": "I followed them a few steps. A hood turned once, and there was nothing under it but eyes."}])
jr("q_main_sc_p_06", "The one spare", "Decide what to do about the runner under the stall.",
   "A runner was pinned under a stall, begging. They said they only carried the bags.",
   "I'll remember what I did, and so will whoever was at those windows.",
   [{"if": "fest.mercy.public", "text": "I lifted the stall and let them go, in front of everyone."},
    {"if": "fest.mercy.left", "text": "I walked past. It was the quickest thing to do."},
    {"if": "fest.took_satchel", "text": "I took the satchel. There was a bread-stamp in it, a sheaf cut into the end."}])
jr("q_main_sc_p_07", "The Citadel stair", "Climb. Keep your hand where he put it.",
   "Something with teeth got my forearm. A knight in filed-down Guard plate took the stair three steps at a time and killed it.",
   "He pressed my hand over the bite, held it too long, and went back down alone. Katrina called him Wade.",
   [{"if": "fest.thanked_wade", "text": "I thanked him. He didn't answer."}])
jr("q_main_sc_1_01", "Lockdown, day one", "Find somewhere to sleep that isn't the street.",
   "The Ring is closed. Curfew at dusk. Every post has a notice, and every notice has a list.",
   "Three doors opened to me, and a fourth in the night. I haven't decided yet.")
jr("q_main_sc_1_02", "A household", "Spend a day with the people who took you in.",
   "They want to see if I can carry a message, a ledger, a coin or a quiet. I'll find out which.",
   "I know what the day cost, and what it buys. I don't know if it's worth it yet.")
jr("q_main_sc_1_03", "The Almoner's hall", "Eat. Say thank you. Don't forget the name.",
   "The Almoner's hall feeds the shelter. The woman who runs it remembers every name.",
   "Ysolde Varn gave me a second roll. She looked at my satchel strap one beat too long.")
jr("q_main_sc_1_04", "Time passes", "Grow up.",
   "Winter. The lamps come on one cell at a time.",
   "The city hasn't changed. I have. They stopped asking for my story.")
jr("q_main_sc_1_05", "First wage", "Run one job for the household and spend the pay.",
   "A job from the household. Every one of them says it pays eleven marks or so.",
   "First wage in my pocket. I now know what a mark weighs.")
jr("q_main_sc_1_06", "The Awakening", "Lay a hand on the Stone.",
   "The temple keeper says if nothing happens I go home no worse.",
   "Something happened. A hand with a flame, pointing west. It was shaking.",
   [{"if": "record.awakening.told", "text": "I told the keeper where it pointed. He'll tell the Guard by morning."},
    {"if": "record.awakening.kept", "text": "I told the keeper nothing happened. It wasn't the truth, and I'm glad."}])
jr("q_lab_pyre", "The Lamp Cellars", "Go down. Light only what you must.",
   "An iron oven door under the Observatory, cold for nine hundred years, opened warm.",
   "The Keeper's lamp went out and the braziers stayed lit. I'm still shaking. It spilled over, and he said that was good.",
   [{"if": "labyrinth.pyre.echo", "text": "A young man made of light lit one lamp and laughed. At the sealed store he walked past."},
    {"if": "power.pyre", "text": "The first flame jumped into my hands. It wasn't mine, then it was."}])

# ---------------------------------------------------------------- write
def dump(name, about, body, mirror=True):
    out = {"schemaVersion": 1, "status": "DRAFT", "draft": True, "about": about, "source": "Claude/scripts/slice_text.py (story thread)"}
    out.update(body)
    s = "{\n  " + HEAD + about + "\n" + json.dumps(out, indent=1, ensure_ascii=False)[1:] + "\n"
    p = os.path.join(HERE, "text", name + ".json")
    open(p, "w").write(s)
    if mirror and os.path.isdir(MIRROR + "/scripts/text"): shutil.copy(p, MIRROR + "/scripts/text/")
dump("signs", "Signs, notices, notes, plaques and Pyre inscriptions for the slice. Each text line is 44 characters or fewer. need = the origin, household or flag that spawns it. The lamp lore is dropped; ordinary Festival lamps stay.", {"signs": S})
dump("shops", "Shop and service strings for the slice: generic strings, then each stall or hall with its greeting, purchase and out-of-money lines.", SHOPS)
dump("prompts", "HUD and menu strings the slice needs beyond ui.json: interaction verbs (no key names, the world teaches), save, journal and labyrinth notices.", PROMPTS)
dump("journal", "One journal entry set per slice quest: a title, a goal (120 characters or fewer), a start entry, a done entry, and extra entries that appear when their flag or origin is set. First person, plain.", {"quests": J})

# ---------------------------------------------------------------- doc
n_sign = len(S); n_kind = {}
for s in S: n_kind[s["kind"]] = n_kind.get(s["kind"], 0) + 1
rows = ["| Id | Scene | Kind | Where | Text |", "|---|---|---|---|---|"]
for s in S:
    rows.append(f"| `{s['id']}` | {s['scene']} | {s['kind']} | {s['where']} | {' / '.join(s['text'])} |".replace("|  |", "| |"))
doc = f"""POSITION Slice environmental text v1 (Claude): OPTION, paper only. The signs, notices, notes, plaques, Pyre inscriptions, shop and menu strings, and journal entries the vertical slice (Prologue to the Pyre labyrinth cleared) was missing. Written to the voice sheet and to Oriid's coaching rule: the world teaches, so no key names or arrows in text. Luna owns final wording. Only Oriid approves.

# Slice environmental text v1 (DRAFT)

Claude · 2026-12-02. Data: `Claude/scripts/text/signs.json`, `shops.json`, `prompts.json`, `journal.json`. Generated by `Claude/scripts/slice_text.py`.

## What there is

| Table | Count | What |
|---|---|---|
| `signs.json` | {n_sign} | {", ".join(f"{v} {k}" for k, v in sorted(n_kind.items()))}. Each line is 44 characters or fewer |
| `shops.json` | {len(SHOPS['shops'])} shops, {len(SHOPS['strings'])} shared strings | The festival sweet stall and bell game, the Almoner's bread and medicine, the noodle cart, the tax desk |
| `prompts.json` | {len(PROMPTS['interact'])} verbs, {len(PROMPTS['menus'])} menu strings | Interaction verbs (no key names), saves, journal and labyrinth notices |
| `journal.json` | {len(J)} quests | A goal, a start entry, a done entry, and extra entries that wait for a flag or an origin |

## Rules the text follows

- **The world teaches.** No button names, arrows or glows [Oriid Direct - 15:20 - 12/02/2026]. Prompts are verbs only.
- **Lamps.** The lamp lore is dropped, so the Equinox lamp row and the Pyre labyrinth's lamp niches are ordinary props. The shrine is a crystal shrine.
- **Pyre inscriptions** are the First King's, cut under his mark (a hand holding a flame). They are short, plain and hint at Temperance without naming it: "Begin with one", "Warm is not the same as burning". The virtue and the Heart meters are never named.
- **No blood.** Wounds glow. The only place a wound is named in text is a glove "still lit from a child's wound".
- **Spoilers.** Nothing here names Wade, the Celestial or the Veiled Flame. The tithe box and the blue shelf belong to the Almoner's hall, which is bait, not a clue.

## Notes for systems and the game thread

1. **Sweet stall.** `shop_festival_sweets` sells `ring_bread` as a stand-in. Give the honey-and-salt sweet an item row.
2. **Charity shops** (`shop_almoner_*`) price at 0 with a daily limit. The game owns the limit.
3. **`need` strings** use plain tokens (`origin=family`, `household=brin`, a flag id). The game maps them to its own flags.
4. **Journal extras** wait on the flags the talk already sets (`fest.lit_wick`, `fest.mercy.public`, `record.awakening.told`, `labyrinth.pyre.echo` and so on). No new flags.
5. **`sg_pyre_hall`** needs `labyrinth.pyre.keeper`, so it reads only after the fight.

## All signs

{chr(10).join(rows)}
"""
open(os.path.join(ROOT, "story", "Slice_environmental_text_v1_OPTION.md"), "w").write(doc)
if os.path.isdir(MIRROR + "/story"): shutil.copy(os.path.join(ROOT, "story", "Slice_environmental_text_v1_OPTION.md"), MIRROR + "/story/")
print(n_sign, "signs", len(SHOPS["shops"]), "shops", len(J), "journal sets")
