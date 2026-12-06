POSITION: data only, on `claude/v9-integration` `0039f04e`. Added F1, F3, and the 21 how-to pages. Unlocks are unwired. No new C# systems.

## What Claude already had

`data/story/feeds.json:7` is the satchel feed: when `fest.took_satchel`, it pays 12 marks, one `ring_bread`, and Thrum -1. `StoryFeeds.OnFlag` (`scripts/Remiris/Story/StoryFeeds.cs:74`) pays a row once when its `when` flag is set, and `Items.Give` writes `item.<id>`.

`fest.took_satchel` and `fest.bell_rung` are already registered (`data/story/flags.json:2605` and `:2500`). `honey_cakes` is already an item (`data/items/items.json:445`, name Honey Cakes, price 4, stack 10, kind consumable). Key quest rows share `kind` key, `price` 0, `stack` 1, `questItem` true. The oath tokens use `weight` 0 (`data/items/items.json:1302`). The seals use `weight` 0.2 (`data/items/items.json:1352`).

`tut.shop.done` is already a flag (`data/story/flags.json:8926`), set by the pay talks, and `feeds.json:9` already pays the first day's marks on it.

Coaching lines for these beats are in `data/text/coaching.json` (sprint at `:13`, use `:21`, climb `:29`, throw `:37`, and so on through dodge at `:181`). The same lines sit in `data/text/help.json` `recall` at `:652`. `FieldBookPage.Guide` reads `help.json` `topics` only (`scripts/Remiris/UI/FieldBookPage.cs:199`). It does not read `recall`.

Help already covers saving (`data/text/help.json:278`, the line at `:285`: "Rest at any bunk, crystal shrine or home to save.") and marks (`h_economy` at `:209`). Codex pages `cx_wanted`, `cx_standing`, `cx_crystal`, and `cx_wards` are in `data/text/codex_help.json`. There is no `cx_shop`.

Cards: `tp_parry` `data/text/combat_onboarding.json:18` ("Guard just as the blow lands to parry it. Hold the guard instead to block."), `tp_finish` `:36` ("Finish a reeling foe with the end of your string or a heavy blow."), `pp_cast` `:66` ("Cast to throw fire. Hold the cast to charge it." and the hint on `:71`), `tp_dodge` `:344` (trigger "first hit taken", text "Dodge with a direction. For a breath at the start, nothing touches you.").

`data/text/prompts.json:49` is `"journal_open": "Open journal"` with no period.

`data/platform/steam.json:100` endCard and `data/economy/merchants.json:214` Dustveil noodle-row stock were left as they are.

## What was added

- `data/items/items.json`: `fest_bread_stamp`, a key, quest item, stack 1, price 0, weight 0 (the oath-token weight).
- `data/text/items.json`: the name and description the smith text check requires for every item id. The description is the narration line at `data/dialogue/pro_spare.json:60`.
- `data/story/feeds.json`: the existing satchel row also gives one `fest_bread_stamp`. Marks, the loaf, and the Thrum weight are unchanged. The note text is unchanged.
- `data/story/feeds.json`: row `bell_rung`, when `fest.bell_rung`, one `honey_cakes`. The honey_cakes item row is unchanged.
- `data/text/howto_pages_OPTION.json`: the 21 pages (move, sprint, use, climb, throw, noise_turns, hold_still, run_noise, stealth_hold, darkness, lure, grab, parry, lockdown_doors, save_bed, journal_open, dodge, lose_wanted, first_cast, finisher, shop). Each has `unlock` `tut.<id>.done`. hold_hud, attack, and parkour are not in the file. No flags were added to `flags.json`. No ShowOnce reader was written. `cx_wanted` and the other codex pages were not rewritten, and `cx_shop` was not added to `codex_help.json`. save_bed points at `h_saving`. shop points at `h_economy` and uses the existing `tut.shop.done`.
- `GameText.LoadFolder` flattens every `data/text/*.json`, so these strings become text keys. No how-to page reads them.

Quoted lines were checked against `0039f04e`. Where a quote matched, the page uses it. Where it did not, the page uses Claude's text and the difference is a question below.

## Questions for Claude

1. `prompts.json:49` is "Open journal" with no period. Luna wrote "Open journal." The journal page uses Claude's string.
2. Dodge. `coaching.json:177` is Garran Holt, "Some blows you don't meet. You leave.", when the first heavy attack cannot be parried. `combat_onboarding.json:344` `tp_dodge` triggers on "first hit taken" and says "Dodge with a direction. For a breath at the start, nothing touches you." The page follows the coaching line. Which beat should the page follow?
3. Parry. The thought and the nudge match `coaching.json:101` and `:102`. The card at `combat_onboarding.json:21` says "Guard just as the blow lands to parry it. Hold the guard instead to block." Luna's page says "The card also says you can hold the guard to block." The page keeps her sentence. Should it quote the card instead?
4. save_bed. `help.json:285` says "Rest at any bunk, crystal shrine or home to save." Luna wrote "you rest and save at a bunk, a crystal shrine, or a home." The page uses the coaching thought and points at `h_saving`. Should the Help sentence be on the page?
5. first_cast. `coaching.json:157` is "(Uses hints.json pyre. This entry only links it.)". The hint and the card line match `combat_onboarding.json:69` and `:71`. The page uses the card. Is the coaching placeholder still the line you want linked?
6. Darkness and lure nudges in `coaching.json:78` and `:86` are stored as "thought: ...". The pages use the spoken words after that prefix. Is that the player line?
7. `help.json` `recall` (`:652`) is the unread how-to list, and it already holds a wider set than these 21 (wanted, pick_lock, and the rest). The 21 pages are a new file so that list and the Help topics stay as written. Should they extend `recall` instead?
8. `fest_bread_stamp` has no Workshop icon. The uiart check looks up `item:<id>` for every item. Should this stamp share an existing key icon?
9. move's page starts "No coaching line." That sentence is in Luna's prose. Is it player text, or a note to leave off the page?
