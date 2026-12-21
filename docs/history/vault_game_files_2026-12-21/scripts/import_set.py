# Import sets for the game thread (coordinator relay 22:46Z, 12/02/2026).
# Builds Claude/import/slice_v1/ (Prologue to Pyre cleared, per plan/Vertical_slice_Festival_to_Pyre_v1_OPTION.md)
# and Claude/import/acts2_5_v1/ (everything after Pyre, Acts 2 to 5 and the Epilogue).
# Each set holds copies of the source files in the game's own format (JSONC with the // [DRAFT - Claude] line),
# a slice route for the campaign bot, a flags list cut from quest_flags.json, and MANIFEST.md + manifest.json in play order.
# Excluded on purpose: archive folders, anything naming the Vestal (cut, Oriid 17:07), the lore/ texts (lamp lore, archived),
# and NG+ only talk (ng_wake) in the slice.
import json, re, os, glob, shutil, collections

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "import")
MIRROR = "/mnt/project-files/v9-plan/import"
SKIP_DIRS = {"encounters", "quests", "routes", "text", "levels", "documents", "glossary", "lore", "_archive", "archive", "__pycache__"}

def ld(p):
    return json.loads(re.sub(r'^\s*//.*$', '', open(p).read(), flags=re.M))

# ---------- index every talk file and its PLAY_WHEN row ----------
TALK = {}   # id -> dict(path, folder, scene, when, speaker)
for d in sorted(os.listdir(HERE)):
    p = os.path.join(HERE, d)
    if not os.path.isdir(p) or d in SKIP_DIRS: continue
    rows = {}
    pw = os.path.join(p, "PLAY_WHEN.md")
    if os.path.exists(pw):
        for line in open(pw):
            m = re.match(r'\|\s*`([^`]+)\.json`\s*\|(.*)', line)
            if m:
                cells = [c.strip() for c in m.group(2).split("|")]
                rows[m.group(1)] = cells
    for f in sorted(glob.glob(os.path.join(p, "*.json"))):
        tid = os.path.basename(f)[:-5]
        c = rows.get(tid, ["", "", ""]) + ["", "", ""]
        TALK[tid] = dict(path=f, folder=d, scene=c[0], when=c[1], speaker=c[2])

QUESTS = {os.path.basename(f)[:-5]: f for f in glob.glob(os.path.join(HERE, "quests", "q_*.json"))}
REG = ld(os.path.join(HERE, "quest_flags.json"))
ROUTE = ld(os.path.join(HERE, "routes", "main.json"))

def banned(path):
    t = open(path).read()
    return "Vestal" in t

def flags_in(obj, acc):
    if isinstance(obj, dict):
        for k, v in obj.items():
            if k in ("set", "need", "start", "heard", "done_sets", "done") and isinstance(v, list):
                for x in v:
                    if isinstance(x, str):
                        for part in x.split("|"):
                            if not part.startswith(("scene:", "talk:", "kill:", "place:", "at:", "fight:")) and "<" not in part:
                                acc.add(part.split("=")[0].lstrip("!"))
            else:
                flags_in(v, acc)
    elif isinstance(obj, list):
        for v in obj: flags_in(v, acc)

