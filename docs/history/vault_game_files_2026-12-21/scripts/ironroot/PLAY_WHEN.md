# Ironroot Cathedral (Thrum), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ic_woodward.json` | Thrum | Reaching the split tree with labyrinth.thrum.known, once | Woodward Hesk |
| `ic_door.json` | Thrum | At the split tree gate, first time | Narration |
| `ic_door_lirael.json` | Thrum | At the split tree gate with Lirael in the party | Lirael |
| `ic_r1.json` | Thrum | Entering thrum_r1, first time; grants power.thrum | Narration |
| `ic_r1_wrong.json` | Thrum | The first off-key answer in thrum_r1 | Narration |
| `ic_r2.json` | Thrum | Entering thrum_r2 | Narration |
| `ic_r2_pulse.json` | Thrum | The first Thrum pulse in thrum_r2 | Narration |
| `ic_r2_kaelin.json` | Thrum | Entering thrum_r2 with Kaelin in the party | Kaelin |
| `ic_r3.json` | Thrum | Entering thrum_r3 | Narration |
| `ic_r3_lirael.json` | Thrum | At the thrum_r3 door with Lirael in the party | Lirael |
| `ic_r4.json` | Thrum | Entering thrum_r4 | Narration |
| `ic_r4_ring.json` | Thrum | The first charged ring on the patched wall in thrum_r4 | Narration |
| `ic_r4_burn.json` | Thrum | Burning the root wall in thrum_r4, if power.pyre | Narration |
| `ic_r4_ward.json` | Thrum | The first Thrum hit on the adept's Hoarfrost ward | Narration |
| `ic_r4_glass.json` | Thrum | The first ring near the adept's glass lanterns | Narration |
| `ic_r5.json` | Thrum | Entering thrum_r5 | Narration |
| `ic_r5_saiya.json` | Thrum | At the thrum_r5 door with Saiya in the party | Saiya |
| `ic_r6.json` | Thrum | Entering thrum_r6 | Narration |
| `ic_r6_back.json` | Thrum | Reaching the Keeper's door with any of thrum_gift_item, thrum_gift_charge or thrum_gift_health | Narration |
| `ic_r6_none.json` | Thrum | Reaching the Keeper's door with no gift given | Narration |
| `ic_bell_look.json` | Thrum | After lab_thrum_keeper, before the first toll | Narration |
| `ic_bell_next.json` | Thrum | The first time a bell leans back before a toll | Narration |
| `ic_bell_beat.json` | Thrum | The first on-beat strike | Narration |
| `ic_bell_miss.json` | Thrum | The first off-beat strike that gets the player hit | Narration |
| `ic_bell_kaelin.json` | Thrum | The Bellwright fight with Kaelin in the party, from the first toll | Kaelin |
| `ic_bell_silence.json` | Thrum | The first silence move | Narration |
| `ic_bell_three.json` | Thrum | Three patterns answered in a row | Narration |
| `ic_bell_lirael.json` | Thrum | The Bellwright fight with Lirael in the party, at the last quarter | Lirael |
| `ic_weld.json` | Thrum | On labyrinth.thrum.keeper, before tp_weld | Narration |
| `ic_exit.json` | Thrum | Leaving after labyrinth.thrum.keeper | Narration |
| `ic_hesk.json` | Thrum | Back at the split tree after labyrinth.thrum.cleared | Woodward Hesk |
| `ic_lirael_after.json` | Thrum | Leaving the split tree with Lirael in the party after labyrinth.thrum.cleared | Lirael |
