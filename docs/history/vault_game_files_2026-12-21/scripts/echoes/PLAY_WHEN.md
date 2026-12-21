# Echoes: reactive scenes for second playthroughs, when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ec_origin_family.json` | Echo, Lockdown Day 1 (after the first shelter scene) | Lockdown Day 1 at the overflow shelter, once, if origin.family | Shelter elder |
| `ec_origin_orphan.json` | Echo, Lockdown Day 1 (after the first shelter scene) | Lockdown Day 1 at the overflow shelter, once, if origin.orphan | Shelter kid |
| `ec_origin_escaped_marked.json` | Echo, Lockdown Day 1 (after the first shelter scene) | Lockdown Day 1 at the overflow shelter, once, if origin.tally_marked | Shelter elder |
| `ec_origin_escaped_counted.json` | Echo, Lockdown Day 1 (after the first shelter scene) | Lockdown Day 1 at the overflow shelter, once, if origin.escaped and not origin.tally_marked | Shelter elder |
| `ec_varn_mercy_public.json` | Echo, the Almoner's hall visit | After a1_varn_hall's first beat, if fest.mercy.public | Ysolde Varn |
| `ec_varn_mercy_left.json` | Echo, the Almoner's hall visit | After a1_varn_hall's first beat, if fest.mercy.left | Ysolde Varn |
| `ec_word_kept.json` | Echo, the Almoner's hall visit | After a1_varn_hall's first beat, if word.plaza_kept | Ysolde Varn |
| `ec_word_sold.json` | Echo, Lockdown week | Lockdown week, on a Ring street, once, if word.plaza_sold | Buyer |
| `ec_word_dropped.json` | Echo, Lockdown week | Lockdown week at the overflow shelter, once, if word.plaza_dropped | Shelter elder |
| `ec_job_tam_raced.json` | Echo, the teen job | On a break during the teen job, once, if fest.raced | Tam |
| `ec_job_bell_rung.json` | Echo, the teen job | Passing a Ring stall during the teen job, once, if fest.bell_rung | Stall keeper |
| `ec_job_played_tag.json` | Echo, the teen job | Passing the stalls during the teen job, once, if fest.played_tag | Stall kid |
| `ec_house_tasted_brin.json` | Echo, the time skip | In the years after the time skip, once, when the player meets this household's head in the street | Brin Calder |
| `ec_house_tasted_pell.json` | Echo, the time skip | In the years after the time skip, once, when the player meets this household's head in the street | Esen Pell |
| `ec_house_tasted_rook.json` | Echo, the time skip | In the years after the time skip, once, when the player meets this household's head in the street | Rook Vane |
| `ec_house_tasted_tovik.json` | Echo, the time skip | In the years after the time skip, once, when the player meets this household's head in the street | Tovik Reed |
| `ec_winter_crowd_shield.json` | Echo, Household Winter | Household Winter, at the shelter, once, if choke2.crowd_shield | Shelter elder |
| `ec_awakening_told.json` | Echo, the road north | On the road north after the Awakening, once, if record.awakening.told | Temple keeper |
| `ec_awakening_kept.json` | Echo, the road north | On the road north after the Awakening, once, if record.awakening.kept | Temple keeper |
| `ec_rf_hooded_child.json` | Echo, the Listening Well | At the Listening Well after Irena's first speech, once, if rf.prologue_child | Elder Irena Havel |
| `ec_handler_talked_down.json` | Echo, Dustveil cells | In the Dustveil cells in Act 2 or 3, once, if handler.talked_down | District warden |
| `ec_handler_broken.json` | Echo, Dustveil cells | In the Dustveil cells in Act 2 or 3, once, if handler.broken | District warden |
| `ec_handler_sister_taken.json` | Echo, Dustveil cells | In the Dustveil cells in Act 2 or 3, once, if handler.sister_taken | District warden |
| `ec_rhen_herd_credit.json` | Echo, camp talks | At rest with Rhen, once, if rhen.herd_credit | Rhen Windmane |
| `ec_rhen_herd_shared.json` | Echo, camp talks | At rest with Rhen, once, if rhen.herd_shared | Rhen Windmane |
| `ec_rhen_herd_taken.json` | Echo, camp talks | At rest with Rhen, once, if rhen.herd_taken | Rhen Windmane |
| `ec_choke3_gate_early.json` | Echo, the Spine gate | After Choke 3, on a road near the Spine, once, if choke3.gate_closed_early | Road warden |
| `ec_road1_lantern.json` | Echo, the Road after Choke 2 | After the Second Cascade, at the shelter, once, if road.gift1.lantern | Shelter elder |
| `ec_road1_iron.json` | Echo, the Road after Choke 2 | After the Second Cascade, at the shelter, once, if road.gift1.iron | Shelter elder |
| `ec_road2_lantern.json` | Echo, the Road after the Handler | After the Handler's scene, at the Citadel war table, once, if road.gift2.lantern | Aldric Sterling |
| `ec_road2_iron.json` | Echo, the Road after the Handler | After the Handler's scene, at the Citadel war table, once, if road.gift2.iron | Aldric Sterling |
| `ec_road3_lantern.json` | Echo, the Road after the Spine gate | After the Spine gate, on a road near the Spine, once, if road.gift3.lantern | Road warden |
| `ec_road3_iron.json` | Echo, the Road after the Spine gate | After the Spine gate, on a road near the Spine, once, if road.gift3.iron | Road warden |
| `ec_hunt_almoner_lantern.json` | Echo, priest hunts | Before the almoner fight, after bs_hunt_almoner_pre, if the player holds at least two Lantern Road Gifts | Ysolde Varn, the Almoner |
| `ec_hunt_almoner_iron.json` | Echo, priest hunts | Before the almoner fight, after bs_hunt_almoner_pre, if the player holds at least two Iron Road Gifts | Ysolde Varn, the Almoner |
| `ec_hunt_shepherd_lantern.json` | Echo, priest hunts | Before the shepherd fight, after bs_hunt_shepherd_pre, if the player holds at least two Lantern Road Gifts | Radomir Kessel, the Shepherd |
| `ec_hunt_shepherd_iron.json` | Echo, priest hunts | Before the shepherd fight, after bs_hunt_shepherd_pre, if the player holds at least two Iron Road Gifts | Radomir Kessel, the Shepherd |
| `ec_hunt_mender_lantern.json` | Echo, priest hunts | Before the mender fight, after bs_hunt_mender_pre, if the player holds at least two Lantern Road Gifts | Baltasar Ondrák, the Mender |
| `ec_hunt_mender_iron.json` | Echo, priest hunts | Before the mender fight, after bs_hunt_mender_pre, if the player holds at least two Iron Road Gifts | Baltasar Ondrák, the Mender |
| `ec_hunt_reader_lantern.json` | Echo, priest hunts | Before the reader fight, after bs_hunt_reader_pre, if the player holds at least two Lantern Road Gifts | Konstantin Ruhl, the Reader |
| `ec_hunt_reader_iron.json` | Echo, priest hunts | Before the reader fight, after bs_hunt_reader_pre, if the player holds at least two Iron Road Gifts | Konstantin Ruhl, the Reader |
| `ec_hunt_chandler_lantern.json` | Echo, priest hunts | Before the chandler fight, after bs_hunt_chandler_pre, if the player holds at least two Lantern Road Gifts | Mathilde Saur, the Chandler |
| `ec_hunt_chandler_iron.json` | Echo, priest hunts | Before the chandler fight, after bs_hunt_chandler_pre, if the player holds at least two Iron Road Gifts | Mathilde Saur, the Chandler |
| `ec_witness_varn_lantern.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.varn.stand_lantern; the speaker is the priest now being fought, and not the Almoner | {speaker} |
| `ec_witness_varn_iron.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.varn.stand_iron; the speaker is the priest now being fought, and not the Almoner | {speaker} |
| `ec_witness_varn_dark.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.varn.stand_dark; the speaker is the priest now being fought, and not the Almoner | {speaker} |
| `ec_witness_kessel_lantern.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.kessel.stand_lantern; the speaker is the priest now being fought, and not the Shepherd | {speaker} |
| `ec_witness_kessel_iron.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.kessel.stand_iron; the speaker is the priest now being fought, and not the Shepherd | {speaker} |
| `ec_witness_kessel_dark.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.kessel.stand_dark; the speaker is the priest now being fought, and not the Shepherd | {speaker} |
| `ec_witness_ondrak_lantern.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ondrak.stand_lantern; the speaker is the priest now being fought, and not the Mender | {speaker} |
| `ec_witness_ondrak_iron.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ondrak.stand_iron; the speaker is the priest now being fought, and not the Mender | {speaker} |
| `ec_witness_ondrak_dark.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ondrak.stand_dark; the speaker is the priest now being fought, and not the Mender | {speaker} |
| `ec_witness_ruhl_lantern.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ruhl.stand_lantern; the speaker is the priest now being fought, and not the Reader | {speaker} |
| `ec_witness_ruhl_iron.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ruhl.stand_iron; the speaker is the priest now being fought, and not the Reader | {speaker} |
| `ec_witness_ruhl_dark.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.ruhl.stand_dark; the speaker is the priest now being fought, and not the Reader | {speaker} |
| `ec_witness_saur_lantern.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.saur.stand_lantern; the speaker is the priest now being fought, and not the Chandler | {speaker} |
| `ec_witness_saur_iron.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.saur.stand_iron; the speaker is the priest now being fought, and not the Chandler | {speaker} |
| `ec_witness_saur_dark.json` | Echo, priest hunts | Before a later hunt's fight, once per earlier priest, if cult.saur.stand_dark; the speaker is the priest now being fought, and not the Chandler | {speaker} |
| `ec_hunt_varn_orphan.json` | Echo, priest hunts | Before the Almoner fight, after her pre-line, if origin.orphan | Ysolde Varn, the Almoner |
| `ec_hunt_kessel_escaped.json` | Echo, priest hunts | Before the Shepherd fight, after his pre-line, if origin.escaped | Radomir Kessel, the Shepherd |
| `ec_hunt_saur_family.json` | Echo, priest hunts | Before the Chandler fight, after her pre-line, if origin.family | Mathilde Saur, the Chandler |
| `ec_romance_saiya_camp.json` | Echo, camp talks | At rest with Saiya, once, in Act 4 or Act 5 after the commit night, if romance.saiya | Saiya |
| `ec_romance_saiya_gate.json` | Echo, the final gate | At the last camp before the final gate, once, if romance.saiya | Saiya |
| `ec_romance_kaelin_camp.json` | Echo, camp talks | At rest with Kaelin Windreed, once, in Act 4 or Act 5 after the commit night, if romance.kaelin | Kaelin Windreed |
| `ec_romance_kaelin_gate.json` | Echo, the final gate | At the last camp before the final gate, once, if romance.kaelin | Kaelin Windreed |
| `ec_romance_lirael_camp.json` | Echo, camp talks | At rest with Lirael Mossvein, once, in Act 4 or Act 5 after the commit night, if romance.lirael | Lirael Mossvein |
| `ec_romance_lirael_gate.json` | Echo, the final gate | At the last camp before the final gate, once, if romance.lirael | Lirael Mossvein |
| `ec_romance_rhen_camp.json` | Echo, camp talks | At rest with Rhen Windmane, once, in Act 4 or Act 5 after the commit night, if romance.rhen | Rhen Windmane |
| `ec_romance_rhen_gate.json` | Echo, the final gate | At the last camp before the final gate, once, if romance.rhen | Rhen Windmane |
| `ec_romance_wade_camp.json` | Echo, camp talks | At rest with Wade Merrick, once, in Act 4 or Act 5 after the commit night, if romance.wade | Wade Merrick |
| `ec_romance_wade_gate.json` | Echo, the final gate | At the last camp before the final gate, once, if romance.wade | Wade Merrick |
| `ep_afterlight_unlit.json` | Echo, Epilogue opening | Epilogue opening in the Ring (not after Damnation), if !fest.lit_wick | Lamp-tender |
| `ep_vessel_dusk_player.json` | Echo, Epilogue | Epilogue, after ep_vessel_player, once, if ws.seal.vessel=player | Narration |
| `ep_vessel_dusk_companion.json` | Echo, Epilogue | Epilogue, after ep_vessel_<id>, once, if a companion is the vessel | Narration |
| `ec_crown_redemption.json` | Echo, Epilogue | Epilogue, after ep_crown_council's first line, once, if ws.ending=redemption | Temple keeper |
| `ec_unmaking_why_window.json` | Echo, New Game+ wake | After ng_wake's echo line, once, on the first run after the Unmaking, if ngplus.unmaking.window | Narration |
| `ec_unmaking_why_city.json` | Echo, New Game+ wake | After ng_wake's echo line, once, on the first run after the Unmaking, if ngplus.unmaking.city | Narration |
| `ec_unmaking_why_seal.json` | Echo, New Game+ wake | After ng_wake's echo line, once, on the first run after the Unmaking, if ngplus.unmaking.seal | Narration |
| `ec_evening_saiya_romance.json` | Echo, Epilogue | After ep_evening's saiya line, once, if ws.epilogue.with=saiya and romance.saiya | Narration |
| `ec_evening_rhen_romance.json` | Echo, Epilogue | After ep_evening's rhen line, once, if ws.epilogue.with=rhen and romance.rhen | Narration |
| `ec_evening_lirael_romance.json` | Echo, Epilogue | After ep_evening's lirael line, once, if ws.epilogue.with=lirael and romance.lirael | Narration |
| `ec_evening_kaelin_romance.json` | Echo, Epilogue | After ep_evening's Kaelin line, once, if ws.epilogue.with=kaelin and romance.kaelin and Kaelin is not the vessel | Narration |
| `ec_evening_kaelin_romance_glass.json` | Echo, Epilogue | After ep_evening's Kaelin line, once, if ws.epilogue.with=kaelin and romance.kaelin and ws.seal.vessel=kaelin | Narration |
| `ec_wade_home_romance.json` | Echo, Epilogue | After ep_wade_home's last line, once, if romance.wade | Narration |
| `ep_stair_descent.json` | Echo, Epilogue | After cs_end_ascension and before ep_afterlight, once, if ws.ending.cycle=ascension | Narration |
