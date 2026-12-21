# Ice Range chains and secret-gap field beats: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rc_lake_1.json` | Ice Range chain: The Lake Under the Lake | At Greyglass Lake in the Ice Range, end of Act 1 onward, after the Ice Dungeon | Maren Holt |
| `rg_lake_holes.json` | Ice Range chain: The Lake Under the Lake | Reaching the far holes with rc.lake.on | Narration |
| `rg_lake_shaft.json` | Ice Range chain: The Lake Under the Lake | Opening the far hole with rc.lake.on | Narration |
| `rg_lake_vault.json` | Ice Range chain: The Lake Under the Lake | Entering the vault with rc.lake.on | Narration |
| `rc_lake_2.json` | Ice Range chain: The Lake Under the Lake | In the vault after its adepts fall, with rc.lake.on | Tobin Holt |
| `rc_lake_3.json` | Ice Range chain: The Lake Under the Lake | Back at the huts after rc_lake_2 | Maren Holt |
| `rc_post_1.json` | Ice Range chain: The Snow Courier | At the courier hut below the high pass, Act 2 onward | Ilka Rusk |
| `rg_post_ridge.json` | Ice Range chain: The Snow Courier | Walking the ridge with rc.post.on | Narration |
| `rg_post_hut.json` | Ice Range chain: The Snow Courier | Reaching the halfway shelter with rc.post.on | Narration |
| `rc_post_2.json` | Ice Range chain: The Snow Courier | In the halfway shelter, after rg_post_hut | Petrus |
| `rc_post_3.json` | Ice Range chain: The Snow Courier | In the far valley after rc_post_2 | Widow Kell |
| `rc_post_3_sold.json` | Ice Range chain: The Snow Courier | In the far valley after rc_post_2 with rc.post.end=sold | Guard clerk |
| `rg_fleet_dark.json` | Secret gap: The Drowned Fleet | Diving past the reef after gap_fleet_1 | Narration |
| `rg_fleet_taken.json` | Secret gap: The Drowned Fleet | Straight after gap_fleet_2 with gap.fleet.taken | Narration |
| `rg_pass_cornice.json` | Secret gap: The Colony Road | On the colony road after gap_pass_1 | Narration |
| `rg_pass_door.json` | Secret gap: The Colony Road | At the way-station door, before gap_pass_2 | Narration |
| `rg_pass_white.json` | Secret gap: The Colony Road | Walking into the edge storm past the way-station | Narration |
