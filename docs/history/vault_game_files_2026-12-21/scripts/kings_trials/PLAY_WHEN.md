# King's Trials and personal-step doors: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `kt_pyre_enter.json` | King's Trial (pyre) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_pyre_passed.json` | King's Trial (pyre) | When the King's Trial is passed | Narration |
| `kt_hoarfrost_enter.json` | King's Trial (hoarfrost) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_hoarfrost_passed.json` | King's Trial (hoarfrost) | When the King's Trial is passed | Narration |
| `kt_volt_enter.json` | King's Trial (volt) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_volt_passed.json` | King's Trial (volt) | When the King's Trial is passed | Narration |
| `kt_aqua_enter.json` | King's Trial (aqua) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_aqua_passed.json` | King's Trial (aqua) | When the King's Trial is passed | Narration |
| `kt_thrum_enter.json` | King's Trial (thrum) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_thrum_passed.json` | King's Trial (thrum) | When the King's Trial is passed | Narration |
| `kt_draw_enter.json` | King's Trial (draw) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_draw_passed.json` | King's Trial (draw) | When the King's Trial is passed | Narration |
| `kt_dawnlight_enter.json` | King's Trial (dawnlight) | Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5) | Narration, then First King (voice) |
| `kt_dawnlight_passed.json` | King's Trial (dawnlight) | When the King's Trial is passed | Narration |
| `kt_pyre_changed.json` | King's Trial (pyre) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `kt_hoarfrost_changed.json` | King's Trial (hoarfrost) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `kt_volt_changed.json` | King's Trial (volt) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `kt_aqua_changed.json` | King's Trial (aqua) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `kt_thrum_changed.json` | King's Trial (thrum) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `kt_draw_changed.json` | King's Trial (draw) | Entering the labyrinth for the second pass, before the King's charge | Narration |
| `ps_pyre_door.json` | Personal step (pyre) | After the King's Trial is passed, at the second door | Narration |
| `ps_hoarfrost_door.json` | Personal step (hoarfrost) | After the King's Trial is passed, at the second door | Narration |
| `ps_volt_door.json` | Personal step (volt) | After the King's Trial is passed, at the second door | Narration |
| `ps_aqua_door.json` | Personal step (aqua) | After the King's Trial is passed, at the second door | Narration |
| `ps_thrum_door.json` | Personal step (thrum) | After the King's Trial is passed, at the second door | Narration |
| `ps_draw_door.json` | Personal step (draw) | After the King's Trial is passed, at the second door | Narration |
| `ps_dawnlight_door.json` | Personal step (dawnlight) | After the King's Trial is passed, at the second door | Narration |
