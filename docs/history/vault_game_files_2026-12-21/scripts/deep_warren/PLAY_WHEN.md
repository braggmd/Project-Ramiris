# The Deep Warren (Draw), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `dw_mouth.json` | Draw | Reaching the burrow mouth with labyrinth.draw.known, once | Warrenkin elder |
| `dw_door.json` | Draw | At the burrow mouth, first time | Narration |
| `dw_r1.json` | Draw | Entering draw_r1, first time; grants power.draw | Narration |
| `dw_r1_land.json` | Draw | Landing in draw_r1 | Narration |
| `dw_r1_wrong.json` | Draw | The first wrong pull in draw_r1 | Narration |
| `dw_r2.json` | Draw | Entering draw_r2 | Narration |
| `dw_r2_saiya.json` | Draw | Entering draw_r2 with Saiya in the party | Saiya |
| `dw_r2_rhen.json` | Draw | Entering draw_r2 with Rhen in the party | Rhen |
| `dw_r3.json` | Draw | Entering draw_r3 | Narration |
| `dw_r3_loop.json` | Draw | Coming back round the left fork in draw_r3 | Narration |
| `dw_r4.json` | Draw | Entering draw_r4 | Narration |
| `dw_r4_pull.json` | Draw | The first Draw pull on a loose prop in draw_r4 | Narration |
| `dw_r4_floor.json` | Draw | The first gravity turn in draw_r4 | Narration |
| `dw_r4_ward.json` | Draw | The first Draw hit on the Warden's Thrum ward | Narration |
| `dw_r4_hook.json` | Draw | The first Reeling hook in draw_r4 | Narration |
| `dw_r5.json` | Draw | Entering draw_r5 | Narration |
| `dw_r5_lost.json` | Draw | The first time the player strays in draw_r5 | Narration |
| `dw_r5_thrum.json` | Draw | The first Thrum pulse in draw_r5, if power.thrum | Narration |
| `dw_r6.json` | Draw | Entering draw_r6 | Narration |
| `dw_r6_together.json` | Draw | At the big stone in draw_r6 | Listener guide |
| `dw_ll_look.json` | Draw | After bf_last_listener_intro, before lab_draw_listener | Narration |
| `dw_ll_coat.json` | Draw | During lab_draw_listener, after its third line | Narration |
| `dw_ll_candles.json` | Draw | During lab_draw_listener, after its sixth line | Narration |
| `dw_ll_stay.json` | Draw | At the end of lab_draw_listener; sets labyrinth.draw.keeper | Narration |
| `dw_ll_left.json` | Draw | Standing up during lab_draw_listener; sets draw_listener_left_early and labyrinth.draw.keeper | Narration |
| `dw_exit.json` | Draw | Leaving the well after labyrinth.draw.keeper | Narration |
| `dw_elder.json` | Draw | Back at the burrow mouth after labyrinth.draw.cleared | Warrenkin elder |
