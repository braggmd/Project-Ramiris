#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04: quest-flow audit. Dead start/step flags (set by nothing in data or code), at:
places not on the map, scene:/fight: targets missing, quests with no map pin, act windows. Run: python3 tools/audit_quest_flow.py ."""
import json, os, re, sys, glob, collections
ROOT = sys.argv[1]
def load(p):
    s = open(p, encoding="utf-8").read()
    s = re.sub(r"^\s*//.*$", "", s, flags=re.M)
    try: return json.loads(s)
    except Exception as e: return None
Q = {}
for p in glob.glob(f"{ROOT}/data/quests/*.json"):
    d = load(p)
    if isinstance(d, dict) and d.get("id", "").startswith("q_"): Q[d["id"]] = d
# ---- setters
exact, prefixes = set(), set()
def add_flag(f):
    if not isinstance(f, str) or not f: return
    f = f.lstrip("!")
    if f.startswith("ws.") or ":" in f: return
    if "{" in f or "<" in f: prefixes.add(re.split(r"[{<]", f)[0])
    else: exact.add(f)
def walk(o, key=""):
    if isinstance(o, dict):
        for k, v in o.items(): walk(v, k)
    elif isinstance(o, list):
        for v in o: walk(v, key)
    elif isinstance(o, str):
        kl = key.lower()
        if any(t in kl for t in ("set", "flag", "grant", "unlock", "sets", "gives_flag", "onwin", "on_win", "done")) and "need" not in kl and "goal" not in kl:
            if re.fullmatch(r"[a-z0-9_.!]+", o) and "." in o: add_flag(o)
for p in glob.glob(f"{ROOT}/data/**/*.json", recursive=True):
    if "/quests/" in p: continue
    d = load(p)
    if d is not None: walk(d)
exact_nonquest = set(exact)
for q in Q.values():
    for f in q.get("done_sets", []): add_flag(f)
cs = ""
for p in glob.glob(f"{ROOT}/scripts/Remiris/**/*.cs", recursive=True):
    if "/Tests/" in p: continue
    cs += open(p, encoding="utf-8").read() + "\n"
for m in re.finditer(r'(?:StoryFlags\.Set|Flags\.Set|SetFlag|\.Set)\(\s*\$?"([a-z0-9_.{}<>A-Za-z\[\]]+)"', cs):
    add_flag(m.group(1))
for m in re.finditer(r'(?:StoryFlags\.Set|SetFlag)\(\s*"([a-z0-9_.]+)"\s*\+', cs): prefixes.add(m.group(1))
for m in re.finditer(r'"([a-z0-9_]+\.[a-z0-9_.]*\.)"\s*\+', cs): prefixes.add(m.group(1))   # "quest." + key + ...
for m in re.finditer(r'\b\w*Prefix\w*\s*=\s*"([a-z0-9_]+(?:\.[a-z0-9_]+)*\.)"', cs): prefixes.add(m.group(1))   # const SeenPrefix = "fauna.seen."
for m in re.finditer(r'\$"([a-z0-9_]+(?:\.[a-z0-9_]+)*\.)\{', cs): prefixes.add(m.group(1))   # $"tree.{power}.tier{n}"
exact_nonquest |= exact
prefixes_code = set(prefixes)
# runtime-made flags
prefixes |= {"scene.", "encounter.", "item.", "quest.", "labyrinth.", "companion.", "found.", "met.", "romance.", "pq.", "party.with.", "rest.", "works.", "home.", "purse.", "raid.", "settle.", "virtue.", "ending."}
talks = {os.path.basename(p)[:-5] for p in glob.glob(f"{ROOT}/data/dialogue/*.json")}
encs = {os.path.basename(p)[:-5] for p in glob.glob(f"{ROOT}/data/encounters/*.json")}
mp = load(f"{ROOT}/data/world/map.json")
places = {p["id"] for p in mp["places"]} | {d["id"] for d in mp["districts"]} | {w["id"] for w in mp["waystones"]} | {r["id"] for r in mp["regions"]} | set(mp.get("where", {}).keys())
pointplaces = {p["id"] for p in mp["places"]} | {d["id"] for d in mp["districts"]} | {w["id"] for w in mp["waystones"]}
# places the code sets itself (WarrenKit's draw_gate, the guarded places' back ways in AI/StealthGates)
pointplaces |= set(re.findall(r'WorldState\.Set\("place",\s*"([a-z0-9_]+)"\)', cs))
sg = f"{ROOT}/scripts/Remiris/AI/StealthGates.cs"
if os.path.exists(sg): pointplaces |= set(re.findall(r'\["[a-z_]+"\]\s*=\s*"([a-z0-9_]+)"', open(sg, encoding="utf-8").read()))
# scene.x is set by any dialogue end (QuestCampaign) -> talk must exist
def set_somewhere(f):
    if f in exact: return True
    return any(f.startswith(p) for p in prefixes if len(p) > 3)
issues = collections.defaultdict(list)
ACTN = {"prologue": 0, "epilogue": 6}
for qid, q in sorted(Q.items()):
    acts = [ACTN.get(a, int(a) if a.isdigit() else -1) for a in q.get("acts", [])]
    for f in q.get("start", []) + q.get("heard", []):
        for part in str(f).split("|"):
            part = part.strip().lstrip("!")
            if ":" in part or part.startswith("ws."): continue
            if not set_somewhere(part): issues["dead start flag"].append(f"{qid}: {part}")
    steps = q.get("steps", [])
    for st in steps:
        for c in st.get("done", []):
            for part in str(c).split("|"):
                neg = part.startswith("!"); part = part.lstrip("!")
                if part.startswith("at:"):
                    pl = part[3:]
                    if pl not in pointplaces: issues["at: place unknown"].append(f"{qid}/{st['id']}: {pl}")
                elif part.startswith("scene:") or part.startswith("talked:"):
                    t = part.split(":", 1)[1]
                    if t not in talks: issues["scene: talk missing"].append(f"{qid}/{st['id']}: {t}")
                    elif t not in set(q.get("talk", [])) and not any(t in (qq.get("talk") or []) for qq in Q.values()):
                        issues["scene: talk not attached to any quest"].append(f"{qid}/{st['id']}: {t}")
                elif part.startswith("fight:"):
                    e = part[6:]
                    if e not in encs: issues["fight: encounter missing"].append(f"{qid}/{st['id']}: {e}")
                elif part.startswith("quest:"):
                    if part[6:] not in Q: issues["quest: unknown"].append(f"{qid}/{st['id']}: {part}")
                elif part.startswith(("has:", "time:", "ws.")): pass
                elif not neg and not set_somewhere(part):
                    issues["dead step flag"].append(f"{qid}/{st['id']}: {part}")
        # marker: a step that needs a trip somewhere but the quest only names a region or nothing
    w = q.get("where", "")
    if not w: issues["no where (no marker)"].append(qid)
    elif w not in places: issues["where unknown (no marker)"].append(f"{qid}: {w}")
    for t in q.get("talk", []):
        if t not in talks: issues["talk file missing"].append(f"{qid}: {t}")
    if not acts or -1 in acts: issues["bad acts"].append(qid)
    # chained quests: quest:X in start of a quest whose acts end before X's acts begin
    for f in q.get("start", []):
        if str(f).startswith("quest:") and f[6:] in Q:
            pa = [ACTN.get(a, int(a) if a.isdigit() else -1) for a in Q[f[6:]].get("acts", [])]
            if pa and acts and min(pa) > max(acts): issues["act window: prerequisite opens after this quest closes"].append(f"{qid} needs {f[6:]}")
# circular: a step waits on a flag only its own quest's done_sets give (and nothing else sets)
own_only = collections.Counter()
for qid, q in Q.items():
    for f in q.get("done_sets", []): own_only[f] += 1
for qid, q in Q.items():
    ds = set(q.get("done_sets", []))
    for st in q.get("steps", []):
        for c in st.get("done", []):
            for part in str(c).split("|"):
                if part in ds and own_only[part] == 1:
                    # set elsewhere in code/data?
                    exact_wo = part in exact_nonquest or any(part.startswith(p) for p in prefixes_code if len(p) > 3)
                    if not exact_wo: issues["circular: step waits on its own done_sets"].append(f"{qid}/{st['id']}: {part}")
# talks a quest lists whose file-level need can never hold
for qid, q in Q.items():
    for t in q.get("talk", []):
        p = f"{ROOT}/data/dialogue/{t}.json"
        if not os.path.exists(p): continue
        d = load(p) or {}
        for n in d.get("need", []) or []:
            for part in str(n).split("|"):
                part = part.strip()
                if part.startswith("!") or ":" in part or part.startswith("ws.") or "=" in part or ">" in part: continue
                if not set_somewhere(part): issues["talk need never set"].append(f"{qid}: {t} needs {part}")
for k, v in issues.items():
    print(f"== {k}: {len(v)}")
    for x in v[:400]: print("   ", x)
print("quests", len(Q))
# act windows via quest-set flags
ACT = lambda q: [ACTN.get(a, int(a) if a.isdigit() else -1) for a in q.get("acts", [])]
setter = collections.defaultdict(list)
for qid, q in Q.items():
    for f in q.get("done_sets", []): setter[f].append(qid)
win = []
for qid, q in Q.items():
    for f in q.get("heard", []) + q.get("start", []):
        for part in str(f).split("|"):
            part = part.strip()
            if part.startswith("quest:"): srcs = [part[6:]]
            elif part in setter and part not in exact_nonquest and not any(part.startswith(p) for p in prefixes_code if len(p) > 3): srcs = setter[part]
            else: continue
            sa = [min(ACT(Q[s])) for s in srcs if s in Q and ACT(Q[s])]
            if sa and ACT(q) and min(sa) > max(ACT(q)): win.append(f"{qid} (acts {q['acts']}) waits on {part}, first set in act {min(sa)}")
print("== act window dead:", len(win)); [print("   ", w) for w in win]
