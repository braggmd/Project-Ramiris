#!/usr/bin/env python3
"""Talk sync check (story thread, 2026-12-04, OPTION).
Compares every talk file the vault's scripts/ folders hold with the game's data/dialogue and
data/cutscenes. Reports: same, differ (and how), vault-only, game-only (story ids).
Usage: talk_sync_check.py <game_root> [out.md]
The game's files are the source of truth for lines (v10 review, section 4)."""
import sys, os, re, json, glob, collections, difflib
VAULT = os.path.join(os.path.dirname(os.path.abspath(__file__)))
game = sys.argv[1]; out = sys.argv[2] if len(sys.argv) > 2 else None

def load(p):
    s = open(p, encoding="utf-8").read()
    s = re.sub(r'^\s*//.*$', '', s, flags=re.M)
    try: return json.loads(s)
    except Exception: return None

def lines(d):
    """Spoken text in play order-ish: (who, line) for nodes and option texts, sentence-joined."""
    out = []
    def walk(x):
        if isinstance(x, dict):
            for k in ("line", "text", "say", "body"):
                v = x.get(k)
                if isinstance(v, str) and v.strip(): out.append(v.strip())
            for v in x.values():
                if isinstance(v, (dict, list)): walk(v)
        elif isinstance(x, list):
            for v in x: walk(v)
    walk(d)
    return out

def norm(ls):  # nodes split into one-sentence pieces in the game: compare the joined text
    return re.sub(r'\s+', ' ', " ".join(ls)).strip()

gfiles = {}
for sub in ("dialogue", "cutscenes"):
    for p in glob.glob(os.path.join(game, "data", sub, "*.json")):
        gfiles[os.path.basename(p)] = p
vfiles = {}
for p in glob.glob(os.path.join(VAULT, "*", "*.json")):
    if "/archive/" in p: continue
    d = load(p)
    if not isinstance(d, dict) or "nodes" not in d and "beats" not in d and "lines" not in d: continue
    vfiles.setdefault(os.path.basename(p), p)

same, differ, vonly, bad = [], [], [], []
for name, vp in sorted(vfiles.items()):
    gp = gfiles.get(name)
    if not gp: vonly.append((name, os.path.relpath(vp, VAULT))); continue
    vd, gd = load(vp), load(gp)
    if gd is None: bad.append(name); continue
    a, b = norm(lines(vd)), norm(lines(gd))
    if a == b: same.append(name); continue
    wa, wb = set(re.findall(r"[a-z']+", a.lower())), set(re.findall(r"[a-z']+", b.lower()))
    gonly = len(wb - wa); vonly_w = len(wa - wb)
    kind = "game split or trimmed" if not (wa - wb) else ("vault has newer words" if not (wb - wa) else "both changed")
    sa = re.split(r'(?<=[.!?])\s+', a); sb = re.split(r'(?<=[.!?])\s+', b)
    sm = difflib.SequenceMatcher(None, sa, sb); eg = ""
    for op, i1, i2, j1, j2 in sm.get_opcodes():
        if op != "equal":
            eg = (" ".join(sa[i1:i2])[:90] or "-") + " → " + (" ".join(sb[j1:j2])[:90] or "-"); break
    differ.append((name, os.path.relpath(vp, VAULT), kind, vonly_w, gonly, eg.replace("|", "/")))

R = []
R.append(f"# Talk sync check: vault scripts vs game ({os.path.basename(os.path.abspath(game))})\n")
R.append(f"Vault talk files {len(vfiles)}; same {len(same)}; differ {len(differ)}; vault-only {len(vonly)}; unreadable in game {len(bad)}.\n")
R.append("Rule (v10 review, OPTION): the game's file wins unless the vault change is a later Oriid-tagged or lint fix; the owner settles each row the same day.\n")
kinds = collections.Counter(d[2] for d in differ)
R.append("Differ by kind: " + ", ".join(f"{k} {n}" for k, n in kinds.most_common()) + "\n")
R.append("\n## Differ\n\n| File | Vault path | Kind | Vault words / game words | First change (vault → game) |\n|---|---|---|---|---|")
for n, p, k, a, b, eg in differ: R.append(f"| {n} | `{p}` | {k} | {a} / {b} | {eg} |")
R.append("\n## Vault only (not in the game)\n")
for n, p in vonly: R.append(f"- `{p}`")
txt = "\n".join(R) + "\n"
if out: open(out, "w").write(txt)
print(txt.splitlines()[2]); print(txt.splitlines()[6] if len(txt.splitlines())>6 else "")
