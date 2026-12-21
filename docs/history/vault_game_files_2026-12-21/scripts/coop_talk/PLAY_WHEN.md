# Co-op talk: Holm's yard for two, when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ob_yard2_intro.json` | sc_1_06 | Either seat passes the Guard yard gate after act1.temple.called, two players in | Sergeant Holm |
| `ob_yard2_string.json` | sc_1_06 | First swing in the yard with ob.yard.on, two players in | Sergeant Holm |
| `ob_yard2_parry.json` | sc_1_06 | After the first full string, two players in | Sergeant Holm |
| `ob_yard2_break.json` | sc_1_06 | After the first parry in the yard, two players in | Sergeant Holm |
| `ob_yard2_finish.json` | sc_1_06 | The first time the sparring knight is broken, two players in | Sergeant Holm |
| `ob_yard2_wall.json` | sc_1_06 | After the finisher lesson, two players in | Sergeant Holm |
| `ob_yard2_after.json` | sc_1_06 | Passing the yard after a1_awaken, two players in | Sergeant Holm |
