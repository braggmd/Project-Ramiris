# New Game+ rebirth: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rb_choice.json` | New Game+ start | Before ng_wake, after choosing a finished save | Narration |
| `rb_run_1.json` | New Game+ wake | After ng_wake, when ngplus.run=1 (runs above 7 repeat run 7) | Narration |
| `rb_run_2.json` | New Game+ wake | After ng_wake, when ngplus.run=2 (runs above 7 repeat run 7) | Narration |
| `rb_run_3.json` | New Game+ wake | After ng_wake, when ngplus.run=3 (runs above 7 repeat run 7) | Narration |
| `rb_run_4.json` | New Game+ wake | After ng_wake, when ngplus.run=4 (runs above 7 repeat run 7) | Narration |
| `rb_run_5.json` | New Game+ wake | After ng_wake, when ngplus.run=5 (runs above 7 repeat run 7) | Narration |
| `rb_run_6.json` | New Game+ wake | After ng_wake, when ngplus.run=6 (runs above 7 repeat run 7) | Narration |
| `rb_run_7.json` | New Game+ wake | After ng_wake, when ngplus.run=7 (runs above 7 repeat run 7) | Narration |
| `rb_echo_ascension.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.ascension | Narration |
| `rb_echo_saiyas_ascension.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.saiyas_ascension | Narration |
| `rb_echo_the_watch.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.the_watch | Narration |
| `rb_echo_the_parting.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.the_parting | Narration |
| `rb_echo_redemption.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.redemption | Narration |
| `rb_echo_iron_seal.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.iron_seal | Narration |
| `rb_echo_damnation.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.damnation | Narration |
| `rb_echo_the_unmaking.json` | New Game+ Ring | Entering the Ring plaza on a New Game+ run, if ngplus.seen.the_unmaking | Narration |
| `rb_sense_lamptender.json` | New Game+ | Festival wick, any New Game+ run | Lamp-tender |
| `rb_sense_parent_family.json` | New Game+ | pro_origin_family on a New Game+ run | {speaker} |
| `rb_sense_shelter_kid.json` | New Game+ | pro_origin_orphan on a New Game+ run | Shelter kid |
| `rb_sense_wade.json` | New Game+ | The Citadel stair, on a New Game+ run | Narration |
| `rb_sense_katrina.json` | New Game+ | The Citadel stair, run 2 and later | Katrina |
| `rb_sense_hooded.json` | New Game+ | The crawl-gap, run 3 and later | Hooded child |
| `rb_sense_temple.json` | New Game+ | The Awakening, run 2 and later | Temple keeper |
| `rb_sense_saur.json` | New Game+ | Council Hall steps, run 1 and later, on ngplus.body=new | Mathilde Saur |
| `rb_sense_varn.json` | New Game+ | The Almoner's hall, run 2 and later | Ysolde Varn |
| `rb_sense_kessel.json` | New Game+ | Before the Shepherd fight, run 2 and later | Radomir Kessel, the Shepherd |
| `rb_sense_ondrak.json` | New Game+ | Before the Mender fight, run 2 and later | Baltasar Ondrák, the Mender |
| `rb_sense_ruhl.json` | New Game+ | Before the Reader fight, run 3 and later | Konstantin Ruhl, the Reader |
| `rb_sense_rabbit.json` | New Game+ | Any Rabbit Folk talk, run 4 and later | Rabbit Folk elder |
| `rb_sense_cassius.json` | New Game+ speech | During pro_speech, run 3 and later | Narration, then Cassius Thorne |
| `rb_comp_saiya_new.json` | With the companion | First meeting on a New Game+ run, ngplus.body=new | Saiya |
| `rb_comp_saiya_same.json` | With the companion | First meeting on a New Game+ run, ngplus.body=same | Saiya |
| `rb_comp_rhen_new.json` | With the companion | First meeting on a New Game+ run, ngplus.body=new | Rhen Windmane |
| `rb_comp_rhen_same.json` | With the companion | First meeting on a New Game+ run, ngplus.body=same | Rhen Windmane |
| `rb_comp_kaelin_new.json` | With the companion | First meeting on a New Game+ run, ngplus.body=new | Kaelin Windreed |
| `rb_comp_kaelin_same.json` | With the companion | First meeting on a New Game+ run, ngplus.body=same | Kaelin Windreed |
| `rb_comp_lirael_new.json` | With the companion | First meeting on a New Game+ run, ngplus.body=new | Lirael Mossvein |
| `rb_comp_lirael_same.json` | With the companion | First meeting on a New Game+ run, ngplus.body=same | Lirael Mossvein |
| `rb_comp_wade_new.json` | With the companion | First meeting on a New Game+ run, ngplus.body=new | Narration |
| `rb_comp_wade_same.json` | With the companion | First meeting on a New Game+ run, ngplus.body=same | Narration |
| `rb_unlock_ascension.json` | New Game+ wake | First wake after the ascension ending, once per carried power | Narration |
| `rb_unlock_saiyas_ascension.json` | New Game+ wake | First wake after the saiyas_ascension ending, once per carried power | Narration |
| `rb_unlock_the_watch.json` | New Game+ wake | First wake after the the_watch ending, once per carried power | Narration |
| `rb_unlock_the_parting.json` | New Game+ wake | First wake after the the_parting ending, once per carried power | Narration |
| `rb_unlock_redemption.json` | New Game+ wake | First wake after the redemption ending, once per carried power | Narration |
| `rb_unlock_iron_seal.json` | New Game+ wake | First wake after the iron_seal ending, once per carried power | Narration |
| `rb_unlock_damnation.json` | New Game+ wake | First wake after the damnation ending, once per carried power | Narration |
| `rb_unlock_unmaking.json` | New Game+ wake | First wake after the Unmaking | Narration |
| `rb_unlock_all_seven.json` | New Game+ wake | First wake with ngplus.seen for all seven endings | Narration |
| `rb_seventh_wake.json` | New Game+ wake | Run 7's wake (ngplus.run>=7 and all seven endings seen) | Narration |
| `rb_seventh_sword.json` | New Game+ wake | Run 7, the child's bedroom | Narration |
| `rb_seventh_parent.json` | New Game+ wake | Run 7, at the front door with the wooden sword equipped | The parent's name from the origin |
| `rb_seventh_dais.json` | New Game+ speech | Run 7, before pro_speech, at the Dais | Narration, then Cassius Thorne |
| `rb_seventh_gate.json` | New Game+ final gate | Run 7 with ngplus.fast_path, entering the window room | Narration, then The First King (voice) |
| `rb_seen_lamp_eater.json` | New Game+ Ring | Night, Festival ruins, Act 1 on, ngplus.run>=1 | Narration |
| `rb_seen_echo_thrall.json` | any | Any district at dusk, ngplus.run>=2 | Narration |
| `rb_seen_thunderhoof_bull_2.json` | region_reach | The Reach, east of the first herd, ngplus.run>=3 | Narration |
| `rb_seen_cinder_king.json` | city | The first day of each season, ngplus.run>=4 | Narration |
| `rb_seen_celestial_shard.json` | regions | Regions, Act 3 on, ngplus.run>=5 | Narration |
| `rb_seen_kings_shadow_roaming.json` | dawnlight_tomb | Dusk outside the Dawnlight labyrinth, ngplus.run>=6 | Narration |
| `rb_echo_thrall_down.json` | any | Defeating an Echo-thrall | Narration, then the Echo-thrall |
| `rb_cinder_king_pre.json` | city | Entering the Cinder King's district | The Cinder King |
| `rb_shard_1.json` | regions | When the shard begins copying a tier-1 game | The Celestial shard |
| `rb_shard_2.json` | regions | When the shard begins copying a tier-1 game | The Celestial shard |
| `rb_shard_3.json` | regions | When the shard begins copying a tier-1 game | The Celestial shard |
| `rb_shadow_taunt_a.json` | dawnlight_tomb | When the player has a high Wrath record, ngplus.run>=6 | The King's Shadow |
| `rb_shadow_taunt_b.json` | dawnlight_tomb | When the player wields the Shadow, ngplus.run>=6 | The King's Shadow |
| `rb_item_regressors_locket.json` | any | First pickup of Regressor's Locket | Narration |
| `rb_item_second_life_lantern.json` | any | First pickup of Second-life Lantern | Narration |
| `rb_item_brides_ring.json` | any | First pickup of The Bride's Ring | Narration |
| `rb_item_tide_reader_charm.json` | any | First pickup of Tide-reader charm | Narration |
| `rb_item_warden_hide_coat.json` | any | First pickup of Warden-hide coat | Narration |
| `rb_item_shard_glass_blade.json` | any | First pickup of Shard-glass blade | Narration |
| `rb_item_first_kings_spare_pin.json` | any | First pickup of The First King's spare pin | Narration |
| `rb_item_childs_wooden_sword.json` | any | First pickup of A child's wooden sword | Narration |
