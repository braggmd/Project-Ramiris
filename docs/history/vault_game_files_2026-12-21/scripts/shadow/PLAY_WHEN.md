# The Shadow path: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a5_shadow_lamp.json` | dawn_r3 | In the Open Hand room. The offer option shows only on heart.evil_run; for everyone else this file plays as the take path | The First King |
| `a5_shadow_saiya.json` | dawn_r3 | After a5_shadow_lamp's offer path, if Saiya is present. Sets companion.saiya.left and clears romance.saiya | Saiya |
| `a5_shadow_kin.json` | dawn_keeper | Entering the tomb hall with power.shadow. The Keeper fight follows on both paths (the Shadow fights at half its adapting ward's tiers when the player stood aside, DRAFT) | The King's Shadow |
| `a5_shadow_echo.json` | dawn_keeper | At the tomb hall win with power.shadow (replaces the Echo's one finished line). The moon gate opens to darkness | The First King |
| `a5_shadow_cassius.json` | sc_5_04 | At the moon door landing before the fight, with power.shadow (replaces his opening line). The mantle can't be answered with Dawnlight on this path; clean parries only | Cassius Thorne |
