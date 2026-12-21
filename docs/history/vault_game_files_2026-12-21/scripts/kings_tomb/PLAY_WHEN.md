# The First King's tomb (Dawnlight), room by room: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ft_floor.json` | Dawnlight | At the temple floor with labyrinth.dawnlight.known, first time | Narration |
| `ft_door.json` | Dawnlight | At the tomb door, first time | Narration |
| `ft_door_saiya.json` | Dawnlight | At the tomb door with Saiya in the party | Saiya |
| `ft_r1.json` | Dawnlight | Entering dawn_r1 | Narration |
| `ft_r1_push.json` | Dawnlight | The first push-back in dawn_r1 | Narration |
| `ft_r1_glyph.json` | Dawnlight | The first time the light crosses the glyph wall in dawn_r1 | Narration |
| `ft_r2.json` | Dawnlight | Entering dawn_r2 | Narration |
| `ft_r2_fidget.json` | Dawnlight | The first restart in dawn_r2 | Narration |
| `ft_r2_open.json` | Dawnlight | One full cycle stood still in dawn_r2; sets dawn_waited | Narration |
| `ft_r2_lirael.json` | Dawnlight | Entering dawn_r2 with Lirael in the party | Lirael |
| `ft_r3.json` | Dawnlight | Entering dawn_r3, first time; grants power.dawnlight | Narration |
| `ft_r3_full.json` | Dawnlight | In dawn_r3 with dawn.full | Narration |
| `ft_r3_glyph.json` | Dawnlight | The first Dawnlight cast near the glyph wall | Narration |
| `ft_r4.json` | Dawnlight | Entering dawn_r4 | Narration |
| `ft_r4_pool.json` | Dawnlight | The first Dawnlight pool in dawn_r4 | Narration |
| `ft_r4_cut.json` | Dawnlight | The first Dawn cut in dawn_r4 | Narration |
| `ft_r4_flare.json` | Dawnlight | The first full-charge Mend in the tomb | Narration |
| `ft_r5.json` | Dawnlight | Entering dawn_r5 | Narration |
| `ft_r5_pyre.json` | Dawnlight | Entering the pyre door in dawn_r5 | Narration |
| `ft_r5_hoarfrost.json` | Dawnlight | Entering the hoarfrost door in dawn_r5 | Narration |
| `ft_r5_volt.json` | Dawnlight | Entering the volt door in dawn_r5 | Narration |
| `ft_r5_aqua.json` | Dawnlight | Entering the aqua door in dawn_r5 | Narration |
| `ft_r5_thrum.json` | Dawnlight | Entering the thrum door in dawn_r5 | Narration |
| `ft_r5_draw.json` | Dawnlight | Entering the draw door in dawn_r5 | Narration |
| `ft_r5_done.json` | Dawnlight | Finishing every held power's room in dawn_r5 | Narration |
| `ft_r6.json` | Dawnlight | Entering dawn_r6 | Narration |
| `ft_r6_rush.json` | Dawnlight | The first time the player crosses into the arena before the light moves | Narration |
| `ft_r6_wade.json` | Dawnlight | Entering dawn_r6 with Wade at the player's side (companion.wade.loyal). Wade never speaks until ep_wade_home | Narration |
| `ft_shadow_look.json` | Dawnlight | After bf_kings_shadow_intro, before the first strike | Narration |
| `ft_shadow_kit.json` | Dawnlight | The first time the Shadow uses one of the player's most-used arts | Narration |
| `ft_shadow_dark.json` | Dawnlight | The first ward break the player lands outside the light | Narration |
| `ft_shadow_light.json` | Dawnlight | The first ward break landed inside the light | Narration |
| `ft_shadow_wait.json` | Dawnlight | The first time the player holds back in the dark for the light to come | The King's Shadow |
| `ft_shadow_blade.json` | Dawnlight | The final phase begins | Narration |
| `ft_shadow_parry.json` | Dawnlight | The first clean parry in the final phase | Narration |
| `ft_shadow_saiya.json` | Dawnlight | The King's Shadow fight with Saiya in the party, after the first copied art | Saiya |
| `ft_shroud.json` | Dawnlight | On labyrinth.dawnlight.keeper, after lab_dawn_end, before lp_shroud | Narration |
| `ft_exit.json` | Dawnlight | Leaving the tomb after labyrinth.dawnlight.keeper | Narration |
| `ft_saiya_after.json` | Dawnlight | Leaving the tomb with Saiya in the party after labyrinth.dawnlight.keeper | Saiya |
