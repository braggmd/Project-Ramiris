# Act 5 endings: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a5_echo_missing_trial.json` | sc_5_05 | At the top step if any labyrinth.<id>.trial is missing; plays instead of a5_stair_dark's second line | The First King |
| `a5_echo_missing_step.json` | sc_5_05 | At the top step if a seed in campaign.awakening's own steps is missing (stands in for the virtues until Oriid's meters) | The First King |
| `a5_echo_missing_grammar.json` | sc_5_05 | At the top step if Field Grammar is under 100 (fragments .0 to .9, ascension.json) | The First King |
| `a5_echo_ready.json` | sc_5_05 | At the top step when ending.best_ready, before the two powers are given | The First King |
| `a5_ramiris_saiya.json` | sc_5_05 | Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape=saiya. The Celestial is ended for good after this (Oriid card 16:38) | Ramiris |
| `a5_ramiris_kaelin.json` | sc_5_05 | Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape=kaelin. The Celestial is ended for good after this (Oriid card 16:38) | Ramiris |
| `a5_ramiris_lirael.json` | sc_5_05 | Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape=lirael. The Celestial is ended for good after this (Oriid card 16:38) | Ramiris |
| `a5_ramiris_player.json` | sc_5_05 | Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape=player. The Celestial is ended for good after this (Oriid card 16:38) | Ramiris |
| `a5_ramiris_default.json` | sc_5_05 | Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape=default. The Celestial is ended for good after this (Oriid card 16:38) | Ramiris |
| `a5_unmaking.json` | sc_5_05 | When the Unmaking fires (ending_cycle.json triggers). Sets ws.ending=unmaking, ending.chosen. No Epilogue. The next regression starts | none (narration card) |
| `a5_final_king.json` | sc_5_05 | On entering the window room on a run with ngplus.seen for all seven endings. Replaces a5_moon's naming | none (narration card) |
| `ep_final_king.json` | sc_e_06 | After ws.ending=final_king, as the last Epilogue scene. No New Game+ follows | The lamp-tender |
| `ep_saiya_visit.json` | sc_e_04 | Last Epilogue scene on ending.ascender=saiya, at the player's home | Saiya |
| `ep_vessel_player.json` | sc_e_03 | Epilogue on ws.seal.vessel=player, after Crown or Council | {household} |
| `ep_vessel_rhen.json` | sc_e_03 | Epilogue on ws.seal.vessel=rhen, after Crown or Council | Rhen Windmane |
| `ep_vessel_kaelin.json` | sc_e_03 | Epilogue on ws.seal.vessel=kaelin, after Crown or Council | Kaelin Windreed |
| `ep_vessel_lirael.json` | sc_e_03 | Epilogue on ws.seal.vessel=lirael, after Crown or Council | Lirael Mossvein |
| `ep_vessel_saiya.json` | sc_e_03 | Epilogue on ws.seal.vessel=saiya, after Crown or Council | Saiya |
| `ep_afterlight_cold.json` | sc_e_01 | Epilogue opening on ws.ending=iron_seal (replaces ep_afterlight) | The lamp-tender |
| `ep_evening_iron.json` | sc_e_03 | Epilogue on ws.ending=iron_seal (replaces ep_evening) | none (narration card) |
| `ep_afterlight_late.json` | sc_e_01 | Epilogue opening on ws.ending=redemption (replaces ep_afterlight) | The lamp-tender |
| `ng_wake.json` | sc_p_01 | First scene of a New Game+ run. {echo} is the line for the last ending reached (new_game_plus.json echoes) | none (narration card) |
