# Voice-over prep exported from the GAME's own line files (2026-12-04, story thread). DRAFT, paper only.
# Run: python3 voice_export_game.py [GAME_ROOT]   (GAME_ROOT = a checkout of the game repo; default the story thread's worktree)
# Reads: data/dialogue/*.json, data/cutscenes/*.json (+ direction/direction.json for shot and beat notes), and the spoken
#   text files (combat barks, companion combat and tactics and field lines, boss fight lines, living world, crowd barks,
#   co-op calls, city works, trade). Lines handed to other threads but not yet in the game (endgame fight lines,
#   townsfolk news) are read from the vault and marked "pending in game".
# Writes (vault Claude/voice/game/ and /mnt/project-files/v9-story/voice/):
#   cues.csv                    one row per audio cue: id, priority, act, speaker, text, context (the line before), direction, emotion,
#                               intensity 1-5, target and max seconds, source
#   casting.csv                 one row per speaking character
#   scripts/<Speaker>.md        recording script for each role with 8 or more cues, in play order, with direction per line
#   scripts/ensemble_<n>.md     the smaller roles, grouped by act
#   story/Voice_casting_sheets_v1_OPTION.md, story/Voice_recording_script_v2_OPTION.md (index and totals)
# Split rules (spoken vs narration, name merges), feel and profile heuristics come from voice.py and voice_prep.py via ast,
# so there is one source of truth for them.
import ast, collections, csv, glob, io, json, math, os, re, shutil, sys, unicodedata
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
GAME = sys.argv[1] if len(sys.argv) > 1 else "/tmp/claude-0/wt2"
D = os.path.join(GAME, "data")
OUT = os.path.join(ROOT, "voice", "game"); MIRROR = "/mnt/project-files/v9-story/voice"

# ---- borrow voice_prep.py's definitions (everything before its ROWS list, plus the temp-voice slots), without running its outputs
_src = open(os.path.join(HERE, "voice_prep.py")).read()
_head = _src[:_src.index("\nROWS = []")]
_tree = ast.parse(_src)
_slots = [n for n in _tree.body if (isinstance(n, ast.Assign) and any(getattr(t, "id", "") in ("SLOTS", "ASSIGN", "NO_TTS") for t in n.targets))
          or (isinstance(n, ast.FunctionDef) and n.name == "slot_for")]
VP = {"__file__": os.path.join(HERE, "voice_prep.py"), "__name__": "voice_prep_defs"}
_argv = sys.argv; sys.argv = [sys.argv[0]]
exec(compile(_head, "voice_prep.py", "exec"), VP)
exec(compile(ast.Module(body=_slots, type_ignores=[]), "voice_prep.py", "exec"), VP)
sys.argv = _argv
canon, vsplit, ACT, tier_of, TIER_NAME, profile, feel, seconds, slot_for, SLOTS, NO_TTS = (VP[k] for k in
    ("canon", "vsplit", "ACT", "tier_of", "TIER_NAME", "profile", "feel", "seconds", "slot_for", "SLOTS", "NO_TTS"))
ld = VP["ld"]; slug = VP["slug"]
_canon = canon
SHORT = {"Rhen": "Rhen Windmane", "Kaelin": "Kaelin Windreed", "Lirael": "Lirael Mossvein", "Irena Havel": "Elder Irena Havel", "Elder Havel": "Elder Irena Havel",
         "Aldric Rowland Sterling": "Aldric Sterling", "Ysra Vale": "Dame Ysra Vale", "Holm": "Sergeant Holm"}
def canon(w): w = _canon(w); return SHORT.get(w, w)

# ---- which vault folder (act) each talk file belongs to
FOLDER = {}
for p in glob.glob(os.path.join(HERE, "*", "*.json")):
    f = os.path.basename(os.path.dirname(p))
    if f not in ("text", "quests", "routes", "encounters", "_archive"): FOLDER.setdefault(os.path.basename(p)[:-5], f)
PREFIX_ACT = {"bs": "big_fights", "es": "act5_endings", "cw": "city_chains", "gf": "big_fights", "lf": "labyrinth_finals", "amb": "ambient"}
def act_of(fid):
    f = FOLDER.get(fid) or PREFIX_ACT.get(fid.split("_")[0], "")
    return f, ACT.get(f, f or "Other")

# ---- direction already written for cutscenes and talks (direction.json): per shot and per beat
DIR = ld(os.path.join(D, "cutscenes", "direction", "direction.json"))
BEAT = {}
for tid, t in DIR.get("talk", {}).items():
    for b in t.get("beats", []): BEAT[(tid, b.get("node"))] = (t, b)
