# Rabbit Folk side quests in the Verge: when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `qd_rf_sq_stores_open.json` | talk q_rf_sq_stores | At the Warren storehouse once the rabbit way is open | Hobb |
| `qd_rf_sq_stores_turn.json` | talk q_rf_sq_stores | With meat in the pack, after the open talk | Hobb |
| `qd_rf_sq_snares_open.json` | talk q_rf_sq_snares | At the frozen falls once the rabbit way is open | Warrenkin mother |
| `qd_enc_rf_sq_snares_in.json` | talk q_rf_sq_snares | As enc_rf_sq_snares starts | Narration |
| `qd_enc_rf_sq_snares_after.json` | talk q_rf_sq_snares | Once enc_rf_sq_snares is won or spared | Narration |
| `qd_rf_sq_snares_turn.json` | talk q_rf_sq_snares | With the boy, after the fight | Warrenkin mother |
| `qd_rf_sq_forgets_open.json` | talk q_rf_sq_forgets | At Tamsin's burrow once the rabbit way is open | Wren |
| `qd_rf_sq_forgets_tale.json` | talk q_rf_sq_forgets | In Tamsin's burrow, after the open talk | Tamsin |
| `qd_rf_sq_forgets_turn.json` | talk q_rf_sq_forgets | After the tale | Wren |
| `qd_rf_sq_left_open.json` | talk q_rf_sq_left | At the Warren gate once the rabbit way is open | Warren gatekeeper |
| `qd_enc_rf_sq_left_in.json` | talk q_rf_sq_left | As enc_rf_sq_left starts | Narration |
| `qd_enc_rf_sq_left_after.json` | talk q_rf_sq_left | Once enc_rf_sq_left is won or spared | Narration |
| `qd_rf_sq_left_gate.json` | talk q_rf_sq_left | At the gate after the mill fight | Warren gatekeeper |
| `qd_rf_sq_hungry_open.json` | talk q_rf_sq_hungry | On the Herds' Highway once the rabbit way is open | Drover |
| `qd_enc_rf_sq_hungry_in.json` | talk q_rf_sq_hungry | As enc_rf_sq_hungry starts | Narration |
| `qd_enc_rf_sq_hungry_after.json` | talk q_rf_sq_hungry | Once enc_rf_sq_hungry is won or spared | Narration |
| `qd_rf_sq_hungry_turn.json` | talk q_rf_sq_hungry | Back with the drover after the gully fight | Drover |
