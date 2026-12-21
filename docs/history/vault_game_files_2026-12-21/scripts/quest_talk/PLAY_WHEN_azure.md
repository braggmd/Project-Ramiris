# Azure Expanse sea quests: when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `qd_az_reef_warden_open.json` | talk q_az_reef_warden | At the Reefborn stilt landing, Act 2 on | Odo |
| `qd_az_reef_warden_sick.json` | talk q_az_reef_warden | On fauna.seen.reef_warden during the quest | Narration |
| `qd_az_reef_warden_calmed.json` | talk q_az_reef_warden | Once fauna.calmed.reef_warden is set | Odo |
| `qd_az_reef_warden_killed.json` | talk q_az_reef_warden | Once fauna.killed.reef_warden is set | Odo |
| `qd_enc_az_reef_sludge_in.json` | talk q_az_reef_warden | As enc_az_reef_sludge starts | Odo |
| `qd_enc_az_reef_sludge_after.json` | talk q_az_reef_warden | Once enc_az_reef_sludge is won or spared | Odo |
| `qd_az_reef_warden_turn.json` | talk q_az_reef_warden | Once enc_az_reef_sludge is won | Odo |
| `qd_az_siren_open.json` | talk q_az_siren | On the Saltmouth salvage pier, Act 3 on | Hesper Coyle |
| `qd_enc_az_siren_in.json` | talk q_az_siren | As enc_az_siren starts | Narration |
| `qd_enc_az_siren_after.json` | talk q_az_siren | Once enc_az_siren is won or spared | Narration |
| `qd_az_siren_turn.json` | talk q_az_siren | Once enc_az_siren is won and the player holds siren_lure | Hesper Coyle |
| `qd_az_behemoth_open.json` | talk q_az_behemoth | At Saltmouth once q_az_siren is done, Act 4 on | Hesper Coyle |
| `qd_enc_az_behemoth_in.json` | talk q_az_behemoth | As enc_az_behemoth starts | Narration |
| `qd_enc_az_behemoth_after.json` | talk q_az_behemoth | Once enc_az_behemoth is won or spared | Narration |
| `qd_az_behemoth_turn.json` | talk q_az_behemoth | Once enc_az_behemoth is won | Hesper Coyle |
| `qd_az_sky_whale_open.json` | talk q_az_sky_whale | On the Reefborn windwatch, Act 2 on | Nell |
| `qd_az_sky_whale_seen.json` | talk q_az_sky_whale | Once fauna.seen.sky_whale is set | Nell |
