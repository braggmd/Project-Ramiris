# Line-polish pass (coordinator relay 23:14Z, 12/02/2026). Run it LAST, after the generators and before quests.py / voice.py / import_set.py.
# 1. OVERRIDES: voice fixes from the voice direction sheet. Narration filed under a character's name moves to Narration, mixed lines split into
#    a spoken node and a narration node, shared parent lines get each parent's own sound, a stray "blood" goes (wounds glow, Oriid 12/02).
# 2. AUTO-SPLIT: any line over the 84-character subtitle cue becomes a chain of nodes (same speaker), split at sentence breaks, then clause breaks.
#    The first chunk keeps the node id, so every goto and next elsewhere still lands. Options and next move to the last chunk.
# Idempotent: an override is skipped once its first new node exists; a split line is no longer over the limit.
# Usage: python3 polish.py [slice|act2|all|everything]   (all = slice and Act 2; everything = every talk folder)
import json, os, re, glob, sys, shutil
HERE = os.path.dirname(os.path.abspath(__file__))
MIRROR = "/mnt/project-files/v9-plan/scripts"
LIMIT = 84
NAR = "Narration"

def load(p):
    raw = open(p).read()
    com = next((l for l in raw.split("\n") if l.strip().startswith("//")), "  // [DRAFT - Claude]")
    d = json.loads(re.sub(r'^\s*//.*$', '', raw, flags=re.M))
    return com.strip(), d
def save(p, com, d):
    body = json.dumps(d, indent=2, ensure_ascii=False)
    open(p, "w").write("{\n  " + com + "\n" + body[2:] + "\n")

