# The Shadow path and the Veiled Flame, grown out: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `sh_first_dark.json` | Act 5, after the tomb | The first Shadow cast after a5_shadow_echo | Narration |
| `sh_rhen.json` | Act 5, after the tomb | First rest after the tomb with power.shadow, if Rhen Windmane is in the party | Rhen Windmane |
| `sh_kaelin.json` | Act 5, after the tomb | First rest after the tomb with power.shadow, if Kaelin Windreed is in the party | Kaelin Windreed |
| `sh_lirael.json` | Act 5, after the tomb | First rest after the tomb with power.shadow, if Lirael Mossvein is in the party | Lirael Mossvein |
| `sh_wade.json` | Act 5, after the tomb | First rest after the tomb with power.shadow and companion.wade.loyal | Wade Merrick (gesture card) |
| `sh_gate.json` | sc_5_04 (moon_gate) | Arriving through the final gate with power.shadow (replaces mh_gate_in) | Narration |
| `sh_h1_wall.json` | sc_5_04 (moon_hall1) | When the Shadow has been held on h1_far_wall for 3 s (replaces mh_h1_wall) | Narration |
| `sh_h1_dark.json` | sc_5_04 (moon_hall1) | On entering moon_hall1 with power.shadow (replaces mh_h1_dark) | Narration |
| `sh_cel_notice.json` | celestial_sky, tier 2 start | On entering tier 2 with power.shadow, after cel_tear | The Celestial (chorus) |
| `sh_window_places.json` | sc_5_05 | Entering the window room with power.shadow, after the stalemate | Narration |
| `vf_test_refused.json` | Act 3 to 4, the Old Castle | The next visit to the Old Castle after fl_flame.refused | Dame Ysra Vale |
| `vf_test_killed.json` | Act 3 to 4, the Old Castle | The next visit to the Old Castle after fl_flame.killed | Dame Ysra Vale |
| `vf_oath.json` | Act 4, the Old Castle | Act 4, at the Old Castle, after veiled_flame.test_passed and either Test outcome | Dame Ysra Vale |
| `vf_dark_job.json` | Act 4, the Old Castle | Act 4, at the Old Castle, after veiled_flame.sworn, before the dark districts' second stage | Orren Mask |
| `vf_turn_crown.json` | sc_e_02 | Epilogue, after ep_crown_council, if ws.leader=crown and veiled_flame.sworn and not crown.knives | Narration |
| `vf_turn_knives.json` | sc_e_02 | Epilogue, after ep_crown_council, if ws.leader=crown and crown.knives and veiled_flame.sworn | Narration |
