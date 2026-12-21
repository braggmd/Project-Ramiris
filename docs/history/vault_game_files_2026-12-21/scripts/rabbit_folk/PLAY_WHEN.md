# Rabbit Folk access: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rf_read_good.json` | sc_3_06 | Arriving at the Warrenkin gate, heart band good | Elder Irena Havel |
| `rf_read_absolute_good.json` | sc_3_06 | Arriving at the Warrenkin gate, heart band absolute_good | Elder Irena Havel |
| `rf_read_entry.json` | sc_2_listening_well | First talk with Hesper at the Listening Well, before a2_listening_well. Sets rf.read.seen | Hesper |
| `rf_fame.json` | Act 3 on | After rf_read_*, the next visit to the Warrenkin gate or Warrenrow. {fame_match}: 'The song and your smell agree. That's rarer than you'd think.' when ws.fame and ws.heart.band point the same way; 'The song says one thing. Your smell says another. We listen to the smell.' when they don't | Listener |
| `rf_read_neutral.json` | sc_3_06 | Arriving at the Warrenkin gate, heart band neutral | Elder Irena Havel |
| `rf_read_evil.json` | sc_3_06 | Arriving at the Warrenkin gate, heart band evil | Elder Irena Havel |
| `rf_read_absolute_evil.json` | sc_3_06 | Arriving at the Warrenkin gate, heart band absolute_evil | Elder Irena Havel |
| `rf_earn.json` | sc_3_06 | After rf_read_neutral, at the Warrenkin gate | Tobin Havel |
| `rf_home_good.json` | sc_3_06 | After rq_rf_8, heart band good or absolute_good | Elder Irena Havel |
| `rf_home_earned.json` | sc_3_06 | After rq_rf_8 and quest.rf_earn.done, heart band neutral | Elder Irena Havel |
| `rf_home_lapsed.json` | Any | Reaching the burrow after the heart band falls to evil | Tobin Havel |
| `rf_smuggler.json` | Act 3 to 5 | Warrenrow or the Peaks' foot, after ws.rf_state=refused (or any time, for a player who wants to avoid the Warren) | Nim |
| `rf_sneak_heard.json` | Act 3 to 5 | Detected while sneaking through the Warren's outer runs | Listener |
| `rf_reckoning.json` | Act 3 to 5 | Leaving the Draw labyrinth after a sneak that was heard, or by Nim's run | Elder Irena Havel |
| `rf_hay_lost.json` | Act 3 to 5 | Next visit to the burrow mouth after ws.rf.hay.burned reaches 1 to 3 (file need) | Tobin Havel |
| `rf_hay_gone.json` | Act 3 to 5 | Next visit to the burrow mouth after ws.rf.hay.burned reaches 4 (file need). Plays instead of rf_hay_lost | Elder Irena Havel |
