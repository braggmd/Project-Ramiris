# What Claude already had

Vault `39082d5` and `36e864c` are in `braggmd/Oriid-s-Obsidian-Library`, not this repo. Game tip `claude/v9-integration` is still `0039f04e`.

## Yard string check
`data/text/combat_onboarding.json` (story thread, 12/04) gives `tp_string` the trigger "first swing" and the line "Swing again before the swing ends to keep the string going." The check in `CoreLoopTestYard.cs` is named for that: string on the first swing, then parry, break, and finish, then the cards fade. `Claude/systems/Combat_v10_evaluation_v1_OPTION.md` says the yard fade passes alone and fails only in the full run, an order leak. The full-run detail that failed the fade still had `string=True` while the card on screen was the peril-thrust line, so `CardText.Length > 0` was whatever card was already up, not the string sentence.

## Quest-flow audit
`tools/audit_quest_flow.py` is quests thread 12/04 (patch 0027, widened in 0033). Line 52 treats every `quest.*` flag as runtime-made. Line 87 skips every `ws.` check. `Claude/plans/Quests_resume_plan_2026-12-04_OPTION.md` says the audit reads 0 problems. Moddz's maps (vault `4690d8a` Act 1, `a18be8f` Acts 2-4) name that gap. The strict script does not edit his audit.
