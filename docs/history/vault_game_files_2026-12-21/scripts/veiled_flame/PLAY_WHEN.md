# The Veiled Flame's Test: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `vf_back_door.json` | Act 3, the Old Castle back door | Entering by the back door (needs veiled_flame.invited) | Dame Ysra Vale |
| `vf_orren_walk.json` | Act 3, Warrenrow | Reaching the street above the Almoner's hall (needs veiled_flame.test_on) | Orren Mask |
| `vf_tithe_book.json` | Act 3, under the Almoner's hall | Reaching the ovens | Narration |
| `vf_test_passed.json` | Act 3, the Old Castle | Bringing the Tithe Book back; sets veiled_flame.test_passed | Dame Ysra Vale |
