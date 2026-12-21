"""Builds data/story/flags.json, the one flag registry (save v2). Usage: gen_flags.py OUT_JSON VAULT_CLAUDE GAME_REPO V9_DATA
Sources: the story thread's quest_flags.json (quests and dialogue), flag literals in the game code, and flags named in the
systems data. Families built in code at run time are listed as prefixes."""
import json, os, re, sys, glob
OUT, V, REPO, DATA = sys.argv[1:5]
q = json.load(open(os.path.join(V, "scripts/quest_flags.json")))
flags = {}
def add(name, typ="flag", set_by=(), read_by=(), src=None, **kw):
    e = flags.setdefault(name, {"name": name, "type": typ, "set_by": [], "read_by": []})
    if typ != "flag" and e["type"] == "flag": e["type"] = typ
    for s in set_by:
        if s not in e["set_by"]: e["set_by"].append(s)
    for r in read_by:
        if r not in e["read_by"]: e["read_by"].append(r)
    if src: e.setdefault("from", [])
    if src and src not in e["from"]: e["from"].append(src)
    e.update({k: v for k, v in kw.items() if v is not None})
for f in q["flags"]:
    add(f["name"], "value" if f["name"].startswith("ws.") else f.get("type", "flag"), f.get("set_by", []), f.get("read_by", []), "quests")
for n in q.get("unset", []):
    add(n, "value" if n.startswith("ws.") else "flag", (), ("quests",), "quests")
# Flag literals in game code.
for path in glob.glob(os.path.join(REPO, "scripts/**/*.cs"), recursive=True):
    src = open(path, encoding="utf-8").read()
    rel = os.path.relpath(path, REPO).replace("\\", "/")
    if "/Tests/" in rel: continue   # test-only flags stay out of the registry
    for m in re.finditer(r'(StoryFlags|WorldState)\.(Set|Has|Clear)\("([^"]+)"', src):
        name = m.group(3)
        if name.endswith("."): continue   # a prefix built at run time; see PREFIXES
        if m.group(1) == "WorldState" and m.group(2) == "Set": name = "ws." + name
        add(name, "value" if name.startswith("ws.") else "flag", (rel,) if m.group(2) == "Set" else (), (rel,) if m.group(2) == "Has" else (), "code")
# Flags named in the systems data: quest.<id>.<step>, home.*, ws.* keys, labyrinth onWin flags.
FLAGLIKE = re.compile(r'^(quest|home|labyrinth|companion|campaign|ws|rf|gate|skill|record|promise|household|fest|keeper)\.[a-z0-9_.<>=]+$')
def lenient(path):
    txt = "\n".join(l for l in open(path, encoding="utf-8").read().split("\n") if not l.lstrip().startswith("//"))
    try: return json.loads(txt)
    except Exception: return None
for path in glob.glob(os.path.join(DATA, "data/**/*.json"), recursive=True) + glob.glob(os.path.join(REPO, "data/**/*.json"), recursive=True):
    if path.replace("\\", "/").endswith("story/flags.json"): continue
    base = DATA if path.startswith(DATA) else REPO
    rel = "data/" + os.path.relpath(path, os.path.join(base, "data")).replace("\\", "/")
    def walk(o):
        if isinstance(o, dict):
            for k, v in o.items():
                if isinstance(k, str) and FLAGLIKE.match(k) and "<" not in k: add(k.split("=")[0], "value" if k.startswith("ws.") else "flag", (), (rel,), "data")
                walk(v)
        elif isinstance(o, list):
            for v in o: walk(v)
        elif isinstance(o, str) and FLAGLIKE.match(o) and "<" not in o:
            add(o.split("=")[0], "value" if o.startswith("ws.") else "flag", (), (rel,), "data")
    doc = lenient(path)
    if doc is not None: walk(doc)
