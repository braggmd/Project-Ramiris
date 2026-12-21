# Act 5, the moon climb and Cassius: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a4c_rooftop.json` | sc_4_07a | On the Spine roof after the Overtime race, either result | Cassius Thorne |
| `a4c_seal_break.json` | sc_4_08 | At the end of Choke 4; line b plays only if any priest was spared | Cassius Thorne |
| `a5m_island.json` | sc_5_00 | At the island castle's ring tower after the Seal Break; Brother Wren speaks instead if Ysra is dead, Hesk if both are | Dame Ysra Vale (or Brother Wren, or Hesk) |
| `a5m_climb.json` | sc_5_00 | Halfway up the ring tower, with the companions present (each line plays only if that companion is with the player) | Narration, then companions |
| `a5m_gate.json` | sc_5_01 | At the top of the ring tower | none (narration card) |
| `a5m_summit_hall.json` | sc_5_03a | Entering memory room 1 after Cassius falls | Narration, the councillor, young Cassius |
| `a5m_summit_offering.json` | sc_5_03b | Entering memory room 2 | Young Cassius, narration |
| `a5m_cassius_last.json` | sc_5_02a | When Cassius's health breaks at the prison door | Cassius Thorne |
