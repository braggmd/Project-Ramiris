# Side quest dialogue, batch 1 (district quests): when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `qd_sq_lumen_hours_work.json` | side quest sq_lumen_hours | After sq_lumen_hours, once sq.lumen_hours.on is set; plays at the pillar steps | Pillar keeper |
| `qd_sq_lumen_hours_turn.json` | side quest sq_lumen_hours | After qd_sq_lumen_hours_work, at dusk | Pillar keeper |
| `qd_sq_lumen_arcade_work.json` | side quest sq_lumen_arcade | Once sq.lumen_arcade.on is set, at the lender's office over the arcade | The lender |
| `qd_sq_lumen_arcade_turn.json` | side quest sq_lumen_arcade | After the work beat, once the lender's men are beaten (enc_sq_sq_lumen_arcade) | Arcade stall-keeper |
| `qd_sq_lumen_halo_work.json` | side quest sq_lumen_halo | Once sq.lumen_halo.on is set, on top of the halo viaduct | Lamplighter |
| `qd_sq_lumen_halo_turn.json` | side quest sq_lumen_halo | Act 3, once the Skirlers on the round are beaten | Lamplighter |
| `qd_sq_lumen_halo_act4.json` | side quest sq_lumen_halo | Act 4, at the foot of the viaduct, once sq_lumen_halo is finished | Lamplighter |
| `qd_sq_spine_kit_work.json` | side quest sq_spine_kit | Once sq.spine_kit.on is set, on the Spine stair | Narration |
| `qd_sq_spine_kit_turn.json` | side quest sq_spine_kit | After the helmet is found | Guard recruit |
| `qd_sq_spine_bell_work.json` | side quest sq_spine_bell | Once sq.spine_bell.on is set, in the bell loft at noon | Bell-keeper |
| `qd_sq_spine_bell_turn.json` | side quest sq_spine_bell | After the messengers on the back stair are beaten | Bell-keeper |
| `qd_sq_spine_names_work.json` | side quest sq_spine_names | After sq_spine_names, any later visit to the names wall | Guard widow |
| `qd_sq_spine_names_turn.json` | side quest sq_spine_names | After the work beat, the next time the player passes the names wall | Guard widow |
| `qd_sq_crown_son_work.json` | side quest sq_crown_son | Once sq.crown_son.on is set, at the Veyra gate | Veyra gate porter |
| `qd_sq_crown_son_turn.json` | side quest sq_crown_son | After the letter reaches the Veyra gate | House son |
| `qd_sq_crown_credit_work.json` | side quest sq_crown_credit | Once sq.crown_credit.on is set, in the House counting rooms | Narration |
| `qd_sq_crown_credit_turn.json` | side quest sq_crown_credit | After the House's hired men are beaten (enc_sq_sq_crown_credit) | House steward |
| `qd_sq_crown_garden_work.json` | side quest sq_crown_garden | Once sq.crown_garden.on is set, in the Terrace garden | Narration |
| `qd_sq_crown_garden_turn.json` | side quest sq_crown_garden | After the game of tag | Gardener |
| `qd_sq_crown_garden_act4.json` | side quest sq_crown_garden | Act 4, at the garden gate | Gardener |
| `qd_sq_ink_pages_work.json` | side quest sq_ink_pages | Once sq.ink_pages.on is set, in the archive stacks at night | Student |
| `qd_sq_ink_pages_turn.json` | side quest sq_ink_pages | After the cutter is found | Scholar |
| `qd_sq_ink_copyist_work.json` | side quest sq_ink_copyist | Once sq.ink_copyist.on is set, at the copyist's desk across two visits | Old copyist |
| `qd_sq_ink_copyist_turn.json` | side quest sq_ink_copyist | After the third fragment | Old copyist |
| `qd_sq_ink_reading_work.json` | side quest sq_ink_reading | Once sq.ink_reading.on is set, at noon by the reading room (Act 3 if the cutter was not found) | Narration |
| `qd_sq_ink_reading_turn.json` | side quest sq_ink_reading | After the torches are beaten off | Reading teacher |
| `qd_sq_ink_reading_act4.json` | side quest sq_ink_reading | Act 4, at the reading room, once sq_ink_reading is finished | Reading teacher |
| `qd_sq_warren_shelter_work.json` | side quest sq_warren_shelter | Once sq.warren_shelter.known is set, inside the shelter | Shelter child |
| `qd_sq_warren_shelter_turn.json` | side quest sq_warren_shelter | After the game of caps | Shelter child |
| `qd_sq_warren_walls_work.json` | side quest sq_warren_walls | Once sq.warren_walls.on is set, in the three houses | Narration |
| `qd_sq_warren_walls_turn.json` | side quest sq_warren_walls | After the three houses | Warrenrow neighbour |
| `qd_sq_warren_bread_work.json` | side quest sq_warren_bread | Once sq.warren_bread.on is set, in the relief hall | Relief hall cook |
| `qd_sq_warren_bread_turn.json` | side quest sq_warren_bread | After the work beat (and after the relief hall fight, if it happened) | Relief hall cook |
| `qd_sq_warren_bread_act4.json` | side quest sq_warren_bread | Act 4, at the relief hall, once sq_warren_bread is finished | Relief hall cook |
| `qd_sq_dust_stair_work.json` | side quest sq_dust_stair | Once sq.dust_stair.known is set, behind the stall | Narration |
| `qd_sq_dust_stair_turn.json` | side quest sq_dust_stair | After the stair | Narration |
| `qd_sq_dust_fence_work.json` | side quest sq_dust_fence | Once sq.dust_fence.on is set, in the far cells | Narration |
| `qd_sq_dust_fence_turn.json` | side quest sq_dust_fence | After the pens are cleared | Syndicate crew boss |
| `qd_sq_dust_lamps_work.json` | side quest sq_dust_lamps | Once sq.dust_lamps.on is set, in the stall lanes at dusk | Tapper |
| `qd_sq_dust_lamps_turn.json` | side quest sq_dust_lamps | After the lamp-cutters | Tapper |
| `qd_sq_dust_lamps_act4.json` | side quest sq_dust_lamps | Act 4, in Dustveil, once sq_dust_lamps is finished and sq.dust_lamps.lit is set | Tapper |
| `qd_sq_vein_whistle_work.json` | side quest sq_vein_whistle | Once sq.vein_whistle.on is set, under the cranes | Crane foreman |
| `qd_sq_vein_whistle_turn.json` | side quest sq_vein_whistle | After the lesson | Narration |
| `qd_sq_vein_shift_work.json` | side quest sq_vein_shift | Once sq.vein_shift.on is set, from the relief hall to the convoy yard | Narration |
| `qd_sq_vein_shift_turn.json` | side quest sq_vein_shift | After the convoy | Shift foreman |
| `qd_sq_vein_gate_work.json` | side quest sq_vein_gate | Once sq.vein_gate.on is set, at the raid-gate on the night of the Act 2 assault | Gatekeeper |
| `qd_sq_vein_gate_turn.json` | side quest sq_vein_gate | After the raid-gate is held | Gatekeeper |
| `qd_sq_vein_gate_act4.json` | side quest sq_vein_gate | Act 4, at the raid-gate, once sq_vein_gate is finished | Gatekeeper |
