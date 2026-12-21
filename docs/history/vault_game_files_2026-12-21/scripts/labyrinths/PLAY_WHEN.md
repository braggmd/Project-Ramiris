# Labyrinth Echo, Keeper and Trial door scenes: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `lab_pyre_echo.json` | Pyre | Echo room, after Walk room 6 | Echo, then Wall plaque |
| `lab_pyre_echo_burned.json` | Pyre | In room 6, if pyre_store_burned | Echo |
| `lab_pyre_keeper.json` | Pyre | Keeper fight start | Cinder Warden |
| `lab_hoar_echo.json` | Hoarfrost | The fork, room 4, and the bottom | Echo, then Wall plaque |
| `lab_hoar_keeper.json` | Hoarfrost | Line 1 at fight start, line 2 when the copy pattern breaks | Rime Bride |
| `lab_volt_echo.json` | Volt | Echo room after room 6; sets the Act 4 weak-point marker in code | Echo, then Wall plaque |
| `lab_volt_keeper.json` | Volt | Keeper fight start | Linesman |
| `lab_aqua_echo.json` | Aqua | Echo room before the last door | Echo, then Wall plaque |
| `lab_aqua_keeper.json` | Aqua | Keeper fight start; Saiya's bark bk_saiya plays after if present | Drowned Mercy |
| `lab_thrum_echo.json` | Thrum | Echo room after room 6 | Echo, then Wall plaque |
| `lab_thrum_keeper.json` | Thrum | Line 1 at fight start, line 2 on defeat | Bellwright |
| `lab_draw_echo.json` | Draw | Echo room after room 6 | Echo, then Listener |
| `lab_draw_listener.json` | Draw | The bottom of the Deep Warren | Last Listener |
| `lab_dawn_echo.json` | Dawnlight | The Keeper's room, before the fight | Echo |
| `lab_dawn_keeper.json` | Dawnlight | One line per phase, spoken in the dark parts of the light cycle | King's shadow |
| `lab_dawn_end.json` | Dawnlight | After the King's shadow falls | Echo, then Wall plaque |
| `lab_pyre_trial_door.json` | Pyre | At the King's Trial door after the late key | First King (voice) |
| `lab_hoar_trial_door.json` | Hoar | At the King's Trial door after the late key | First King (voice) |
| `lab_volt_trial_door.json` | Volt | At the King's Trial door after the late key | First King (voice) |
| `lab_aqua_trial_door.json` | Aqua | At the King's Trial door after the late key | First King (voice) |
| `lab_thrum_trial_door.json` | Thrum | At the King's Trial door after the late key | First King (voice) |
| `lab_draw_trial_door.json` | Draw | At the King's Trial door after the late key | First King (voice) |
| `lab_dawn_trial_door.json` | Dawn | At the King's Trial door after the late key | First King (voice) |
