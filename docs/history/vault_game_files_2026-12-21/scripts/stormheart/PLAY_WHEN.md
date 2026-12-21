# Stormheart (Volt), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `sv_watcher.json` | Volt | Reaching the pylon ring with labyrinth.volt.known, once | Pylon-watcher Bree |
| `sv_door.json` | Volt | At the pylon gate, first time | Narration |
| `sv_door_rhen.json` | Volt | At the pylon gate with Rhen in the party | Rhen |
| `sv_door_saiya.json` | Volt | At the pylon gate with Saiya in the party | Saiya |
| `sv_r1.json` | Volt | Entering volt_r1, first time; grants power.volt | Narration |
| `sv_r1_open.json` | Volt | The first Volt cast into the pylon | Narration |
| `sv_r2.json` | Volt | Entering volt_r2 | Narration |
| `sv_r2_thrall.json` | Volt | The first time shock down a root hits a thrall | Narration |
| `sv_r2_cut.json` | Volt | The first charge that dies at a broken root | Narration |
| `sv_r3.json` | Volt | Entering volt_r3 | Narration |
| `sv_r3_reset.json` | Volt | The first reset on the Order Board | Narration |
| `sv_r3_done.json` | Volt | Solving the Order Board | Narration |
| `sv_r4.json` | Volt | Entering volt_r4 | Narration |
| `sv_r4_self.json` | Volt | The first time the player is caught in their own shocked pool | Narration |
| `sv_r4_ice.json` | Volt | The first time Hoarfrost freezes a pool in volt_r4 | Narration |
| `sv_r4_ward.json` | Volt | The first Volt hit on the adept's Aqua ward | Narration |
| `sv_r4_saiya.json` | Volt | Entering volt_r4 with Saiya in the party | Saiya |
| `sv_r5.json` | Volt | Entering volt_r5 | Narration |
| `sv_r5_rhen.json` | Volt | Entering volt_r5 with Rhen in the party | Rhen |
| `sv_r5_crystal.json` | Volt | The first crystal chain in volt_r5 | Narration |
| `sv_r5_struck.json` | Volt | The first time a ceiling strike hits the player | Narration |
| `sv_r6.json` | Volt | Entering volt_r6 | Narration |
| `sv_r6_drop.json` | Volt | The first time the chain drops in volt_r6 | Narration |
| `sv_r6_held.json` | Volt | Finishing the Long Circuit; lab_volt_echo plays next | Narration |
| `sv_keeper_mend.json` | Volt | The first time the Linesman mends a cut line | Narration |
| `sv_keeper_feed.json` | Volt | The first time his ward heals from a live post | Narration |
| `sv_keeper_wet.json` | Volt | The first time the player is hit through wet ground | Narration |
| `sv_keeper_frozen.json` | Volt | The first time the player freezes a puddle in the arena | Narration |
| `sv_keeper_half.json` | Volt | The first time he mends a post while at least one other is still live | Narration |
| `sv_keeper_dark.json` | Volt | All six posts dark at once; the ward is open for the finisher | Narration |
| `sv_keeper_saiya.json` | Volt | The Linesman fight with Saiya in the party, after his first mend | Saiya |
| `sv_exit.json` | Volt | Leaving the arena after labyrinth.volt.keeper | Narration |
| `sv_load.json` | Volt | On labyrinth.volt.keeper, before vp_load | Narration |
| `sv_bree.json` | Volt | Back at the pylon ring after labyrinth.volt.cleared | Pylon-watcher Bree |
| `sv_saiya_after.json` | Volt | Leaving the pylon ring with Saiya in the party after labyrinth.volt.cleared | Saiya |
