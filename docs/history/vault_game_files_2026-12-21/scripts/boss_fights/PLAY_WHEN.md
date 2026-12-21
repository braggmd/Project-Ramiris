# Keeper fight intros: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `bf_cinder_warden_intro.json` | Labyrinth (Pyre) | Entering the Pyre Keeper's arena, first time only | The Cinder Warden |
| `bf_rime_bride_intro.json` | Labyrinth (Hoarfrost) | Entering the Hoarfrost Keeper's arena, first time only | The Rime Bride |
| `bf_linesman_intro.json` | Labyrinth (Volt) | Entering the Volt Keeper's arena, first time only | The Linesman |
| `bf_drowned_mercy_intro.json` | Labyrinth (Aqua) | Entering the Aqua Keeper's arena, first time only | The Drowned Mercy |
| `bf_bellwright_intro.json` | Labyrinth (Thrum) | Entering the Thrum Keeper's arena, first time only | The Bellwright |
| `bf_last_listener_intro.json` | Labyrinth (Draw) | Entering the Draw Keeper's arena, first time only | The Last Listener |
| `bf_kings_shadow_intro.json` | Labyrinth (Dawnlight) | Entering the Dawnlight Keeper's arena, first time only | King's Shadow |
