"""New Game+ systems data (OPTION, systems thread 12/02).
Writes <OUT>/data/progression/ngplus.json and updates ascension.json's ownSteps with the anti-virtue sides.
Usage: python3 gen_ngplus.py OUT VAULT_CLAUDE
Built on [Oriid Direct - 16:38 - 12/02/2026] (rebirth, soul keeps everything, slightly harder each run, 1-2 new things),
the story thread's Claude/scripts/endings/new_game_plus.json (schema 2: frame, carries, fresh-per-run names) and
Claude/scripts/labyrinths/personal_steps.json (own steps = the Awakening, anti-virtue side)."""
import json, os, sys

OUT, VC = sys.argv[1], sys.argv[2]
story = json.load(open(os.path.join(VC, "scripts/endings/new_game_plus.json")))
steps = json.load(open(os.path.join(VC, "scripts/labyrinths/personal_steps.json")))["steps"]

# ---- rebirth appearance: the same body editor as character creation, all of it open again ----
appearance = {
    "rule": "At each rebirth the player may change the whole body and keep the whole soul [Oriid Direct - 16:38 - 12/02/2026]. The editor is the character-creation editor; every slot is open, nothing about the soul is shown or changed here.",
    "store": "ws.player.body.<slot>=<value>; the story thread's a5_ramiris_player shape reads these (player.body)",
    "slots": [
        {"id": "frame", "kind": "pick", "options": ["slight", "lean", "average", "broad", "heavy"], "default": "average"},
        {"id": "height", "kind": "slider", "min": 0.9, "max": 1.1, "step": 0.01, "default": 1.0, "note": "x of the base adult height; the child body scales from it"},
        {"id": "build", "kind": "slider", "min": 0.0, "max": 1.0, "step": 0.05, "default": 0.5, "note": "soft to hard; maquette-to-grounded blend per the art direction"},
        {"id": "face", "kind": "pick", "count": 16, "default": 0, "note": "presets, each with brow, jaw and nose sliders below"},
        {"id": "brow", "kind": "slider", "min": 0.0, "max": 1.0, "step": 0.05, "default": 0.6, "note": "hard brows are the house look"},
        {"id": "jaw", "kind": "slider", "min": 0.0, "max": 1.0, "step": 0.05, "default": 0.5},
        {"id": "nose", "kind": "slider", "min": 0.0, "max": 1.0, "step": 0.05, "default": 0.5},
        {"id": "skin", "kind": "pick", "count": 12, "default": 4},
        {"id": "hair", "kind": "pick", "count": 18, "default": 2},
        {"id": "hairColour", "kind": "pick", "count": 14, "default": 3},
        {"id": "eyes", "kind": "pick", "count": 10, "default": 1},
        {"id": "marks", "kind": "multi", "options": ["freckles", "scar_brow", "scar_cheek", "scar_lip", "burn_hand", "tattoo_wrist", "none"], "max": 3, "default": ["none"]},
        {"id": "voice", "kind": "pick", "count": 6, "default": 0, "note": "6 voice sets (pitch shared by child and adult lines)"},
    ],
    "rebirthOnly": [
        {"id": "keepSame", "desc": "One press: keep last life's body. The default selection"},
        {"id": "soulMark", "kind": "pick", "options": "one of the carried powers' colours, or none", "default": "none",
         "desc": "A faint mark in the eyes or the light-mark, in a carried power's colour. Cosmetic only. Only shows if at least one power is carried"},
        {"id": "lastBody", "desc": "The last life's body is kept as an Echo-thrall model (run 2 bonus enemy), so the editor saves it before the change"},
    ],
    "child": "The Prologue child body is derived from the same slots (height x0.62, build softened). There is no separate child editor",
    "coop": "A guest's body is their own; the host's rebirth changes only the host",
}

# ---- per-run scaling ----
# Story numbering: run 1 = the first New Game+ (second life). Oriid: 'slightly' harder each run.
H, D, HCAP, DCAP = 8, 6, 40, 30
runs = []
for r, row in enumerate(story["difficulty"]["perRun"], start=1):
    runs.append({
        "run": r,
        "enemyHealthPct": min(H * r, HCAP),
        "enemyDamagePct": min(D * r, DCAP),
        "rules": row["foes"].split("; ", 1)[1] if r > 1 and "; " in row["foes"] else (row["foes"] if r == 1 else ""),
    })
