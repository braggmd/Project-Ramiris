# The Verdant Kin line: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `fl_kin_door.json` | Verdant Kin line | Act 2 or 3, in the Verdant Veil near Ironroot Cathedral, the first time the player passes a Kin healer's camp | Kin healer Wren Ashfall |
| `fl_kin_door_done.json` | Verdant Kin line | Returning to Wren with clean spring water, after fl_kin_door | Kin healer Wren Ashfall |
| `fl_kin_errand.json` | Verdant Kin line | Act 3, in the canopy village, after fl_kin_door_done | Elder Thornwhisper |
| `fl_kin_errand_village.json` | Verdant Kin line | Arriving at the calcification-band village with the Kin's sacks, after fl_kin_errand | Villager |
| `fl_kin_test.json` | Verdant Kin line | Act 3, in the canopy village after fl_kin_errand_village, if Lirael is not recruited (a3_lirael_test plays instead when she is) | Elder Thornwhisper |
| `fl_kin_oath.json` | Verdant Kin line | Act 3, after fl_kin_test or a3_lirael_test, if not lirael.grove_burned_inside | Elder Thornwhisper |
| `fl_kin_turn.json` | Verdant Kin line | Act 4, at the Veil's edge when the dark districts begin, if quest.faction_verdant_kin.oath | Elder Thornwhisper |
