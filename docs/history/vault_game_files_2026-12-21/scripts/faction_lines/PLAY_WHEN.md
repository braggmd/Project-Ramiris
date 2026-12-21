# Faction lines: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `fl_guard_door.json` | Guard line | Act 1, at the Muster Stair, if Known with the Guard or household.brin | Aldric Sterling |
| `fl_syndicate_door.json` | Syndicate line | Act 1 onward, after ev_dust_pickpocket | Pickpocket |
| `fl_houses_door.json` | Houses line | Act 1, at the New Castle, if household.pell or Known with the court | House clerk |
| `fl_scholars_door.json` | Scholars line | Act 2, after ev_ink_glyph | Scholar |
| `fl_tappers_door.json` | Tappers | Act 2 (Act 1 for a Rogue), after the Syndicate Errand | Tapper |
| `fl_tappers_take.json` | Tappers | After each Tappers job except the last | Tapper |
| `fl_guard_fence.json` | Guard line | Act 2 to 3, Trusted with the Guard, after catching the fence | Aldric Sterling |
| `fl_tappers_last.json` | Tappers | Act 3, the last Tappers job; opens the Chandler's hunt early | Tapper |
| `fl_scholars_fragment.json` | Scholars line | Act 3 to 4, Sworn as a Reader | Scholar |
| `fl_flame_surrendered.json` | Veiled Flame | Act 3 to 4, after the Old Castle invite and the Flame's errand | Veiled knight |
| `fl_houses_dark.json` | Houses line | Act 4, Sworn as a Factor, when the districts start going dark | House steward |
| `fl_double_agent.json` | Double agent | When the player is Trusted with both the Guard and the Syndicate | Aldric Sterling |
| `fl_sea_wreck.json` | Sea groups | Act 3, at the shared wreck | Reefborn diver |
| `fl_grove_shards.json` | Grove Wardens | Act 4, Sworn with the Grove Wardens | Matron Silverwhisper |
| `fl_windborne_run.json` | Windborne | Overtime, at the second stop | Khaness Stormrider |
