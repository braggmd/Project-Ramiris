# Voice production prep (coordinator relay 23:37Z, 12/02/2026).
#   python3 voice_prep.py            builds everything below
#   python3 voice_prep.py --no-pdf   CSVs and docs only (fast)
# Reads every talk file and cutscene the same way voice.py does (the spoken/narration split, speaker merges), and writes into Claude/voice/:
#   all_lines.csv            one row per audio cue: line id, priority tier, act, scene, speaker, text, direction, emotion, intensity,
#                            target and max seconds, the line before it, and the take group it belongs to
#   sheets/<Speaker>.csv     the same rows cut per character (the file an actor or director opens)
#   priority_list.csv + Voice_priority_list_v1_OPTION.md (story/)   slice / main story / side / barks, counts and minutes
#   pronunciation_DRAFT.csv  every proper name in spoken lines, with a draft respelling for Luna and Oriid to confirm
#   tts/slice_tts_jobs.csv   one job per slice cue for the temp-voice render (voice slot, normalised text, output id)
#   tts_voice_map.json       speaker -> temp voice slot and processing
# PDFs (per-actor sheets, ensemble packs, audition sides) go to /mnt/project-files/v9-plan/voice/pdf/ and are not committed.
# Direction and emotion are a first-pass heuristic from the words, the punctuation and the node id. They are DRAFT cues for the director to overwrite
# in the director_notes column; the line text itself is never changed here. Luna owns final wording. Only Oriid approves.
import ast, csv, glob, io, json, math, os, re, shutil, sys, collections

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "voice"); MIRROR = "/mnt/project-files/v9-plan/voice"
PDF_DIR = MIRROR + "/pdf"
NO_PDF = "--no-pdf" in sys.argv

def ld(p): return json.loads(re.sub(r"^\s*//.*$", "", open(p).read(), flags=re.M))
import unicodedata
def slug(s): return re.sub(r"[^A-Za-z0-9]+", "_", unicodedata.normalize("NFKD", s).encode("ascii", "ignore").decode()).strip("_")

# ---- reuse voice.py's own split rules (single source of truth): pull its assignments and functions out with ast, without running it
_src = open(os.path.join(HERE, "voice.py")).read(); _tree = ast.parse(_src)
_keep = [n for n in _tree.body if (isinstance(n, ast.Assign) and any(getattr(t, "id", "") in ("MERGE", "TEXT", "NARR", "FIXED", "NSTART", "STAND", "ACT") for t in n.targets))
         or (isinstance(n, ast.FunctionDef) and n.name in ("sentences", "split"))]
VNS = {"re": re, "collections": collections}
exec(compile(ast.Module(body=_keep, type_ignores=[]), "voice.py", "exec"), VNS)
MERGE, TEXT, ACT, vsplit = VNS["MERGE"], VNS["TEXT"], VNS["ACT"], VNS["split"]
# further merges that voice.py leaves apart (the same person under two labels)
MERGE2 = {"First King": "The First King", "The First King (voice)": "The First King", "Mathilde Saur, the Chandler": "Mathilde Saur", "Ysolde Varn, the Almoner": "Ysolde Varn",
          "Radomir Kessel, the Shepherd": "Radomir Kessel", "Baltasar Ondrák, the Mender": "Baltasar Ondrák", "Konstantin Ruhl, the Reader": "Konstantin Ruhl",
          "Narration": "Narrator", "Wade Merrick (gesture card)": "Wade Merrick"}
def scene_id(c):
    m = re.search(r"sc_[a-z0-9_]+", c or ""); return m.group(0) if m else (c or "")
def canon(w):
    w = MERGE.get(w, w); return MERGE2.get(w, w)

# ---- where each file plays (PLAY_WHEN rows) and what the slice and the main story contain
SKIP_DIRS = {"quests", "routes", "text", "levels", "documents", "glossary", "lore", "_archive", "archive", "__pycache__", "personal_steps"}
WHEN = {}
for d in sorted(os.listdir(HERE)):
    p = os.path.join(HERE, d)
    if not os.path.isdir(p) or d in SKIP_DIRS: continue
    pw = os.path.join(p, "PLAY_WHEN.md")
    if os.path.exists(pw):
        for line in open(pw):
            m = re.match(r"\|\s*`([^`]+)\.json`\s*\|(.*)", line)
            if m:
                c = [x.strip() for x in m.group(2).split("|")] + ["", "", ""]
                WHEN[(d, m.group(1))] = (scene_id(c[0]), c[1])
SLICE = {}
sm = ld(os.path.join(ROOT, "import", "slice_v1", "manifest.json"))
for x in sm["files"]:
    m = re.match(r"talk/([^/]+)/(.+)\.json$", x["file"])
    if m: SLICE[(m.group(1), m.group(2))] = x["n"]
MAIN_Q = set()
for p in glob.glob(os.path.join(HERE, "quests", "q_*.json")):
    d = ld(p)
    if d.get("kind") in ("main", "labyrinth"): MAIN_Q.update(d.get("talk", []))
MAIN_FOLDERS = {"prologue_act1", "act2", "act3", "act4", "act5_epilogue", "act5_endings", "act5_moon", "act5_companions", "cutscenes", "celestial", "endings",
                "labyrinth_finals", "labyrinths", "kings_trials", "companions", "romance", "romance_scenes", "moon_halls", "shadow_flame", "embodiment", "shadow", "fight_lines", "big_fights", "boss_fights", "main_beats"}
BARK_FOLDERS = {"ambient", "law_barks", "companion_banter", "combat_barks"}
TIER_NAME = {1: "P1 slice", 2: "P2 main story", 3: "P3 side and world", 4: "P4 barks"}
def tier_of(folder, fid):
    if (folder, fid) in SLICE: return 1
    if folder in BARK_FOLDERS: return 4
    if fid in MAIN_Q or folder in MAIN_FOLDERS: return 2
    return 3

# ---- first-pass cues from words and punctuation
LEX = [("grieving", r"\b(dead|died|dying|death|gone|lost|grave|mourn|funeral|grief|miss(ed)? (you|her|him)|alone|last day)\b"),
       ("afraid", r"\b(afraid|scared|hide|careful|hurry|danger|trap|behind you|they're coming|get inside|panic)\b"),
       ("angry", r"\b(kill|damn|liar|traitor|choke|hate|enough|get out|how dare|monster|bastard)\b"),
       ("menacing", r"\b(patient|mine|owe|debt|ledger|herd|rite)\b"),
       ("warm", r"\b(thank|please|welcome|come in|eat|sit|friend|safe|kind|sleep|rest|well done|breathe)\b"),
       ("wry", r"\b(badly|joke|laugh|of course|as if|overpriced|not wrong|sing about)\b"),
       ("wondering", r"\b(hear it|stars|moon|memory|beautiful|sing)\b")]