# Known values: enums and defaults (systems docs).
ENUMS = {
 "ws.heart.band": (["absolute_good", "good", "neutral", "evil", "absolute_evil"], "neutral"),
 "ws.vow": (["shelter", "strike"], None),
 "ws.rf.warren": (["welcome", "escort", "watched", "refused", "hostile", "sentenced"], None),
 "ws.rf_state": (["open", "closed", "sold", "still_hidden"], "still_hidden"),   # the dialogue's name (Listening Well)
}
for k, (vals, d) in ENUMS.items(): add(k, "value", (), (), "systems", values=vals, default=d)
for k in ["ws.heart", "ws.heart.good", "ws.heart.evil", "ws.home.residents"]: add(k, "value", (), (), "systems", kind="int", default="0")
add("ws.home.stage", "value", (), (), "systems", values=["cots", "kitchen_bench", "yard", "rooms_by_people", "refuge"])
for k in ["campaign.awakening.first", "campaign.awakening.full"]: add(k, "flag", ("data/story/ascension.json",), (), "systems")
add("campaign.awakening.by", "flag", ("data/story/ascension.json",), (), "systems", values=["player", "saiya", "none"])
add("campaign.celestial.faced", "flag", ("data/bosses/celestial.json",), (), "systems")
for k in ["home.raid.done", "home.raid.lost"]: add(k, "flag", ("Systems/Shelter.cs",), (), "systems")
for k in ["ws.money", "ws.heat", "ws.days"]: add(k, "value", (), (), "systems", kind="int", default="0")
PREFIXES = [
 {"prefix": "campaign.chapter.", "type": "flag", "setBy": "Story/Campaign.cs (FlagChapter)", "note": "one per chapter reached"},
 {"prefix": "campaign.ending.", "type": "flag", "setBy": "Story/Campaign.cs (FlagEnding)"},
 {"prefix": "campaign.grammar.", "type": "flag", "setBy": "Story/Campaign.cs (FlagGrammar)", "note": "index"},
 {"prefix": "campaign.trial.", "type": "flag", "setBy": "Story/Campaign.cs (FlagTrial)", "note": "index 0-6"},
 {"prefix": "campaign.priest.dead.", "type": "flag", "setBy": "Story/Campaign.cs", "readBy": "Records"},
 {"prefix": "campaign.priest.spared.", "type": "flag", "setBy": "Story/Campaign.cs", "readBy": "Records"},
 {"prefix": "companion.", "type": "flag", "setBy": "Story/Companion.cs", "note": "companion.<id>.met/.recruited/.oath/.dead/.soul/.soul_rest"},
 {"prefix": "labyrinth.", "type": "flag", "setBy": "Story/Labyrinths.cs", "note": "labyrinth.<id>.known/.walk/.echo/.keeper/.cleared/.trial/.own_step"},
 {"prefix": "keeper.", "type": "flag", "setBy": "Story/Campaign.cs (boss data id)"},
 {"prefix": "age.stage.", "type": "flag", "setBy": "Story/AgeStage.cs"},
 {"prefix": "upgrade.", "type": "flag", "setBy": "Story/Upgrades.cs"},
 {"prefix": "hint.stage.", "type": "flag", "setBy": "hint ladder"},
 {"prefix": "scene.", "type": "flag", "setBy": "street director", "note": "scene.<event id> seen"},
 {"prefix": "record.", "type": "flag", "note": "record.<verb>.<subject>.<publicity>"},
 {"prefix": "promise.", "type": "flag", "setBy": "Records"},
 {"prefix": "quest.", "type": "flag", "note": "quest.<id>.<step>, written by the quest runner"},
 {"prefix": "ws.quest.", "type": "value", "note": "quest state"},
 {"prefix": "ws.district.", "type": "value", "values": ["open", "tense", "locked_down", "lost"], "note": "ws.district.<id>.state"},
 {"prefix": "ws.standing.", "type": "value", "values": ["hated", "wary", "neutral", "known", "trusted", "sworn"], "note": "data/progression/factions.json"},
 {"prefix": "ws.warrant.", "type": "value", "kind": "int", "note": "ws.warrant.<district>"},
 {"prefix": "ws.companion.", "type": "value", "note": "ws.companion.<id>.loyalty"},
 {"prefix": "ws.hunt.", "type": "value", "note": "ws.hunt.<id>.step"},
 {"prefix": "ws.home.", "type": "value"},
 {"prefix": "home.", "type": "flag", "note": "home.<property or room>.offered/.owned"},
 {"prefix": "gate.", "type": "flag", "note": "gate.<place>.heard/.forced"},
 {"prefix": "skill.", "type": "flag", "note": "skill.<id> learned"},
 {"prefix": "tut.", "type": "flag", "note": "tut.<verb>.shown/.done (first hour pacing)"},
 {"prefix": "guest.", "type": "flag", "note": "co-op guest record, never on the host"},
 {"prefix": "ngplus.", "type": "flag", "note": "ngplus.seen.<ending>, ngplus.memory.<key> (story thread new_game_plus.json); kept across New Game+"},
 {"prefix": "item.", "type": "flag", "note": "item.<id>: a story item the player holds (item.grove_seed, item.saiya_pin)"},
 {"prefix": "world.", "type": "flag", "note": "world.<lasting change to a place>, e.g. world.celestial_crater (boss onWin / worldChange)"},
 {"prefix": "heart.", "type": "flag", "note": "heart.<major choice id>=good|evil|neither (Systems/HeartBands.cs; data/story/heart.json)"},
 {"prefix": "save.", "type": "flag", "note": "reserved for the save format (save.v=<n>)"},
]
RENAMES = [  # old -> new, applied on load to saves older than "since" (save v2 rename map; flag audit v1)
 {"from": "mercy.drowned_cleansed", "to": "labyrinth.aqua.mercy_cleansed", "since": 2},
 {"from": "aqua_mercy_cleansed", "to": "labyrinth.aqua.mercy_cleansed", "since": 2},
 {"from": "cult.cassius.dead", "to": "campaign.cassius.dead", "since": 2},
 {"from": "comp.saiya.met", "to": "companion.saiya.met", "since": 2},
]
stale = [r["from"] for r in RENAMES if r["from"] in flags]
for n in stale: flags.pop(n)   # the old name moves to the rename map; the writers are told to use the new one
if stale: print("renamed names still used by quests or code (tell their owner):", stale)
def covered(n): return any(n.startswith(p["prefix"]) for p in PREFIXES)
out = {"schemaVersion": 2, "status": "DRAFT",
  "source": "systems thread gen_flags.py: story thread quest_flags.json + game code literals + systems data. Flag audit v1 naming rules.",
  "saveFlagsVersion": 2, "versionFlag": "save.v",
  "rules": "Flags are true or false. Anything with more than two states, a count or a number is a ws.<key>=<value> value. Every flag set or read must be listed here or covered by a prefix.",
  "prefixes": PREFIXES, "renames": RENAMES,
  "flags": sorted(flags.values(), key=lambda e: e["name"])}
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(out, open(OUT, "w"), indent=1, ensure_ascii=False)
open(OUT, "a").write("\n")
print(len(out["flags"]), "flags;", sum(1 for e in out["flags"] if covered(e["name"])), "also under a prefix;", len(PREFIXES), "prefixes")