SHOT = {}
for cid, c in DIR.get("cutscenes", {}).items():
    for s in c.get("shots", []): SHOT[(cid, s.get("n"))] = (c, s)
VOICE_WORDS = re.compile(r"\b(line|voice|says|said|quiet|soft|low|whisper|shout|calls?|breath|murmur|flat|warm|cold|slow|fast|level|clipped|steady|cracks?)\b", re.I)
def dir_note(src):
    if not src: return ""
    whole, b = src; bits = []
    sfx = b.get("sfx") or ""
    for part in re.split(r";\s*", sfx):
        if VOICE_WORDS.search(part) and not re.match(r"^(room tone|footsteps)$", part.strip(), re.I): bits.append(part.strip())
    job = whole.get("job", "")
    return "; ".join(bits)[:220], job

# ---- rows
ROWS = []; NARR = []; CHOICE = []
def add(fid, node, who, text, prev, kind, src=None, extra="", pending=False):
    who = canon(who)
    folder, act = act_of(fid) if kind in ("talk", "cutscene") else (kind, kind)
    ROWS.append(dict(fid=fid, node=str(node), who=who, text=text.strip(), prev=prev, kind=kind, folder=folder, act=act,
                     src=src, extra=extra, pending=pending))

for p in sorted(glob.glob(os.path.join(D, "dialogue", "*.json"))):
    d = ld(p); fid = d.get("id") or os.path.basename(p)[:-5]; prev = ""
    byid = {n["id"]: n for n in d.get("nodes", [])}; pred = {}
    for n in d.get("nodes", []):   # the line the player actually heard before this one (from next and option links)
        for t in [n.get("next")] + [o.get("next") for o in n.get("options", [])]:
            if t and t not in pred: pred[t] = (n, next((o.get("text") for o in n.get("options", []) if o.get("next") == t), None))
    for n in d.get("nodes", []):
        who = canon(n["who"]); sp, na = vsplit(who, n["line"], fid)
        if n["id"] in pred:
            pn, opt = pred[n["id"]]; prev = f'{canon(pn["who"])}: {pn["line"]}'[:160] + (f' / Player picks: "{opt}"' if opt else "")
        elif n["id"] == d.get("start"): prev = "(opens the talk)"
        if sp: add(fid, n["id"], who, sp, prev, "talk", BEAT.get((fid, n["id"])))
        if na: NARR.append((fid, n["id"], who, na))
        for o in n.get("options", []): CHOICE.append((fid, n["id"], o.get("text", "")))
        prev = f'{who}: {n["line"]}'[:160]
for p in sorted(glob.glob(os.path.join(D, "cutscenes", "*.json"))):
    d = ld(p); fid = d.get("id") or os.path.basename(p)[:-5]; prev = ""
    for i, s in enumerate(d.get("shots", []), 1):
        if not s.get("line"): continue
        who = canon(s.get("who") or "(caption)"); sp, na = vsplit(who, s["line"], fid)
        if sp: add(fid, f"shot{i}", who, sp, prev, "cutscene", SHOT.get((fid, i)))
        if na: NARR.append((fid, f"shot{i}", who, na))
        if s.get("answer"): add(fid, f"shot{i}_answer", "Crowd", s["answer"], s["line"], "cutscene", SHOT.get((fid, i)))
        prev = f"{who}: {s['line']}"[:160]

# ---- spoken text files: walk with a speaker that each file's shape sets
COMP = {"saiya": "Saiya", "rhen": "Rhen Windmane", "kaelin": "Kaelin Windreed", "lirael": "Lirael Mossvein", "wade": "Wade Merrick"}
SKIP = {"about", "note", "notes", "status", "source", "ai", "role", "flavour", "family", "weapon", "power", "label", "name", "id", "data", "intro",
        "schemaVersion", "draft", "hint", "body", "prompt", "where", "who", "events", "bossNeedSyntax", "desc", "description", "title", "need",
        "power_order", "tandem", "labyrinth", "speaker", "plaque", "foot", "clerk", "petitioners", "sounds_only", "weave_arts", "crouched_casts",
        "wheel", "emotes", "paired", "wildlife_sounds", "chapters", "chapter_titles", "kind", "base", "ask"}