# ---------- the slice, scene by scene ----------
# (scene id, title, quest ids, extra talk ids in play order, cutscenes, levels)
SLICE = [
 ("sc_p_01", "Origin night", ["q_main_sc_p_01"], [], [], []),
 ("sc_p_02", "Equinox in the Ring", ["q_main_sc_p_02"], [], [], ["festival_blockout"]),
 ("sc_p_03", "The speech", ["q_main_sc_p_03"], [], [], []),
 ("sc_p_04", "The Cascade", ["q_main_sc_p_04"], [], ["cs_p_cascade"], []),
 ("sc_p_05", "The hooded child, and the escape streets", ["q_main_sc_p_05"], ["pro_lamp_row", "pro_bell_alley", "pro_spine_call"], [], []),
 ("sc_p_06", "The one spare", ["q_main_sc_p_06"], [], [], []),
 ("sc_p_07", "The Citadel stair", ["q_main_sc_p_07"], [], ["cs_p_citadel_stair"], []),
 ("sc_1_01", "Lockdown Day 1", ["q_main_sc_1_01"], ["ec_origin_family", "ec_origin_orphan", "ec_origin_escaped_marked", "ec_origin_escaped_counted", "ec_word_sold", "ec_word_dropped"], [], []),
 ("sc_1_02", "Household midday", ["q_main_sc_1_02"], ["ec_winter_crowd_shield"], [], []),
 ("sc_1_03", "The Almoner's hall", ["q_main_sc_1_03"], ["ec_varn_mercy_public", "ec_varn_mercy_left", "ec_word_kept"], [], []),
 ("sc_1_04", "The time skip", ["q_main_sc_1_04"], ["ec_house_tasted_brin", "ec_house_tasted_pell", "ec_house_tasted_rook", "ec_house_tasted_tovik"], ["cs_1_time_skip"], []),
 ("sc_1_05", "Teen job", ["q_main_sc_1_05"], ["ec_job_tam_raced", "ec_job_bell_rung", "ec_job_played_tag"], [], []),
 ("sc_1_06", "The Awakening", ["q_main_sc_1_06"], [], ["cs_1_awakening"], []),
 ("sc_1_07", "The road to the Observatory and Pyre, the Lamp Cellars", ["q_lab_pyre"],
   ["ec_awakening_told", "ec_awakening_kept", "lf_pyre_first_hand", "lf_pyre_hints", "lab_pyre_echo_burned", "lab_pyre_echo", "lf_pyre_keeper_arrive",
    "bs_keeper_cinder_warden_pre_good", "bs_keeper_cinder_warden_pre_evil", "lab_pyre_keeper",
    "bs_keeper_cinder_warden_ward", "emb_first_surge", "bs_keeper_cinder_warden_lamp_slam", "bs_keeper_cinder_warden_cinder_rush",
    "bs_keeper_cinder_warden_drink_fire", "bs_keeper_cinder_warden_brazier_relight",
    "bs_keeper_cinder_warden_defeat", "emb_first_after", "lf_pyre_keeper_after"],
   ["cs_1_pyre_gate"], ["pyre_blockout"]),
]
SLICE_SKIP = {"ng_wake": "NG+ only (plays on a reborn run)"}
LATE_TEXT = ["signs_act2", "shops_act2", "prompts_act2", "journal_act2", "signs_act3_5", "shops_act3_5", "prompts_act3_5", "journal_act3_5", "rebirth_lore"]   # Acts 2 to 5 only
TEXT_FILES = ["ui", "front_end", "coaching", "hints", "items", "powers", "skills", "bosses", "barks", "signs", "shops", "prompts", "journal", "help", "codex_help", "map_tooltips", "codex_hover", "options_menu"]

