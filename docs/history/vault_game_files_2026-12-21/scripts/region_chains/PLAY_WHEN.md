# Region side-quest chains and secret gaps: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rc_obs_1.json` | Crowns chain: The Observatory's Debt | At the Aetherium Observatory, Act 2 onward | Astronomer Pell Oakes |
| `rc_obs_2.json` | Crowns chain: The Observatory's Debt | In the Observatory dome | Narration |
| `rc_obs_3.json` | Crowns chain: The Observatory's Debt | In the quarry village, after step 2 | Corvin Dask |
| `rc_shrine_1.json` | Crowns chain: The Hill Shrine | On the road through the western foothills | Pilgrim |
| `rc_shrine_2.json` | Crowns chain: The Hill Shrine | Inside the shrine | Narration |
| `rc_appr_1.json` | Groves chain: The Warden's Apprentice | At the Whispering Shrine | Matron Silverwhisper |
| `rc_appr_2.json` | Groves chain: The Warden's Apprentice | In the Groves, near the lake | Fen |
| `rc_appr_3.json` | Groves chain: The Warden's Apprentice | Back at the Whispering Shrine | Matron Silverwhisper |
| `rc_dam_1.json` | Groves chain: The Dam Keepers | At the dam on the great lake, north of the city | Dam keeper Hanne |
| `rc_dam_2.json` | Groves chain: The Dam Keepers | The sluice gates, at night | Grey Choir singer |
| `rc_dam_3.json` | Groves chain: The Dam Keepers | Back at the dam | Dam keeper Hanne |
| `rc_ford_1.json` | Reach chain: The Ford That Burned | At Kettle Ford, while it is burned or rebuilding | Headwoman Oda |
| `rc_ford_2.json` | Reach chain: The Ford That Burned | The Redcaps' camp | Corran Red |
| `rc_ford_3.json` | Reach chain: The Ford That Burned | Back at Kettle Ford | Headwoman Oda |
| `rc_foal_1.json` | Reach chain: The Thunder Foal | At a Windborne camp | Khaness Stormrider |
| `rc_foal_2.json` | Reach chain: The Thunder Foal | The camp's horse lines | Narration |
| `rc_mouth_1.json` | Azure chain: The River Mouth | At the Reefborn village where the river meets the sea | Net-mender Isa |
| `rc_mouth_2.json` | Azure chain: The River Mouth | Upriver, in the reeds | Narration |
| `rc_mouth_3.json` | Azure chain: The River Mouth | Back at the river mouth, three days after step 2 | Net-mender Isa |
| `rc_storm_1.json` | Azure chain: The Stormcaller's Ransom | At the Reefborn village | Diver's mother |
| `rc_storm_2.json` | Azure chain: The Stormcaller's Ransom | Aboard the Stormcaller ship in the Veils | Vasha Gale |
| `rc_heal_1.json` | Veil chain: The Healer's Silence | In the canopy village | Healer Sorrel |
| `rc_heal_2.json` | Veil chain: The Healer's Silence | In the oldest tree | Narration |
| `rc_path_1.json` | Veil chain: The Path That Moved | On the Veil floor | Kin scout |
| `rc_path_2.json` | Veil chain: The Path That Moved | Deep in the Veil | Ash |
| `rf_road_1.json` | Rabbit Folk chain: The Unmarked Road | At the Listening Well, after rf.state=open | Hesper |
| `rf_road_2.json` | Rabbit Folk chain: The Unmarked Road | Crossing the edge.gap.rabbit_folk point (sets edge.gap.rabbit_folk in code) | Narration |
| `rf_road_3.json` | Rabbit Folk chain: The Unmarked Road | Entering the hidden valley | Narration |
| `rf_road_4.json` | Rabbit Folk chain: The Unmarked Road | The Elder's hall in the hidden valley | Elder Irena Havel |
| `gap_fleet_1.json` | Secret gap: The Drowned Fleet | Diving past the reef line on a night the bell rings twice (edge.gap.reef) | Narration |
| `gap_fleet_2.json` | Secret gap: The Drowned Fleet | On the drowned fleet's seabed | Narration |
| `gap_pass_1.json` | Secret gap: The Colony Road | Climbing the rockfall behind the Observatory (edge.gap.west_pass) | Narration |
| `gap_pass_2.json` | Secret gap: The Colony Road | Inside the way-station in the high pass | Narration |
