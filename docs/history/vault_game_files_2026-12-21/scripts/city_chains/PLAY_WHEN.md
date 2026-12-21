# City side-quest chains: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ch_lender_1.json` | Lumen Ring chain: The Patient Lender | Acts 2 to 3, after sq_lumen_arcade | Arcade stall-keeper |
| `ch_lender_2.json` | Lumen Ring chain: The Patient Lender | Sneaking into the back room behind the cloth stall | Narration |
| `ch_lender_3.json` | Lumen Ring chain: The Patient Lender | Talking to Osric at the arcade after step 2 | Osric Penhallow |
| `ch_lender_4.json` | Lumen Ring chain: The Patient Lender | Returning to the arcade at dusk after step 3 | Narration |
| `ch_stacks_1.json` | Inkward chain: The Closed Stacks | Inkward library, Act 2 onward (after ambient amb_inkward_dawn_1) | Librarian |
| `ch_stacks_2.json` | Inkward chain: The Closed Stacks | The closed stacks, at night | Tessaly Moor |
| `ch_stacks_3.json` | Inkward chain: The Closed Stacks | The Inkward foot, first bell, every third night | Copyist |
| `ch_stacks_4.json` | Inkward chain: The Closed Stacks | Back at the library after step 3 | Librarian |
| `ch_king_1.json` | Old Castle chain: The King Nobody Sees | Old Castle town, Act 2 onward | Wenna |
| `ch_king_2.json` | Old Castle chain: The King Nobody Sees | At the Old Castle gate with the petition | Gate knight |
| `ch_king_3.json` | Old Castle chain: The King Nobody Sees | The Old Castle archive (needs veiled_flame.invited) | Brother Wren |
| `ch_king_4.json` | Old Castle chain: The King Nobody Sees | Back in the Old Castle town after step 2 or 3 | Wenna |