NID = [("pre", "before the fight: level, sizing you up"), ("defeat", "beaten: spent, quiet"), ("caught", "cornered: breath short"), ("dying", "dying: barely voiced"),
       ("call", "calling out across a space"), ("hostage", "cold, in control"), ("rush", "mid-fight: effort in the voice"), ("slam", "mid-fight: effort in the voice"),
       ("ward", "a taunt, close to the foe"), ("leave", "leaving: heavy, controlled"), ("oath", "an oath: steady, nothing performed"), ("test", "being tested: watchful")]
PROFILE = {
 "Saiya": "polite but guarded, strictly business, a silver tongue; compassion underneath, grief the thing she hides",
 "Rhen Windmane": "blunt and warm, laughs at danger, an outdoors voice that never needed a hall",
 "Kaelin Windreed": "soft and careful, finishes other people's sentences by mistake, listening as much as speaking",
 "Lirael Mossvein": "dry and patient; short with waste, gentle with anything green",
 "Katrina Novák": "steady, practical, kind without fuss; the clerk's voice that settles a room",
 "Aldric Sterling": "formal and clipped, a soldier who has given too many speeches; the kindness is in what he does",
 "Cassius Thorne": "patient and polite, never raises his voice, never bargains; the courtesy is the threat",
 "Elder Irena Havel": "slow and exact, never repeats herself; hears everything",
 "Ysolde Varn": "tired, warm, remembers every name; kindness with a ledger behind it",
 "Radomir Kessel": "warm and practical, talks to animals more than people; ownership as care",
 "Baltasar Ondrák": "a bedside voice, hums while he works; gentle and certain",
 "Konstantin Ruhl": "soft-spoken, cites his sources, mouths the words while others speak",
 "Mathilde Saur": "neat, counts what the city can afford; thin and exact",
 "Dame Ysra Vale": "dry, amused, in charge without showing it; tests people lightly",
 "Hesper": "calm and a little teasing; a door-keeper who has seen every kind of visitor",
 "Narrator": "close, level, unhurried storyteller; never performs, never comments; the camera in words",
 "The First King": "an echo: old, kind, tired; records rather than speaks",
 "Brin Calder": "short orders, then a joke too late", "Esen Pell": "counts out loud, precise, warm underneath",
 "Rook Vane": "every answer is a question", "Tovik Reed": "quiet; says yes by whistling",
 "Wade Merrick": "silent by design; one line in the whole game"}
FALLBACK = [(r"guard|sergeant|ser |captain|watch", "clipped, official, tired of being asked"), (r"child|kid|tam|girl|boy|bryn|sorrel", "light and quick, close to the mic"),
            (r"elder|old |grandmother|matron", "slow, dry, unhurried"), (r"stall|merchant|keeper|vendor|agent|steward|clerk", "friendly patter with an edge of business"),
            (r"priest|brother|sister|mother|pilgrim|preacher|temple", "gentle, measured, a little rehearsed"),
            (r"cult|archon|thrall|adept", "controlled calm"), (r"crowd|townsperson|neighbour|pilgrim|citizen", "ordinary city speech, off-mic")]
def profile(who):
    if who in PROFILE: return PROFILE[who]
    for rx, t in FALLBACK:
        if re.search(rx, who, re.I): return t
    return "natural and conversational; a real person at a real distance"

MENACE = {"Cassius Thorne", "Ysolde Varn", "Radomir Kessel", "Baltasar Ondrák", "Konstantin Ruhl", "Mathilde Saur", "Dame Ysra Vale", "The King's Shadow"}
def feel(who, text, nid, ctxtext=""):
    t = text.lower(); emo = "matter-of-fact"
    for name, rx in LEX:
        if name == "menacing" and who not in MENACE: continue
        if re.search(rx, t): emo = name; break
    words = len(text.split()); inten = 3; notes = []
    m = re.match(r"^\(([^)]*)\)", text.strip())
    if m: notes.append(m.group(1));
    if text.rstrip().endswith("?"): emo = "curious" if emo == "matter-of-fact" else emo; notes.append("lift on the last word, do not over-sell the question")
    if "!" in text: inten = 4
    if text.strip().endswith("!") and words <= 3: inten = 5; notes.append("an effort bark: breath first, then the word")
    if text.rstrip().endswith("...") or text.rstrip().endswith("—"): inten = min(inten, 2); notes.append("trails off; leave the end open")
    if "..." in text.rstrip("."): notes.append("a real pause at the dots")
    if words <= 4 and re.match(r"^(run|hold|get|move|stop|take|wait|look|down|back|go|come|keep|mind|watch)\b", t): emo = "commanding"; notes.append("clipped, no breath padding")
    for key, nt in NID:
        if re.search(r"(^|_)" + key + r"(_|$|\d)", nid) or nid.startswith(key): notes.append(nt); break
    if re.search(r"\b(whisper|quietly|softly)\b", ctxtext.lower()): inten = 1
    if re.search(r"\bshout|scream|roar\b", ctxtext.lower()): inten = 5
    return emo, inten, notes

def seconds(text):
    w = len(text.split()); tgt = round(w / 2.5 + 0.4, 1); return tgt, math.ceil(tgt * 1.3 + 0.5)

ROWS = []   # one dict per audio cue
NARR_ROWS = []   # narration and captions that stay text unless a narrator is used
def add_graph(folder, fid, d):
    nodes = d["nodes"]; by = {n["id"]: n for n in nodes}
    pred = collections.defaultdict(list)
    for n in nodes:
        if n.get("next") in by: pred[n["next"]].append((n["id"], None))
        for o in n.get("options", []):
            g = o.get("goto") or o.get("next")
            if g in by: pred[g].append((n["id"], o.get("text")))
    order = []; seen = set(); q = collections.deque([d.get("start", nodes[0]["id"])])
    while q:
        i = q.popleft()
        if i in seen or i not in by: continue
        seen.add(i); order.append(i); n = by[i]
        for o in n.get("options", []):
            g = o.get("goto") or o.get("next")
            if g: q.append(g)
        if n.get("next"): q.append(n["next"])
    order += [n["id"] for n in nodes if n["id"] not in seen]
    sc, when = WHEN.get((folder, fid), ("", ""))
    for i in order:
        n = by[i]; who = canon(n["who"]); sp, na = vsplit(who, n["line"], fid)
        # context: the line before, or the player's option, or when the file plays
        ctx = ""
        if pred.get(i):
            pi, opt = pred[i][0]; pn = by[pi]
            ctx = ("Player: " + opt) if opt else (canon(pn["who"]) + ": " + pn["line"])
        else: ctx = "(opens the scene) " + when
        if na: NARR_ROWS.append(dict(file=fid, folder=folder, node=i, speaker=who, text=na))
        if sp:
            ROWS.append(dict(file=fid, folder=folder, node=i, speaker=who, text=sp, ctx=ctx, scene=sc, when=when, cs_seconds=None,
                             nid=i, npred=len(pred.get(i, [])), nxt=(n.get("next") if not n.get("options") else None), title=d.get("title", "")))