# ---------- 1. voice overrides: (file id, node id) -> list of (who, line); who-only change = [(who, None)] ----------
def only(who): return [(who, None)]
OV = {
 # the Prologue: narration filed under a character's name
 ("pro_hooded", "follow"): only(NAR), ("pro_hooded", "stay"): only(NAR),
 ("pro_spare", "helped"): only(NAR), ("pro_spare", "left"): only(NAR), ("pro_spare", "took"): only(NAR),
 ("pro_stair", "wound"): only(NAR), ("pro_stair", "pause"): only(NAR),
 # parents: each household sounds like itself (voice sheet: Brin gruff and steady, Esen brisk, Rook answers with questions, Tovik near-silent)
 ("a1_door_brin", "taste"): [("Brin Calder", "A day, then. It costs sweat. It buys a place on the Muster Stair roll.")],
 ("a1_door_brin", "walk"): [("Brin Calder", "Shelter's open till curfew. Don't be last in line. Last in line is where I'd find you.")],
 ("a1_door_pell", "taste"): [("Esen Pell", "A day. It costs your afternoons. It buys a desk and a ledger clasp.")],
 ("a1_door_pell", "commit"): [("Esen Pell", "Then you're on the books. Shoes by the door, paired. I will check.")],
 ("a1_door_pell", "walk"): [("Esen Pell", "The shelter keeps a list. Be early, and be on it.")],
 ("a1_door_rook", "taste"): [("Rook Vane", "A day, then. What does it cost? You'll find out. It buys the stall that hid you, and a door below it.")],
 ("a1_door_rook", "commit"): [("Rook Vane", "Then you're mine. Don't tell anyone. Who would you tell?")],
 ("a1_door_rook", "walk"): [("Rook Vane", "Shelter's open till curfew. Late kids get noticed. Do you want to be noticed?")],
 ("a1_door_tovik", "taste"): [("Tovik Reed", "A day. It costs sleep. It buys the night door.")],
 ("a1_door_tovik", "commit"): [(NAR, "Tovik whistles once, low."), ("Tovik Reed", "Stay.")],
 ("a1_door_tovik", "walk"): [("Tovik Reed", "Shelter's open till curfew. Go.")],
 # the skip: the shared line is narration; Tovik's memory loses the word the game never shows
 ("a1_skip_brin", "f2"): only(NAR), ("a1_skip_pell", "f2"): only(NAR), ("a1_skip_rook", "f2"): only(NAR), ("a1_skip_tovik", "f2"): only(NAR),
 ("a1_skip_tovik", "f3"): [("Tovik Reed", "A man in armour left the Ring that night, his glove still lit from a child's wound. He looked sorry.")],
 # the street job tests
 ("a1_plaza_word_test", "keep"): [("Buyer", "Your loss."), (NAR, "He spits, and the street lets you through.")],
 ("a1_plaza_word_test", "sell"): only(NAR), ("a1_plaza_word_test", "drop"): only(NAR),
 ("a1_varn_hall", "thanks"): only(NAR), ("a1_varn_hall", "stamp"): only(NAR),
 ("a1_varn_hall", "roll"): [(NAR, "She hands you a second roll."), ("Ysolde Varn", "Come back tomorrow. Same time.")],
 ("a1_job_tovik", "whistle"): only(NAR),
 ("a1_job_tovik_pay", "door"): [("Old man's daughter", "It was the green door. Thank you. He'd have frozen."), (NAR, "She takes him in, then comes back with a purse. Twelve marks.")],
 ("a1_job_tovik_pay", "tovik"): only(NAR),
 ("a1_awaken", "vision"): only(NAR),
 ("a1_awaken", "kept"): [(NAR, "He looks at your hand, then at the stone, which is still warm."), ("Temple keeper", "Go home, then.")],
 # Pyre
 ("lab_pyre_keeper", "l1"): only(NAR),
 # Wade has one spoken line in the whole game, "I'm home." (voice sheet). Everything else he does is a gesture.
 ("emb_comp_wade", "a"): [(NAR, "Wade looks at the light running off your arms, then at the dark ahead. He shakes his head once: pretty is not enough.")],
 # mixed lines the narration rule cannot see
 ("rm_rhen_spark", "n0"): only(NAR), ("rm_saiya_spark", "n0"): only(NAR), ("rm_kaelin_spark", "n0"): only(NAR),
 ("fw_wade_claimed", "n0"): only(NAR),
 ("rm_saiya_spark", "n1"): [(NAR, "She lets you. She doesn't look up."), ("Saiya", "You'd make a terrible merchant. You're honest about the wrong things.")],
 ("pq_wade_3", "show"): [(NAR, "Katrina waits. Wade sets his sword down at her door, the way he did at your feet."), ("Katrina", "Well. That's a start.")],
 ("pq_wade_3", "stair"): [("Katrina", "Then he's still the man I was going to marry. That's all I needed."), (NAR, "She takes his hand. He lets her.")],
 ("cb_saiya_test", "iron"): [(NAR, "She looks at you as if you'd hit her. Then she tells you anyway."), ("Saiya", "Under the Warrenrow digs. Black tanks. A man who hummed. Don't ask me again.")],
 ("pq_saiya_3", "hers"): [(NAR, "She sits down across from him and says nothing for an hour. Then she buys him a cake and leaves."), ("Saiya", "Don't ask me. I don't know either.")],
 ("ep_afterlight", "lit"): only(NAR),
 ("rm_wade_spark", "n0"): only(NAR), ("rm_wade_strain", "n0"): only(NAR),
 ("rm_rhen_spark", "n1"): [("Rhen Windmane", "Again."), (NAR, "You've got it wrong. He hasn't. He's smiling at the sky.")],
 ("rm_kaelin_commit", "yes"): [(NAR, "She doesn't say anything. For once, nothing is talking to her at all.")],
 ("emb_first_surge", "c"): [(NAR, "Hold it."), (NAR, "It drains while it lasts. Let go before you're empty.")],

 # Act 2
 ("lab_volt_keeper", "l1"): only(NAR), ("lab_aqua_keeper", "l1"): only(NAR), ("lab_thrum_keeper", "l1"): only(NAR), ("lab_thrum_keeper", "l2"): only(NAR),
 ("a2_handler", "listen"): only(NAR), ("a2_handler", "public"): only(NAR), ("a2_handler", "leverage"): only(NAR),
 ("a2_katrina_rumor", "saw"): [(NAR, "She straightens the papers on her desk, twice."), ("Katrina", "Did he look at you?")],
 # Rabbit Folk never repeat a word (voice sheet): the second "breath" goes
 ("a2_listening_well", "pay"): [("Elder Irena Havel", "Now you know where we live. What will you give for the debt?")],
 ("a2_listening_well", "closed"): [(NAR, "She nods slowly."), ("Elder Irena Havel", "We will move what we can before they come.")],
 ("a2_listening_well", "sold"): only(NAR),
 ("a2_rhen_test", "share"): [(NAR, "He laughs out loud and slaps your shoulder."), ("Rhen Windmane", "The Clans will sing about this, badly.")],
 ("a2_rhen_test", "credit"): [("Rhen Windmane", "Credit. Fair, by city rules. Fine.")],
 ("a2_rhen_test", "nothing"): only(NAR),
 ("a2_volt_rhen_door", "with"): [(NAR, "He checks the sky, then grins."), ("Rhen Windmane", "Two hours of good weather. Let's not waste them.")],
 ("a2_mender_sickbed", "what"): [("Baltasar Ondrák", "A wolf, once. Cold for a thousand years. I gave it a shape."), (NAR, "He hums, and steps backward into the tank, and is gone.")],
 ("a2_mender_sickbed", "blade"): only(NAR),
 ("a2_winter_brin", "sat"): only(NAR), ("a2_winter_pell", "sat"): only(NAR), ("a2_winter_rook", "sat"): only(NAR), ("a2_winter_tovik", "sat"): only(NAR),
 ("a2_winter_pell", "table"): [(NAR, "She slides a key across the table."), ("Esen Pell", "Yours. Don't lose it. I only had two cut.")],
 ("a2_winter_tovik", "table"): [("Tovik Reed", "The night door's unlocked. It stays that way.")],
 ("a2_who_you_house", "paid"): only(NAR), ("a2_who_you_house", "rescue"): only(NAR), ("a2_who_you_house", "deal"): only(NAR), ("a2_who_you_house", "traded"): only(NAR),
 ("a2_choke3_moment", "cover"): only(NAR), ("a2_choke3_moment", "charge"): only(NAR), ("a2_choke3_moment", "close"): only(NAR),
 ("a2_trophy_fence", "pay"): only(NAR), ("a2_trophy_fence", "threat"): only(NAR),
 ("a2_trophy_fence", "favor"): [("Noble fence", "A favour from below. Fine. Beyond the Veinworks, the hill with the cold door.")],
 ("a2_open_map_warden", "who"): [("Road warden", "Tanner's boy. His mother comes out every week and sits with it.")],
}

