# Strict quest-flow check vs Moddz

Run: `python3 tools/audit_quest_flow_strict.py` on `claude/v9-integration` `0039f04e` (worktree). The script reports a step `done` flag only when no non-test writer sets it. `Validate`, `Force`, and `ForceDone` are skipped, and so is `QaRunner.cs`. It does not treat every `quest.*` flag as set, and it does check `ws.key=value`. `Items.Give` writes `item.*`: `Set` calls `StoryFlags.Set(FlagPrefix + id)` and `FlagPrefix` is `"item."` (`Items.cs` lines 21 and 124), which is what `QuestCheck` reads for `has:`.

Strict total: **110** unset step flags.

Moddz Act 1 (`4690d8a`, `Moddz_unset_quest_flags_act1_v1_PROPOSED.md`): 24 rows. Acts 2-4 (`a18be8f`, `Moddz_unset_quest_flags_acts2to4_v1_PROPOSED.md`): 54 rows. Together 78 flags.

- Match: **78**. Every Moddz row is in the strict output, same quest, step, and flag.
- Script-only: **32**.
- Moddz-only: **0**.

## Script-only (32)

Act 1 faction steps outside his 24 (he mapped door/test, and houses `turn`, not the rest). Still unset on `0039f04e`. Story patch 0010, which is not on this tip, is what his Acts 2-4 note says writes the later faction talks.

- `q_faction_guard` errand, oath, turn
- `q_faction_houses` errand, oath
- `q_faction_syndicates` errand, test, oath, turn

District `do` / `finish` pairs outside his Acts 2-4 list (mostly act 1; `q_sq_warren_walls` is acts 1 and 2): `q_sq_crown_garden`, `q_sq_dust_stair`, `q_sq_lumen_halo`, `q_sq_lumen_hours`, `q_sq_spine_kit`, `q_sq_spine_names`, `q_sq_vein_whistle`, `q_sq_warren_bread`, `q_sq_warren_shelter`, `q_sq_warren_walls`. Twenty flags.

Main scenes whose step waits on the quest's own `done_sets`, which cannot satisfy the step: `q_main_sc_3_02`, `q_main_sc_3_11`, `q_main_sc_4_03` (`quest.main_sc_*.done`).

## Not flagged, and why

`has:siren_lure` (`q_az_siren` `s3`) and `has:meat` (`q_rf_sq_stores` `s1`) are set. The first strict run listed both (112, of which these two). `Fauna.cs` gives the lure through `Items.Give`, and meat is an inventory item. `Give` writes `item.<id>`, so both checks hold. Moddz already called the lure set because the item exists in `loot_items.json`.

`fauna.seen.` / `fauna.calmed.` / `fauna.killed.` are written in `Fauna.cs` through those prefix constants. `labyrinth.<id>.walk` and `.own_step` are written with interpolated `StoryFlags.Set`. `work.first_paid` is `Bounties.FirstPaidFlag`. `at:` is the place the player is standing in. `scene:` is set when that talk ends, if the talk file exists. `fight:` is set when `Encounters.Report` records a win, if the encounter file exists. `quest:<id>` holds when that quest is done. Veiled Flame `oath` is set in `vf_oath.json`, which is why it is not a Moddz row and not a strict row.