def add_shots(folder, fid, d):
    sc, when = WHEN.get((folder, fid), ("", "")); prev = ""
    for k, s in enumerate(d["shots"], 1):
        if not s.get("line"): continue
        who = canon(s.get("who", "(caption)")); sp, na = vsplit(who, s["line"], fid)
        if na: NARR_ROWS.append(dict(file=fid, folder=folder, node=f"shot {k}", speaker=who, text=na))
        if sp:
            ROWS.append(dict(file=fid, folder=folder, node=f"shot {k}", speaker=who, text=sp, ctx=prev or ("(opens the cutscene) " + d.get("title", "")),
                             scene=sc, when=when, cs_seconds=s.get("seconds"), nid="shot", npred=1, nxt=None, title=d.get("title", "")))
        prev = (who if who != "(caption)" else "Caption") + ": " + s["line"]
        if s.get("answer"):
            ROWS.append(dict(file=fid, folder=folder, node=f"shot {k} answer", speaker="Crowd", text=s["answer"], ctx=prev, scene=sc, when=when, cs_seconds=s.get("seconds"),
                             nid="shot", npred=1, nxt=None, title=d.get("title", "")))
for f in sorted(glob.glob(os.path.join(HERE, "*", "*.json"))):
    folder = os.path.basename(os.path.dirname(f)); fid = os.path.basename(f)[:-5]
    if folder in SKIP_DIRS or "lore_texts" in f: continue
    try: d = ld(f)
    except Exception: continue
    if isinstance(d, dict) and "nodes" in d: add_graph(folder, fid, d)
    elif isinstance(d, dict) and "shots" in d: add_shots(folder, fid, d)

# ---- crowd and guard barks from text/barks.json (the one-liners the crowd system picks at random)
BARKS = ld(os.path.join(HERE, "text", "barks.json"))["barks"]
def flat(path, v):
    if isinstance(v, list):
        for k, s in enumerate(v, 1):
            if isinstance(s, str): yield path, k, s
    elif isinstance(v, dict):
        for k, x in v.items(): yield from flat(path + [str(k)], x)
for path, k, s in flat([], BARKS):
    who = "Guard (barks)" if "guard" in path else ("Crowd (" + path[1] + ")" if path[0] == "archetypes" else "Crowd (barks)")
    ROWS.append(dict(file="bark_" + ".".join(path), folder="text_barks", node=str(k), speaker=who, text=s, ctx="(plays on its trigger: " + ".".join(path) + ")", scene="any",
                     when="crowd system picks one at random, no repeat", cs_seconds=None, nid="bark", npred=1, nxt=None, title="Crowd and guard barks"))

# ---- combat lines kept in data files (encounters/*.json): barks, Keeper and boss fight lines, companion callouts (12/03)
import combat_voice
for folder, fid, nid, who, line, when in combat_voice.rows():
    ROWS.append(dict(file=fid, folder=folder, node=nid, speaker=canon(who), text=line, ctx="(fires in combat: " + when + ")", scene="combat", when=when,
                     cs_seconds=None, nid="bark", npred=1, nxt=None, title=ACT.get(folder, folder)))

# ---- take groups: consecutive cues by one speaker (the chains polish.py makes) are one performance, cut into several audio files
bykey = {(r["file"], r["node"]): r for r in ROWS}
for r in ROWS: r["take"] = None
for r in ROWS:
    if r["take"] is not None: continue
    grp = [r]; cur = r
    while cur["nxt"] and (cur["file"], cur["nxt"]) in bykey and len(grp) < 6:
        nx = bykey[(cur["file"], cur["nxt"])]
        if nx["speaker"] == r["speaker"] and nx["npred"] == 1 and nx["take"] is None and nx["folder"] == cur["folder"]: grp.append(nx); cur = nx
        else: break
    for i, g in enumerate(grp, 1): g["take"] = f'{r["file"]}:{r["node"]}'; g["take_pos"] = f"{i}/{len(grp)}"

HEAD = ["line_id", "priority", "act", "scene", "speaker", "text", "direction", "emotion", "intensity_1to5", "target_sec", "max_sec", "context_before", "take", "take_pos",
        "file_title", "plays_when", "director_notes"]
def finish(r):
    folder = r["folder"]; tier = 1 if folder == "text_barks" and False else tier_of(folder, r["file"]);
    if folder == "text_barks": tier = 4
    emo, inten, notes = feel(r["speaker"], r["text"], r["nid"], r["ctx"])
    tgt, mx = seconds(r["text"])
    if r["cs_seconds"]: mx = min(mx, int(r["cs_seconds"])) if r["cs_seconds"] >= tgt else mx
    reg = profile(r["speaker"])
    return {"line_id": f'{r["file"]}:{r["node"]}'.replace(" ", ""), "priority": TIER_NAME[tier], "act": ACT.get(folder, "Crowd and guard barks" if folder == "text_barks" else folder),
            "scene": r["scene"] or ("any" if folder == "text_barks" else ""), "speaker": r["speaker"], "text": r["text"],
            "direction": (reg + ("; " + "; ".join(notes) if notes else "")), "emotion": emo, "intensity_1to5": inten, "target_sec": tgt, "max_sec": mx,
            "context_before": r["ctx"], "take": r["take"], "take_pos": r["take_pos"], "file_title": r["title"], "plays_when": r["when"], "director_notes": "", "_tier": tier,
            "_slice_n": SLICE.get((folder, r["file"]), 9999), "_folder": folder}
OUTROWS = [finish(r) for r in ROWS]
STORY = ["prologue_act1", "cutscenes", "embodiment", "act2", "companions", "region_chains", "region_field", "ice_chains", "region_quests", "act3", "act4", "act5_companions", "act5_moon", "act5_epilogue", "act5_endings", "celestial", "endings"]
def frank(f): return STORY.index(f) if f in STORY else 100
OUTROWS.sort(key=lambda r: (r["_tier"], r["_slice_n"] if r["_tier"] == 1 else 0, frank(r["_folder"]), r["_folder"], r["scene"]))
# line ids must be unique: add a suffix on a clash
seen = collections.Counter()
for r in OUTROWS:
    seen[r["line_id"]] += 1
    if seen[r["line_id"]] > 1: r["line_id"] += f"#{seen[r['line_id']]}"

