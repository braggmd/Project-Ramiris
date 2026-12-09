#!/usr/bin/env python3
"""Strict quest-step flag audit. Unlike tools/audit_quest_flow.py, a quest.* flag is not assumed set, and ws.* values are checked.
A step flag is reported when nothing outside tests and self-tests (Validate / Force / ForceDone) writes it during play.
Run: python3 tools/audit_quest_flow_strict.py <repo root>
One row per unset flag: quest id, step id, flag, file:line of the check.
"""
import fnmatch, glob, json, os, re, sys

ROOT = sys.argv[1] if len(sys.argv) > 1 else "."

def load(p):
    s = open(p, encoding="utf-8").read()
    s = re.sub(r"^\s*//.*$", "", s, flags=re.M)
    try:
        return json.loads(s)
    except Exception:
        return None

def strip_methods(text, names):
    """Drop the bodies of methods whose names are in names (self-tests and the route bot's Force)."""
    lines = text.splitlines(keepends=True)
    out, skip, depth, base = [], False, 0, 0
    head = re.compile(r"\b(" + "|".join(names) + r")\s*\(")
    for line in lines:
        if not skip and head.search(line) and not line.strip().startswith("//"):
            skip = True
            base = depth
            depth += line.count("{") - line.count("}")
            if depth <= base and "{" in line and line.count("}") >= line.count("{"):
                skip = False
                depth = base
            continue
        if skip:
            depth += line.count("{") - line.count("}")
            if depth <= base:
                skip = False
                depth = max(depth, 0)
            continue
        depth += line.count("{") - line.count("}")
        out.append(line)
    return "".join(out)

quests = {}
for p in glob.glob(f"{ROOT}/data/quests/*.json"):
    d = load(p)
    if isinstance(d, dict) and str(d.get("id", "")).startswith("q_"):
        quests[d["id"]] = (p, d)

exact = set()          # story flags and full "ws.key=value" strings
ws_keys = set()        # keys written by WorldState.Set / Add, value not pinned
prefixes = set()       # "fauna.seen." style concatenations
patterns = []          # fnmatch, from $"labyrinth.{id}.walk"
gives = set()

def add_exact(f):
    if not isinstance(f, str) or not f or "{" in f or "<" in f:
        return
    exact.add(f.lstrip("!"))

def walk_sets(o):
    if isinstance(o, dict):
        for k, v in o.items():
            if k in ("set", "sets", "onWin", "on_win", "onLetGo", "grant") and isinstance(v, list):
                for s in v:
                    add_exact(s)
            elif k in ("give", "Give") and isinstance(v, str):
                gives.add(v)
            else:
                walk_sets(v)
    elif isinstance(o, list):
        for v in o:
            walk_sets(v)

for p in glob.glob(f"{ROOT}/data/**/*.json", recursive=True):
    d = load(p)
    if d is not None:
        walk_sets(d)

# another quest finishing writes its done_sets; a quest's own done_sets cannot satisfy its own steps
done_by_other = {}
for qid, (_, q) in quests.items():
    for f in q.get("done_sets") or []:
        done_by_other.setdefault(f, set()).add(qid)