# Narration filed under a character's name (found in the emotional-high-points pass, 12/03; coordinator relay 00:21Z).
# Mixed lines: the third-person action becomes narration and the spoken part stays with the character.
OV.update({
 ("a3_kaelin_meet", "join"): [(NAR, "She covers the shard with her hand, then takes it away."), ("Kaelin Windreed", "All right.")],
 ("a3_warrenkin", "charter"): [(NAR, "Her ears lift."), ("Warrenkin elder", "Then the Deep Warren is yours to walk.")],
 ("a3_warrenkin", "sold"): [(NAR, "She doesn't move for a long time."), ("Warrenkin elder", "Then we'll watch you the whole way down.")],
 ("a3_wade_thread", "told_line"): [(NAR, "She hears it and has to sit down."), ("Katrina", "Then find out. Please.")],
 ("a5c_rhen_eve", "burn"): [(NAR, "He's quiet a long time."), ("Rhen Windmane", "Then I'll carry it. Somebody should know what it weighed.")],
 ("pq_rhen_3", "leave"): [(NAR, "He ties his own knot beside theirs."), ("Rhen Windmane", "Nearly home. That'll do for a verse.")],
 ("ev_spine_helmet", "r1"): [(NAR, "He jams it on backwards."), ("Guard recruit", "Thanks!")],
})
# Whole nodes that are narration (current node ids, applied after splitting).
NARR_FIX = {
 "a3_first_king_scrap": ["again"], "a3_kaelin_test": ["sold", "sold_s2"], "a3_lirael_test": ["burn"],
 "a3_saiya_clock": ["sold", "sold_s2", "now"], "a3_stand_ondrak": ["fielded"], "a3_stand_saur": ["relit"], "a3_stand_varn": ["paid"],
 "a4_edge_prisoner": ["refuse"], "a4_overtime": ["go"], "a5_tomb_rite": ["finish"],
 "ep_evening": ["s", "l", "k", "r"], "ep_saiya_visit": ["quiet_n2"],
 "bs_hunt_chandler_caught": ["kill"], "bs_hunt_reader_caught": ["go_n2", "kill"],
 "gate_flame_pay": ["threat_n2"], "gate_reefborn_pay": ["threat_n2"], "gate_vaults_pay": ["threat_n2"], "gate_windborne_pay": ["threat_n2"],
 "gate_reefborn_reckoning": ["run"], "fl_syndicate_door": ["r2"], "fl_windborne_run": ["r2", "r3", "r4"], "fl_guard_fence": ["r2"],
 "rf_smuggler": ["threat", "threat_n3"], "rf_reckoning": ["hear"], "rc_appr_2": ["r1_n2"],
 "rq_groves_lost": ["hear", "hear_s2"], "rq_ice_5": ["argue", "sell_n2"], "rq_peaks_runner": ["take"],
 "rq_reach_deserter": ["sell", "report_n2"], "rq_reach_1": ["wait"], "rq_sea_4": ["sell", "legion"], "a5_shadow_lamp": ["echo"],
 "ev_crown_carriage": ["r1"], "ev_crown_duel": ["r1"], "ev_dark_boats": ["r1"], "ev_dark_looters": ["r1"], "ev_dust_pickpocket": ["r1"],
 "ev_grove_blight": ["r1"], "ev_reach_rider": ["r1"], "ev_shore_wreck": ["r1", "r2", "r3"], "ev_spine_bribe": ["r2"], "ev_warren_bread": ["r1"],
 "a1_chandler_lamps": ["wrong"], "rm_lirael_spark": ["n0", "n0_s2"],
 "bt_kaelin_lirael_3": ["l2"], "ch_king_4": ["forge", "forge_s2"],
}
# Speech filed as narration.
SPEECH_FIX = {("rq_groves_lost", "n0_n2"): "Pilgrim"}



