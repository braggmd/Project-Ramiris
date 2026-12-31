#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04 (v10 silent content): where the written-but-silent talks play in the world.
Writes data/world/talk_spots.json. The overworld (Levels/RegionKit) puts a speaker at each spot; walking up plays the
talk once its own file-level "need" holds (Dialogue.Playable), at the right time of day. A quest's "talk" field is only
checked, never played, so these 73 district and faction talks (story patch 0010) needed a spot to be heard.

Speakers and times come from the vault's Claude/scripts/quest_talk/PLAY_WHEN.md and PLAY_WHEN_factions.md (story
thread). Places: the district side quests stand in their own district (one spot per quest, so the work, turn and Act 4
talks of a quest share one speaker); faction talks at the faction's seat, the out-of-city ones at the map place the
PLAY_WHEN line names (the Riders' camp, the groves, the Shallows shore, the reef).
"at" is a district id (offset from the district's centre in the overworld city) or a map place id (offset from it).
Run: python3 tools/gen_talk_spots.py
"""
import json, math, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DISTRICT = {"lumen": "lumen_ring", "spine": "citadel_spine", "crown": "crown_terraces", "ink": "inkward",
            "warren": "warrenrow", "dust": "dustveil", "vein": "veinworks"}
# faction talk -> place (district or map place)
FACTION = {"guard": "citadel_spine", "houses": "crown_terraces", "scholars": "inkward", "synd": "dustveil",
           "wind_door": "w_kettle_ford", "wind": "w_riders_camp", "grove_door": "gr_sorrel", "grove": "gr_hollow",
           "sea_door": "w_saltmouth", "sea": "w_reef"}

# (talk, speaker, when) from PLAY_WHEN; when: "" any time, "night", "dusk", "noon" (midday on the city clock)
TALKS = [
    ("qd_fac_grove_door", "Grove Warden", ""), ("qd_fac_grove_errand", "Matron Silverwhisper", ""),
    ("qd_fac_grove_oath", "Matron Silverwhisper", ""), ("qd_fac_grove_test", "Matron Silverwhisper", ""),
    ("qd_fac_guard_errand", "Aldric Sterling", ""), ("qd_fac_guard_oath", "Aldric Sterling", ""), ("qd_fac_guard_turn", "Aldric Sterling", ""),
    ("qd_fac_houses_errand", "House steward", ""), ("qd_fac_houses_oath", "House steward", ""), ("qd_fac_houses_seal", "House steward", ""),
    ("qd_fac_scholars_errand", "Scholar", ""), ("qd_fac_scholars_oath", "Scholar", ""), ("qd_fac_scholars_test", "Scholar", ""),
    ("qd_fac_sea_door", "Narration", ""), ("qd_fac_sea_errand", "Reefborn diver", ""), ("qd_fac_sea_oath", "Reefborn diver", ""), ("qd_fac_sea_turn", "Reefborn diver", ""),
    ("qd_fac_synd_errand", "Pickpocket", ""), ("qd_fac_synd_heist", "Pickpocket", ""), ("qd_fac_synd_oath", "Pickpocket", ""), ("qd_fac_synd_turn", "Pickpocket", ""),
    ("qd_fac_wind_door", "Wounded rider", ""), ("qd_fac_wind_errand", "Khaness Stormrider", ""), ("qd_fac_wind_oath", "Khaness Stormrider", ""), ("qd_fac_wind_test", "Khaness Stormrider", ""),
    ("qd_sq_crown_credit_turn", "House steward", ""), ("qd_sq_crown_credit_work", "Narration", ""),
    ("qd_sq_crown_garden_act4", "Gardener", ""), ("qd_sq_crown_garden_turn", "Gardener", ""), ("qd_sq_crown_garden_work", "Narration", ""),
    ("qd_sq_crown_son_turn", "House son", ""), ("qd_sq_crown_son_work", "Veyra gate porter", ""),
    ("qd_sq_dust_fence_turn", "Syndicate crew boss", ""), ("qd_sq_dust_fence_work", "Narration", ""),
    ("qd_sq_dust_lamps_act4", "Tapper", ""), ("qd_sq_dust_lamps_turn", "Tapper", ""), ("qd_sq_dust_lamps_work", "Tapper", "dusk"),
    ("qd_sq_dust_stair_turn", "Narration", ""), ("qd_sq_dust_stair_work", "Narration", ""),
    ("qd_sq_ink_copyist_turn", "Old copyist", ""), ("qd_sq_ink_copyist_work", "Old copyist", ""),
    ("qd_sq_ink_pages_turn", "Scholar", ""), ("qd_sq_ink_pages_work", "Student", "night"),
    ("qd_sq_ink_reading_act4", "Reading teacher", ""), ("qd_sq_ink_reading_turn", "Reading teacher", ""), ("qd_sq_ink_reading_work", "Narration", "noon"),
    ("qd_sq_lumen_arcade_turn", "Arcade stall-keeper", ""), ("qd_sq_lumen_arcade_work", "The lender", ""),
    ("qd_sq_lumen_halo_act4", "Lamplighter", ""), ("qd_sq_lumen_halo_turn", "Lamplighter", ""), ("qd_sq_lumen_halo_work", "Lamplighter", ""),
    ("qd_sq_lumen_rite_work", "Pawnbroker", ""),
    ("qd_sq_lumen_retake_work", "Rhen Windmane", ""),  # 12/13 story lane: win back a dark district (no-fail Overtime)  # 12/13 story lane: Saiya's rite pages (no-fail clock)
    ("qd_sq_lumen_hours_turn", "Pillar keeper", "dusk"), ("qd_sq_lumen_hours_work", "Pillar keeper", ""),
    ("qd_sq_spine_bell_turn", "Bell-keeper", ""), ("qd_sq_spine_bell_work", "Bell-keeper", "noon"),
    ("qd_sq_spine_kit_turn", "Guard recruit", ""), ("qd_sq_spine_kit_work", "Narration", ""),
    ("qd_sq_spine_names_turn", "Guard widow", ""), ("qd_sq_spine_names_work", "Guard widow", ""),
    ("qd_sq_vein_gate_act4", "Gatekeeper", ""), ("qd_sq_vein_gate_turn", "Gatekeeper", ""), ("qd_sq_vein_gate_work", "Gatekeeper", "night"),
    ("qd_sq_vein_shift_turn", "Shift foreman", ""), ("qd_sq_vein_shift_work", "Narration", ""),
    ("qd_sq_vein_whistle_turn", "Narration", ""), ("qd_sq_vein_whistle_work", "Crane foreman", ""),
    ("qd_sq_warren_bread_act4", "Relief hall cook", ""), ("qd_sq_warren_bread_turn", "Relief hall cook", ""), ("qd_sq_warren_bread_work", "Relief hall cook", ""),
    ("qd_sq_warren_shelter_turn", "Shelter child", ""), ("qd_sq_warren_shelter_work", "Shelter child", ""),
    ("qd_sq_warren_walls_turn", "Warrenrow neighbour", ""), ("qd_sq_warren_walls_work", "Narration", ""),
]

# Dialogue round 8 (12/13): the city side quests' givers. A quest's "start" is its giver's talk (scene:sq_*), and nothing
# played those talks, so no city side quest could start. The giver stands with the quest's work and turn-in speaker
# (same group) and only while the quest can be offered (spot "quest": TalkSpots.QuestOpen checks its acts).
GIVERS = [
    ("sq_crown_credit", "House steward", ""), ("sq_crown_garden", "Gardener", ""), ("sq_crown_son", "House son", ""),
    ("sq_dust_fence", "Syndicate crew boss", ""), ("sq_dust_lamps", "Tapper", ""), ("sq_dust_stair", "Narration", ""),
    ("sq_ink_copyist", "Old copyist", ""), ("sq_ink_pages", "Scholar", ""), ("sq_ink_reading", "Reading teacher", ""),
    ("sq_lumen_arcade", "Arcade stall-keeper", ""), ("sq_lumen_halo", "Lamplighter", "dusk"), ("sq_lumen_hours", "Pillar keeper", "day"),
    ("sq_spine_bell", "Bell-keeper", ""), ("sq_spine_kit", "Guard recruit", ""), ("sq_spine_names", "Guard widow", ""),
    ("sq_vein_gate", "Gatekeeper", ""), ("sq_vein_shift", "Shift foreman", ""), ("sq_vein_whistle", "Crane foreman", ""),
    ("sq_warren_bread", "Relief hall cook", ""), ("sq_warren_shelter", "Shelter child", ""), ("sq_warren_walls", "Warrenrow neighbour", ""),
]
TALKS += GIVERS

# Dialogue round 8 (12/13): the faction doors. Each faction's errand talk (qd_fac_*) needs the flag its door talk (fl_*)
# sets, and nothing played the doors, so no faction chain could start. The door stands with the faction's speaker while
# the faction quest's act is on; the Verdant Kin chain (all fl_kin_*, ordered by their own needs) stands at the Kin camp.
FACTION_TALKS = {  # talk: (group, place, quest)
    "fl_guard_door": ("fac_guard", "citadel_spine", "q_faction_guard"),
    "fl_houses_door": ("fac_houses", "crown_terraces", "q_faction_houses"),
    "fl_scholars_door": ("fac_scholars", "inkward", "q_faction_scholars"),
    "fl_syndicate_door": ("fac_synd", "dustveil", "q_faction_syndicates"),
    "fl_kin_door": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_door_done": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_errand": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_test": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_oath": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_turn": ("fac_kin", "vv_kin_camp", "q_faction_verdant_kin"),
    "fl_kin_errand_village": ("fac_kin_village", "vv_band_village", "q_faction_verdant_kin"),
    # round 9 (12/13): the faction middle beats fill the steps nothing else ends (a 4th field = the step they play at)
    "fl_guard_fence": ("fac_guard", "citadel_spine", "q_faction_guard", "test"),
    "fl_double_agent": ("fac_guard", "citadel_spine", "q_faction_guard"),
    "fl_houses_dark": ("fac_houses", "crown_terraces", "q_faction_houses", "turn"),
    "fl_scholars_fragment": ("fac_scholars", "inkward", "q_faction_scholars", "turn"),
    "fl_sea_wreck": ("fac_sea", "w_reef", "q_faction_sea_groups", "test"),
    "fl_windborne_run": ("fac_wind", "w_riders_camp", "q_faction_windborne", "turn"),
    "qd_hessa_captives": ("sq_lumen_rite", "lumen_ring", ""),   # 12/30: the people Hessa took, after enc_3_10 (a shared spot: nobody else in the Ring moves)
    "fl_tappers_door": ("fac_tappers", "dustveil", ""), "fl_tappers_take": ("fac_tappers", "dustveil", ""),
    "fl_tappers_last": ("fac_tappers", "dustveil", ""),
    # the guarded-place gates' first ask (the Veiled Flame's gate is left to the story lane: it clashes with the writ arc)
    "gate_vaults_door": ("gate_vaults", "civic_heart", "q_gate_vaults", "ask"),
    "gate_reefborn_door": ("gate_reefborn", "w_saltmouth", "q_gate_reefborn", "ask"),
    "gate_windborne_door": ("gate_windborne", "w_riders_camp", "q_gate_windborne", "ask"),
    # Azure side quests (their files' needs keep the order) and the Rabbit Folk side quests at the warren falls
    "qd_az_siren_open": ("az_hesper", "w_saltmouth", "q_az_siren"), "qd_az_siren_turn": ("az_hesper", "w_saltmouth", "q_az_siren"),
    "qd_az_behemoth_open": ("az_hesper", "w_saltmouth", "q_az_behemoth"), "qd_az_behemoth_turn": ("az_hesper", "w_saltmouth", "q_az_behemoth"),
    "qd_az_sky_whale_open": ("az_sky", "w_saltmouth", "q_az_sky_whale"), "qd_az_sky_whale_seen": ("az_sky", "w_saltmouth", "q_az_sky_whale"),
    "qd_az_reef_warden_open": ("az_reef", "w_reef", "q_az_reef_warden"), "qd_az_reef_warden_sick": ("az_reef", "w_reef", "q_az_reef_warden"),
    "qd_az_reef_warden_calmed": ("az_reef", "w_reef", "q_az_reef_warden"), "qd_az_reef_warden_killed": ("az_reef", "w_reef", "q_az_reef_warden"),
    "qd_az_reef_warden_turn": ("az_reef", "w_reef", "q_az_reef_warden"),
    **{f"qd_rf_sq_{q}_{t}": (f"rf_sq_{q}", "w_warren_falls", f"q_rf_sq_{q}") for q, ts in
       {"forgets": ("open", "tale", "turn"), "hungry": ("open", "turn"), "left": ("open", "gate"), "snares": ("open", "turn"), "stores": ("open", "turn")}.items() for t in ts},
}
FACTION_WHO = {"fl_guard_door": "Aldric Sterling", "fl_houses_door": "House clerk", "fl_scholars_door": "Scholar",
               "fl_syndicate_door": "Pickpocket", "fl_kin_door": "Kin healer Wren Ashfall", "fl_kin_door_done": "Kin healer Wren Ashfall",
               "fl_kin_errand": "Elder Thornwhisper", "fl_kin_test": "Elder Thornwhisper", "fl_kin_oath": "Elder Thornwhisper",
               "fl_kin_turn": "Elder Thornwhisper", "fl_kin_errand_village": "Villager"}
def _load(p):
    import re
    return json.loads(re.sub(r"^\s*//.*$", "", open(p, encoding="utf-8").read(), flags=re.M))


def _who(t):
    if t in FACTION_WHO:
        return FACTION_WHO[t]
    d = _load(os.path.join(ROOT, "data/dialogue", t + ".json"))
    return next((n["who"] for n in d["nodes"] if n.get("who") not in (None, "Narration")), "Narration")


TALKS += [(t, _who(t), "") for t in FACTION_TALKS]

# Dialogue round 8 (12/13): the region quests' talks (rq_*, rc_*) had nothing to play them either. Each quest's talks
# stand at one map place, in step order: a talk is ready only while its step is the quest's current one (spot "quest"
# and "step", TalkSpots.QuestOpen). Places: the quest's fight place or its giver's home.
REGION_AT = {
    "q_region_crowns": "cr_first_lamp", "q_region_groves": "gr_sorrel", "q_region_ice": "ic_toll_house",
    "q_region_reach": "w_two_wells", "q_region_sea": "w_saltmouth", "q_region_veil": "vv_kin_camp",
    "q_rq_crowns_kids": "cr_dome_path", "q_rq_crowns_quarry": "rc_obs", "q_rq_groves_blight": "gr_blight",
    "q_rq_groves_lost": "gr_post", "q_rq_ice_springs": "ic_under_lake", "q_rq_ice_statue": "ic_courier_pass",
    "q_rq_peaks_anchor": "fp_anchor_stone", "q_rq_peaks_runner": "rc_road", "q_rq_reach_birds": "w_redfield",
    "q_rq_reach_deserter": "w_hollin_farm", "q_rq_sea_koi": "w_saltmouth", "q_rq_sea_whale": "w_reef",
    "q_rq_veil_seed": "vv_band_village", "q_rq_veil_stone": "vv_kin_camp",
    "q_rc_appr": "gr_pools", "q_rc_dam": "rc_dam", "q_rc_foal": "rc_foal", "q_rc_ford": "rc_ford", "q_rc_heal": "rc_heal",
    "q_rc_lake": "ic_under_lake", "q_rc_mouth": "rc_mouth", "q_rc_obs": "rc_obs", "q_rc_path": "rc_path",
    "q_rc_post": "ic_courier_pass", "q_rc_road": "rc_road", "q_rc_shrine": "rc_shrine", "q_rc_storm": "rc_storm",
}


# 12/16 (OPTION): the Kept Word (q_region_rf) steps that waited on unwritten rq_rf_* quests close on drafted scenes, each
# at its own place. Only these talks get spots; its other talks play on the story route.
RF_KEPT_WORD = {
    "rf_kw_slips": "warrenrow", "rf_kw_way_down": "w_warren_falls", "rf_kw_dark": "w_warren_falls",
    "rf_kw_blizzard": "w_warren_falls", "rf_kw_tunnels": "w_warren_falls", "rf_kw_gate_word": "lumen_ring",
    "rf_kw_elders": "w_warren_falls",
}


def _load(p):
    import re
    return json.loads(re.sub(r"^\s*//.*$", "", open(p, encoding="utf-8").read(), flags=re.M))


def region_talks():
    """(talk, who, quest, step, place) for every scene: talk a region quest's steps end on, in step order."""
    out = []
    for qid, at in REGION_AT.items():
        q = _load(os.path.join(ROOT, "data/quests", qid + ".json"))
        for st in q["steps"]:
            for c in st["done"]:
                for side in c.split("|"):
                    side = side.strip()
                    if not side.startswith("scene:"):
                        continue
                    talk = side[6:]
                    d = _load(os.path.join(ROOT, "data/dialogue", talk + ".json"))
                    who = next((n["who"] for n in d["nodes"] if n.get("who") not in (None, "Narration")), "Narration")
                    out.append((talk, who, qid, st["id"], at))
    q = _load(os.path.join(ROOT, "data/quests", "q_region_rf.json"))
    for st in q["steps"]:
        for c in st["done"]:
            for side in c.split("|"):
                talk = side.strip()[6:] if side.strip().startswith("scene:") else ""
                if talk in RF_KEPT_WORD:
                    d = _load(os.path.join(ROOT, "data/dialogue", talk + ".json"))
                    who = next((n["who"] for n in d["nodes"] if n.get("who") not in (None, "Narration")), "Narration")
                    out.append((talk, who, "q_region_rf", st["id"], RF_KEPT_WORD[talk]))
    return out


def group(talk):
    if talk in FACTION_TALKS:
        return FACTION_TALKS[talk][0]
    if talk in RF_KEPT_WORD:   # one speaker per place: the Kept Word's scenes are spread over three places
        return "q_region_rf_" + RF_KEPT_WORD[talk]
    if talk in _REGION:
        return _REGION[talk][0]
    """The quest or faction a talk belongs to: its talks share one speaker spot."""
    if talk.startswith("qd_sq_"):
        return "sq_" + "_".join(talk[6:].split("_")[:2])
    if talk.startswith("sq_"):
        return "sq_" + "_".join(talk[3:].split("_")[:2])
    f = talk[7:].split("_")[0]
    return "fac_" + (f + "_door" if talk.endswith("_door") else f)


_REGION = {}


def place(talk):
    if talk in FACTION_TALKS:
        return FACTION_TALKS[talk][1]
    if talk in _REGION:
        return _REGION[talk][2]
    if talk.startswith("qd_sq_"):
        return DISTRICT[talk[6:].split("_")[0]]
    if talk.startswith("sq_"):
        return DISTRICT[talk[3:].split("_")[0]]
    f = talk[7:].split("_")[0]
    return FACTION.get(f + "_door") if talk.endswith("_door") and f + "_door" in FACTION else FACTION[f]


def main():
    for talk, who, qid, step, at in region_talks():
        _REGION[talk] = (qid, step, at)
        TALKS.append((talk, who, ""))
    groups = {}
    for t, _, _ in TALKS: groups.setdefault(place(t), [])
    for t, _, _ in TALKS:
        g = group(t)
        if g not in groups[place(t)]: groups[place(t)].append(g)
    spots = []
    for t, who, when in TALKS:
        p = place(t); gs = groups[p]; i = gs.index(group(t))
        # speakers of one place stand on a ring round it, clear of the district's centre (the Lumen pillar, the hall)
        r = 26.0 + 4.0 * (i % 2)
        a = math.tau * (i + 0.5) / max(len(gs), 1)
        spot = {"talk": t, "group": group(t), "at": p, "dx": round(math.cos(a) * r, 1), "dz": round(math.sin(a) * r, 1),
                "who": who, "when": when}
        if t.startswith("sq_"): spot["quest"] = "q_" + t
        if t in FACTION_TALKS and FACTION_TALKS[t][2]: spot["quest"] = FACTION_TALKS[t][2]
        if t in FACTION_TALKS and len(FACTION_TALKS[t]) > 3: spot["step"] = FACTION_TALKS[t][3]
        if t in _REGION: spot["quest"], spot["step"] = _REGION[t][0], _REGION[t][1]
        spots.append(spot)
    data = {"_comment": "[DRAFT - Claude] generated by tools/gen_talk_spots.py (quests thread 12/04, v10 silent content). Edit the tool.",
            "schemaVersion": 1, "status": "DRAFT", "spots": spots}
    with open(os.path.join(ROOT, "data/world/talk_spots.json"), "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1, ensure_ascii=False); fh.write("\n")
    print(f"{len(spots)} talks on {len({s['group'] for s in spots})} speaker spots in {len(groups)} places")


if __name__ == "__main__":
    main()