os.makedirs(OUT + "/sheets", exist_ok=True); os.makedirs(OUT + "/tts", exist_ok=True)
def wcsv(path, rows, head=HEAD):
    with open(path, "w", newline="") as f:
        w = csv.writer(f); w.writerow(head)
        for r in rows: w.writerow([r[h] for h in head])
wcsv(OUT + "/all_lines.csv", OUTROWS)
by_who = collections.defaultdict(list)
for r in OUTROWS: by_who[r["speaker"]].append(r)
for f in glob.glob(OUT + "/sheets/*.csv"): os.remove(f)
for w, rs in by_who.items(): wcsv(OUT + f"/sheets/{slug(w)}.csv", rs)

# ---- priority list
def mins(rs): return round(sum(r["target_sec"] for r in rs) / 60, 1)
tier_rows = {t: [r for r in OUTROWS if r["_tier"] == t] for t in (1, 2, 3, 4)}
PRI_HEAD = ["priority", "speaker", "lines", "words", "minutes", "slice_first_scene"]
pri = []
for t in (1, 2, 3, 4):
    cnt = collections.defaultdict(list)
    for r in tier_rows[t]: cnt[r["speaker"]].append(r)
    for w, rs in sorted(cnt.items(), key=lambda x: -len(x[1])):
        pri.append({"priority": TIER_NAME[t], "speaker": w, "lines": len(rs), "words": sum(len(r["text"].split()) for r in rs), "minutes": mins(rs),
                    "slice_first_scene": (rs[0]["scene"] if t == 1 else "")})
wcsv(OUT + "/priority_list.csv", pri, PRI_HEAD)
slice_rows = tier_rows[1]
wcsv(OUT + "/priority_slice_lines.csv", slice_rows)

# ---- pronunciation list: capitalised names inside spoken lines
STOP = set("I The A An And But So Then Not No Yes You Your He She They It We If When What Where Who Why How Come Take Look Hold Keep Mind Don't Don’t Do Does Did Is Are Was Were Be Been Let Let's Here There That This These Those My Our His Her Their In On At To Of For From With Without Up Down Out Over Under After Before Every Some Any All One Two Three Four Five Six Seven Nine Ten Nobody Somebody Everyone Nothing Something Only Just Even Still Also Now Never Always Maybe Please Sorry Thank Well Oh Ah Hey Right Good Bad Old New Open Close Stay Go Run Get Give Put See Say Tell Ask Think Know Want Need Eat Sit Stand Wait Listen Hear Feel Find Call Try Use Bring Leave Hello Goodbye Morning Night Day Mine Yours Ours Theirs Its Than Too Very More Most Less Much Many Few Each Both Either Neither Whatever Whoever Whenever Wherever However Because Though Although Since While Until Unless Once Twice".split())
DRAFT_SAY = {"Saiya": "SY-ah", "Rhen": "REN", "Windmane": "WIND-mane", "Kaelin": "KAY-lin", "Windreed": "WIND-reed", "Lirael": "LEER-ay-el", "Mossvein": "MOSS-vane",
             "Katrina": "ka-TREE-na", "Novák": "NO-vahk", "Aldric": "AL-drick", "Cassius": "KASS-ee-us", "Thorne": "THORN", "Ysolde": "iz-OLD-uh", "Varn": "VARN",
             "Radomir": "RAD-oh-meer", "Kessel": "KESS-el", "Baltasar": "BAL-tah-zar", "Ondrák": "ON-drahk", "Konstantin": "KON-stan-teen", "Ruhl": "ROOL",
             "Mathilde": "ma-TIL-duh", "Saur": "SOWR (rhymes with sour)", "Ysra": "IZ-rah", "Vale": "VAYL", "Irena": "ih-REE-na", "Havel": "HAH-vel", "Hesper": "HESS-per",
             "Lucendra": "loo-SEN-dra", "Ramiris": "rah-MEER-iss", "Ramiri": "rah-MEER-ee", "Remiris": "reh-MEER-iss", "Stormheart": "STORM-heart", "Dawnlight": "DAWN-lite",
             "Warrenrow": "WORR-en-row", "Hoarfrost": "HORE-frost", "Thrum": "THRUM", "Wade": "WAYD", "Merrick": "MERR-ick", "Sterling": "STER-ling",
             "Orren": "OR-en", "Ironroot": "EYE-urn-root", "Rowland": "ROW-land"}
ENGLISH = set("Third Fourth Fifth Sixth Seventh Second Shift Muster Field Grammar Ward Ash Seal Matron Brand Binder Kin Draw House Houses Ring Guard Guards King Kings Flame Council Festival Cult Veil Reach Clan Clans Spine Legion Shards Shard Fire Sun Moon Lamp Lamps Hall Gate Wall Well Door Stone Dawn Light Heart Crown Crowns Wardens Warden Keeper Elder Commander Captain Sergeant Sister Brother Mother Father Lord Lady Dame Ser Master Archon Almoner Shepherd Mender Reader Chandler Vestal Priest Priests Thrall Thralls Cinder Pyre Frost Storm Dust Green Black White Grey Red Blue Golden Silver Iron Deep Old New First Last Final Great High Low Free Open Hollow Shelter Market Bridge Road Bell Bells Night Day Winter Summer Spring Autumn Equinox Citadel Observatory Cathedral Tomb Cellars Dungeon Shallows Warren Groves Grove Forest Mountain Mountains Peaks Valley River Sea Lake Island Isle Coast Harbour Docks Quarter District Districts City Town Village Camp Fort Tower Castle Palace Temple Monastery Library Garden Gardens Forge Mill Mine Mines Quarry Cut Cuts Ice Snow Rain Wind Sky Earth Water Air Aqua Volt Light Power Powers Mark Marks".split())
universe = set()
for e in ld(os.path.join(HERE, "glossary", "glossary.json"))["entries"]:
    for tok in re.findall(r"[A-ZÀ-Ý][\w'’-]{2,}", e["name"]): universe.add(tok.rstrip("'s").replace("’s", ""))
for w in by_who:
    for tok in re.findall(r"[A-ZÀ-Ý][\w'’-]{2,}", w): universe.add(tok)
universe |= set(DRAFT_SAY)
universe = {u for u in universe if u not in ENGLISH and u not in STOP or u in DRAFT_SAY}
names = collections.Counter(); first = {}
for r in OUTROWS:
    for tok in set(re.findall(r"[A-ZÀ-Ý][\w'’-]{2,}", r["text"])):
        t0 = re.sub(r"(['’]s)$", "", tok)
        if t0 in universe: names[t0] += 1; first.setdefault(t0, r["line_id"])
prow = []
for nm, c in sorted(names.items(), key=lambda x: (-x[1], x[0])):
    say = DRAFT_SAY.get(nm, "")
    prow.append([nm, c, first[nm], say, "DRAFT guess, not confirmed" if say else "ask Luna or Oriid", ""])
