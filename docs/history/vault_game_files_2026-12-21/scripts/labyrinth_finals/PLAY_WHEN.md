# Labyrinth finals (all seven): when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `lf_hoarfrost_edda_1.json` | Hoarfrost | Room 2, with hoar_lantern_carried | Edda Lorn (voice) |
| `lf_hoarfrost_edda_2.json` | Hoarfrost | The fork, room 4, with hoar_lantern_carried | Edda Lorn (voice) |
| `lf_hoarfrost_edda_3.json` | Hoarfrost | Room 6, before the Keeper, with hoar_lantern_carried | Edda Lorn (voice) |
| `lf_hoarfrost_hints.json` | Hoarfrost | One line per room as the player enters rooms 3, 5 and 6 | Echo |
| `lf_hoarfrost_keeper_arrive.json` | Hoarfrost | On entering the Keeper's hall, before bs_keeper_rime_bride_pre_* | Narration |
| `lf_hoarfrost_keeper_after.json` | Hoarfrost | After the Rime Bride falls, before a1_frost_bottom; Edda's line only with hoar_lantern_carried | Narration, then Edda Lorn (voice) |
| `lf_hoarfrost_edda_trial.json` | Hoarfrost, King's Trial | At the Bridal Hall bridge, with hoar_lantern_delivered and no companion chosen | Edda Lorn |
| `lf_hoarfrost_own_step.json` | Hoarfrost, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_volt_hints.json` | Volt | One line per room as the player enters rooms 2, 4 and 6 | Echo |
| `lf_volt_keeper_arrive.json` | Volt | On entering the Keeper's field, before bs_keeper_linesman_pre_* | Narration, then the rider's echo |
| `lf_volt_keeper_after.json` | Volt | After the Linesman falls | Narration, then the rider's echo |
| `lf_volt_own_step.json` | Volt, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_aqua_hints.json` | Aqua | One line per room as the player enters rooms 2, 4 and 6 | Echo |
| `lf_aqua_keeper_arrive.json` | Aqua | On entering the Keeper's pool, before bs_keeper_drowned_mercy_pre_* | Narration |
| `lf_aqua_keeper_after.json` | Aqua | After the Drowned Mercy falls | Narration |
| `lf_aqua_own_step.json` | Aqua, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_thrum_hints.json` | Thrum | One line per room as the player enters rooms 2, 4 and 6 | Echo |
| `lf_thrum_keeper_arrive.json` | Thrum | On entering the Keeper's clearing, before bs_keeper_bellwright_pre_* | Narration |
| `lf_thrum_keeper_after.json` | Thrum | After the Bellwright falls | Narration |
| `lf_thrum_own_step.json` | Thrum, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_pyre_first_hand.json` | Pyre | Room 1, on entry | Narration |
| `lf_pyre_hints.json` | Pyre | One line per room as the player enters rooms 2, 4 and 6 | Echo |
| `lf_pyre_keeper_arrive.json` | Pyre | On entering the Keeper's cellar, before bs_keeper_cinder_warden_pre_* | Narration |
| `lf_pyre_keeper_after.json` | Pyre | After the Cinder Warden falls | Narration, then the First King (voice) |
| `lf_pyre_own_step.json` | Pyre, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_draw_hesper.json` | Draw | At the burrow mouth (needs rf.state=open) | Hesper |
| `lf_draw_hints.json` | Draw | One line per room as the player enters rooms 2, 4 and 6 | Echo |
| `lf_draw_listener_arrive.json` | Draw | On reaching the bottom of the Deep Warren | Narration |
| `lf_draw_own_step.json` | Draw, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
| `lf_dawn_hints.json` | Dawnlight | As the player reaches the first dune, the colonnade and the tomb door | Echo |
| `lf_dawn_keeper_arrive.json` | Dawnlight | On entering the Keeper's hall, before lab_dawn_keeper | Narration, then the King's Shadow |
| `lf_dawn_keeper_after.json` | Dawnlight | After the King's Shadow falls, before lab_dawn_end | Narration, then the First King (voice) |
| `lf_dawnlight_own_step.json` | Dawnlight, King's Trial, the second door | Entering the player's own step under the King's Trial | none (narration card) |
