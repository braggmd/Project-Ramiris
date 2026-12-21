# Cutscenes: when each plays

[DRAFT - Claude] Shot lists for the key story moments, in the format of `data/cutscenes/` (v9 guides, `CUTSCENES.md`). Staging, colours and positions are placeholders for GW and the art thread; words are Luna's to replace. `festival_speech` (the Archon speaks) already ships in the build and is not repeated here.

Play from code with `await Cutscene.Play(root, player, "<id>");`. Only `story_card` is used as a sound, because it is the one id in the format guide; the wanted cues are listed below for the audio pass.

| File | Scene | When it plays | Length |
|---|---|---|---|
| `cs_p_cascade.json` | sc_p_04 | Prologue, straight after festival_speech ends and the horn sounds | 7 shots, 23 s |
| `cs_p_citadel_stair.json` | sc_p_07 | Prologue, when the player child reaches the Spine stair with Katrina | 7 shots, 24.5 s |
| `cs_1_time_skip.json` | sc_1_04 | The time skip that closes the Prologue, after the household line's last child scene | 4 shots, 21 s |
| `cs_1_awakening.json` | sc_1_06 | Act 1 opens here: when the youth, come of age, puts a hand on the stone in the First King's temple | 5 shots, 21 s |
| `cs_1_pyre_gate.json` | sc_1_07 | Act 1, the first time the iron oven door under the observatory opens | 3 shots, 13 s |
| `cs_1_second_cascade.json` | sc_1_12 | Act 1, as Choke 2 begins in the plaza | 4 shots, 16 s |
| `cs_2_open_map.json` | sc_2_02 | Act 2, the first time the player passes the healing band's edge | 3 shots, 15 s |
| `cs_2_spine_gate.json` | sc_2_14 | Act 2, as Choke 3 begins at the Spine gate | 5 shots, 21 s |
| `cs_3_warrenkin_gate.json` | sc_3_06 | Act 3, on reaching the top of the Frostshatter climb | 3 shots, 14 s |
| `cs_3_bell.json` | sc_3_13 | Act 3, at the Citadel bell, before the Vow talk | 3 shots, 14 s |
| `cs_4_counter_starts.json` | sc_4_01 | Act 4, the moment after the bell is rung | 4 shots, 17 s |
| `cs_4_seal_break.json` | sc_4_06 | Act 4, when Choke 4 ends at the plaza door | 4 shots, 19 s |
| `cs_4_late_key.json` | sc_4_08 | Act 4, right after cs_4_seal_break, in the nearest cleared labyrinth | 3 shots, 14 s |
| `cs_5_tomb.json` | sc_5_01 | Act 5, the first time the NW temple floor opens | 3 shots, 15 s |
| `cs_5_door.json` | sc_5_02 | Act 5, entering the core for the last fight | 4 shots, 19 s |
| `cs_5_accounts.json` | sc_5_03 | Act 5, after Cassius falls, before the moon gate | 3 shots, 15 s |
| `cs_5_moon_gate.json` | sc_5_04 | Act 5, when Dawnlight touches the gate | 3 shots, 15 s |
| `cs_5_celestial.json` | sc_5_05 | Act 5, entering the moon prison | 3 shots, 16 s |
| `cs_ep_home.json` | Epilogue, Good branch | Epilogue, only if Wade lived on the Good branch | 4 shots, 18 s |
| `cs_end_ascension.json` | sc_5_05 | ending.cycle=ascension: after a5_ramiris_<ws.ramiris.shape>, as the Celestial is ended for good [Oriid via card - 16:38 - 12/02/2026] | 5 shots, 26 s |
| `cs_end_saiya.json` | sc_5_05 | ending.cycle=saiyas_ascension: after a5_stair_saiya and the blink (a5c_saiya_ascend_after) | 5 shots, 21.5 s |
| `cs_end_watch.json` | sc_5_05 | ending.cycle=the_watch: the last power goes out under the player's hands at the seal stone | 4 shots, 20 s |
| `cs_end_parting.json` | sc_5_05 | ending.cycle=the_parting: the player steps out of the ring and leaves the companion vessel kneeling | 4 shots, 19 s |
| `cs_end_redemption.json` | sc_5_05 | ending.cycle=redemption: the third step inside the black seam | 4 shots, 19 s |
| `cs_end_iron.json` | sc_5_05 | ending.cycle=iron_seal: the last token of a set in Cassius's iron ring | 4 shots, 19 s |
| `cs_end_damnation.json` | sc_5_05 | ending.cycle=damnation: after the bloody route's fight, the player dies (Damnation canon) | 4 shots, 19 s |
| `cs_end_unmaking.json` | sc_5_05 | ending.cycle=the_unmaking: after a5_unmaking (ending_cycle.json triggers). FINAL DRAFT | 6 shots, 27 s |
| `cs_end_final_king.json` | sc_5_05 | ending.cycle=the_final_king: after a5_ramiris_<ws.ramiris.shape> and cel_last_word, on a run with all seven endings seen. FINAL DRAFT | 7 shots, 35 s |
| `cs_1_stone_day.json` | sc_1_06 | Act 1, arriving in the temple yard on Stone Day, before at1_queue | 3 shots, 13 s |
| `cs_3_six_faces.json` | sc_3_01 | The Act 2 to 3 turn: the morning after the Spine gate holds, at the Council Hall board | 4 shots, 18 s |
| `cs_hunt_almoner_fall.json` | the almoner hunt | When the almoner hunt is won (encounter end), before ec_hunt_almoner_iron or _lantern | 4 shots, 16 s |
| `cs_hunt_shepherd_fall.json` | the shepherd hunt | When the shepherd hunt is won (encounter end), before ec_hunt_shepherd_iron or _lantern | 4 shots, 16 s |
| `cs_hunt_mender_fall.json` | the mender hunt | When the mender hunt is won (encounter end), before ec_hunt_mender_iron or _lantern | 4 shots, 16 s |
| `cs_hunt_reader_fall.json` | the reader hunt | When the reader hunt is won (encounter end), before ec_hunt_reader_iron or _lantern | 4 shots, 16 s |
| `cs_hunt_chandler_fall.json` | the chandler hunt | When the chandler hunt is won (encounter end), before ec_hunt_chandler_iron or _lantern | 4 shots, 16 s |
| `cs_5_cassius_falls.json` | sc_5_02 | Act 5, when Cassius dies at the door, before cs_5_accounts | 4 shots, 18 s |
| `cs_5_window.json` | sc_5_05 | Act 5, the first step into the great hall with the window, after cs_5_celestial and before a5_moon | 4 shots, 21 s |

## Wanted sound cues (not in the files yet)

- `cs_p_cascade`: three horn notes, grate clank, the teleport fold.
- `cs_p_citadel_stair`: a hunter's laugh cut short.
- `cs_1_awakening`: a low flame breath on the hand shot.
- `cs_4_seal_break`: one long crack, then every lamp's hum dropping together.
- `cs_5_moon_gate`: a single held note as the line closes.
- `cs_ep_home`: silence. No music under Wade's line.

## Staging notes

- Anchors are `plaza_center`, `player` or `world`. Scenes away from the plaza use `player`, so they stage wherever the player stands; `cs_2_spine_gate`, `cs_3_bell` and `cs_5_door` use `world` with placeholder positions that GW moves onto the real level.
- Actor kinds are only `human`, `robed` and `thrall`. Hybrids use `thrall`. The First King's echo is a pale `human`. Statues are a white `human`.
- Some shots have no `line` and hold on a face. If the checker requires a line on every shot, give those shots `"line": ""`.
