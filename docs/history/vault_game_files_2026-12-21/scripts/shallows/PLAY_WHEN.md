# The Azure Shallows (Aqua), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `as_keeper_marro.json` | Aqua | Reaching the tide pool with labyrinth.aqua.known, once | Tide-keeper Marro |
| `as_door.json` | Aqua | At the tide pool gate, first time | Narration |
| `as_door_saiya.json` | Aqua | At the tide pool gate with Saiya in the party | Saiya |
| `as_r1.json` | Aqua | Entering aqua_r1, first time; grants power.aqua | Narration |
| `as_r1_open.json` | Aqua | The crab leaves aqua_r1 | Wall plaque |
| `as_r2.json` | Aqua | Entering aqua_r2 | Narration |
| `as_r2_raise.json` | Aqua | The first hall swap in aqua_r2 | Narration |
| `as_r2_adept.json` | Aqua | Reaching the adept's ledge in aqua_r2 | Cult adept |
| `as_r2_ward.json` | Aqua | The first Aqua hit on the adept's Pyre ward | Narration |
| `as_r3.json` | Aqua | Entering aqua_r3 | Narration |
| `as_r3_strike.json` | Aqua | The first time the player strikes the door in aqua_r3 | Narration |
| `as_r3_healed.json` | Aqua | Healing the door in aqua_r3 | Narration |
| `as_r4.json` | Aqua | Entering aqua_r4 | Narration |
| `as_r4_clean.json` | Aqua | The first cleansed stretch in aqua_r4 | Narration |
| `as_r4_binder.json` | Aqua | The first Binder in aqua_r4 | Narration |
| `as_r4_saiya.json` | Aqua | Entering aqua_r4 with Saiya in the party | Saiya |
| `as_r5.json` | Aqua | Entering aqua_r5 with aqua_wounded_count above zero | Narration |
| `as_r5_empty.json` | Aqua | Entering aqua_r5 with aqua_wounded_count at zero | Narration |
| `as_r5_door.json` | Aqua | At the r5 door with aqua_wounded_count above zero | Narration |
| `as_r5_healed.json` | Aqua | The first hybrid healed in aqua_r5 | Narration |
| `as_r5_finished.json` | Aqua | The first hybrid finished in aqua_r5 | Narration |
| `as_r5_shock.json` | Aqua | The first Volt cast into the r5 shallows, if power.volt | Narration |
| `as_r6.json` | Aqua | Entering aqua_r6 | Narration |
| `as_r6_swept.json` | Aqua | The first time a wave sweeps the player back | Narration |
| `as_r6_frozen.json` | Aqua | The first time Hoarfrost freezes a wave in aqua_r6 | Narration |
| `as_mercy_look.json` | Aqua | After lab_aqua_keeper, before the first attack | Narration |
| `as_mercy_basin.json` | Aqua | The first basin cleaned during the fight | Narration |
| `as_mercy_thrash.json` | Aqua | The first time the player is hit while cleaning a basin | Narration |
| `as_mercy_half.json` | Aqua | Three basins cleaned | Narration |
| `as_mercy_clean.json` | Aqua | All five basins cleaned; sets aqua_mercy_cleansed, then bs_keeper_drowned_mercy_defeat | Narration |
| `as_mercy_fought.json` | Aqua | Defeating the Drowned Mercy in the fight, without aqua_mercy_cleansed | Narration |
| `as_mercy_saiya.json` | Aqua | The Drowned Mercy fight with Saiya in the party, after the first thrash | Saiya |
| `as_exit.json` | Aqua | Leaving the lagoon after labyrinth.aqua.keeper | Narration |
| `as_marro.json` | Aqua | Back at the tide pool after labyrinth.aqua.cleared | Tide-keeper Marro |
| `as_saiya_after.json` | Aqua | Leaving the tide pool with Saiya in the party after labyrinth.aqua.cleared | Saiya |