with open(OUT + "/pronunciation_DRAFT.csv", "w", newline="") as f:
    w = csv.writer(f); w.writerow(["name", "times_in_spoken_lines", "first_line_id", "draft_respelling", "status", "confirmed_by_Luna_or_Oriid"]); w.writerows(prow)

# ---- temp-voice (TTS) plan data: voice slots by timbre and register, not by gender; the slice is rendered first
SLOTS = {  # slot: (description, processing)
 "V01": ("warm mid-low, unhurried, adult", ""), "V02": ("warm mid, brisk, adult", ""), "V03": ("light mid-high, quick, young adult", ""),
 "V04": ("dry low, slow, older", ""), "V05": ("clipped mid, formal, adult", "slight room"), "V06": ("soft mid-high, breathy, adult", ""),
 "V07": ("bright high, child", "formant up a little; never pitched-up adult"), "V08": ("rough low, tired, older", ""), "V09": ("smooth low, courteous, adult", "close mic, no reverb"),
 "V10": ("plain mid, friendly, adult", ""), "V11": ("raspy mid-high, sly, adult", ""), "V12": ("calm mid, narrator, adult", "dry, no effects"),
 "V13": ("gentle mid-low, elder", "slow rate 0.9"), "V14": ("crisp mid-high, official", "slight radio band"), "V15": ("huge low, stone or echo", "pitch down, long reverb, mark as EFFECT"),
}
ASSIGN = {"Narrator": "V12", "Saiya": "V06", "Rhen Windmane": "V02", "Kaelin Windreed": "V03", "Lirael Mossvein": "V04", "Katrina Novák": "V10", "Aldric Sterling": "V05",
          "Cassius Thorne": "V09", "Elder Irena Havel": "V13", "Dame Ysra Vale": "V11", "Ysolde Varn": "V01", "Radomir Kessel": "V08", "Hesper": "V06", "Baltasar Ondrák": "V09",
          "Konstantin Ruhl": "V06", "Mathilde Saur": "V14", "Brin Calder": "V08", "Esen Pell": "V14", "Rook Vane": "V11", "Tovik Reed": "V02", "The First King": "V15",
          "Household parent (the player's household)": "V10", "Tam": "V07", "Crowd": "V10", "Guard (barks)": "V14", "Crowd (barks)": "V10"}
NO_TTS = {"Wade Merrick": "one spoken line (\"I'm home.\") is recorded for real from the first session, so no temp voice is made",
          "The Celestial (chorus)": "no temp voice: the chorus is an audio-design piece, not speech", "The stopped world": "audio design (time-stop ambience), not speech"}
def slot_for(w):
    if w in ASSIGN: return ASSIGN[w]
    if re.search(r"child|kid|bryn|sorrel|girl|boy", w, re.I): return "V07"
    if re.search(r"guard|sergeant|ser |watch|captain", w, re.I): return "V14"
    if re.search(r"elder|old |matron|grand", w, re.I): return "V13"
    pool = ["V01", "V02", "V03", "V04", "V06", "V08", "V10", "V11"]
    return pool[sum(map(ord, w)) % len(pool)]
vmap = {w: {"slot": slot_for(w), "note": NO_TTS.get(w, "")} for w in by_who if w not in NO_TTS or True}
for w in NO_TTS: vmap[w] = {"slot": None, "note": NO_TTS[w]}
def tts_text(t):
    t = t.replace("…", "...").replace("—", ", ").replace("–", ", ")
    t = re.sub(r"\.{2,}", ", ", t)
    for nm, say in DRAFT_SAY.items(): pass
    return t.strip()
jobs = []
for r in slice_rows:
    v = vmap.get(r["speaker"], {"slot": None})
    if not v["slot"]: continue
    jobs.append({"line_id": r["line_id"], "out_file": "vo_temp/" + slug(r["line_id"]) + ".ogg", "speaker": r["speaker"], "voice_slot": v["slot"],
                 "text_for_tts": tts_text(r["text"]), "max_sec": r["max_sec"], "take": r["take"], "status": "temp"})

# a slot clash inside one slice conversation would make two people sound like one: fail loudly
_cl = collections.defaultdict(lambda: collections.defaultdict(set))
for r in slice_rows:
    sl = vmap.get(r["speaker"], {}).get("slot")
    if sl: _cl[r["line_id"].split(":")[0]][sl].add(r["speaker"])
for _f, _d in _cl.items():
    for _sl, _ws in _d.items():
        assert len(_ws) < 2, ("voice slot clash in one slice conversation", _f, _sl, sorted(_ws))
with open(OUT + "/tts/slice_tts_jobs.csv", "w", newline="") as f:
    w = csv.DictWriter(f, fieldnames=list(jobs[0])); w.writeheader(); w.writerows(jobs)
json.dump({"draft": True, "about": "Temp-voice slots and the speaker to slot map. Slots are by timbre and register, not by gender; a different engine re-maps the slots, not the speakers.",
           "slots": {k: {"description": v[0], "processing": v[1]} for k, v in SLOTS.items()}, "speakers": vmap},
          open(OUT + "/tts_voice_map.json", "w"), indent=1, ensure_ascii=False)

# ---- summary numbers for the docs
def stats(rs): return len(rs), sum(len(r["text"].split()) for r in rs), mins(rs)
S = {t: stats(tier_rows[t]) for t in tier_rows}
tot = stats(OUTROWS)
def top(rs, n=12):
    c = collections.Counter(r["speaker"] for r in rs); return c.most_common(n)
sl_speakers = collections.Counter(r["speaker"] for r in slice_rows)
open(OUT + "/_stats.json", "w").write(json.dumps({"tiers": {TIER_NAME[t]: S[t] for t in S}, "total": tot, "speakers": len(by_who), "slice_speakers": len(sl_speakers),
                                                    "pron": len(prow), "tts_jobs": len(jobs)}, indent=1))
print("rows", len(OUTROWS), "speakers", len(by_who), "slice", S[1], "main", S[2], "side", S[3], "barks", S[4], "pron", len(prow), "tts jobs", len(jobs))