def walk(kind, fid, v, path, who, when):
    if isinstance(v, str):
        if " " not in v.strip() and not re.search(r"[!?.]$", v): return
        t = v
        if t.startswith("Narration: ") or who == "Wade Merrick":
            if who == "Wade Merrick" and t.strip() == "I'm home.": pass
            else: NARR.append((fid, ".".join(path), who, t.replace("Narration: ", ""))); return
        add(fid, ".".join(path), who, t, "(fires on: " + when + ")", kind, None, pending=kind.endswith("(pending in game)"))
    elif isinstance(v, list):
        for i, x in enumerate(v, 1): walk(kind, fid, x, path + [str(i)], who, when)
    elif isinstance(v, dict):
        w = v.get("speaker") or v.get("name") or v.get("label") or who
        if isinstance(v.get("who"), str) and len(v["who"]) < 40 and "line" not in v: w = v["who"]
        if "line" in v and isinstance(v["line"], str):
            need = " and ".join(v.get("need", [])) if isinstance(v.get("need"), list) else ""
            walk(kind, fid, v["line"], path, w, when + (f" (only if {need})" if need else "")); return
        for k, x in v.items():
            if k in SKIP: continue
            ww = COMP.get(k, w) if (path and path[-1] == "companions") or k in COMP else w
            walk(kind, fid, x, path + [k], ww, ".".join(path[1:] + [k]) if len(path) > 1 else k)

def text(n):
    p = os.path.join(D, "text", n + ".json"); return ld(p) if os.path.exists(p) else None
cb = text("combat_barks")
walk("Combat barks", "combat_barks", {"foes": cb["foes"], "companions": cb["companions"]}, ["combat_barks"], "Cult soldier", "combat")
cc = text("companion_combat"); walk("Companion combat calls", "companion_combat", {"companions": cc["companions"]}, ["companion_combat"], "", "combat")
ct = text("companion_tactics"); walk("Companion combat calls", "companion_tactics", {"companions": ct["companions"]}, ["companion_tactics"], "", "combat")
cf = text("companion_field"); walk("Companion field remarks", "companion_field", {"companions": cf["companions"]}, ["companion_field"], "", "field")
bf = text("boss_fight_lines")
for k, v in bf["keepers"].items(): walk("Keeper and boss fight lines", "boss_fight_lines", v, ["boss_fight_lines", "keepers", k], v["name"], "fight")
for k, v in bf["bosses"].items(): walk("Keeper and boss fight lines", "boss_fight_lines", v, ["boss_fight_lines", "bosses", k], v["speaker"], "fight")
lw = text("living_world")
for k, who in (("townsfolk", "Townsfolk"), ("guard", "Guard (barks)"), ("player", "Townsfolk (to the player)"), ("weather", "Townsfolk (weather talk)")):
    if k in lw: walk("Living world barks", "living_world", lw[k], ["living_world", k], who, k)
bk = text("barks")
def walk_barks(v, path):
    if isinstance(v, dict):
        for a, b in v.items(): walk_barks(b, path + [a])
    elif isinstance(v, list):
        who = "Guard (barks)" if "guard" in path else "Crowd (barks)"
        for i, s in enumerate(v, 1): add("barks", ".".join(path + [str(i)]), who, s, "(crowd system: " + ".".join(path) + ")", "Crowd and guard barks")
walk_barks(bk["barks"], ["barks"])
cw = text("coop_wheel")
for grp in ("calls", "replies"):
    for c in cw.get(grp, []):
        walk("Co-op calls", "coop_wheel", c.get("captions", {}), ["coop_wheel", grp, c["id"]], "Player (co-op calls)", "the " + c.get("label", c["id"]) + " call")
wl = text("city_works_lines")
if wl:
    walk("City works", "city_works_lines", wl.get("says", {}), ["city_works_lines", "says"], "Townsfolk (works news)", "a funded work's news")
    walk("City works", "city_works_lines", {"companions": wl.get("comp", {})}, ["city_works_lines", "comp"], "", "walking past a finished work")
