#!/usr/bin/env python3
"""[DRAFT - Claude] Dialogue round 6 (12/13): the first-two-hours dialogue read-through check.

Walks every talk the first two hours can play (the Festival Prologue, Chapters 1-2 on the act 1 route, the Pyre and
Hoarfrost labyrinths, the Lumen Ring regulars, first-hours street lines, the yard, camp/ambient lines that can fire
there) and confirms three things:

  silent    every talk has something that plays it: a quest step (scene:/talked:), a talk spot, an ambient line row,
            a companion talk rule, Ring folk, a route file, or a literal id in game code (tests excluded)
  orphans   every node is reachable from the talk's start (through next, goto and alt-free option links), and every
            option leads to a node that exists (or ends the talk)
  length    no paragraph runs past the card limit (MAX_LINE characters) and no reply past MAX_REPLY; a card shows a
            beat of at most three paragraphs (Dialogue.BeatMax), so a single line has to fit one third of a card

Run from the repo root:  python3 tools/check_first_hours_dialogue.py [--report out.md]
Exit code 1 when anything fails. The suite runs the same rules in C# (CoreLoopTestTalkBeats, tag talkbeats).
"""
import json, os, re, sys, glob

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
D = os.path.join(ROOT, "data", "dialogue")
MAX_LINE = 520     # PROTOTYPE [GUESS]: one paragraph on a talk card (three fit the lower third at 1280x720)
MAX_REPLY = 240    # PROTOTYPE [GUESS]: one reply button (wraps to three lines in the reply column)
FIRST_PREFIX = ("pro_", "kf_", "a1_", "ch1_", "ch2_", "at1_", "fh_", "ob_yard", "ring_", "lab_pyre", "lab_hoar", "ng_", "morning")
# talks the code builds by name from parts (so no literal id exists): prefix -> where
DYNAMIC = {"ob_yard": "Levels/OnboardingYard (ob_yard_<step>)", "ring_": "Story/RingFolk.Talks", "pro_origin_": "FestivalCourse (pro_origin_<origin>)",
           "a1_door_": "act 1 route (a1_door_<who>)", "a1_job_": "act 1 route (a1_job_<who>)", "a1_skip_": "act 1 route", "a1_named_": "act 1 route",
           "a1_choke2_": "act 1 route", "kf_": "FestivalCourse dais/knife (kf_<who>_dais)",
           "pro_first_death_": "Story/CampaignFirstDeath (pro_first_death_<origin>)", "pro_first_wake_": "Story/CampaignFirstDeath (pro_first_wake_<origin>)"}