# ---------- 1b. narration under a character's name, found by rule (Acts 3 to 5 and the rest) ----------
# A sentence is narration when it starts "He/She/They/<their first name>" plus an action verb in the present tense, or when it directly follows one
# and begins Then, Later, At, Under, or "You hear/see/follow/feel". Runs of the same kind become nodes: Narration, or the speaker.
_V = ("kneels|straightens|hands|slides|nods|turns|looks|steps|lifts|shrugs|smiles|laughs|goes|walks|stares|reaches|takes|pulls|pushes|shakes|draws|holds|lets|"
      "opens|closes|stops|waits|whistles|hums|points|watches|glances|sighs|frowns|grins|leans|rises|stands|sits|says nothing|doesn't flinch|does not flinch|bows|"
      "kisses|embraces|hugs|touches|puts|sets|places|gives|offers|pours|breathes|weighs|counts|writes|folds|unrolls|picks|drops|raises|lowers|clasps|presses|"
      "grips|squeezes|wipes|blinks|tilts|hesitates|pauses|falls|vanishes|disappears|fades|flickers|bursts|flares|breaks|cracks|spits|snarls|growls|howls|"
      "screams|cries|weeps|chuckles|snorts|sniffs|swallows|exhales|inhales|coughs|stumbles|staggers|collapses|crouches|climbs|jumps|runs|rushes|charges|lunges|"
      "strikes|swings|slashes|stabs|parries|dodges|blocks|tears|sees|finds|is gone|goes down|hasn't said|lowers|doesn't say|doesn't look|doesn't take|doesn't fight")
_SKIP_FIRST = ("The ", "Cassius's", "Night", "King's", "City", "Road", "Noble", "Stall", "Shelter", "Tax", "Temple", "Veiled", "Vein", "District", "Cult", "Neighbour", "Buyer", "Old", "Arcade", "Guard", "Grey", "Man", "Lady", "Kin", "House", "Bell", "Pillar", "Pilgrim", "Quarry", "Warrenkin", "Legion", "Deserter", "Debt", "Cell", "Scholar")
def _eligible(who):
    return who not in ("Narration", "Echo", "Prompt", "(caption)") and not who.startswith(("The ", "{")) and "card" not in who and "(" not in who
def _is_n(who, s, prev_n):
    first = who.split()[0].rstrip(",") if who and who[0].isupper() else ""
    names = [re.escape(first)] if first and not first.startswith(_SKIP_FIRST) else []
    if re.match(r"^(?:He|She|They" + ("|" + "|".join(names) if names else "") + r") (?:(?:then|slowly|just|also|quietly|gently|only) )?(?:" + _V + r")\b", s): return True
    if re.match(r"^(?:He|She|They)'s [a-z]+ing\b|^(?:He|She|They)'s (?:pressed|turned|gone|down|halfway)\b|^The fire(?:'s| burns)\b", s): return True
    return prev_n and bool(re.match(r"^(?:Then\b|Later\b|At [a-z]|Under [a-z]|You (?:hear|see|follow|feel|watch|notice|can tell)\b)", s))