scaling = {
    "rule": "Foe health +8% and damage +6% per New Game+ run, capped at +40% and +30% (run 5). The kept soul grows faster than this on purpose, so later runs still feel quicker and easier, as Oriid asked. Difficulty choice (Harsh/Easier) applies on top. Ward rules, puzzles and endings never scale",
    "replaces": "the story thread's +10% steps to +60% (too steep for 'slightly'); its per-run foe rules are kept as written",
    "runs": runs,
    "after7": "Run 8 and later repeat run 7's numbers. The Final King ends New Game+",
    "regressor": "Run 1 and later use the Regressor tier (story thread): tier 2 gets an adapting ward with 1 re-form, tier 3 reformMax +1, Keepers ward against the last finishing power. With 4 or more carried powers, tier 1 Cult foes start warded",
    "counterCarry": "Regressor foes also start with the counter for the last run's most used power (virtue doc)",
}

# ---- bonus enemies and items: story names, systems numbers ----
B = [
    (1, [("lamp_eater", "The Lamp-eater", "hybrid", "Festival ruins, night only, Act 1 on", 2, "Snuffs lamps in a 15 m ring, then hunts in the dark it made. Weak to Pyre and Dawnlight (light relights the ring)", 1400)],
        [("regressors_locket", "Regressor's Locket", "trinket", "In the player's pocket at the start of the run", "Shows last run's death places on the map, and the cause on hover")]),
    (2, [("echo_thrall", "Echo-thrall", "thrall", "Any district at dusk, 1 to 3 per night, Act 2 on", 2, "A grey copy of the player's last body. Fights with last run's most used power at tier 2", 600)],
        [("second_life_lantern", "Second-life Lantern", "tool", "Sold by the Festival lamp-seller from Act 1", "A hand lantern in the carried powers' colours. Lit, it counts as daylight for Dawnlight and breaks Shroud in 6 m")]),
    (3, [("thunderhoof_bull_2", "Thunderhoof herd bull (second herd)", "beast", "The Reach, a second herd past the first", 3, "Adapting ward like a labyrinth beast; calming it counts like the first bull", 3200)],
        [("brides_ring", "The Bride's Ring", "trinket", "Hoarfrost labyrinth, behind the King's Trial door", "Hoarfrost casts on a Spared target freeze without harm (Chastity deeds +1 instead of 0)"),
         ("tide_reader_charm", "Tide-reader charm", "trinket", "Aqua labyrinth, the Wounded Tide room", "Shows wet ground and dark water through walls in 20 m; Aqua heals +10%")]),
    (4, [("cinder_king", "The Cinder King", "keeper", "Walks one Ring district once a season (the calendar's first day of each season)", 3, "A roaming Keeper with Pyre's adapting ward; leaves burned streets the player can put out (Temperance +2 per fire)", 7000)],
        [("warden_hide_coat", "Warden-hide coat", "apparel", "Drop from the Cinder King", "Chest armour: fire damage x0.6, Wet lasts twice as long on the wearer")]),
    (5, [("celestial_shard", "Celestial shard", "shard", "Hunts the player in the regions, never in the city, from Act 3", 3, "A fragment that copies one of the Celestial's tier-1 games for 30 s at a time; dies to any finished King's Trial power", 4500)],
        [("shard_glass_blade", "Shard-glass blade", "weapon", "Drop from the Celestial shard", "One-hand blade; hits break one ward layer every third strike")]),
    (6, [("kings_shadow_roaming", "The King's Shadow (roaming)", "keeper", "Outside the Dawnlight labyrinth at dusk, Act 3 on", 3, "Taunts with the player's Wrath record; a Shadow wielder meets it as an equal (no ward)", 8000)],
        [("first_kings_spare_pin", "The First King's spare pin", "trinket", "The Old Castle archive, beside Field Grammar page .7", "Crystal shrines heal fully and clear a second recent-layer half each day")]),
    (7, [],
        [("childs_wooden_sword", "A child's wooden sword", "weapon", "In the child's bedroom in the Prologue", "Usable by the child body; hits like the Knight's Sword. Oriid: by the seventh ending you could finish as a child")]),
]
fresh = []
for run, enemies, items in B:
    fresh.append({
        "run": run,
        "enemies": [{"id": i, "name": n, "kind": k, "where": w, "tier": t, "does": d, "health": hp} for i, n, k, w, t, d, hp in enemies],
        "items": [{"id": i, "name": n, "slot": s, "where": w, "does": d} for i, n, s, w, d in items],
        "flagOnSeen": f"ngplus.fresh.{run}",
    })