def copy(src, dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    shutil.copy2(src, os.path.join(dst_dir, os.path.basename(src)))
    return os.path.relpath(os.path.join(dst_dir, os.path.basename(src)), OUT)

def build(name, title, scenes, route_quests, about, extra_routes=(), extra_data=(), route_end=None):
    out = os.path.join(OUT, name)
    if os.path.exists(out): shutil.rmtree(out)
    os.makedirs(out)
    order = []; n = 0; missing = []; skipped = []; talk_ids = []; qids = []; flags = set()
    def add(kind, src, sub, scene, note=""):
        nonlocal n
        if banned(src):
            skipped.append((os.path.relpath(src, ROOT), "names the Vestal (cut)")); return
        n += 1
        rel = copy(src, os.path.join(out, sub))
        order.append(dict(n=n, scene=scene, kind=kind, file=rel.split("/", 1)[1], note=note))
    for sc, stitle, qs, extra, cuts, levels in scenes:
        for lv in levels:
            add("level", os.path.join(HERE, "levels", lv + ".json"), "levels", sc, "block-out")
        for q in qs:
            if q not in QUESTS: missing.append(q); continue
            qd = ld(QUESTS[q]); qids.append(q); flags_in(qd, flags)
            add("quest", QUESTS[q], "quests", sc, qd.get("title", ""))
            qt = qd.get("talk", [])
            seq = extra if set(qt) <= set(extra) and extra else qt + [e for e in extra if e not in qt]
            for t in seq:
                if t in SLICE_SKIP and name.startswith("slice"):
                    skipped.append((t, SLICE_SKIP[t])); continue
                if t not in TALK: missing.append(t); continue
                if t in talk_ids: continue
                talk_ids.append(t); flags_in(ld(TALK[t]["path"]), flags)
                info = TALK[t]; add("talk", info["path"], "talk/" + info["folder"], sc, info["when"])
            extra = []
        for t in extra:
            if t not in TALK: missing.append(t); continue
            if t in talk_ids: continue
            talk_ids.append(t); flags_in(ld(TALK[t]["path"]), flags)
            add("talk", TALK[t]["path"], "talk/" + TALK[t]["folder"], sc, TALK[t]["when"])
        for c in cuts:
            if c not in TALK: missing.append(c); continue
            add("cutscene", TALK[c]["path"], "talk/cutscenes", sc, TALK[c]["when"])
    for tf in TEXT_FILES + ([] if name.startswith("slice") else LATE_TEXT):
        add("text", os.path.join(HERE, "text", tf + ".json"), "text", "all", "in-game text tables (whole files)")
    if not name.startswith("slice"):
        add("data", os.path.join(HERE, "encounters", "pacing_encounters_v1.json"), "data", "all", "pacing fix data: encounters, changed rooms, second-pass waves, systems asks")
    for fn, note in extra_data:
        add("data", os.path.join(HERE, "encounters", fn), "data", "all", note)
    # flags: registry rows touched by this set, plus any flag the set uses that the registry lacks
    ids = set(talk_ids) | set(qids)
    reg = [r for r in REG["flags"] if set(r.get("set_by", [])) & ids or set(r.get("read_by", [])) & ids or r["name"] in flags]
    known = {r["name"] for r in REG["flags"]}
    unreg = sorted(f for f in flags if f not in known and not f.startswith(("ws.", "heart.", "road.", "standing.")))
    fl = {"draft": True, "about": f"Flags this set sets or reads, cut from scripts/quest_flags.json. {about}",
          "flags": reg, "not_in_registry": unreg}
    with open(os.path.join(out, "flags.json"), "w") as f:
        f.write("{\n  // [DRAFT - Claude] Generated by scripts/import_set.py. Flags for this import set.\n" + json.dumps(fl, indent=1)[1:])
    n += 1; order.append(dict(n=n, scene="all", kind="flags", file="flags.json", note=f"{len(reg)} registry flags"))
    # campaign-bot route
    ch = {k: v for k, v in ROUTE["choices"].items() if k in ids}
    rt = {"id": f"route_{name}", "draft": True, "about": f"route_main cut to this set. {about}", "choices": ch, "quests": route_quests}
    if name.startswith("slice"):
        rt["ending_act"] = {"place": "pyre_cleared", "stop_after": "q_lab_pyre"}
        rt["expect"] = {"flags": ["quest.main_sc_1_06.done", "labyrinth.pyre.walk", "labyrinth.pyre.echo",
                                  "labyrinth.pyre.keeper", "labyrinth.pyre.cleared", "power.pyre"]}
    elif route_end:
        rt["ending_act"] = route_end["ending_act"]; rt["expect"] = route_end["expect"]
    else:
        rt["ending_act"] = ROUTE.get("ending_act"); rt["expect"] = ROUTE.get("expect")
    os.makedirs(os.path.join(out, "routes"), exist_ok=True)
    with open(os.path.join(out, "routes", f"route_{name}.json"), "w") as f:
        f.write("{\n  // [DRAFT - Claude] Campaign-bot route, generated by scripts/import_set.py from routes/main.json.\n" + json.dumps(rt, indent=1)[1:])
    if name.startswith("slice"):
        shutil.copy(os.path.join(out, "routes", f"route_{name}.json"), os.path.join(HERE, "routes", "slice_v1.json"))  # sync_story.py carries scripts/routes/
    n += 1; order.append(dict(n=n, scene="all", kind="route", file=f"routes/route_{name}.json", note=f"{len(ch)} choice points, {len(route_quests)} quests"))
    for r in extra_routes:
        add("route", os.path.join(HERE, "routes", r + ".json"), "routes", "all", "full route (other ending)")
    # manifest
    man = {"draft": True, "set": name, "title": title, "about": about, "files": order,
           "skipped": [{"what": a, "why": b} for a, b in skipped], "missing": sorted(set(missing))}
    json.dump(man, open(os.path.join(out, "manifest.json"), "w"), indent=1)
    L = [f"POSITION Import set {name} (Claude): DRAFT, paper only. Generated by `Claude/scripts/import_set.py`; do not hand-edit, rerun it.", "",
         f"# {title}", "", about, "",
         "**Format.** Every file is a straight copy of the source in `Claude/scripts/`, in the format `tools/sync_story.py` already reads: JSON with one `// [DRAFT - Claude]` comment line. Folder layout: `quests/`, `talk/<source folder>/`, `levels/`, `text/`, `routes/`, plus `flags.json`. Load in the order below; within a scene, talk files are listed in the order they play.", "",
         f"**Counts.** {sum(1 for o in order if o['kind']=='talk')} talk, {sum(1 for o in order if o['kind']=='cutscene')} cutscenes, {sum(1 for o in order if o['kind']=='quest')} quests, {sum(1 for o in order if o['kind']=='level')} levels, {sum(1 for o in order if o['kind']=='text')} text tables, {len(reg)} flags, {len(ch)} bot choice points.", "",
         "| # | Scene | Kind | File | When / note |", "|---|---|---|---|---|"]
    for o in order:
        L.append(f"| {o['n']} | {o['scene']} | {o['kind']} | `{o['file']}` | {o['note'].replace('|','/')} |")
    L += ["", "## Left out on purpose", ""]
    L += [f"- `{a}`: {b}" for a, b in skipped] or ["- Nothing in this set's file list."]
    L += ["- Archive folders (`Claude/archive/`, `scripts/*/_archive`), the cut Vestal, and the lamp lore texts (`scripts/lore/`) are never read."]
    if unreg:
        L += ["", "## Flags used here that the registry doesn't list yet", "", "For systems to add or rename: " + ", ".join(f"`{x}`" for x in unreg) + "."]
    if missing:
        L += ["", "## Named but not found", "", ", ".join(f"`{m}`" for m in sorted(set(missing)))]
    open(os.path.join(out, "MANIFEST.md"), "w").write("\n".join(L) + "\n")
    return order, skipped, missing, unreg

# ---------- the slice ----------
slice_quests = [q for _, _, qs, *_ in SLICE for q in qs]
s = build("slice_v1", "Playable slice import set: Prologue to Pyre cleared",
          SLICE, slice_quests,
          "Prologue (sc_p_01 to sc_p_07) and Act 1 up to the Pyre labyrinth cleared (sc_1_01 to sc_1_07), per plan/Vertical_slice_Festival_to_Pyre_v1_OPTION.md. Demo defaults from that plan: Loving family origin, Brin household.")

# ---------- Acts 2 to 5: every quest after q_lab_pyre on route_main, then the rest by act ----------
SCENE_RE = re.compile(r'sc_(\d)_(\d\d)')
in_slice = set(slice_quests)
rq = [q for q in ROUTE["quests"] if q not in in_slice]
others = sorted((q for q in QUESTS if q not in in_slice and q not in rq),
                key=lambda q: (min(ld(QUESTS[q]).get("acts", ["9"]) or ["9"]), q))
LATE = []
for q in rq + others:
    qd = ld(QUESTS[q]); acts = qd.get("acts", [])
    m = SCENE_RE.search(q)
    LATE.append((m.group(0) if m else "act " + "/".join(acts), qd.get("title", q), [q], [], [], []))
# talk no quest names, grouped by folder, in folder order (cutscenes, Acts, labyrinths, regions, endings...)
named = set()
for q in QUESTS: named |= set(ld(QUESTS[q]).get("talk", []))
FOLDER_ORDER = ["prologue_act1", "act1_temple", "onboarding", "hoarfrost", "embodiment", "act2", "stormheart", "shallows", "ironroot", "deep_warren", "kings_tomb", "mid_hours", "act3", "act4", "late_hours", "main_beats", "labyrinths", "labyrinth_finals", "kings_trials", "kings_fingers", "kings_hands",
                "veiled_flame", "side_quests", "city_chains", "side_activities", "street_events", "region_quests", "region_chains", "region_field", "romance_scenes", "moon_halls", "ice_chains", "raiders",
                "rabbit_folk", "guarded_places", "faction_lines", "faction_kin", "shadow_flame", "companions", "companion_banter", "romance", "homes", "shadow", "ambient",
                "law_barks", "places", "boss_talk", "boss_fights", "big_fights", "bosses", "celestial", "act5_moon", "act5_companions", "act5_endings", "act5_epilogue",
                "endings", "rebirth", "cutscenes"]
slice_talk = {o["file"].split("/")[-1][:-5] for o in s[0]}
for fo in FOLDER_ORDER + sorted({v["folder"] for v in TALK.values()} - set(FOLDER_ORDER)):
    ids = [t for t, v in TALK.items() if v["folder"] == fo and t not in named and t not in slice_talk]
    if not ids: continue
    cuts = [t for t in ids if fo == "cutscenes"]
    LATE.append((fo, f"{fo}: talk no quest file names", [], [t for t in ids if fo != "cutscenes"], cuts, []))
LATE.insert(0, ("levels", "Labyrinth and moon block-outs", [], [], [], ["hoarfrost_blockout", "volt_blockout", "aqua_blockout", "thrum_blockout", "draw_blockout", "dawnlight_blockout", "moon_prison_blockout"]))
# quest-less rows need a dummy quest loop; build() handles extras after quests
a = build("acts2_5_v1", "Acts 2 to 5 import set: after Pyre to the Epilogue",
          LATE, rq,
          "Everything after the slice: Act 1's back half (sc_1_08 on), Acts 2 to 5, the endings and the Epilogue. Main quests come in route_main order; then side, region, faction and labyrinth quests by act; then talk files no quest names, by folder.",
          extra_routes=[os.path.basename(r)[:-5] for r in sorted(glob.glob(os.path.join(HERE, "routes", "*.json"))) if not r.endswith(("main.json","slice_v1.json"))])

# ---------- first hours after the slice: sc_1_08 to the first Act 2 labyrinth doors (first_hours.py, coordinator relay 01:27Z 12/03) ----------
FIRST = [
 ("sc_1_08", "The Chandler's lamps, and the work board", ["q_main_sc_1_08", "q_fh_work_board"], ["fh_city_lamps", "fh_city_gates_open"], [], []),
 ("sc_1_09", "Named after Lockdown", ["q_main_sc_1_09"], ["fh_road_west"], [], []),
 ("sc_1_10", "Labyrinth 2: Hoarfrost", ["q_lab_hoarfrost"], ["fh_cutters_welcome", "hf_hermit", "hf_door", "hf_doorway", "a1_frost_guide", "hf_r1", "hf_r1_fall", "hf_r2", "hf_r2_fall", "hf_r3", "hf_r3_ward", "hf_r3_gate", "hf_r3_both", "lab_hoar_echo", "hf_r4", "hf_r4_back", "hf_r5", "hf_r5_shove", "hf_r6", "hf_r6_onehand", "bf_rime_bride_intro", "lab_hoar_keeper", "hf_keeper_lantern", "hf_keeper_setdown", "a1_frost_bottom", "hf_exit", "hf_edda", "hf_cutters_back", "fh_tavern_first"], [], ["hoarfrost_blockout"]),
 ("sc_1_11", "Saiya at the stall, and the Collector's book", ["q_main_sc_1_11", "q_fh_collectors_book"], [], [], []),
 ("sc_1_12", "Choke 2: the Second Cascade", ["q_main_sc_1_12"], [], ["cs_1_second_cascade"], []),
 ("city", "City side quests open after Choke 2", ["q_sq_lumen_hours", "q_sq_spine_kit", "q_sq_spine_names", "q_sq_warren_shelter", "q_sq_dust_stair", "q_sq_vein_whistle"], [], [], []),
 ("regions", "The first region questlines (Crowns, the ice range)", ["q_region_crowns", "q_rq_crowns_kids", "q_rq_crowns_quarry", "q_region_ice", "q_rq_ice_statue", "q_rq_ice_springs"], [], [], []),
 ("sc_2_01", "Household Winter", ["q_main_sc_2_01"], [], [], []),
 ("sc_2_02", "The open map, and Saiya joins", ["q_main_sc_2_02", "q_fh_saiya_joins"], ["a2_open_map_warden", "fh_sy_gate_out", "fh_sy_first_statue", "fh_sy_board", "fh_sy_cap", "fh_sy_road", "fh_sy_rumour", "fh_sy_lead_marked", "fh_sy_watched", "fh_sy_reach", "fh_sy_azure", "fh_sy_market", "bk_saiya_road", "bk_saiya_good", "bk_saiya_evil", "bk_saiya_hurt", "ct_saiya_1"], ["cs_2_open_map"], []),
 ("sc_2_03", "The first Act 2 labyrinth doors", [], ["fh_sy_volt_door", "fh_sy_aqua_door", "fh_sy_thrum_door"], [], []),
]
fq = [q for _, _, qs, *_ in FIRST for q in qs]
f = build("first_hours_v1", "First hours import set: after Pyre to the open map",
          FIRST, fq,
          "The first hours after the slice, from the Chandler's lamps (sc_1_08) to the open map (sc_2_02) and the first three Act 2 labyrinth doors. Adds the work board, the Collector's book and Saiya as the first companion (scripts/first_hours.py), and the repeatable world content with the hooks that turn it on. Load after slice_v1. The acts2_5_v1 set still holds the same files; this set is the short path to play the next hours.",
          extra_data=[("world_content_v1.json", "repeatable world content: notices, road encounters, rumours, Leads"), ("first_hours_hooks_v1.json", "when each piece of world content turns on, by flag")],
          route_end={"ending_act": {"place": "open_map", "stop_after": "q_fh_saiya_joins"},
                     "expect": {"flags": ["labyrinth.hoarfrost.cleared", "power.hoarfrost", "companion.saiya.met", "item.collectors_book", "work.board.known", "quest.main_sc_1_12.done", "quest.main_sc_2_02.done", "companion.saiya.joined"]}})
if os.path.isdir("/mnt/project-files/v9-plan"):
    shutil.copytree(OUT, MIRROR, dirs_exist_ok=True)  # network mount: no rmtree
for nm, r in (("slice_v1", s), ("acts2_5_v1", a), ("first_hours_v1", f)):
    print(nm, "files", len(r[0]), "skipped", len(r[1]), "missing", sorted(set(r[2]))[:20], "unregistered", r[3][:30])