tl = text("trade_lines")
if tl: walk("Trade", "trade_lines", tl["lines"], ["trade_lines"], "Trader", "the trade page")
# handed over, not yet in the game: the vault's copies
for n, kind in (("endgame_fight_lines", "Endgame fight lines (pending in game)"), ("townsfolk_news", "Townsfolk news (pending in game)")):
    v = text(n)   # in the game now (12/05): read the game's copy, else the vault's
    if not v:
        p = os.path.join(HERE, "text", n + ".json")
        if not os.path.exists(p): continue
        v = json.load(open(p))
    else: kind = kind.replace(" (pending in game)", "")
    if n == "endgame_fight_lines":
        for k, x in v["keepers"].items(): walk(kind, n, x, [n, "keepers", k], x["who"], "Keeper dais")
        walk(kind, n, {k: x for k, x in v["listener"].items() if k.startswith("chapter_") or k == "pull_narr"}, [n, "listener"], "Last Listener", "the Listener")
        names = {"ysgar": "Ysgar (Warden captain)", "hessa": "Hessa (Warden captain)", "korrund": "Korrund (Warden captain)"}
        for k, x in v["captains"].items(): walk(kind, n, x, [n, "captains", k], names[k], "captain duel")
        walk(kind, n, {"companions": {}}, [n], "", "")
        for k, x in v["captain_fall_companions"].items():
            for c, l in x.items(): walk(kind, n, l, [n, "captain_fall", k, c], COMP[c], k + " falls")
    else:
        for k, x in v["news"].items():
            for b, y in x.items(): walk(kind, n, y, [n, k, b], "Townsfolk (news)", k + " " + b)
        for i, y in enumerate(v.get("wanted", []), 1): walk(kind, n, y, [n, "wanted", str(i)], "Townsfolk (news)", "wanted talk")

# ---- the Celestial never speaks (Oriid); Wade keeps his one line
# Oriid's card 12/04 05:52 UTC: narration is text only, no narrator. Narrator lines go to the not-recorded list.
for r in ROWS:
    if r["who"] == "Narrator": NARR.append((r["fid"], r["node"], "Narrator", r["text"]))
ROWS = [r for r in ROWS if not r["who"].startswith("The Celestial") and r["who"] not in ("", "(caption)", "Narrator")]
ROWS = [r for r in ROWS if r["who"] != "Wade Merrick"]   # Wade never speaks (Oriid 12/05)

# ---- priority and direction per cue
BARK_KINDS = {"Combat barks", "Companion combat calls", "Living world barks", "Crowd and guard barks", "Co-op calls", "Townsfolk news (pending in game)", "Townsfolk news", "Trade"}
MAIN_KINDS = {"Keeper and boss fight lines", "Endgame fight lines (pending in game)", "Endgame fight lines"}
def prio(r):
    if r["kind"] in ("talk", "cutscene"): return TIER_NAME[tier_of(r["folder"], r["fid"])]
    if r["kind"] in MAIN_KINDS: return TIER_NAME[2]
    if r["kind"] in BARK_KINDS: return TIER_NAME[4]
    return TIER_NAME[3]
KIND_NOTE = {"Combat barks": "mid-fight: effort in the voice, short, record three takes at rising strain",
             "Companion combat calls": "a call across a fight: loud enough to cut through, never a scream",
             "Companion field remarks": "on the road, half to themself, relaxed",
             "Keeper and boss fight lines": "a fight line: the speaker is winning or losing, and you can hear which",
             "Endgame fight lines": "a fight line: the speaker is winning or losing, and you can hear which",
             "Endgame fight lines (pending in game)": "a fight line: the speaker is winning or losing, and you can hear which",
             "Living world barks": "off-mic street voice, reacting, not performing", "Crowd and guard barks": "off-mic street voice, one breath",
             "Co-op calls": "a short call to a friend, clear, game-volume", "Townsfolk (news)": "gossip: low, to a neighbour",
             "Townsfolk news": "gossip: low, to a neighbour, as if the player is overhearing",
             "Townsfolk news (pending in game)": "gossip: low, to a neighbour, as if the player is overhearing",
             "City works": "proud, ordinary, a little surprised it happened", "Trade": "a trader's patter at a yard, friendly, an eye on the coin"}
EMO_NOTE = {"grieving": "held back; the grief is under the words, not on them", "afraid": "breath high and quick, eyes elsewhere",
            "angry": "tight and close; loud only where the line has a !", "menacing": "quiet and courteous; the threat is in the calm",
            "warm": "a smile you can hear, nothing sweet", "wry": "dry and underplayed, let the joke sit", "wondering": "slow, as if looking at something far off",
            "curious": "a real question; lift at the end", "commanding": "an order, clipped, no padding",
            "matter-of-fact": "plain and present, at arm's length from the player; in character, not performed"}