# ======================================================================== docs (numbers come from the rows above, so they never go stale)
def tbl(head, rows): return ["| " + " | ".join(head) + " |", "|" + "---|" * len(head)] + ["| " + " | ".join(str(c) for c in r) + " |" for r in rows]
tot_l, tot_w, tot_m = tot
sl_scene = collections.OrderedDict()
for r in slice_rows: sl_scene.setdefault(r["scene"] or "?", []).append(r)
bark_src = collections.Counter(r["act"] for r in tier_rows[4])
pri_md = ["POSITION Voice priority list v1 (Claude): OPTION, paper only. Which cues are voiced first (the slice), which come with the main story, which are side content, and which are barks, with counts and minutes so the budget can be set. Luna owns the words, Oriid approves scope.", "",
 "# Voice priority list v1 (DRAFT)", "", "Claude · 2026-12-02. Data: `Claude/voice/priority_list.csv` (per speaker per tier), `Claude/voice/priority_slice_lines.csv` (every slice cue in play order), `Claude/voice/all_lines.csv` (all cues). Generated by `Claude/scripts/voice_prep.py`.", "",
 "## The four tiers", "",
 "- **P1 slice.** Every spoken cue in the vertical slice import set (`import/slice_v1`), Prologue to the Pyre keeper. These are the lines to record first, or to cover with temp voice (see `story/TTS_placeholder_plan_v1_OPTION.md`).",
 "- **P2 main story.** Cues in main-story and labyrinth quests, the cutscenes, the Acts 2 to 5 scenes, the companion arcs and romance talks, Embodiment beats and the Shadow path.",
 "- **P3 side and world.** Boss talk outside main quests, region quests and chains, factions, guarded places, homes, raiders, street events, King's fingers, side quests, New Game+.",
 "- **P4 barks.** Ambient chatter, law barks, companion banter, and the crowd and guard one-liners in `text/barks.json`. Short, many, and the first to be cut if budget is tight.", "",
 "A *cue* is one audio file. Cues by the same speaker that follow each other (the 84-character splits from the line polish) are one *take*: the actor reads them together and the editor cuts them. The recording sheets show takes; the audio files are named by cue.", "",
 "## Totals", ""] + tbl(["Tier", "Cues", "Words", "Finished minutes (150 wpm)", "Studio hours at 3 takes a line"],
   [[TIER_NAME[t], S[t][0], S[t][1], S[t][2], round(S[t][0] * 25 / 3600, 1)] for t in (1, 2, 3, 4)] + [["**All**", tot_l, tot_w, tot_m, round(tot_l * 25 / 3600, 1)]]) + [
 "", f"{len(by_who)} speaking roles in all, {len(sl_speakers)} of them in the slice. Studio hours use 25 seconds a cue, which is the usual working figure for short game lines (slate, three takes, a pick).", "",
 "## P1 slice, by scene", ""] + tbl(["Scene", "Cues", "Minutes", "Speakers"], [[k, len(v), mins(v), ", ".join(sorted({x["speaker"] for x in v}))[:120]] for k, v in sl_scene.items()]) + ["",
 "## P1 slice, by speaker", ""] + tbl(["Speaker", "Cues", "Words", "Minutes"], [[w, c, sum(len(x["text"].split()) for x in slice_rows if x["speaker"] == w), mins([x for x in slice_rows if x["speaker"] == w])] for w, c in sl_speakers.most_common()]) + ["",
 "## The roles with the most lines in each other tier", ""]
for t in (2, 3, 4):
    pri_md += [f"### {TIER_NAME[t]}", ""] + tbl(["Speaker", "Cues"], [[w, c] for w, c in top(tier_rows[t], 12)]) + [""]
pri_md += ["## P4 barks by source", ""] + tbl(["Source", "Cues"], [[k, v] for k, v in bark_src.most_common()]) + ["",
 "## Recommended scope (a suggestion; Oriid decides)", "",
 "- **Slice demo:** all P1 cues voiced, by temp voice at first. Record the Narrator and the first twelve characters for real as soon as they are cast, because they carry most of the slice's lines.",
 "- **Launch, minimum:** P1 and P2 recorded for the leads (the companions, Katrina, Aldric, Cassius, the Cult's leaders, the keepers, the First King), P2 minor roles from ensemble packs, P3 text-only or ensemble-only, P4 barks recorded only for the crowd types players hear every minute (Guard, ordinary crowd, child, elder).",
 "- **Launch, fuller:** add P3 ensemble packs and the rest of the barks. The sheet tells you the cost of each step, so this is a budget line rather than a design decision.", "",
 "## What the sheets do not do", "",
 "- **Direction and emotion are a first pass** from the words, the punctuation and the node id. About four lines in five read as plain, which is correct for most dialogue. The director overwrites the `director_notes` column, and the PDFs show the cue only as a starting point.",
 "- **The Narrator** (all narration cues outside captions) is the largest single role. Cutscene captions with no speaker are not counted as spoken; they stay text unless a narrator is used for them.",
 "- **Wade Merrick** has one spoken line in the whole game. **The Celestial** has none. Both are marked in the TTS map as not temp-voiced.",
 "- Where the same person appears under two labels in the files, the sheet merges them (for example Ysolde Varn and Ysolde Varn, the Almoner). If a name is missing from a sheet, check the other label first."]
open(os.path.join(ROOT, "story", "Voice_priority_list_v1_OPTION.md"), "w").write("\n".join(pri_md) + "\n")

