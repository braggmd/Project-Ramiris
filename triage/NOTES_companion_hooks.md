# Companion recruit and Test hooks

## What Claude already had
`claude/v9-integration` is still `0039f04e`. `CompanionRules.Join` and `PassTest` exist (`CompanionRules.cs`, `TestPassed` is 15, and each companion json `trust.testPassed` is 15). Callers of `Join` are only in `CoreLoopTestLevels7.cs`. `PassTest` has no caller outside its own definition. `CompanionTalks.Install` already listens on `StoryFlags.FlagSet` for `rest.*` (about line 156) and does not join or pass the Test. Vault `Claude/` was not carrying a play wiring of these two on this tip.

## Hooks
`CompanionTalks.Install` now, on that same handler:

- `companion.<id>.recruited` calls `CompanionRules.Join` for that id, using `QuestLog.Act` or `ws.act` (at least 1).
- `companion.<id>.test_lantern` or `companion.<id>.test_iron` calls `CompanionRules.PassTest`, which adds 15 on the track they care about and sets `companion.<id>.test`.

## Who the hooks reach
The five ids are saiya, rhen, kaelin, lirael, wade. The recruit hook fires for `companion.<id>.recruited`. Play already sets that flag for Rhen (`a2_rhen_meet.json`), Kaelin (`a3_kaelin_meet.json`, `companion_recruit.json`), and Lirael (`a3_lirael_meet.json`).

Key mismatches, left alone:

- Saiya's join talk sets `comp.saiya.state=party` (`fh_saiya_join.json`), not `companion.saiya.recruited`. The hook does not see that key.
- Wade's play flags are `companion.wade.loyal` and `companion.wade.oath`, not `companion.wade.recruited`. `Join` also requires `onlyIf` `wade.branch=good`. Not handled (Moddz Q1-Q9 stay Claude's).

`CompanionRules.Validate` sets `companion.<id>.recruited` for all five, then calls `Join` itself to check one slot before Act 4 and a second slot in Act 4. The hook does not join while that self-test is on the stack. A recruited flag set from play or from any other caller still joins.
