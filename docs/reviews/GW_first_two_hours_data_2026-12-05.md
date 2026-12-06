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

## Round 2: G13, G15, G17

### What Claude already had

`data/text/bosses.json:98` is the Cinder Warden card: title THE CINDER WARDEN, subtitle Keeper of the Lamp Cellars, line "Every fire you light, it drinks.", defeat "The braziers go dark. So does it." No C# read that file at `0039f04e`.

The fight is awaited in `Campaign.KeeperFight` (`scripts/Remiris/Story/Campaign.cs:1012`). Before the body spawns it plays `lab_pyre_keeper` (`data/dialogue/lab_pyre_keeper.json:10`, "The lamp-head turns toward the braziers, and every one of them flares.") and `bf_cinder_warden_intro` (`data/dialogue/bf_cinder_warden_intro.json:10`). After the fight it plays `bs_keeper_cinder_warden_defeat` (`data/dialogue/bs_keeper_cinder_warden_defeat.json:10`, "Go up the stair. Light only what you must.") and `lf_pyre_keeper_after` (`data/dialogue/lf_pyre_keeper_after.json:16`, "The braziers stay lit. They don't need it any more."). Story cards go through `Campaign.Card` (`Campaign.cs:1196`) into `StoryUi.Open` (`scripts/Remiris/Story/StoryUi.cs:193`). A one-line caption is `StoryUi.Subtitle` (`:139`). The ending-card loop at `Campaign.cs:909` was left alone.

`data/playtest/pacing_targets.json:4` lists 13 beats in minutes from the first frame. Quest ids are `q_main_` plus that beat id (`data/quests/q_main_sc_p_01.json:2`). A quest finishing sets its state to done (`QuestLog.cs:262`) and raises `QuestLog.StateChanged` (`:211`). `PlaytestLog` (`scripts/Remiris/Playtest/PlaytestLog.cs:11`) is off unless `--playtest` or `RAMIRIS_PLAYTEST=1`, and already has `BeatEnd` (`:115`).

### MusicLayers on the Festival-to-Pyre route

`MusicDirector.Enabled` defaults to false (`scripts/Remiris/Audio/MusicDirector.cs:19`). `--music` sets it (`scripts/Remiris/Debug/DevTools.cs:76`). `Campaign.Act3Board` attaches it only when that flag is on (`Campaign.cs:640`). It plays three generated stems on the Music bus (`MusicDirector.cs:56`).

`SoundManager.AttachWorld` attaches `MusicLayers` only when the director is off (`scripts/Remiris/Audio/SoundManager.cs:56`). `MusicLayers.Tick` mutes every stem and returns when `MusicDirector.Current` is set (`scripts/Remiris/Audio/MusicLayers.cs:157`). They do not both play.

When `MusicLayers` does play, `_Ready` starts the theme `MusicRules.Theme("lucendra")` (`MusicLayers.cs:95`). Each tick (`:160`) keeps `lucendra` while the region is city or empty. A region named `labyrinth` keeps the theme it already has. Any other region asks `MusicRules.Theme` (`scripts/Remiris/Systems/MusicRules.cs:154`). `data/audio/music.json:160` maps the labyrinth id `pyre` to `motif_pyre`, but `SoundManager.Region` is the word `labyrinth` inside one (`SoundManager.cs:243`), so the Pyre walk does not switch to `motif_pyre`. Stems are the names in `LoopSynth.Stems` (`scripts/Remiris/Audio/LoopSynth.cs:245`). A file `res://audio/music/<theme>_<stem>.wav` wins; otherwise the stem is generated (`LoopSynth.cs:257`). The step comes from `MusicRules.Target` (`MusicRules.cs:92`): 0 is silence, 5 a fight, 6 a boss. The silence clock rests calm music after about 150 seconds (`MusicRules.cs:135`, `music.json:122`).

The festival tune and the crowd are not `MusicLayers` stems. `PrologueDirectorV56.FestivalTick` plays `crowd_murmur` on Ambience and `festival_tune` on Music (`scripts/Remiris/AI/PrologueDirectorV56.cs:211`, catalog `scripts/Remiris/Audio/AudioCatalog.cs:96`). Lockdown Day 1 plays `lockdown_horn` and then the card "The lockdown horn" (`scripts/Remiris/Story/LockdownDay1.cs:297`). Nothing in that horn starts a music silence. The horn and `festival_tune` are one-shot `AudioHooks` tones.

### What was added

- `BossCards` loads `bosses.json` and can return the Cinder Warden card and defeat line. It does not show them.
- `PacingTargets` parses every pacing row. `PlaytestLog` hooks it when a playtest log opens. A quest `q_main_<beat>` reaching done logs minutes from that hook against the row's start and end, through `PlaytestLog.Ev("pacing")` and `BeatEnd`. With the log off, the hook writes nothing.
- `MusicDirector` was not turned on.

### Questions for Claude

10. G13. The defeat talks do not say the bosses.json line. "The braziers go dark. So does it." and "The braziers stay lit" disagree. Showing the card means awaiting `StoryUi` inside `KeeperFight`, which is `Campaign.cs`, though not the ending hook at `:909`. Should the bosses.json card replace `bf_cinder_warden_intro` and `bs_keeper_cinder_warden_defeat`, and is that edit allowed?
11. G17. Turning `MusicDirector` on for the slice would stop `MusicLayers` from attaching and would put its three stems on the Music bus under `festival_tune`, which already uses that bus. Left off. Should the slice keep `MusicLayers` plus the festival tune, the crowd, and the horn, with the director staying off?