def load(p):
    s = open(p, encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", s, flags=re.M))

def talk_ids():
    return {os.path.basename(p)[:-5] for p in glob.glob(os.path.join(D, "*.json"))}

def callers(ids):
    """Every talk id something plays. A quest's own "talk" list is only checked, never played, so it is left out."""
    called = set()
    lit = re.compile(r'"([a-z0-9_]+)"')
    for p in glob.glob(os.path.join(ROOT, "scripts", "Remiris", "**", "*.cs"), recursive=True):
        if os.sep + "Tests" + os.sep in p:
            continue
        called |= set(lit.findall(open(p, encoding="utf-8").read())) & ids
    for p in glob.glob(os.path.join(ROOT, "data", "quests", "*.json")):
        q = load(p)
        txt = json.dumps({k: v for k, v in q.items() if k != "talk"})
        called |= {m for m in re.findall(r"(?:scene|talked):([a-z0-9_]+)", txt)} & ids
        called |= set(lit.findall(txt)) & ids
    # any other data file that names the talk (levels, labyrinth rooms, talk spots, ambient rows, companion rules, routes,
    # cutscenes); the dialogue files themselves, the flag registry and quest "talk" lists do not count
    for p in glob.glob(os.path.join(ROOT, "data", "**", "*.json"), recursive=True):
        rel = os.path.relpath(p, ROOT).replace(os.sep, "/")
        if rel.startswith(("data/dialogue/", "data/quests/")) or rel == "data/story/flags.json":
            continue
        text = open(p, encoding="utf-8").read()
        called |= set(lit.findall(text)) & ids
        called |= set(re.findall(r"\b[a-z0-9]+_[a-z0-9_]+\b", text)) & ids   # a talk named inside a sentence (an echo room's "beat")
    return called

# talks kept on purpose though nothing plays them, and nodes nothing reaches on purpose (with the reason)
KNOWN_SILENT = {"morning_errand": "docs/dev/DIALOGUE.md's worked example of the dialogue runner"}
# the old Stone Day opening (household morning, temple road walk): unplayed by design, kept for the story lane's planned
# temple-road walk before the Awakening (story lane, 12/13)
KNOWN_SILENT.update({t: "old Stone Day opening, kept for the planned temple-road walk (story lane 12/13)" for t in (
    "at1_home_brin", "at1_home_pell", "at1_home_rook", "at1_home_tovik", "at1_morning_brin", "at1_morning_pell",
    "at1_morning_rook", "at1_morning_tovik", "at1_road_pilgrim", "at1_road_vendor")})
KNOWN_DEAD = {("a1_awaken", "stone"): "cs_1_awakening shows the stone and the vision; the talk starts at 'where'",
              ("a1_awaken", "vision"): "cs_1_awakening shows the stone and the vision; the talk starts at 'where'"}


def code_entered():
    """(talk, node) pairs game code enters by name: a .cs file names both the talk and the node."""
    pairs = set()
    for p in glob.glob(os.path.join(ROOT, "scripts", "Remiris", "**", "*.cs"), recursive=True):
        if os.sep + "Tests" + os.sep in p:
            continue
        words = set(re.findall(r'"([a-z0-9_]+)"', open(p, encoding="utf-8").read()))
        pairs |= {(t, n) for t in words for n in words}
    return pairs


def first_hours(ids):
    out = {t for t in ids if t.startswith(FIRST_PREFIX)}
    route = load(os.path.join(ROOT, "data", "tests", "routes", "act1.json"))
    lit = re.compile(r'"([a-z0-9_]+)"')
    for q in route["quests"]:
        p = os.path.join(ROOT, "data", "quests", q + ".json")
        if os.path.exists(p):
            out |= set(lit.findall(open(p, encoding="utf-8").read())) & ids
    # quest-owned talks of later chapters that only share a prefix stay in: the prefix is the first-hours family
    return sorted(out)

def check_talk(t, entered=frozenset()):
    errs = []
    d = load(os.path.join(D, t + ".json"))
    nodes = {n["id"]: n for n in d.get("nodes", [])}
    start = d.get("start", "")
    if start not in nodes:
        return [f"{t}: start node '{start}' is missing"], 0, 0
    seen, todo = set(), [start] + [n for n in nodes if (t, n) in entered]
    while todo:
        n = todo.pop()
        if n in seen or n not in nodes:
            continue
        seen.add(n)
        x = nodes[n]
        if x.get("next"):
            if x["next"] not in nodes:
                errs.append(f"{t}: node '{n}' goes next to missing '{x['next']}'")
            todo.append(x["next"])
        for o in x.get("options", []):
            g = o.get("goto", "")
            if g and g not in nodes:
                errs.append(f"{t}: reply '{o.get('short') or o.get('text', '')[:30]}' leads to missing node '{g}'")
            if g:
                todo.append(g)
    for n in nodes:
        if n not in seen and (t, n) not in KNOWN_DEAD:
            errs.append(f"{t}: node '{n}' is orphaned (nothing reaches it from '{start}')")
    longest = 0
    for x in nodes.values():
        for line in [x.get("line", "")] + [a.get("line", "") for a in x.get("alts", [])]:
            longest = max(longest, len(line))
            if len(line) > MAX_LINE:
                errs.append(f"{t}: node '{x['id']}' runs {len(line)} characters (card limit {MAX_LINE})")
        for o in x.get("options", []):
            if len(o.get("text", "")) > MAX_REPLY:
                errs.append(f"{t}: a reply in '{x['id']}' runs {len(o['text'])} characters (limit {MAX_REPLY})")
    return errs, len(nodes), longest

def main():
    ids = talk_ids()
    called = callers(ids)
    talks = first_hours(ids)
    entered = code_entered()
    silent, problems, nodes = [], [], 0
    for t in talks:
        if t not in called and t not in KNOWN_SILENT and not any(t.startswith(p) for p in DYNAMIC):
            silent.append(t)
        e, n, _ = check_talk(t, entered)
        problems += e; nodes += n
    lines = [f"# First-two-hours dialogue check", "", f"{len(talks)} talks, {nodes} nodes checked.", "",
             f"- silent talks: {len(silent)}", f"- orphan or broken links and over-long lines: {len(problems)}", ""]
    if silent:
        lines += ["## Silent (nothing plays them)", ""] + [f"- {t}" for t in silent] + [""]
    if problems:
        lines += ["## Problems", ""] + [f"- {p}" for p in problems] + [""]
    out = "\n".join(lines)
    if "--report" in sys.argv:
        open(sys.argv[sys.argv.index("--report") + 1], "w", encoding="utf-8").write(out)
    print(out)
    sys.exit(1 if silent or problems else 0)

if __name__ == "__main__":
    main()
