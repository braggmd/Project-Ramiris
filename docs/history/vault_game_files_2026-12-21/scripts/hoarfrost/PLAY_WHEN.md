# The Ice Dungeon (Hoarfrost), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `hf_hermit.json` | sc_1_10 | Crossing the hermit's bridge with labyrinth.hoarfrost.known, once | Hermit |
| `hf_door.json` | sc_1_10 | At the Ice Dungeon door, first time | Narration |
| `hf_doorway.json` | sc_1_10 | Entering hoar_guide, first time; grants power.hoarfrost, then a1_frost_guide plays | Narration |
| `hf_r1.json` | sc_1_10 | Entering hoar_r1 | Narration |
| `hf_r1_fall.json` | sc_1_10 | The first fall in hoar_r1 | Narration |
| `hf_r2.json` | sc_1_10 | Entering hoar_r2 | Narration |
| `hf_r2_fall.json` | sc_1_10 | The first fall in hoar_r2 | Narration |
| `hf_r3.json` | sc_1_10 | Entering hoar_r3 | Narration |
| `hf_r3_ward.json` | sc_1_10 | The first Hoarfrost hit on the adept's ward | Narration |
| `hf_r3_gate.json` | sc_1_10 | First frost cast on the r3 grille (optional shortcut to the ledge) | Narration |
| `hf_r3_both.json` | sc_1_10 | The first time a bridge melts in the trench | Narration |
| `hf_r4.json` | sc_1_10 | At the fork in hoar_r4, after lab_hoar_echo | Narration |
| `hf_r4_back.json` | sc_1_10 | Picking the lantern back up from the hook | Narration |
| `hf_r5.json` | sc_1_10 | Entering hoar_r5 | Narration |
| `hf_r5_shove.json` | sc_1_10 | The first statue shove | Narration |
| `hf_r6.json` | sc_1_10 | Entering hoar_r6 | Narration |
| `hf_r6_onehand.json` | sc_1_10 | Entering hoar_r6 with hoar_lantern_carried | Narration |
| `hf_keeper_lantern.json` | sc_1_10 | The Rime Bride's first copied move while hoar_lantern_carried | Narration |
| `hf_keeper_setdown.json` | sc_1_10 | Setting the lantern down during the Rime Bride fight | Narration |
| `hf_exit.json` | sc_1_10 | Leaving through the exit arch after labyrinth.hoarfrost.keeper | Narration |
| `hf_edda.json` | sc_1_10 | At the exit arch after a1_frost_bottom, if hoar_lantern_delivered | Edda Lorn |
| `hf_cutters_back.json` | sc_1_10 | Returning to the cutting pond after labyrinth.hoarfrost.cleared | Tally-man Orsk |