OUTR = []
for r in ROWS:
    emo, inten, notes = feel(r["who"], r["text"], r["node"], (r["src"][1].get("sfx", "") if r["src"] else ""))
    dn, job = dir_note(r["src"]) if r["src"] else ("", "")
    d = [x for x in [dn] + notes if x]
    if r["kind"] in KIND_NOTE: d.insert(0, KIND_NOTE[r["kind"]])
    if not job and r["kind"] == "talk" and r["fid"] in DIR.get("talk", {}): job = DIR["talk"][r["fid"]].get("job", "")
    if r["kind"] in ("talk", "cutscene") and not d: d = [EMO_NOTE.get(emo, EMO_NOTE["matter-of-fact"])]
    tgt, mx = seconds(r["text"])
    if r["kind"] == "cutscene" and r["src"] and r["src"][1].get("seconds"): mx = max(mx, r["src"][1]["seconds"])
    OUTR.append({"cue_id": f'{r["fid"]}:{r["node"]}', "priority": prio(r), "act": r["act"] if r["kind"] in ("talk", "cutscene") else r["kind"],
                 "speaker": r["who"], "text": r["text"], "context": r["prev"], "direction": "; ".join(dict.fromkeys(d)),
                 "scene_job": job, "emotion": emo, "intensity_1to5": inten, "target_sec": tgt, "max_sec": mx,
                 "source": ("data/dialogue/" if r["kind"] == "talk" else "data/cutscenes/" if r["kind"] == "cutscene" else
                            "vault Claude/scripts/text/" if r["pending"] else "data/text/") + r["fid"] + ".json"})
by = collections.defaultdict(list)
for r in OUTR: by[r["speaker"]].append(r)

# ---- casting facts for each role
PRON = {"Saiya": "she", "Rhen Windmane": "he", "Kaelin Windreed": "she", "Lirael Mossvein": "she", "Katrina Novák": "she", "Aldric Sterling": "he",
        "Cassius Thorne": "he", "Wade Merrick": "he", "Elder Irena Havel": "she", "Ysolde Varn": "she", "Radomir Kessel": "he", "Baltasar Ondrák": "he",
        "Konstantin Ruhl": "he", "Mathilde Saur": "she", "Dame Ysra Vale": "she", "Brin Calder": "casting's call", "Esen Pell": "casting's call",
        "Rook Vane": "casting's call", "Tovik Reed": "casting's call", "The First King": "he", "Odile Pask": "she", "The Rime Bride": "she",
        "The Drowned Mercy": "she", "The Linesman": "he", "The Bellwright": "he", "Hessa (Warden captain)": "she", "Ysgar (Warden captain)": "he",
        "Korrund (Warden captain)": "he", "The Cinder Warden": "it", "The King's Shadow": "he", "Narrator": "any", "Player (co-op calls)": "the player's chosen voice"}
ROLE = {"Saiya": "companion; white-haired winged merchant in hiding, the natural Ascension candidate", "Rhen Windmane": "companion; Windborne Clan rider",
        "Kaelin Windreed": "companion; Whisper Shard listener who wants the First King's memory whole", "Lirael Mossvein": "companion; Verdant Kin warden of the forest",
        "Katrina Novák": "Guard clerk at the Gate Ward Office, Wade's former fiancée; carries the child in the Prologue",
        "Aldric Sterling": "Commander of the King's Guard", "Cassius Thorne": "the Archon, immortal leader of the Cult; the main villain",
        "Wade Merrick": "the Cult's Right Hand; one line in the whole game", "Elder Irena Havel": "Rabbit Folk elder",
        "Ysolde Varn": "Cult priest, the Almoner", "Radomir Kessel": "Cult priest, the Shepherd", "Baltasar Ondrák": "Cult priest, the Mender",
        "Konstantin Ruhl": "Cult priest, the Reader", "Mathilde Saur": "Cult priest, the Chandler", "The First King": "an echo of the First King, heard in memories",
        "Narrator": "the narrator, if narration is voiced", "Odile Pask": "clerk of the city works", "Dame Ysra Vale": "head of the Veiled Flame"}
GENDERED = [(r"\b(mother|sister|woman|girl|wife|widow|dame|lady|matron|grandmother|aunt|queen|bride|nun)\b", "she"),
            (r"\b(father|brother|man|boy|husband|ser|lord|grandfather|uncle|king|monk)\b", "he")]
NARR_TXT = [x[3] for x in NARR]
def pronoun(w):
    if w in PRON: return PRON[w]
    for rx, p in GENDERED:
        if re.search(rx, w, re.I): return p
    first = re.split(r"[ ,(]", w)[0]
    if len(first) > 2 and first[0].isupper() and first not in ("The", "Cult", "Crowd", "Guard", "Townsfolk", "Old", "Young"):
        c = collections.Counter()
        for t in NARR_TXT:
            for m in re.finditer(r"\b" + re.escape(first) + r"\b[^.]{0,60}?\b(he|she|his|her|him)\b", t): c["he" if m.group(1) in ("he", "his", "him") else "she"] += 1
        if c: return c.most_common(1)[0][0] + " (from the narration; check)"
    return "casting's call"
