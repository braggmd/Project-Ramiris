# Combat onboarding: Sergeant Holm's Stone Day yard, when each lesson plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ob_yard_intro.json` | sc_1_06 | Passing the Guard yard gate on the temple road after act1.temple.called | Sergeant Holm |
| `ob_yard_string.json` | sc_1_06 | First swing in the yard with ob.yard.on | Sergeant Holm |
| `ob_yard_parry.json` | sc_1_06 | After the first full string, with ob.yard.on | Sergeant Holm |
| `ob_yard_break.json` | sc_1_06 | After the first parry in the yard | Sergeant Holm |
| `ob_yard_finish.json` | sc_1_06 | The first time the sparring knight is broken | Sergeant Holm |
| `ob_yard_wall.json` | sc_1_06 | After the finisher lesson | Sergeant Holm |
| `ob_yard_after.json` | sc_1_06 | Passing the yard after a1_awaken | Sergeant Holm |
