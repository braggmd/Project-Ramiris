# Act 5 and Epilogue: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a5_tomb_rite.json` | sc_5_01 | In the tomb when Dawnlight is reached, if Saiya is present (saved monastery) | Saiya |
| `a5_cassius.json` | sc_5_02 | Cassius's fight at the prison door (after a5m_gate): line 1 at the start, line 2 at phase two if any priest was spared, line 3 at phase three | Cassius Thorne |
| `a5_accounts.json` | sc_5_03 | Before the moon gate; the game reads the accounts before this card | The household parent |
| `a5_moon.json` | sc_5_05 | On entering the prison's last room, after Cassius falls and the two memory rooms (a5m_summit_hall, a5m_summit_offering) | Saiya |
| `a5_stair_dark.json` | sc_5_05 | Casting into a stair socket without ending.best_ready | none (narration card) |
| `a5_stair_climb.json` | sc_5_05 | At the top of the lit stair, if the player climbs | none (narration card) |
| `a5_stair_saiya.json` | sc_5_05 | Giving Saiya the First King's light at the foot of the lit stair | Saiya |
| `a5_vessel_player.json` | sc_5_05 | Holding both hands on the seal stone (not on an evil run) | none (narration card) |
| `a5_vessel_saiya.json` | sc_5_05 | A sworn saiya kneels at the seal stone (not on an evil run) | Saiya |
| `a5_vessel_rhen.json` | sc_5_05 | A sworn rhen kneels at the seal stone (not on an evil run) | Rhen Windmane |
| `a5_vessel_kaelin.json` | sc_5_05 | A sworn kaelin kneels at the seal stone (not on an evil run) | Kaelin Windreed |
| `a5_vessel_lirael.json` | sc_5_05 | A sworn lirael kneels at the seal stone (not on an evil run) | Lirael Mossvein |
| `a5_iron_ring.json` | sc_5_05 | Setting the last token in the iron ring (evil run only) | none (narration card) |
| `a5_tether_line.json` | sc_5_05 | Holding the anchor stone past half the city (evil run only) | none (narration card) |
| `a5_black_seam.json` | sc_5_05 | Walking into the black seam with both hands empty (evil run only) | none (narration card) |
| `a5_refused.json` | sc_5_05 | Touching the iron ring, tether line or seam on a run that is not evil | none (narration card) |
| `ep_afterlight.json` | sc_e_01 | Epilogue opening in the Ring (not after Damnation); plays when fest.lit_wick, else ep_afterlight_unlit | Lamp-tender |
| `ep_crown_council.json` | sc_e_02 | Epilogue, after Afterlight | Temple keeper |
| `ep_wade_home.json` | sc_e_03 | Epilogue, at the Gate Ward Office, only if ws.wade_branch=good | Wade Merrick |
| `ep_evening.json` | sc_e_03 | Epilogue, after Crown or Council | none (narration card) |
| `ep_charter.json` | sc_e_04 | Epilogue, at the Listening Well, only if ending=best | Elder Irena Havel |
| `ep_nomad.json` | sc_e_05 | Epilogue, at the main gate looking at the thinned edge storm, on Best | Tovik Reed |
