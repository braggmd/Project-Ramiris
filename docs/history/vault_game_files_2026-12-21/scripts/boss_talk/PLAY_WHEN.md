# Boss and Keeper talk: when each line plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `bs_hunt_shepherd_pre.json` | Boss talk | At the arena door, before the fight | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_crook_bind.json` | Boss talk | The first time crook_bind is used (phase 0) | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_release_warden.json` | Boss talk | The first time release_warden is used (phase 1) | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_herd_call.json` | Boss talk | The first time herd_call is used (phase 2) | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_chain_hulk.json` | Boss talk | The first time chain_hulk is used (phase 3) | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Radomir Kessel, the Shepherd |
| `bs_hunt_shepherd_caught.json` | Boss talk | At the end of the priest's chase | Radomir Kessel, the Shepherd |
| `bs_hunt_almoner_pre.json` | Boss talk | At the arena door, before the fight | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_ledger_call.json` | Boss talk | The first time ledger_call is used (phase 0) | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_hostage_bind.json` | Boss talk | The first time hostage_bind is used (phase 1) | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_alms_storm.json` | Boss talk | The first time alms_storm is used (phase 2) | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_debt_chain.json` | Boss talk | The first time debt_chain is used (phase 3) | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Ysolde Varn, the Almoner |
| `bs_hunt_almoner_caught.json` | Boss talk | At the end of the priest's chase | Ysolde Varn, the Almoner |
| `bs_hunt_reader_pre.json` | Boss talk | At the arena door, before the fight | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_read_clause.json` | Boss talk | The first time read_clause is used (phase 0) | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_copy_power.json` | Boss talk | The first time copy_power is used (phase 1) | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_seal_word.json` | Boss talk | The first time seal_word is used (phase 2) | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_unwrite.json` | Boss talk | The first time unwrite is used (phase 3) | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Konstantin Ruhl, the Reader |
| `bs_hunt_reader_caught.json` | Boss talk | At the end of the priest's chase | Konstantin Ruhl, the Reader |
| `bs_hunt_chandler_pre.json` | Boss talk | At the arena door, before the fight | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_lamps_out.json` | Boss talk | The first time lamps_out is used (phase 0) | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_false_dawn.json` | Boss talk | The first time false_dawn is used (phase 1) | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_wick_lash.json` | Boss talk | The first time wick_lash is used (phase 2) | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_light_drink.json` | Boss talk | The first time light_drink is used (phase 3) | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Mathilde Saur, the Chandler |
| `bs_hunt_chandler_caught.json` | Boss talk | At the end of the priest's chase | Mathilde Saur, the Chandler |
| `bs_hunt_mender_pre.json` | Boss talk | At the arena door, before the fight | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_skirler_flock.json` | Boss talk | The first time skirler_flock is used (phase 0) | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_regrow_warden.json` | Boss talk | The first time regrow_warden is used (phase 1) | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_sludge_spray.json` | Boss talk | The first time sludge_spray is used (phase 2) | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_stitch.json` | Boss talk | The first time stitch is used (phase 3) | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Baltasar Ondrák, the Mender |
| `bs_hunt_mender_caught.json` | Boss talk | At the end of the priest's chase | Baltasar Ondrák, the Mender |
| `bs_army_wade_pre.json` | Boss talk | At the arena door, before the fight | Wade Merrick (gesture card) |
| `bs_army_wade_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Wade Merrick (gesture card) |
| `bs_army_wade_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Wade Merrick (gesture card) |
| `bs_army_wade_formation_call.json` | Boss talk | The first time formation_call is used (phase 0) | Wade Merrick (gesture card) |
| `bs_army_wade_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Wade Merrick (gesture card) |
| `bs_army_wade_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | Wade Merrick (gesture card) |
| `bs_archon_cassius_pre.json` | Boss talk | At the moon door landing, no priest alive, before a5_cassius | Cassius Thorne |
| `bs_archon_cassius_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Cassius Thorne |
| `bs_archon_cassius_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Cassius Thorne |
| `bs_archon_cassius_first_war_blade.json` | Boss talk | The first time first_war_blade is used (phase 0) | Cassius Thorne |
| `bs_archon_cassius_priest_pattern.json` | Boss talk | The first time priest_pattern is used (phase 1) | Cassius Thorne |
| `bs_archon_cassius_seal_pull.json` | Boss talk | The first time seal_pull is used (phase 2) | Cassius Thorne |
| `bs_archon_cassius_celestial_mantle.json` | Boss talk | The first time celestial_mantle is used (phase 3) | Cassius Thorne |
| `bs_archon_cassius_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Cassius Thorne |
| `bs_archon_cassius_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | Cassius Thorne |
| `bs_hunt_thunderhoof_pre.json` | Boss talk | At the arena door, before the fight | Thunderhoof herd bull (narration card) |
| `bs_hunt_thunderhoof_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Thunderhoof herd bull (narration card) |
| `bs_hunt_thunderhoof_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Thunderhoof herd bull (narration card) |
| `bs_hunt_thunderhoof_thunderhoof_charge.json` | Boss talk | The first time thunderhoof_charge is used (phase 0) | Thunderhoof herd bull (narration card) |
| `bs_hunt_thunderhoof_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Thunderhoof herd bull (narration card) |
| `bs_hunt_thunderhoof_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | Thunderhoof herd bull (narration card) |
| `bs_hunt_azure_drake_pre.json` | Boss talk | At the arena door, before the fight | Azure Drake (narration card) |
| `bs_hunt_azure_drake_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | Azure Drake (narration card) |
| `bs_hunt_azure_drake_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | Azure Drake (narration card) |
| `bs_hunt_azure_drake_azure_drake_charge.json` | Boss talk | The first time azure_drake_charge is used (phase 0) | Azure Drake (narration card) |
| `bs_hunt_azure_drake_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | Azure Drake (narration card) |
| `bs_hunt_azure_drake_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | Azure Drake (narration card) |
| `bs_keeper_cinder_warden_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Cinder Warden |
| `bs_keeper_cinder_warden_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Cinder Warden |
| `bs_keeper_cinder_warden_lamp_slam.json` | Boss talk | The first time lamp_slam is used (phase 0) | The Cinder Warden |
| `bs_keeper_cinder_warden_drink_fire.json` | Boss talk | The first time drink_fire is used (phase 1) | The Cinder Warden |
| `bs_keeper_cinder_warden_brazier_relight.json` | Boss talk | The first time brazier_relight is used (phase 2) | The Cinder Warden |
| `bs_keeper_cinder_warden_cinder_rush.json` | Boss talk | The first time cinder_rush is used (phase 3) | The Cinder Warden |
| `bs_keeper_cinder_warden_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The Cinder Warden |
| `bs_keeper_cinder_warden_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Cinder Warden |
| `bs_keeper_rime_bride_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Rime Bride |
| `bs_keeper_rime_bride_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Rime Bride |
| `bs_keeper_rime_bride_mirror_step.json` | Boss talk | The first time mirror_step is used (phase 0) | The Rime Bride |
| `bs_keeper_rime_bride_ice_lance.json` | Boss talk | The first time ice_lance is used (phase 1) | The Rime Bride |
| `bs_keeper_rime_bride_copy_cast.json` | Boss talk | The first time copy_cast is used (phase 2) | The Rime Bride |
| `bs_keeper_rime_bride_frost_veil.json` | Boss talk | The first time frost_veil is used (phase 3) | The Rime Bride |
| `bs_keeper_rime_bride_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The Rime Bride |
| `bs_keeper_rime_bride_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Rime Bride |
| `bs_keeper_linesman_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Linesman |
| `bs_keeper_linesman_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Linesman |
| `bs_keeper_linesman_line_whip.json` | Boss talk | The first time line_whip is used (phase 0) | The Linesman |
| `bs_keeper_linesman_arc_jump.json` | Boss talk | The first time arc_jump is used (phase 1) | The Linesman |
| `bs_keeper_linesman_switch_flip.json` | Boss talk | The first time switch_flip is used (phase 2) | The Linesman |
| `bs_keeper_linesman_ring_surge.json` | Boss talk | The first time ring_surge is used (phase 3) | The Linesman |
| `bs_keeper_linesman_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The Linesman |
| `bs_keeper_linesman_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Linesman |
| `bs_keeper_drowned_mercy_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Drowned Mercy |
| `bs_keeper_drowned_mercy_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Drowned Mercy |
| `bs_keeper_drowned_mercy_undertow.json` | Boss talk | The first time undertow is used (phase 0) | The Drowned Mercy |
| `bs_keeper_drowned_mercy_sore_burst.json` | Boss talk | The first time sore_burst is used (phase 1) | The Drowned Mercy |
| `bs_keeper_drowned_mercy_tide_wall.json` | Boss talk | The first time tide_wall is used (phase 2) | The Drowned Mercy |
| `bs_keeper_drowned_mercy_drown_hold.json` | Boss talk | The first time drown_hold is used (phase 3) | The Drowned Mercy |
| `bs_keeper_drowned_mercy_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The Drowned Mercy |
| `bs_keeper_drowned_mercy_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Drowned Mercy |
| `bs_keeper_bellwright_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Bellwright |
| `bs_keeper_bellwright_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Bellwright |
| `bs_keeper_bellwright_toll.json` | Boss talk | The first time toll is used (phase 0) | The Bellwright |
| `bs_keeper_bellwright_double_toll.json` | Boss talk | The first time double_toll is used (phase 1) | The Bellwright |
| `bs_keeper_bellwright_rattle_wave.json` | Boss talk | The first time rattle_wave is used (phase 2) | The Bellwright |
| `bs_keeper_bellwright_silence.json` | Boss talk | The first time silence is used (phase 3) | The Bellwright |
| `bs_keeper_bellwright_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The Bellwright |
| `bs_keeper_bellwright_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Bellwright |
| `bs_keeper_kings_shadow_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The King's Shadow |
| `bs_keeper_kings_shadow_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The King's Shadow |
| `bs_keeper_kings_shadow_shadow_step.json` | Boss talk | The first time shadow_step is used (phase 0) | The King's Shadow |
| `bs_keeper_kings_shadow_crown_fall.json` | Boss talk | The first time crown_fall is used (phase 1) | The King's Shadow |
| `bs_keeper_kings_shadow_eclipse.json` | Boss talk | The first time eclipse is used (phase 2) | The King's Shadow |
| `bs_keeper_kings_shadow_last_order.json` | Boss talk | The first time last_order is used (phase 3) | The King's Shadow |
| `bs_keeper_kings_shadow_ward.json` | Boss talk | Each ward re-form (stg_ward_turn), at most once per phase | The King's Shadow |
| `bs_keeper_kings_shadow_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The King's Shadow |
| `bs_keeper_last_listener_pre_good.json` | Boss talk | Before the fight on ws.heart.band=good|ws.heart.band=absolute_good | The Last Listener |
| `bs_keeper_last_listener_pre_evil.json` | Boss talk | Before the fight on ws.heart.band=evil|ws.heart.band=absolute_evil | The Last Listener |
| `bs_keeper_last_listener_defeat.json` | Boss talk | On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story) | The Last Listener |
