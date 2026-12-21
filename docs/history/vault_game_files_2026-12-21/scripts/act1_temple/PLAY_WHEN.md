# Act 1 opens at the temple: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `at1_opening.json` | sc_1_06 | First thing in Act 1, straight after cs_1_time_skip | Narration |
| `at1_morning_brin.json` | sc_1_06 | The household's morning, after at1_opening, if household.brin | Brin Calder |
| `at1_morning_pell.json` | sc_1_06 | The household's morning, after at1_opening, if household.pell | Esen Pell |
| `at1_morning_rook.json` | sc_1_06 | The household's morning, after at1_opening, if household.rook | Rook Vane |
| `at1_morning_tovik.json` | sc_1_06 | The household's morning, after at1_opening, if household.tovik | Tovik Reed |
| `at1_road_pilgrim.json` | sc_1_06 | On the temple road after act1.temple.called, once | Old pilgrim |
| `at1_road_view.json` | sc_1_06 | The first switchback on the temple road, once | Narration |
| `at1_road_vendor.json` | sc_1_06 | Near the temple gate on Stone Day | Charm seller |
| `at1_queue.json` | sc_1_06 | At the temple porch, after act1.temple.called; leads into a1_awaken | Nervous youth |
| `at1_after.json` | sc_1_06 | Right after a1_awaken, on the temple steps | Nervous youth |
| `at1_home_brin.json` | sc_1_06 | Back at the household after a1_awaken, if household.brin | Brin Calder |
| `at1_home_pell.json` | sc_1_06 | Back at the household after a1_awaken, if household.pell | Esen Pell |
| `at1_home_rook.json` | sc_1_06 | Back at the household after a1_awaken, if household.rook | Rook Vane |
| `at1_home_tovik.json` | sc_1_06 | Back at the household after a1_awaken, if household.tovik | Tovik Reed |
