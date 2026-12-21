# Big fights (the Celestial, Cassius, Wade's duel, the five priests): when each beat plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `gf_cel_puppet.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Tier 1 start, the first time an act begins at any place in the window room (celestial.json tiers[0].startsOn) | Narration |
| `gf_cel_puppet_silent.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First hit on the puppet | Narration |
| `gf_cel_puppet_slack.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First break of the puppet (2.2 s reel) | Narration |
| `gf_cel_puppet_thread.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First crushing blow on a slack puppet | Narration |
| `gf_cel_game_sweep.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the sweep game fires in tier 1 | Narration |
| `gf_cel_game_mirror.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the mirror game fires in tier 1 | Narration |
| `gf_cel_game_gather.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the gather game fires in tier 1 | Narration |
| `gf_cel_game_lull.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the lull game fires in tier 1 | Narration |
| `gf_cel_game_swallow.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the swallow game fires in tier 1 | Narration |
| `gf_cel_game_lure.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the lure game fires in tier 1 | Narration |
| `gf_cel_game_fold.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | First time the fold game fires in tier 1 | Narration |
| `gf_cel_puppet_caught.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | The first time the player is caught in tier 1 (knockback, the step undone) | Narration |
| `gf_cel_puppet_companion.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Tier 1, once, with any companion in the room | Narration |
| `gf_cel_puppet_still.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Seal closed on the Good, Iron Seal or Redemption routes (no tier 2) | Narration |
| `gf_cel_chorus_first.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | After cel_notice, before cel_tear | The Celestial (chorus) |
| `gf_cel_ultra.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Tier 2, the ultra embodiment first lights (after cel_tear) | Narration |
| `gf_cel_frozen_city.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Tier 2, the first time the player flies below the rooftop line over the city | Narration |
| `gf_cel_bolt.json` | sc_5_05 moon prison / celestial_sky / celestial_crater | Tier 2, the first thrown frozen bolt that hits | Narration |
| `gf_cas_ot_start.json` | sc_4_07 Overtime | Overtime start, only if every priest is dead (overtime) | Narration |
| `gf_cas_ot_stop.json` | sc_4_07 Overtime | The first rite-point (three in all) | Narration |
| `gf_cas_ot_saved.json` | sc_4_07 Overtime | Breaking his guard at a rite-point | Narration |
| `gf_cas_ot_lost.json` | sc_4_07 Overtime | A rite-point completes | Narration |
| `gf_cas_ot_end.json` | sc_4_07 Overtime | Overtime ends (all three rite-points resolved) | Cassius Thorne |
| `gf_cas_door_open.json` | sc_5_02 The door | After bs_archon_cassius_pre (or its good or evil version), before the first strike | Narration |
| `gf_cas_door_parries.json` | sc_5_02 The door | Phase 0, the first run of three clean parries | Narration |
| `gf_cas_door_priests.json` | sc_5_02 The door | Phase 1 start, if any priest lives | Narration |
| `gf_cas_door_spend.json` | sc_5_02 The door | Phase 1, each kneeling spared priest (spendKneeling) | Narration |
| `gf_cas_door_alone.json` | sc_5_02 The door | Phase 1 start, if no priest lives | Cassius Thorne |
| `gf_cas_door_pull.json` | sc_5_02 The door | Phase 2 start (seal_pull) | Narration |
| `gf_cas_door_anchor.json` | sc_5_02 The door | The first anchored seal pull | Narration |
| `gf_cas_door_mantle.json` | sc_5_02 The door | Phase 3 start (celestial_mantle) | Narration |
| `gf_cas_door_hand.json` | sc_5_02 The door | The first hand_of_five | Narration |
| `gf_cas_door_dazzle.json` | sc_5_02 The door | The first Dawn cut landed in phase 3 | Narration |
| `gf_cas_door_last.json` | sc_5_02 The door | Final break, before the finisher and bs_archon_cassius_defeat | Narration |
| `gf_wade_open.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | After bs_army_wade_pre (or its good or evil version), ws.wade_branch=bad | Narration |
| `gf_wade_guard.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | The first blow stopped by shield_wall | Narration |
| `gf_wade_ring.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | The first Ringing blow into shield_wall | Narration |
| `gf_wade_rows.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | Phase 1 start (first ward break), after bs_army_wade_formation_call | Narration |
| `gf_wade_well.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | The first ground_well | Narration |
| `gf_wade_charge.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | The first parried charge | Narration |
| `gf_wade_helm.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | Last quarter | Narration |
| `gf_wade_last.json` | sc_4_06 Choke 4, the plaza door (Wade's duel) | Final break, then bs_army_wade_defeat and a4_wade_door | Narration |
| `gf_almoner_arena.json` | Priest hunt: the almoner Stand (Act 3) | Entering the Stand arena, after bs_hunt_almoner_pre | Narration |
| `gf_almoner_ledger.json` | Priest hunt: the almoner Stand (Act 3) | The ledger beat in the Stand | Narration |
| `gf_almoner_hostage.json` | Priest hunt: the almoner Stand (Act 3) | The hostage beat in the Stand | Narration |
| `gf_almoner_storm.json` | Priest hunt: the almoner Stand (Act 3) | The storm beat in the Stand | Narration |
| `gf_almoner_withdraw.json` | Priest hunt: the almoner Stand (Act 3) | At a quarter health (withdrawAt 0.25), before the chase | Narration |
| `gf_shepherd_arena.json` | Priest hunt: the shepherd Stand (Act 3) | Entering the Stand arena, after bs_hunt_shepherd_pre | Narration |
| `gf_shepherd_crook.json` | Priest hunt: the shepherd Stand (Act 3) | The crook beat in the Stand | Narration |
| `gf_shepherd_warden.json` | Priest hunt: the shepherd Stand (Act 3) | The warden beat in the Stand | Narration |
| `gf_shepherd_hulk.json` | Priest hunt: the shepherd Stand (Act 3) | The hulk beat in the Stand | Narration |
| `gf_shepherd_withdraw.json` | Priest hunt: the shepherd Stand (Act 3) | At a quarter health (withdrawAt 0.25), before the chase | Narration |
| `gf_mender_arena.json` | Priest hunt: the mender Stand (Act 3) | Entering the Stand arena, after bs_hunt_mender_pre | Narration |
| `gf_mender_flock.json` | Priest hunt: the mender Stand (Act 3) | The flock beat in the Stand | Narration |
| `gf_mender_regrow.json` | Priest hunt: the mender Stand (Act 3) | The regrow beat in the Stand | Narration |
| `gf_mender_stitch.json` | Priest hunt: the mender Stand (Act 3) | The stitch beat in the Stand | Narration |
| `gf_mender_withdraw.json` | Priest hunt: the mender Stand (Act 3) | At a quarter health (withdrawAt 0.25), before the chase | Narration |
| `gf_reader_arena.json` | Priest hunt: the reader Stand (Act 3) | Entering the Stand arena, after bs_hunt_reader_pre | Narration |
| `gf_reader_clause.json` | Priest hunt: the reader Stand (Act 3) | The clause beat in the Stand | Narration |
| `gf_reader_copy.json` | Priest hunt: the reader Stand (Act 3) | The copy beat in the Stand | Narration |
| `gf_reader_unwrite.json` | Priest hunt: the reader Stand (Act 3) | The unwrite beat in the Stand | Narration |
| `gf_reader_withdraw.json` | Priest hunt: the reader Stand (Act 3) | At a quarter health (withdrawAt 0.25), before the chase | Narration |
| `gf_chandler_arena.json` | Priest hunt: the chandler Stand (Act 3) | Entering the Stand arena, after bs_hunt_chandler_pre | Narration |
| `gf_chandler_dark.json` | Priest hunt: the chandler Stand (Act 3) | The dark beat in the Stand | Narration |
| `gf_chandler_dawn.json` | Priest hunt: the chandler Stand (Act 3) | The dawn beat in the Stand | Narration |
| `gf_chandler_drink.json` | Priest hunt: the chandler Stand (Act 3) | The drink beat in the Stand | Narration |
| `gf_chandler_withdraw.json` | Priest hunt: the chandler Stand (Act 3) | At a quarter health (withdrawAt 0.25), before the chase | Narration |