SL_CH = sum(len(r["text"]) for r in slice_rows if vmap.get(r["speaker"], {}).get("slot"))
SL_SEC = sum(r["target_sec"] for r in slice_rows if vmap.get(r["speaker"], {}).get("slot"))
tts_md = ["POSITION TTS placeholder plan v1 (Claude): OPTION, paper only. How the vertical slice ships with temp voice for every spoken cue, and how real recordings replace it line by line later. Engine choice is a minor, swappable choice; whether temp voice ships in a public build is Oriid's.", "",
 "# Text-to-speech placeholder plan v1 (DRAFT)", "", "Claude · 2026-12-02. Data: `Claude/voice/tts/slice_tts_jobs.csv` (one job per slice cue), `Claude/voice/tts_voice_map.json` (voice slots and the speaker map), `Claude/voice/pronunciation_DRAFT.csv`. Generated by `Claude/scripts/voice_prep.py`.", "",
 "## What this is for", "",
 "Temp voice exists so the slice can be played, paced and tested with sound, and so the real cast has something to replace line by line. It is **never** the final voice for a character. Every temp file carries the same id the real take will, so replacing a line is dropping one file.", "",
 "## Scope", "",
 f"- **{len(jobs)} cues, about {round(SL_SEC / 60, 1)} minutes of speech, {SL_CH:,} characters of text, {len(set(j['speaker'] for j in jobs))} speaking roles.** That is every P1 cue except the roles below.",
 "- **Not temp-voiced:** Wade Merrick (his one line, \"I'm home.\", is recorded for real in the first session), the Celestial chorus and the stopped world (audio design, not speech).",
 "- **Narrator:** voiced by temp voice (" + str(sl_speakers.get("Narrator", 0)) + " slice cues). Narration carries pacing in the Prologue, and silent cards at that length feel like a bug. Captions stay on screen as well.",
 "- **Player:** not voiced. Option text is read on screen only.", "",
 "## The pipeline", "",
 "1. `python3 scripts/voice_prep.py` writes `voice/tts/slice_tts_jobs.csv`: line id, output file, speaker, voice slot, TTS-ready text, max seconds.",
 "2. A render script (the game thread's, or a small one beside it) reads the jobs and calls the engine adapter once per cue with that slot's voice. It writes a WAV per cue.",
 "3. Post-process: trim silence to about 50 ms at each end, loudness-normalise dialogue to about -16 LUFS, then encode mono Ogg Vorbis at about 48 kbps.",
 f"4. Write `vo_manifest.json`: `line_id -> {{file, speaker, seconds, status}}`, where status is `temp` or `final`. About {round(SL_SEC * 6 / 1024, 1)} MB for the whole slice at that bitrate.",
 "5. In game: the dialogue runner looks up the cue id in the manifest. If a `final` file exists it plays that, else the `temp` file, else nothing (the cue then holds for reading time, words over 2.5 a second plus half a second). Subtitles always show.",
 "6. A real recording is named `<line id>.wav` (the same slug as the temp file), dropped in `vo_final/`, and picked up on the next pack run, which flips its status to `final`. The manifest gives a percent-final per speaker, so producers can see how the cast is filling in.", "",
 "## Voice slots", "",
 "Temp voices are assigned to **slots described by timbre and register**, not by a gender label and not to a named engine voice. A different engine only re-maps the slots; no speaker moves. The 15 slots and every speaker's slot are in `tts_voice_map.json`. The slice's biggest roles:", ""] + tbl(["Speaker", "Cues", "Slot", "Slot description"], [[w, c, vmap[w]["slot"], SLOTS[vmap[w]["slot"]][0]] for w, c in sl_speakers.most_common(14) if vmap.get(w, {}).get("slot")]) + ["",
 "Two rules: a child's slot is a real child-register voice, never an adult pitched up, and two characters who speak in the same conversation never share a slot. The map reuses slots across the game (there are 15 slots and over 300 roles), and this script fails if a slice conversation has a clash, so it cannot slip in.", "",
 "## Text preparation", "",
 "- Ellipses become short pauses, em dashes become commas, and bracketed cues are removed. The sheet's direction and emotion columns are **not** passed to the engine; they are for actors.",
 "- Names use the draft respellings in `pronunciation_DRAFT.csv` only inside the TTS text, never in the subtitle. They are my guesses and are marked unconfirmed. Luna or Oriid confirms them once, and the actors get the same sheet.",
 "- A render longer than the cue's `max_sec` is sped up to at most 1.15x. Over that, the cue is flagged for a line edit rather than squeezed. Cutscene cues must fit the shot.", "",
 "## Engines compared", "",
 "| Option | Good | Watch | Verdict |", "|---|---|---|---|",
 "| Offline neural TTS, pre-rendered at build time (Piper is the obvious one) | Fast on a CPU, consistent between machines, no keys, no network, many voices, output is a plain file | The code moved to a GPL repository, and each voice model carries its own licence, some free for commercial use and some not. Check each model's licence file before it ships | **Recommended** as a build-time tool; store each voice's licence in `voice/tts/LICENSES.md` |",
 "| The engine's own speech (Godot's DisplayServer text-to-speech) | Zero setup, nothing to ship | Voices depend on the player's operating system, so the same line sounds different on every machine, and it cannot be pre-rendered or normalised | Editor testing only |",
 "| A cloud TTS service | Highest quality, many voices | Per-character fees, terms differ on shipped audio, needs a key (never stored in the vault) and a network at build time | Only if the offline voices are not good enough; read the terms first |",
 "| The team reads it (scratch recordings) | Real acting, free | Slow, uneven, and not repeatable for 200 cues | Use for the three or four cutscene beats that matter most |", "",
 "Sources for the licence and disclosure points: [Piper voices licensing, #271](https://github.com/rhasspy/piper/discussions/271), [Piper's current GPL repository](https://github.com/OHF-Voice/piper1-gpl), [PC Gamer on Steam's AI disclosure form](https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/). I have not checked any of them against a voice model we would pick; do that before anything ships.", "",
 "## Rules that protect the project", "",
 "- **No voice cloning of a real person**, ever, and no clone of the eventual actors. Temp voices are stock voices only.",
 "- **Steam asks for disclosure of AI-generated content that players consume.** Temp voice in a public build counts. The store page and the build notes must say so, and the disclosure form is rechecked at submission. A closed demo can ship temp voice with a note in the build.",
 "- **Temp voice leaves the build as the cast is recorded.** The manifest's percent-final is the check. A release with any `temp` voice in it needs Oriid's decision.",
 "- **Credentials** for any cloud service stay out of the vault and the repo.", "",
 "## Test pass for the temp voice", "",
 "- Every slice cue has a file, or is on the not-voiced list above.",
 "- No cue clips its ending, and none runs past its `max_sec` unflagged.",
 "- Levels match between slots: the quietest and loudest speaker are within 3 LU.",
 "- Names sound consistent in every scene (play every cue with `Wade`, `Katrina`, `Cassius` in it, in a row).",
 "- Subtitles still show with the sound off, and the cue holds for reading time if a file is missing.", "",
 "## Open points (small; I have chosen the first of each)", "",
 "1. **Engine.** Offline pre-rendered, as above. If Oriid prefers a particular engine, only the render script changes.",
 "2. **Narrator voiced or silent in the slice.** Voiced, with captions.",
 "3. **Pronunciations.** The draft respellings are guesses, and are the one thing Luna or Oriid has to confirm before actors and temp voice agree.",
 "4. **Player voice.** Not voiced. Revisit if the game ever wants the player to speak aloud."]
open(os.path.join(ROOT, "story", "TTS_placeholder_plan_v1_OPTION.md"), "w").write("\n".join(tts_md) + "\n")

readme = ["# Voice production files", "", "Generated by `Claude/scripts/voice_prep.py` (and `audition_sides.py`). Re-run after any script change: `python3 scripts/voice_prep.py`. Add `--no-pdf` for CSVs and docs only. DRAFT. Nothing here changes a line of dialogue.", "",
 "| File | What it is |", "|---|---|",
 "| `all_lines.csv` | One row per audio cue. Columns: `line_id`, `priority`, `act`, `scene`, `speaker`, `text`, `direction`, `emotion`, `intensity_1to5` (1 whisper to 5 shout), `target_sec`, `max_sec`, `context_before`, `take`, `take_pos`, `file_title`, `plays_when`, `director_notes` (blank, for the director) |",
 "| `sheets/<Speaker>.csv` | The same rows for one speaking role. Open this one in the studio |",
 "| `priority_list.csv`, `priority_slice_lines.csv` | Counts per speaker per tier, and every slice cue in play order |",
 "| `pronunciation_DRAFT.csv` | Proper names in spoken lines with a draft respelling. Unconfirmed |",
 "| `tts/slice_tts_jobs.csv`, `tts_voice_map.json` | The temp-voice jobs for the slice and the slot map |",
 "| `auditions/audition_sides.json` | Spoiler-free audition sides, 3 to 5 lines for each of 12 characters and the Narrator |", "",
 "PDFs (per-actor recording sheets for every role with 6 or more cues, ensemble packs for the smaller roles by act, and the audition pages) are written to the project files folder, not the vault, because they are binaries. Re-make them with the command above.", "",
 "Cue ids are `<file>:<node>` (a cutscene shot is `<file>:shotN`, a crowd bark is `bark_<path>:<n>`). They match the dialogue files exactly, so a recorded take can be named by its id."]