def age(w, prof):
    s = (w + " " + prof).lower()
    if re.search(r"\b(child|kid|tam|bryn|sorrel|girl|boy|youths?|young)\b", s): return "child or teen"
    if re.search(r"\b(elder|old|older|grand\w*|slow|tired|king|echo)\b", s): return "older adult"
    return "adult"
AFIRST = {}
ORDER = list(VP["STORY"]) if "STORY" in VP else []
def act_rank(a): return next((i for i, f in enumerate(ORDER) if ACT.get(f, f) == a), 99)
cast = []
for w, rs in by.items():
    n = len(rs); words = sum(len(r["text"].split()) for r in rs); mins = round(sum(r["target_sec"] for r in rs) / 60, 1)
    acts = collections.Counter(r["act"] for r in rs)
    first = min(acts, key=act_rank)
    tiers = collections.Counter(r["priority"] for r in rs); top = min(tiers)
    prof = profile(w); emos = ", ".join(e for e, _ in collections.Counter(r["emotion"] for r in rs).most_common(3))
    lead = n >= 40 or w in ROLE
    sample = sorted(rs, key=lambda r: (-len(r["text"]) if 30 < len(r["text"]) < 140 else 0))[:3]
    cast.append(dict(speaker=w, role=ROLE.get(w, "minor role" if n < 8 else "supporting role"), pronoun=pronoun(w), age=age(w, prof),
                     voice_brief=prof, range=emos, cues=n, words=words, minutes=mins, top_priority=top, first_heard=first,
                     acts=", ".join(a for a, _ in acts.most_common(4)), temp_voice=slot_for(w) + " " + SLOTS.get(slot_for(w), ("", ""))[0],
                     casting=("lead: own audition" if lead else "supporting: audition from the sides" if n >= 8 else "ensemble: double with other small roles"),
                     sample=" | ".join(r["text"] for r in sample), no_record=NO_TTS.get(w, "")))
cast.sort(key=lambda c: (-c["cues"]))

# ---- write
if os.path.isdir(OUT): shutil.rmtree(OUT)
os.makedirs(os.path.join(OUT, "scripts"))
def wcsv(p, rows):
    with open(p, "w", newline="") as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0])); w.writeheader(); w.writerows(rows)
wcsv(os.path.join(OUT, "cues.csv"), OUTR); wcsv(os.path.join(OUT, "casting.csv"), cast)
def md_esc(s): return str(s).replace("|", "/").replace("\n", " ")
def script_md(title, rows, head):
    o = [head, "", f"# {title}", ""]
    cur = None
    for r in rows:
        key = (r["act"], r["cue_id"].split(":")[0])
        if key != cur:
            cur = key; o += ["", f"### {r['act']} · `{key[1]}`", ""]
            if r["scene_job"]: o += [f"*Scene: {r['scene_job']}*", ""]
        o += [f"**{r['cue_id']}** · {r['priority']} · {r['emotion']}, {r['intensity_1to5']}/5 · about {r['target_sec']} s (max {r['max_sec']})",
              f"> {r['text']}", ""]
        if r["context"]: o.append(f"- Before: {r['context']}")
        if r["direction"]: o.append(f"- Direction: {r['direction']}")
        o.append("")
    return o
HEAD = ("POSITION Voice recording script v2 (Claude): OPTION, paper only. Exported from the game's own line files by "
        "`Claude/scripts/voice_export_game.py`; re-run after any line change. Words are Luna's to rewrite; casting is Oriid's.")
def play_key(r):
    return (act_rank(r["act"]), r["act"], r["cue_id"].split(":")[0])   # stable sort keeps file order inside a file
leads = [c for c in cast if c["cues"] >= 8]; small = [c for c in cast if c["cues"] < 8]
for c in leads:
    rs = sorted(by[c["speaker"]], key=play_key)
    h = [HEAD, "", f"**{c['speaker']}** · {c['role']} · {c['pronoun']} · {c['age']}", "",
         f"Voice: {c['voice_brief']}. Range in these lines: {c['range']}. {c['cues']} cues, {c['words']} words, about {c['minutes']} minutes clean.", ""]
    open(os.path.join(OUT, "scripts", slug(c["speaker"]) + ".md"), "w").write("\n".join(script_md(f"{c['speaker']}: recording script", rs, "\n".join(h))))
