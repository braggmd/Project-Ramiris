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


def group(talk):
    """The quest or faction a talk belongs to: its talks share one speaker spot."""
    if talk.startswith("qd_sq_"):
        return "sq_" + "_".join(talk[6:].split("_")[:2])
    f = talk[7:].split("_")[0]
    return "fac_" + (f + "_door" if talk.endswith("_door") else f)


def place(talk):
    if talk.startswith("qd_sq_"):
        return DISTRICT[talk[6:].split("_")[0]]
    f = talk[7:].split("_")[0]
    return FACTION.get(f + "_door") if talk.endswith("_door") and f + "_door" in FACTION else FACTION[f]


def main():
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
        spots.append({"talk": t, "group": group(t), "at": p, "dx": round(math.cos(a) * r, 1), "dz": round(math.sin(a) * r, 1),
                      "who": who, "when": when})
    data = {"_comment": "[DRAFT - Claude] generated by tools/gen_talk_spots.py (quests thread 12/04, v10 silent content). Edit the tool.",
            "schemaVersion": 1, "status": "DRAFT", "spots": spots}
    with open(os.path.join(ROOT, "data/world/talk_spots.json"), "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1, ensure_ascii=False); fh.write("\n")
    print(f"{len(spots)} talks on {len({s['group'] for s in spots})} speaker spots in {len(groups)} places")


if __name__ == "__main__":
    main()
