# What Claude already had (v10 leftover failures)

Vault commits `39082d5` and `36e864c` are in `braggmd/Oriid-s-Obsidian-Library`, not this repo. `39082d5` adds the early-fight tune (Warden guard cap, beast attack gap) to `Claude/systems/Combat_v10_evaluation_v1_OPTION.md`. `36e864c` is festival piece art (`FE_stall_backs` and four others). Game tip `claude/v9-integration` is still `0039f04e`.

## Untagged maul swing time (skipped)
`ItemDatabase` sets the Iron Maul `SwingTimeMult` to 1.25 with the note "feel pass 12/04: was 1.4". The base check still multiplies by 1.4. Claude's evaluation says that hard-coded swing was his, fixed on his branches as patch 0022, and is going to him separately. Left alone.

## Yard prompt fade (`CoreLoopTestYard.cs`)
The evaluation says this passes alone and fails only in the full run, so it is an order leak. The watch lives on the player. The block clears `prompt.*` flags and sets time scale to 1, and does not drop cards already queued. The stuck line was `tp_peril_thrust`, while `LastId` was `tp_finish`.

## Workshop icons (`CoreLoopTestUiArt.cs`)
The evaluation names the same two misses: `item:ysgar_cloth` and signal id `combo`. `ysgar_cloth` is loot 12/04 (Ysgar's Cloth). `icons.json` has `item:ysgar_cleaver` and no cloth row. `combo` is the elements-thread Signals call; Claude writes that its icon is missing and the shown name should say "sync". No icon cell was added here.

## Combat options audit (`CoreLoopTestCombatOptions.cs`)
The evaluation says the options list shows the two new rows (Simple Controls, Power Aim) and that the power-wheel row lives on the CAMERA tab only. `BuildCombat` already builds `simple_controls` and `power_aim`. `CombatOptionText.Shown` did not list them, so the audit called them loose. Patch 0001 was that one-line list.

## City works clerk (`CoreLoopTestLevels7.cs`)
The evaluation lists "city works petitioner talks" as a base-suite failure he does not claim. `Fund` sets `works.given` and hands `cw_clerk_first_gift` (`need: works.given`). `cw_clerk_intro` needs `!works.given`. The arrival check expected the first-gift talk, and the full run returned the market thanks first, so a scene flag from an earlier hand was still set.

## Trench behemoth (`CoreLoopTestRoster.cs`)
`gape_bite` is a perilous sweep with damage mult 3.0 and a 2.0 s tell (`ChargedFauna`). The roster caps are 35% of health and 50% in a second; the hit measured 1.14. The audit text calls the behemoth a set piece. `39082d5` shortens beast gaps between blows and does not change this bite. Not retuned.
