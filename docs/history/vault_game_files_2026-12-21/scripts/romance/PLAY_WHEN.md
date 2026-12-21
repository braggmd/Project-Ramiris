# Romance talks: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rm_saiya_commit.json` | Camp talks | At rest with Saiya, after Saiya's is the slowest (canon): companion.saiya.oath, camp talk 4 heard, and the Act 4 rite started, with romance.saiya.spark (companions/rm_saiya_spark), and not romance.saiya.closed | Saiya |
| `rm_kaelin_commit.json` | Camp talks | At rest with Kaelin Windreed, after companion.kaelin.oath and camp talk 4 heard, with romance.kaelin.spark (companions/rm_kaelin_spark), and not romance.kaelin.closed | Kaelin Windreed |
| `rm_lirael_commit.json` | Camp talks | At rest with Lirael Mossvein, after companion.lirael.oath and camp talk 4 heard, with romance.lirael.spark (companions/rm_lirael_spark), and not romance.lirael.closed | Lirael Mossvein |
| `rm_rhen_commit.json` | Camp talks | At rest with Rhen Windmane, after companion.rhen.oath and camp talk 4 heard, with romance.rhen.spark (companions/rm_rhen_spark), and not romance.rhen.closed | Rhen Windmane |
| `rm_wade_commit.json` | Camp talks | At rest with Wade Merrick, after companion.wade (his side quest done) and his oath, with romance.wade.spark (companions/rm_wade_spark), and not romance.wade.closed | Wade Merrick |
