# The false moon's opening halls: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `mh_gate_in.json` | sc_5_04 (moon_gate) | On arriving through the final gate, after cs_5_moon_gate | Narration |
| `mh_gate_jump.json` | sc_5_04 (moon_gate) | The player's first jump in moon_gate | Narration |
| `mh_h1_dark.json` | sc_5_04 (moon_hall1) | On entering moon_hall1 | Narration |
| `mh_h1_breath.json` | sc_5_04 (moon_hall1) | The first time the player stands still for 2 s in moon_hall1 | Narration |
| `mh_h1_warm_saiya.json` | sc_5_04 (moon_hall1) | The player touches h1_warm_l or h1_warm_r | Saiya |
| `mh_h1_warm_rhen.json` | sc_5_04 (moon_hall1) | The player touches h1_warm_l or h1_warm_r | Rhen Windmane |
| `mh_h1_warm_kaelin.json` | sc_5_04 (moon_hall1) | The player touches h1_warm_l or h1_warm_r | Kaelin Windreed |
| `mh_h1_warm_lirael.json` | sc_5_04 (moon_hall1) | The player touches h1_warm_l or h1_warm_r | Lirael Mossvein |
| `mh_h1_wall.json` | sc_5_04 (moon_hall1) | When Dawnlight has been held on h1_far_wall for 3 s | Narration |
| `mh_h1_wall_hint.json` | sc_5_04 (moon_hall1) | 40 s in moon_hall1 without the far wall lit | Narration |
| `mh_h2_enter.json` | sc_5_04 (moon_hall2) | On entering moon_hall2, before a5c_<id>_hall | Narration |
| `mh_h2_iron.json` | sc_5_04 (moon_hall2) | The first time the player looks up at the catwalks (or 6 s in, whichever is first) | Narration |
| `mh_h2_sludge.json` | sc_5_04 (moon_hall2) | First step into a sludge pool in moon_hall2 | Narration |
| `mh_h2_tools.json` | sc_5_04 (moon_hall2) | Examining h2_bench (before or after taking the log) | Narration |
| `mh_h2_tools_blind.json` | sc_5_04 (moon_hall2) | Examining h2_bench, without quest.main_sc_2_10.done | Narration |
| `mh_h2_clear.json` | sc_5_04 (moon_hall2) | All foes in moon_hall2 down | Narration |
| `mh_h3_ramp.json` | sc_5_04 (moon_hall3) | On entering moon_hall3 | Narration |
| `mh_h3_marks.json` | sc_5_04 (moon_hall3) | Passing h3_names | Narration |
| `mh_h3_marks_all.json` | sc_5_04 (moon_hall3) | Passing h3_names with all seven labyrinths cleared (after mh_h3_marks) | Narration |
| `mh_h3_top.json` | sc_5_04 (moon_hall3) | Reaching the top of moon_hall3, before gf_cas_door_open and bs_archon_cassius_pre | Narration |