for p in glob.glob(f"{ROOT}/scripts/Remiris/**/*.cs", recursive=True):
    rel = p.replace("\\", "/")
    if "/Tests/" in rel or rel.endswith("/QaRunner.cs"):
        continue
    text = strip_methods(open(p, encoding="utf-8").read(), ("Validate", "Force", "ForceDone"))
    consts = {}
    for decl in re.finditer(r'(?:const|static readonly) string ([^;]+);', text):
        consts.update(re.findall(r'(\w+)\s*=\s*"([^"]*)"', decl.group(1)))
    for m in re.finditer(r'StoryFlags\.Set\(\s*"([^"]+)"', text):
        add_exact(m.group(1))
    for m in re.finditer(r'StoryFlags\.Set\(\s*"([^"]+)"\s*\+', text):
        prefixes.add(m.group(1))
    for m in re.finditer(r'StoryFlags\.Set\(\s*(\w+)\s*\)', text):
        if m.group(1) in consts:
            add_exact(consts[m.group(1)])
    for m in re.finditer(r'StoryFlags\.Set\(\s*(\w+)\s*\+', text):
        if m.group(1) in consts:
            prefixes.add(consts[m.group(1)])
    for m in re.finditer(r'StoryFlags\.Set\(\s*\$"([^"]+)"', text):
        pat = re.sub(r"\{[^}]+\}", "*", m.group(1))
        literal = pat.replace("*", "")
        if pat.startswith("*") or len(literal) < 4:
            continue   # "{prefix}{id}.{n}" matches every dotted flag
        patterns.append(pat)
    for m in re.finditer(r'WorldState\.Set\(\s*"([^"]+)"\s*,\s*"([^"]+)"', text):
        ws_keys.add(m.group(1))
        add_exact("ws." + m.group(1) + "=" + m.group(2))
    for m in re.finditer(r'WorldState\.(?:Set|Add)\(\s*"([^"]+)"', text):
        ws_keys.add(m.group(1))

talks = {os.path.basename(p)[:-5] for p in glob.glob(f"{ROOT}/data/dialogue/*.json")}
encs = {os.path.basename(p)[:-5] for p in glob.glob(f"{ROOT}/data/encounters/*.json")}

def other_done_sets(flag, qid):
    return any(w != qid for w in done_by_other.get(flag, ()))

def set_in_play(flag, qid):
    """True when play (not a test or a self-test) writes this check."""
    if flag.startswith("time:") or flag.startswith("at:"):
        return True   # the clock, and the place watch, write these while the player travels
    if flag.startswith("quest:"):
        return flag[6:] in quests
    if flag.startswith("fight:"):
        return flag[6:] in encs   # Encounters.Report sets encounter.<id>.won
    if flag.startswith("scene:") or flag.startswith("talked:"):
        return flag.split(":", 1)[1] in talks   # QuestCampaign sets scene.<id> when the talk ends
    if flag.startswith("has:"):
        item = flag[4:]
        # Items.Give -> Set -> StoryFlags.Set(FlagPrefix + id). FlagPrefix is "item.", so a give writes item.<id>, which QuestCheck reads for has:<id>.
        return item in gives or ("item." + item) in exact or "item." in prefixes
    if flag.startswith("ws."):
        body = flag[3:]
        ge = body.find(">=")
        if ge > 0:
            return body[:ge] in ws_keys or flag in exact or other_done_sets(flag, qid)
        eq = body.find("=")
        if eq > 0:
            return flag in exact or other_done_sets(flag, qid)
        return body in ws_keys
    if flag in exact or other_done_sets(flag, qid):
        return True
    if any(flag.startswith(p) and len(p) > 3 for p in prefixes):
        return True
    return any(fnmatch.fnmatch(flag, p) for p in patterns)

rows = []
for qid, (path, q) in sorted(quests.items()):
    lines = open(path, encoding="utf-8").read().splitlines()
    def locate(flag):
        for i, line in enumerate(lines, 1):
            if flag in line:
                return f"{os.path.relpath(path, ROOT)}:{i}"
        return f"{os.path.relpath(path, ROOT)}:?"
    for st in q.get("steps") or []:
        for check in st.get("done") or []:
            parts = [p.strip().lstrip("!") for p in str(check).split("|")]
            parts = [p for p in parts if p]
            if any(set_in_play(p, qid) for p in parts):
                continue
            for p in parts:
                rows.append((qid, st.get("id", "?"), p, locate(p)))

for qid, step, flag, where in rows:
    print(f"{qid}\t{step}\t{flag}\t{where}")
print(f"# {len(rows)} unset step flags", file=sys.stderr)
