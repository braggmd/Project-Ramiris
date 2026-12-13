#!/usr/bin/env python3
"""[DRAFT - Claude] Dialogue overhaul (Oriid 12/13): talk shows as snappy paragraphs, not one sentence per card.

Merges same-speaker "next" chains in data/dialogue/*.json into one paragraph node:
  A (who X, no options, next B) + B (who X, only A leads to it, not the start)  ->  A says "A-line B-line", takes B's
  options and next. Repeats until the chain meets a choice, a new speaker or the paragraph cap.

Safe-guards:
  - a node whose id is named anywhere in code (scripts/**/*.cs string literals) or in other data (data/**/*.json outside
    data/dialogue, e.g. route picks in data/tests/routes) is never merged away;
  - talks walked by line index from code (SKIP_FILES) are left alone;
  - a paragraph stops growing past MAX_CHARS (then the next card starts a new paragraph).
The file's comment lines and key order are kept. Run again any time (it is idempotent); generators that write talks
(gen_road_talks, gen_azure_quests, gen_rabbit_quests, sync_story) should be followed by this script.

  python3 tools/merge_dialogue_chains.py            # rewrite files
  python3 tools/merge_dialogue_chains.py --check    # exit 1 if anything is still mergeable (CI)
  python3 tools/merge_dialogue_chains.py --report   # counts only
"""
import glob
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIALOGUE = os.path.join(ROOT, "data", "dialogue")
MAX_CHARS = 420   # PROTOTYPE [GUESS]: about three lines on the lower-third card at 1080p
# walked node-by-node from code by index (CampaignYears.YearLine, CampaignYard.YardLine) or counted per line (KeeperArena)
SKIP_FILES = {"a1_years", "lab_draw_listener"}
SKIP_PREFIXES = ("ob_yard_",)
COMMENT = re.compile(r"^\s*//.*$", re.M)
LITERAL = re.compile(r'"([A-Za-z0-9_]+)"')


def protected_ids():
    """(talk id, node id) pairs that something outside the talk names, plus ids kept in every talk (GLOBAL_KEEP).
    A node id counts as named when a code file or data file holds it as a string AND also names the talk; route picks
    (data/tests/routes "choices": talk -> node -> goto) are read exactly. data/cutscenes/direction is a writers' doc
    keyed by node and is left to follow (it is not read by the game)."""
    talks = {os.path.basename(p)[:-5] for p in glob.glob(os.path.join(DIALOGUE, "*.json"))}
    pairs = set()
    files = glob.glob(os.path.join(ROOT, "scripts", "**", "*.cs"), recursive=True)
    files += [p for p in glob.glob(os.path.join(ROOT, "data", "**", "*.json"), recursive=True)
              if os.path.dirname(os.path.abspath(p)) != DIALOGUE and "/direction/" not in p and "/tests/routes/" not in p]
    for p in files:
        text = open(p, encoding="utf-8", errors="replace").read()
        lits = set(LITERAL.findall(text))
        for t in lits & talks:
            pairs.update((t, x) for x in lits)
    for p in glob.glob(os.path.join(ROOT, "data", "tests", "routes", "*.json")):
        d = json.loads(COMMENT.sub("", open(p, encoding="utf-8").read()))
        for t, picks in (d.get("choices") or {}).items():
            for node, goto in (picks or {}).items():
                pairs.add((t, node)); pairs.add((t, goto))
    return pairs


GLOBAL_KEEP = {"fade"}   # CompanionTalks: rm_<c>_night must keep its 'fade' node (romance cuts to black)


def split(text):
    """(text before the opening brace, comment lines after it, parsed object)."""
    i = text.index("{")
    body = text[i:]
    comments = [l for l in body.splitlines() if l.strip().startswith("//")]
    return (text[:i], comments), json.loads(COMMENT.sub("", body))


def join(keep, d, ascii_):
    head, comments = keep
    out = json.dumps(d, indent=2, ensure_ascii=ascii_)
    if comments:
        out = "{\n" + "\n".join(comments) + out[1:]
    return head + out + "\n"


def join_lines(a, b):
    a = a.rstrip()
    if not a:
        return b.strip()
    if b.strip()[:1].islower():
        return a + " " + b.strip()   # the line was split mid-sentence: join it back as one
    if a[-1] not in ".!?\"')]…:;,-—":
        a += "."
    return a + " " + b.strip()


def merge(d, keep):
    nodes = d.get("nodes") or []
    by_id = {n.get("id"): n for n in nodes}
    into = {}
    for n in nodes:
        if n.get("next"):
            into.setdefault(n["next"], []).append(n["id"])
        for o in n.get("options", []) or []:
            if o.get("goto"):
                into.setdefault(o["goto"], []).append(n["id"])
    gone = set()
    merged = 0
    for a in nodes:
        if a["id"] in gone:
            continue
        while True:
            b_id = a.get("next", "")
            if not b_id or a.get("options") or b_id not in by_id or b_id in gone:
                break
            b = by_id[b_id]
            if b_id == d.get("start") or (d.get("id"), b_id) in keep or b_id in GLOBAL_KEEP or b.get("who") != a.get("who") or b_id == a["id"]:
                break
            if into.get(b_id, []) != [a["id"]]:
                break   # more than one way in: it must stay its own node
            extra = set(b) - {"id", "who", "line", "next", "options"}
            if extra:
                break   # a node with its own fields (sound, set, need...) keeps its card
            line = join_lines(a.get("line", ""), b.get("line", ""))
            if len(line) > MAX_CHARS:
                break
            a["line"] = line
            a.pop("next", None)
            if b.get("next"):
                a["next"] = b["next"]
            if b.get("options"):
                a["options"] = b["options"]
            # anything that pointed on from b now comes from a
            for k in list(into):
                into[k] = [a["id"] if x == b_id else x for x in into[k]]
            gone.add(b_id)
            merged += 1
    if merged:
        d["nodes"] = [n for n in nodes if n["id"] not in gone]
    return merged


def main():
    check = "--check" in sys.argv
    report = "--report" in sys.argv or check
    keep = protected_ids()
    total = files = 0
    for p in sorted(glob.glob(os.path.join(DIALOGUE, "*.json"))):
        name = os.path.basename(p)[:-5]
        if name in SKIP_FILES or name.startswith(SKIP_PREFIXES):
            continue
        text = open(p, encoding="utf-8").read()
        comments, d = split(text)
        n = merge(d, keep)
        if not n:
            continue
        total += n
        files += 1
        if not report:
            ascii_ = "\\u" in text
            with open(p, "w", encoding="utf-8") as fh:
                fh.write(join(comments, d, ascii_))
    print(f"merge_dialogue_chains: {total} same-speaker links merged in {files} files" + (" (report only)" if report else ""))
    if check and total:
        sys.exit(1)


if __name__ == "__main__":
    main()