fresh_rule = "Each run adds its row to the world for good: run 3 also has runs 1 and 2's foes and items. Health is base (before scaling). Items are added to data/items/items.json with these ids. Run 7 adds no foe: the world feels the player coming"

# ---- what the soul keeps (systems view of the story's 'carries') ----
soul = {
    "keeps": ["soulLevel", "attributes", "skills (stack, every grade)", "skillEvolutions", "powerAffinity",
              "carriedPowers (one per real ending seen, at the highest tier reached)", "codex", "mapKnowledge (remembered outlines)",
              "endingsSeen (ngplus.seen.<id>)", "memory (ngplus.memory.<major id>=<road>)", "settled virtue habits at 50%"],
    "gear": "Weapons and armour keep their upgrade level, minus the three late materials (story thread)",
    "marks": "Up to 1000 marks carry",
    "resets": story["resets"] + ["recent virtue layers", "wanted and fines", "Field Grammar steps (pages are remembered on the map)"],
    "keepsake": "One item of the player's choice from last life's pack, any kind, carried in the child's pocket",
    "saveKey": "user://soul.json beside the run saves (soul save, SaveV2 next step); a new run reads it once at rebirth",
}

# ---- the two sides of each labyrinth (own steps are the Awakening, anti-virtue side) ----
sides = [{"power": s["element"], "kingsTrial": f"labyrinth.{s['element']}.trial", "virtue": s["virtue"],
          "awakening": s["flag"], "sin": s["sin"], "room": s["room"]} for s in steps]
fast = {
    "rule": story["fastPath"]["rule"],
    "needs": [f"labyrinth.{s['element']}.trial" for s in steps] + [s["flag"] for s in steps],
    "flag": "ngplus.fast_path",
    "carriedOpensBoth": "A power carried at tier 5 opens both sides in one visit (personal_steps.json rule)",
}

out = {
    "schemaVersion": 1, "status": "DRAFT",
    "source": "[Oriid Direct - 16:38 - 12/02/2026]; story Claude/scripts/endings/new_game_plus.json (schema 2); Claude/scripts/labyrinths/personal_steps.json",
    "notes": "Systems numbers for New Game+. The story file keeps the frame, echoes and memory options; this file holds what code reads: the body editor, scaling, the fresh foes and items, what the soul keeps, and the fast path.",
    "rebirthAppearance": appearance,
    "scaling": scaling,
    "freshPerRun": {"rule": fresh_rule, "runs": fresh},
    "soul": soul,
    "labyrinthSides": sides,
    "fastPath": fast,
}
p = os.path.join(OUT, "data/progression/ngplus.json")
os.makedirs(os.path.dirname(p), exist_ok=True)
json.dump(out, open(p, "w"), indent=2, ensure_ascii=False)
print("wrote", p)

# ascension.json: own steps are the Awakening (anti-virtue) side; virtues no longer pending.
ap = os.path.join(OUT, "data/story/ascension.json")
a = json.load(open(ap))
seeds = a["awakening"]["full"]["seeds"]
seeds["ownStepSides"] = [{"flag": s["flag"], "sin": s["sin"], "room": s["room"]} for s in steps]
seeds["virtues"] = "Answered: each labyrinth's King's Trial is its virtue side and its own step is the Awakening, anti-virtue side [Oriid Direct - 16:38 - 12/02/2026]. The seven virtue meters are read by the director, not the Awakening"
json.dump(a, open(ap, "w"), indent=2, ensure_ascii=False)
print("updated", ap)
