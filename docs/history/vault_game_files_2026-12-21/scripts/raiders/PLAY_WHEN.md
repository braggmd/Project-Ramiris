# The raider cycle: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rd_settle_thriving.json` | Endless Reach settlements | Passing a settlement in the thriving state | Farmer |
| `rd_settle_raided.json` | Endless Reach settlements | Arriving during a raid | Farmer |
| `rd_settle_burned.json` | Endless Reach settlements | Visiting a settlement in the burned state | Survivor |
| `rd_settle_rebuilding.json` | Endless Reach settlements | Passing a settlement in the rebuilding state | Carpenter |
| `rd_settle_freed.json` | Endless Reach settlements | First visit after its raider party is wiped out | Farmer |
| `rd_ash_hounds_pre.json` | Endless Reach raider camps | Entering the Ash Hounds camp, before the leader fight | Kennel-master Brisk |
| `rd_grey_choir_pre.json` | Endless Reach raider camps | Entering the Grey Choir camp, before the leader fight | Cantor Ilm |
| `rd_tallow_men_pre.json` | Endless Reach raider camps | Entering the Tallow Men camp, before the leader fight | Wick-boss Harl |
| `rd_redcaps_pre.json` | Endless Reach raider camps | Entering the Redcaps camp, before the leader fight | Corran Red |
| `rd_last_tithe_pre.json` | Endless Reach raider camps | Entering the the Last Tithe camp, before the leader fight | Tithe-sister Mabry |
| `rd_ash_hounds_clue.json` | Endless Reach raider camps | Looting the ash_hounds leader; adds a hunt-board clue | none (narration card) |
| `rd_grey_choir_clue.json` | Endless Reach raider camps | Looting the grey_choir leader; adds a hunt-board clue | none (narration card) |
| `rd_tallow_men_clue.json` | Endless Reach raider camps | Looting the tallow_men leader; adds a hunt-board clue | none (narration card) |
| `rd_last_tithe_clue.json` | Endless Reach raider camps | Looting the last_tithe leader; adds a hunt-board clue | none (narration card) |
| `rd_cult_offer.json` | Endless Reach raider camps | Approaching any Cult raider camp peacefully, on heart.evil_run only | Cantor Ilm |