def narr_chunks(who, line):
    sents = re.split(r'(?<=[.!?…])\s+', line)
    kinds, prev = [], False
    for x in sents:
        k = _is_n(who, x, prev); kinds.append(k); prev = k
    if not any(kinds): return None
    out = []
    for x, k in zip(sents, kinds):
        w = NAR if k else who
        if out and out[-1][0] == w: out[-1] = (w, out[-1][1] + " " + x)
        else: out.append((w, x))
    return out

# ---------- 2. the splitter ----------
def clause_split(x, limit):
    """one sentence over the limit: cut at the best clause break so both halves fit if possible"""
    pts = [m.end() for m in re.finditer(r'(?:[;:]|,| —|\.\.\.)\s+(?=\S)', x) if 18 <= m.end() <= len(x) - 12]
    if not pts:
        # no punctuation to cut at: cut before a conjunction near the middle, so a cue continues the sentence
        cj = [m.start() for m in re.finditer(r'\s(?=(?:and|but|so|when|while|before|after|because|until|where|then|or|as|if)\s)', x) if 18 <= m.start() <= len(x) - 12]
        if not cj: return [x]
        q = min([c for c in cj if c <= limit and len(x) - c <= limit] or cj, key=lambda c: abs(c - len(x) / 2))
        a, b = x[:q].strip(), x[q:].strip()
        return [a, b]
    fit = [p for p in pts if len(x[:p].strip()) <= limit and len(x[p:].strip()) <= limit]
    p = min(fit, key=lambda q: abs(q - len(x) / 2)) if fit else max([q for q in pts if len(x[:q].strip()) <= limit] or [min(pts)])
    a, b = x[:p].strip(), x[p:].strip()
    out = []
    for part in (a, b):
        out += clause_split(part, limit) if len(part) > limit else [part]
    return out
def split_line(s, limit=LIMIT):
    if len(s) <= limit: return [s]
    sents = re.split(r'(?<=[.!?…])\s+', s)
    chunks, cur = [], ""
    for x in sents:
        for p in (clause_split(x, limit) if len(x) > limit else [x]):
            if cur and len(cur) + 1 + len(p) <= limit: cur += " " + p
            else:
                if cur: chunks.append(cur)
                cur = p
    if cur: chunks.append(cur)
    return chunks

def chain(nodes, i, chunks, tag):
    """replace nodes[i] with a chain of nodes for chunks [(who, line)]; options and next go to the last"""
    n = nodes[i]; ids = {x["id"] for x in nodes}
    new = []
    for k, (who, line) in enumerate(chunks):
        nid = n["id"] if k == 0 else f'{n["id"]}_{tag}{k+1}'
        while k and nid in ids or nid in {x["id"] for x in new}: nid += "x"
        new.append({"id": nid, "who": who, "line": line})
    for k in range(len(new) - 1): new[k]["next"] = new[k + 1]["id"]
    if "options" in n: new[-1]["options"] = n["options"]
    elif "next" in n: new[-1]["next"] = n["next"]
    nodes[i:i + 1] = new
    return True

def collapse(nodes, i):
    """merge a node and its continuation cues (ids base_s2, base_n2 ...) back into one node, so an override starts from the whole line"""
    n = nodes[i]; base = n["id"]
    while "next" in n and n["next"].startswith(base + "_"):
        k = next((x for x, y in enumerate(nodes) if y["id"] == n["next"]), None)
        if k is None: break
        m = nodes.pop(k)
        if k < i: i -= 1
        n = nodes[i]
        n["line"] = n["line"].rstrip() + " " + m["line"].lstrip() if not n["line"].endswith(("...", "…")) else n["line"] + " " + m["line"]
        if "options" in m: n["options"] = m["options"]; n.pop("next", None)
        elif "next" in m: n["next"] = m["next"]
        else: n.pop("next", None)
    return i

