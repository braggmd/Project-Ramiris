# Romance scenes in full: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rm_saiya_night.json` | Romance track | Act 4, at rest with Saiya, with romance.saiya and without romance.saiya.night; cut to black on the 'fade' node and hold black for 2 s before 'morning' | Saiya |
| `rm_saiya_after.json` | Romance track | The first camp morning after romance.saiya.night is set, if Rhen Windmane is in the party | Rhen Windmane |
| `rm_saiya_moon.json` | sc_5_00 (the island castle) | Night at the island castle before the ring tower climb, straight after ec_romance_saiya_gate, if romance.saiya and romance.saiya.night | Saiya |
| `rm_rhen_night.json` | Romance track | Act 4, at rest with Rhen Windmane, with romance.rhen and without romance.rhen.night; cut to black on the 'fade' node and hold black for 2 s before 'morning' | Rhen Windmane |
| `rm_rhen_after.json` | Romance track | The first camp morning after romance.rhen.night is set, if Kaelin Windreed is in the party | Kaelin Windreed |
| `rm_rhen_moon.json` | sc_5_00 (the island castle) | Night at the island castle before the ring tower climb, straight after ec_romance_rhen_gate, if romance.rhen and romance.rhen.night | Rhen Windmane |
| `rm_kaelin_night.json` | Romance track | Act 4, at rest with Kaelin Windreed, with romance.kaelin and without romance.kaelin.night; cut to black on the 'fade' node and hold black for 2 s before 'morning' | Kaelin Windreed |
| `rm_kaelin_after.json` | Romance track | The first camp morning after romance.kaelin.night is set, if Lirael Mossvein is in the party | Lirael Mossvein |
| `rm_kaelin_moon.json` | sc_5_00 (the island castle) | Night at the island castle before the ring tower climb, straight after ec_romance_kaelin_gate, if romance.kaelin and romance.kaelin.night | Kaelin Windreed |
| `rm_lirael_night.json` | Romance track | Act 4, at rest with Lirael Mossvein, with romance.lirael and without romance.lirael.night; cut to black on the 'fade' node and hold black for 2 s before 'morning' | Lirael Mossvein |
| `rm_lirael_after.json` | Romance track | The first camp morning after romance.lirael.night is set, if Saiya is in the party | Saiya |
| `rm_lirael_moon.json` | sc_5_00 (the island castle) | Night at the island castle before the ring tower climb, straight after ec_romance_lirael_gate, if romance.lirael and romance.lirael.night | Lirael Mossvein |
| `rm_wade_night.json` | Romance track | Act 4, at rest with Wade Merrick, with romance.wade and without romance.wade.night; cut to black on the 'fade' node and hold black for 2 s before 'morning' | Wade Merrick (gesture card) |
| `rm_wade_after.json` | Romance track | The first camp morning after romance.wade.night is set, if Saiya is in the party | Saiya |
| `rm_wade_moon.json` | sc_5_00 (the island castle) | Night at the island castle before the ring tower climb, straight after ec_romance_wade_gate, if romance.wade and romance.wade.night | Wade Merrick (gesture card) |