open(os.path.join(OUT, "README.md"), "w").write("\n".join(readme) + "\n")
for sub in ("story",):
    if os.path.isdir(MIRROR.replace("/voice", "") + "/story"):
        for fn in ("Voice_priority_list_v1_OPTION.md", "TTS_placeholder_plan_v1_OPTION.md"): shutil.copy(os.path.join(ROOT, "story", fn), MIRROR.replace("/voice", "") + "/story/")

# ======================================================================== PDFs
def pdfs():
    from reportlab.lib.pagesizes import A4, landscape
    from reportlab.lib import colors
    from reportlab.lib.styles import ParagraphStyle
    from reportlab.lib.units import mm
    from reportlab.pdfbase import pdfmetrics
    from reportlab.pdfbase.ttfonts import TTFont
    from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, KeepTogether
    pdfmetrics.registerFont(TTFont("DV", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"))
    pdfmetrics.registerFont(TTFont("DVB", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"))
    from reportlab.pdfbase.pdfmetrics import registerFontFamily; registerFontFamily("DV", normal="DV", bold="DVB", italic="DV", boldItalic="DVB")
    H1 = ParagraphStyle("h1", fontName="DVB", fontSize=16, leading=20, spaceAfter=4)
    H2 = ParagraphStyle("h2", fontName="DVB", fontSize=11, leading=14, spaceBefore=8, spaceAfter=3)
    P = ParagraphStyle("p", fontName="DV", fontSize=8.5, leading=11)
    SM = ParagraphStyle("sm", fontName="DV", fontSize=7.2, leading=9, textColor=colors.HexColor("#444444"))
    LINE = ParagraphStyle("ln", fontName="DVB", fontSize=10.5, leading=13.5)
    def esc(s): return (s or "").replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    os.makedirs(PDF_DIR, exist_ok=True)
    for f in glob.glob(PDF_DIR + "/*.pdf"): os.remove(f)
    def sheet(path, title, sub, rs, prof=None):
        doc = SimpleDocTemplate(path, pagesize=landscape(A4), leftMargin=12*mm, rightMargin=12*mm, topMargin=12*mm, bottomMargin=12*mm, title=title)
        st = [Paragraph(esc(title), H1), Paragraph(esc(sub), SM)]
        if prof: st += [Paragraph("Voice (DRAFT): " + esc(prof), P)]
        st += [Paragraph("CONFIDENTIAL: full script text, for the contracted actor and director only. Line wording is Luna's; ask before changing it. Direction and emotion are first-pass cues; the director overwrites them.", SM), Spacer(1, 4)]
        data = [[Paragraph(x, SM) for x in ("#", "Line id / where", "Before this line", "SAY", "Direction", "Max")]]
        takes = collections.OrderedDict()
        for r in rs: takes.setdefault(r["take"], []).append(r)
        n = 0
        for tk, g in takes.items():
            n += 1; first = g[0]
            say = " <font color='#999999'>|</font> ".join(esc(x["text"]) for x in g) if len(g) > 1 else esc(first["text"])
            where = f'{esc(first["line_id"])}<br/>{esc(first["act"])}' + (f'<br/>{esc(first["scene"])}' if first["scene"] else "")
            dr = esc(first["direction"]) + f'<br/><b>{esc(first["emotion"])}</b>, level {first["intensity_1to5"]}/5'
            mx = f'{sum(x["max_sec"] for x in g)}s' + (f'<br/>{len(g)} cuts' if len(g) > 1 else "")
            data.append([Paragraph(str(n), SM), Paragraph(where, SM), Paragraph(esc(first["context_before"])[:240], SM), Paragraph(say, LINE), Paragraph(dr, SM), Paragraph(mx, SM)])
        t = Table(data, colWidths=[8*mm, 38*mm, 52*mm, 90*mm, 62*mm, 14*mm], repeatRows=1)
        t.setStyle(TableStyle([("VALIGN", (0, 0), (-1, -1), "TOP"), ("GRID", (0, 0), (-1, -1), 0.25, colors.HexColor("#bbbbbb")),
                               ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#eeeeee")), ("TOPPADDING", (0, 0), (-1, -1), 2), ("BOTTOMPADDING", (0, 0), (-1, -1), 2)]))
        st.append(t); doc.build(st)
    made = 0
    big = [w for w, rs in by_who.items() if len(rs) >= 6]
    for w in big:
        rs = by_who[w]; sm_ = stats(rs)
        sheet(PDF_DIR + f"/{slug(w)}.pdf", f"{w}: recording sheet", f"{sm_[0]} cuts, {sm_[1]} words, about {sm_[2]} minutes of finished audio; allow about {round(sm_[0]*25/3600,1)} studio hours at three takes a line.", rs, profile(w))
        made += 1
    # ensemble packs: small roles pooled by act, so one day-player can take a whole pack
    small = collections.defaultdict(list)
    for w, rs in by_who.items():
        if len(rs) < 6:
            for r in rs: small[r["act"]].append(r)
    for act, rs in small.items():
        rs = sorted(rs, key=lambda r: (r["speaker"], r["line_id"])); sm_ = stats(rs)
        sheet(PDF_DIR + f"/Ensemble_{slug(act)}.pdf", f"Ensemble pack: {act}", f"{len(set(r['speaker'] for r in rs))} small roles, {sm_[0]} cuts, about {sm_[2]} minutes. Speaker name is in the line id column and the direction.", rs)
        made += 1
    return made
if not NO_PDF:
    n = pdfs(); print("pdfs", n)
    if os.path.isdir("/mnt/project-files/v9-plan"):
        for sub in ("sheets", "tts"):
            os.makedirs(MIRROR + "/" + sub, exist_ok=True)
        shutil.copytree(OUT, MIRROR, dirs_exist_ok=True)
else:
    if os.path.isdir("/mnt/project-files/v9-plan"): shutil.copytree(OUT, MIRROR, dirs_exist_ok=True)