def polish_file(path, stats):
    com, d = load(path)
    if "nodes" not in d: return False
    fid = d["id"]; nodes = d["nodes"]; before = json.dumps(d, sort_keys=True)
    for i in range(len(nodes) - 1, -1, -1):
        n = nodes[i]
        ov = OV.get((fid, n["id"]))
        if not ov: continue
        i = collapse(nodes, i); n = nodes[i]
        if ov[0][1] is None: n["who"] = ov[0][0]
        elif len(ov) == 1: n["who"], n["line"] = ov[0]
        else: chain(nodes, i, ov, "p")
        stats["voice"] += 1
    for n in nodes:
        if n["who"] == "Wade Merrick" and (fid, n["id"]) != ("ep_wade_home", "door"): n["who"] = NAR
    if NARR:
        for i in range(len(nodes) - 1, -1, -1):
            n = nodes[i]
            if _eligible(n["who"]) and (fid, n["id"]) not in NARR_SKIP:
                ch = narr_chunks(n["who"], n["line"])
                if ch and chain(nodes, i, ch, "n"):
                    stats["narr"] += 1
                    if len(ch) == 1 and ch[0][0] == NAR:   # a whole node of narration: its earlier split cues follow it
                        for x in nodes:
                            if x["id"].startswith(n["id"] + "_s") and x["who"] != NAR: x["who"] = NAR
    i = 0
    while i < len(nodes):
        n = nodes[i]
        if len(n["line"]) > LIMIT:
            ch = split_line(n["line"])
            if len(ch) > 1 and chain(nodes, i, [(n["who"], c) for c in ch], "s"):
                stats["split"] += 1; stats["cues"] += len(ch) - 1
            elif len(ch) == 1: stats["stuck"].append((fid, n["id"], len(n["line"])))
        i += 1
    for n in nodes:
        if n["id"] in NARR_FIX.get(fid, ()): n["who"] = NAR
        if (fid, n["id"]) in SPEECH_FIX: n["who"] = SPEECH_FIX[(fid, n["id"])]
    changed = json.dumps(d, sort_keys=True) != before
    if changed: save(path, com, d)
    return changed

def targets(which):
    if which == "everything": return None
    ids = set()
    if which in ("slice", "all", None):
        m = json.load(open(os.path.join(HERE, "..", "import", "slice_v1", "manifest.json")))
        ids |= {os.path.basename(f["file"])[:-5] for f in m["files"] if f["kind"] == "talk"}
    if which in ("act2", "all", None):
        m = json.load(open(os.path.join(HERE, "..", "import", "acts2_5_v1", "manifest.json")))
        for f in m["files"]:
            if f["kind"] != "talk": continue
            if f["file"].split("/")[1] == "act2": ids.add(os.path.basename(f["file"])[:-5])
        ids |= ACT2_EXTRA
    return ids
NARR = True
# false positives of the narration rule: a character describing someone else in speech
NARR_SKIP = {("ch_lender_1", "a"), ("bt_rhen_kaelin_2", "l1")}
ACT2_EXTRA = {"lab_volt_echo", "lab_volt_keeper", "lab_aqua_echo", "lab_aqua_keeper", "lab_thrum_echo", "lab_thrum_keeper"}   # the three Act 2 labyrinths (sc_2_03 to sc_2_05)

def run(which=None):
    ids = targets(which)
    stats = dict(narr=0, voice=0, split=0, cues=0, stuck=[], files=0)
    for p in sorted(glob.glob(os.path.join(HERE, "*", "*.json"))):
        tid = os.path.basename(p)[:-5]
        if ids is not None and tid not in ids: continue
        if any(x in p for x in ("/quests/", "/routes/", "/levels/", "/text/", "/documents/", "/glossary/", "/lore/", "/cutscenes/")): continue
        if polish_file(p, stats):
            stats["files"] += 1
            if os.path.isdir(MIRROR):
                dst = os.path.join(MIRROR, os.path.basename(os.path.dirname(p)))
                os.makedirs(dst, exist_ok=True); shutil.copy2(p, dst)
    print(f"polish: {stats['files']} files changed, {stats['voice']} voice edits, {stats['narr']} narration splits, {stats['split']} lines split into {stats['cues']} extra cues, stuck {stats['stuck']}")
    return stats

if __name__ == "__main__":
    run(sys.argv[1] if len(sys.argv) > 1 else None)