ens = collections.defaultdict(list)
for c in small:
    for r in by[c["speaker"]]: ens[r["act"]].append(r)
ens_files = []
for i, (a, rs) in enumerate(sorted(ens.items(), key=lambda x: act_rank(x[0])), 1):
    fn = f"ensemble_{i:02d}_{slug(a)[:40]}.md"; ens_files.append((fn, a, len(rs), len({r['speaker'] for r in rs})))
    rs.sort(key=lambda r: (r["speaker"], play_key(r)))
    o = [HEAD, "", f"# Ensemble pack: {a}", "", "Small roles in this part of the game, grouped by speaker, so one actor can read several."]
    for w in sorted({r["speaker"] for r in rs}):
        cc_ = next(c for c in cast if c["speaker"] == w)
        o += ["", f"## {w}", "", f"*{cc_['pronoun']} · {cc_['age']} · {cc_['voice_brief']}*"]
        o += script_md("", [r for r in rs if r["speaker"] == w], "")[3:]
    open(os.path.join(OUT, "scripts", fn), "w").write("\n".join(o))

T = collections.Counter(r["priority"] for r in OUTR)
TW = collections.Counter(); TM = collections.Counter()
for r in OUTR: TW[r["priority"]] += len(r["text"].split()); TM[r["priority"]] += r["target_sec"]
words_total = sum(TW.values()); mins_total = round(sum(TM.values()) / 60)
def tbl(h, rows): return ["| " + " | ".join(h) + " |", "|" + "---|" * len(h)] + ["| " + " | ".join(md_esc(x) for x in r) + " |" for r in rows]
KINDS = collections.Counter(r["source"].split("/")[1] if r["source"].startswith("data/") else "pending" for r in OUTR)
cs = ["POSITION Voice casting sheets v1 (Claude): OPTION, paper only. One sheet per speaking character, exported from the game's line files "
      "(eb4c310 plus the story thread's patches) by `Claude/scripts/voice_export_game.py`. Pronouns and ages marked \"check\" or \"casting's call\" "
      "are guesses. Casting choices are Oriid's.", "", "# Voice casting sheets v1 (DRAFT)", "", "Claude · 2026-12-04.", "",
      f"**{len(cast)} speaking roles, {len(OUTR)} cues, about {words_total} words, roughly {mins_total} minutes of clean audio.** "
      f"Leads ({sum(1 for c in cast if c['casting'].startswith('lead'))}) get their own audition; supporting roles audition from the sides in "
      "`Claude/voice/auditions/`; ensemble roles are doubled by a small pool of actors (suggested pairings are in the temp-voice column).", "",
      "- **Wade Merrick** has no lines to record. He never speaks; everything he does is a gesture (Oriid 12/05).",
      "- **The Celestial** has no lines (Oriid). Its chorus is an audio-design piece.",
      "- **No narrator** (Oriid's card, 12/04): narration stays as on-screen text and is never recorded. It is listed in `narration.csv`.",
      "- **The player** is silent in talk. The co-op wheel's calls are the only player voice; record them in a few voice sets players pick from.", "",
      "## Leads", ""]
for c in [c for c in cast if c["casting"].startswith("lead")]:
    cs += [f"### {c['speaker']}", "", f"- **Role:** {c['role']}", f"- **Pronoun, age:** {c['pronoun']}, {c['age']}",
           f"- **Voice brief:** {c['voice_brief']}", f"- **Range in the lines:** {c['range']}",
           f"- **Size:** {c['cues']} cues, {c['words']} words, about {c['minutes']} min clean. First heard: {c['first_heard']}. Mostly in: {c['acts']}.",
           f"- **Top priority:** {c['top_priority']}. Temp voice slot: {c['temp_voice']}.",
           f"- **Sample lines:** {c['sample']}"] + ([f"- **Note:** {c['no_record']}"] if c["no_record"] else []) + \
          [f"- **Script:** `Claude/voice/game/scripts/{slug(c['speaker'])}.md`" if c["cues"] >= 8 else "- **Script:** in the ensemble packs", ""]
cs += ["## Supporting and ensemble roles", ""] + tbl(["Character", "Pronoun", "Age", "Voice brief", "Cues", "Min", "Top priority", "First heard", "Casting"],
      [[c["speaker"], c["pronoun"], c["age"], c["voice_brief"], c["cues"], c["minutes"], c["top_priority"], c["first_heard"], c["casting"]]
       for c in cast if not c["casting"].startswith("lead")])
