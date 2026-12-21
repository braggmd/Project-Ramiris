# Region chain field beats: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rg_obs_dome.json` | Crowns chain: The Observatory's Debt | Entering the observatory dome with rc.obs.on | Narration |
| `rg_obs_fuse.json` | Crowns chain: The Observatory's Debt | The fuse is lit (once, on reaching the ledgers) | Narration |
| `rg_obs_fuse_out.json` | Crowns chain: The Observatory's Debt | The fuse fire is out (wet, frozen or cut) | Narration |
| `rg_obs_thugs.json` | Crowns chain: The Observatory's Debt | Reaching Dask's house with rc.obs.agent or rc.obs.receipts | Narration |
| `rg_shrine_crew.json` | Crowns chain: The Hill Shrine | Reaching the shrine with rc.shrine.on | Narration |
| `rg_shrine_flood.json` | Crowns chain: The Hill Shrine | Opening the shrine floor (before rc_shrine_2) | Narration |
| `rg_shrine_brittle.json` | Crowns chain: The Hill Shrine | First frost or Thrum on the core housing | Narration |
| `rg_appr_dusk.json` | Groves chain: The Warden's Apprentice | The chime grove at dusk with rc.appr.on | Narration |
| `rg_appr_ring.json` | Groves chain: The Warden's Apprentice | First Thrum ring in the chime grove with rc.appr.on | Narration |
| `rg_appr_white.json` | Groves chain: The Warden's Apprentice | The dawn after rc.appr.answered | Narration |
| `rg_appr_held.json` | Groves chain: The Warden's Apprentice | The evening after rc.appr.held | Narration |
| `rg_dam_night.json` | Groves chain: The Dam Keepers | Night on the dam with rc.dam.on | Narration |
| `rg_dam_spill.json` | Groves chain: The Dam Keepers | First sight of the singers at the sluice | Narration |
| `rg_dam_freeze.json` | Groves chain: The Dam Keepers | First frost on the open sluice | Narration |
| `rg_dam_camp.json` | Groves chain: The Dam Keepers | Reaching the gully camp with rc.dam.followed | Narration |
| `rg_ford_raid.json` | Reach chain: The Ford That Burned | The first evening in Kettle Ford with rc.ford.on | Narration |
| `rg_ford_wet.json` | Reach chain: The Ford That Burned | Three roofs soaked during the raid | Narration |
| `rg_ford_duel.json` | Reach chain: The Ford That Burned | The duel after rc.ford.fought | Narration |
| `rg_ford_sister.json` | Reach chain: The Ford That Burned | In Kettle Ford after rc.ford.talked | Ford woman |
| `rg_foal_storm.json` | Reach chain: The Thunder Foal | The storm on the plain with rc.foal.on | Narration |
| `rg_foal_cage.json` | Reach chain: The Thunder Foal | The Tallow Men close in on the foal | Narration |
| `rg_foal_calm.json` | Reach chain: The Thunder Foal | The player stands still near the foal for 5 s | Narration |
| `rg_mouth_walk.json` | Azure chain: The River Mouth | Walking upriver with rc.mouth.on | Narration |
| `rg_mouth_pipe.json` | Azure chain: The River Mouth | Reaching the pipe in the riverbank | Narration |
| `rg_mouth_koi.json` | Azure chain: The River Mouth | At the river mouth after rc.mouth.blocked | Net-mender Isa |
| `rg_storm_deck.json` | Azure chain: The Stormcaller's Ransom | The deck fight on rc.storm.end=fought | Narration |
| `rg_storm_plank.json` | Azure chain: The Stormcaller's Ransom | The first foe knocked overboard | Narration |
| `rg_storm_dive.json` | Azure chain: The Stormcaller's Ransom | The dive on rc.storm.end=traded | Narration |
| `rg_heal_tree.json` | Veil chain: The Healer's Silence | First Thrum ring near the oldest tree with rc.heal.on, or reaching it without Thrum | Narration |
| `rg_heal_fire.json` | Veil chain: The Healer's Silence | The player readies fire near the oldest tree | Narration |
| `rg_heal_down.json` | Veil chain: The Healer's Silence | The relic is cut down | Narration |
| `rg_path_moss.json` | Veil chain: The Path That Moved | Entering the moving wood with rc.path.on | Narration |
| `rg_path_gap.json` | Veil chain: The Path That Moved | Reaching the gully in the moving wood | Narration |
| `rg_path_wound.json` | Veil chain: The Path That Moved | Reaching the Wound's edge with rc.path.on | Narration |
| `rg_road_storm.json` | Rabbit Folk chain: The Unmarked Road | Entering the storm gap with rf.road.on | Narration |
| `rg_road_ice.json` | Rabbit Folk chain: The Unmarked Road | Reaching the ice bridge in the storm gap | Narration |
