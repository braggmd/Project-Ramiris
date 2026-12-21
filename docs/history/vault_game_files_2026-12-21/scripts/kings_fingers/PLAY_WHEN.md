# The King's ten fingers: where and when each talk plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `kf_rook_dais.json` | Prologue, the Dais (sc_p_02) | Walking near the Dais steps before the speech | Tamsin Horne |
| `kf_arden_dais.json` | Prologue, the Dais (sc_p_02) | Talking to the young runner at the foot of the Dais | Pip Arden |
| `kf_fane_dais.json` | Prologue, the crowd by the Dais (sc_p_02) | Pushing towards the rope line before the speech | Nell Fane |
| `kf_fane_knife.json` | Prologue escape (sc_p_05) | Passing the Dais stone after the Cult's attack | Narration |
| `kf_names_stair.json` | Act 1, the names stair | Reaching the top of the names stair for the first time | Garran Holt |
| `kf_holt_yard.json` | Act 1 onward, the Spine yard | Talking to the drillmaster in the yard | Garran Holt |
| `kf_sterling_meet.json` | Act 2, the Citadel Spine | After three Guard work orders are done | Aldric Sterling |
| `kf_brand_wall.json` | Act 2, the Beast assault, east wall | Reaching the east wall before the breach timer ends | Sela Brand |
| `kf_brand_late.json` | Act 2, the Beast assault, east wall | Reaching the east wall after the breach timer ends; sets king_finger.brand.dead | Guard |
| `kf_mask_meet.json` | Act 3, the Old Castle | After the Flame's Test | Orren Mask |
| `kf_wren_archive.json` | Act 3, the Old Castle archive | After the Flame's Test | Brother Wren |
| `kf_vale_after_test.json` | Act 3, the Old Castle | After the Flame's Test | Dame Ysra Vale |
| `kf_hesk_jail.json` | Act 3 or 4, the jail island | While the player is jailed | Hesk |
| `kf_mask_eye.json` | Act 4, after the Reader's ledger or the Shepherd's kill board | Reading the eye page (needs king_finger.mask alive and the ledger or kill board taken) | Narration |
| `kf_mask_feed.json` | Act 4, the Old Castle | The morning after the false move (needs king_finger.mask.ring_used) | Orren Mask |
| `kf_mask_gate.json` | Act 4, the moon gate | Before the gate opens (needs king_finger.mask.told) | Orren Mask |
| `kf_mask_death.json` | Act 4, the Seal Break | After the Seal Break if the eye was neither told nor used; sets king_finger.mask.dead | Dame Ysra Vale |
| `kf_sterling_stair.json` | Act 4, the Citadel stair | Passing the stair if the Spine survived the District Price | Aldric Sterling |
| `kf_sterling_fall.json` | Act 4, the Citadel stair | Passing the stair if the Spine fell in the District Price; sets king_finger.sterling.dead | Aldric Sterling |
| `kf_brand_overtime.json` | Act 4, the Overtime run | Start of the race (needs Sela alive) | Sela Brand, then Rhen Windmane |
| `kf_hesk_open.json` | Act 4, the jail island | Talking to Hesk while the districts burn | Hesk |
| `kf_wren_seal_break.json` | Act 4, the Seal Break | At the Seal Break if any priest lives; sets king_finger.wren.dead | Brother Wren |
| `kf_vale_iron_seal.json` | Epilogue, Iron Seal | Iron Seal ending | Dame Ysra Vale |
| `kf_vale_good.json` | Epilogue, the King's vault | Any good ending with Ysra alive | Dame Ysra Vale |
| `kf_wren_inkward.json` | Epilogue, Inkward | Any ending where no priest lives | Brother Wren |
| `kf_holt_retire.json` | Epilogue, the Spine yard | Any ending except Damnation | Garran Holt |
| `kf_sterling_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.sterling (evil route only) | Aldric Sterling |
| `kf_brand_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.brand (evil route only) | Sela Brand |
| `kf_holt_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.holt (evil route only) | Garran Holt |
| `kf_vale_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.vale (evil route only) | Dame Ysra Vale |
| `kf_mask_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.mask (evil route only) | Orren Mask |
| `kf_wren_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.wren (evil route only) | Brother Wren |
| `kf_hesk_evil_pre.json` | Evil route, a finger fight | Before fighting king_finger.hesk (evil route only) | Hesk |