open(os.path.join(ROOT, "story", "Voice_casting_sheets_v1_OPTION.md"), "w").write("\n".join(cs) + "\n")
rsm = [HEAD, "", "# Voice recording script v2 (DRAFT)", "", "Claude · 2026-12-04. Replaces v1 (12/02), which read the vault's scripts; this one reads "
       "the game's own files, so it carries every line the build plays, the barks and fight lines included.", "", "## Totals", "",
       f"- **{len(cast)} speaking roles, {len(OUTR)} cues, about {words_total} words, roughly {mins_total} minutes clean** (before retakes).",
       f"- **Not recorded:** {len(NARR)} narration lines, captions and gestures (listed in `Claude/voice/game/narration.csv` in case a narrator is used).",
       f"- **Player choices:** {len(CHOICE)} option texts, silent unless the player is voiced (`Claude/voice/game/player_choices.csv`).", ""] + \
      tbl(["Priority", "Cues", "Words", "Minutes"], [[k, T[k], TW[k], round(TM[k] / 60)] for k in sorted(T)]) + ["", "## Where the cues come from", ""] + \
      tbl(["Source", "Cues"], [[k, v] for k, v in KINDS.most_common()]) + ["",
       "## How to read a script", "",
       "- Each cue has an id (`<file>:<node>`, a cutscene shot is `shotN`). Name the take by it so the build can find it.",
       "- **Before** is the line the actor answers, or what fires the line. **Direction** comes from the shot and beat notes in "
       "`data/cutscenes/direction/direction.json` where they exist, then from the kind of line (fight bark, field remark, gossip), then from the words "
       "and punctuation. Intensity runs 1 (whisper) to 5 (shout).",
       "- Lines marked *pending in game* were handed to combat and the AI thread and are not in the build yet; record them last.", "",
       "## Scripts", ""] + tbl(["Role", "Cues", "Min", "File"], [[c["speaker"], c["cues"], c["minutes"], f"`voice/game/scripts/{slug(c['speaker'])}.md`"] for c in leads]) + \
      ["", "## Ensemble packs", ""] + tbl(["Part of the game", "Cues", "Roles", "File"], [[a, n, k, f"`voice/game/scripts/{fn}`"] for fn, a, n, k in ens_files])
open(os.path.join(ROOT, "story", "Voice_recording_script_v2_OPTION.md"), "w").write("\n".join(rsm) + "\n")
with open(os.path.join(OUT, "narration.csv"), "w", newline="") as f:
    w = csv.writer(f); w.writerow(["cue_id", "speaker_in_file", "text"]); [w.writerow([f"{a}:{b}", c, d]) for a, b, c, d in NARR]
with open(os.path.join(OUT, "player_choices.csv"), "w", newline="") as f:
    w = csv.writer(f); w.writerow(["cue_id", "text"]); [w.writerow([f"{a}:{b}", c]) for a, b, c in CHOICE]
open(os.path.join(OUT, "README.md"), "w").write(
    "# Voice prep from the game's files\n\nGenerated by `Claude/scripts/voice_export_game.py` from a game checkout. DRAFT.\n\n"
    "| File | What it is |\n|---|---|\n| `cues.csv` | Every audio cue with priority, act, speaker, text, the line before, direction, emotion, intensity, timing, source file |\n"
    "| `casting.csv` | One row per speaking role: role, pronoun, age, voice brief, range, size, first heard, temp voice slot, casting route |\n"
    "| `scripts/<Role>.md` | Recording script for each role with 8 or more cues, in play order |\n| `scripts/ensemble_*.md` | Smaller roles by part of the game |\n"
    "| `narration.csv`, `player_choices.csv` | Not recorded unless a narrator or the player is voiced |\n\n"
    "Index and totals: `Claude/story/Voice_recording_script_v2_OPTION.md`. Casting: `Claude/story/Voice_casting_sheets_v1_OPTION.md`.\n")
if os.path.isdir(os.path.dirname(MIRROR)):
    shutil.copytree(OUT, MIRROR, dirs_exist_ok=True)   # network mount: copy over, no delete
    for n in ("Voice_casting_sheets_v1_OPTION.md", "Voice_recording_script_v2_OPTION.md"): shutil.copy(os.path.join(ROOT, "story", n), MIRROR)
print("roles", len(cast), "cues", len(OUTR), "words", words_total, "min", mins_total, "leads", len(leads), "ensemble files", len(ens_files),
      "narr", len(NARR), "choices", len(CHOICE), dict(T))
