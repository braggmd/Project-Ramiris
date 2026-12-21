# Fight lines for the side, companion and outskirts quests (batches 3a and 4): when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `qd_enc_sq_rq_crowns_kids_in.json` | fight enc_sq_rq_crowns_kids | As enc_sq_rq_crowns_kids starts (the observatory path, Verdant Crowns) | Narration |
| `qd_enc_sq_rq_crowns_kids_after.json` | fight enc_sq_rq_crowns_kids | Once enc_sq_rq_crowns_kids is won or spared | Scholar child |
| `qd_enc_sq_rq_crowns_quarry_in.json` | fight enc_sq_rq_crowns_quarry | As enc_sq_rq_crowns_quarry starts (the quarry floor, Verdant Crowns) | Quarry foreman |
| `qd_enc_sq_rq_crowns_quarry_after.json` | fight enc_sq_rq_crowns_quarry | Once enc_sq_rq_crowns_quarry is won or spared | Quarry foreman |
| `qd_enc_sq_rq_groves_blight_in.json` | fight enc_sq_rq_groves_blight | As enc_sq_rq_groves_blight starts (the grey ring, Whispering Groves) | Grove Warden |
| `qd_enc_sq_rq_groves_blight_after.json` | fight enc_sq_rq_groves_blight | Once enc_sq_rq_groves_blight is won or spared | Grove Warden |
| `qd_enc_sq_rq_reach_birds_in.json` | fight enc_sq_rq_reach_birds | As enc_sq_rq_reach_birds starts (the lightning tree, Endless Reach) | Clan child |
| `qd_enc_sq_rq_reach_birds_after.json` | fight enc_sq_rq_reach_birds | Once enc_sq_rq_reach_birds is won or spared | Clan child |
| `qd_enc_sq_rq_reach_deserter_in.json` | fight enc_sq_rq_reach_deserter | As enc_sq_rq_reach_deserter starts (the Clan farm, Endless Reach) | Narration |
| `qd_enc_sq_rq_reach_deserter_after.json` | fight enc_sq_rq_reach_deserter | Once enc_sq_rq_reach_deserter is won or spared | Deserter |
| `qd_enc_sq_rq_sea_whale_in.json` | fight enc_sq_rq_sea_whale | As enc_sq_rq_sea_whale starts (the sandbar, Azure Shallows) | Stormcaller |
| `qd_enc_sq_rq_sea_whale_after.json` | fight enc_sq_rq_sea_whale | Once enc_sq_rq_sea_whale is won or spared | Stormcaller |
| `qd_enc_sq_region_crowns_in.json` | fight enc_sq_region_crowns | As enc_sq_region_crowns starts (the survey line, Verdant Crowns) | Mattis Glen |
| `qd_enc_sq_region_crowns_after.json` | fight enc_sq_region_crowns | Once enc_sq_region_crowns is won or spared | Mattis Glen |
| `qd_enc_sq_region_groves_in.json` | fight enc_sq_region_groves | As enc_sq_region_groves starts (the chime road, Whispering Groves) | Sorrel |
| `qd_enc_sq_region_groves_after.json` | fight enc_sq_region_groves | Once enc_sq_region_groves is won or spared | Sorrel |
| `qd_enc_sq_region_ice_in.json` | fight enc_sq_region_ice | As enc_sq_region_ice starts (the Skirler roost, Ice Range) | Old Brannoch |
| `qd_enc_sq_region_ice_after.json` | fight enc_sq_region_ice | Once enc_sq_region_ice is won or spared | Old Brannoch |
| `qd_enc_sq_region_reach_in.json` | fight enc_sq_region_reach | As enc_sq_region_reach starts (the bull's grass, Endless Reach) | Narration |
| `qd_enc_sq_region_reach_after.json` | fight enc_sq_region_reach | Once enc_sq_region_reach is won or spared | Narration |
| `qd_enc_sq_region_sea_in.json` | fight enc_sq_region_sea | As enc_sq_region_sea starts (the chapel cave, Azure Shallows) | Maren Shoal |
| `qd_enc_sq_region_sea_after.json` | fight enc_sq_region_sea | Once enc_sq_region_sea is won or spared | Maren Shoal |
| `qd_enc_pq_saiya_in.json` | fight enc_pq_saiya | As enc_pq_saiya starts (the tank room, with Saiya) | Saiya |
| `qd_enc_pq_saiya_after.json` | fight enc_pq_saiya | Once enc_pq_saiya is won or spared | Saiya |
| `qd_enc_pq_rhen_in.json` | fight enc_pq_rhen | As enc_pq_rhen starts (the riders' last camp at the Hem, with Rhen) | Rhen Windmane |
| `qd_enc_pq_rhen_after.json` | fight enc_pq_rhen | Once enc_pq_rhen is won or spared | Rhen Windmane |
| `qd_enc_pq_lirael_in.json` | fight enc_pq_lirael | As enc_pq_lirael starts (the Mender's cache, with Lirael) | Lirael Mossvein |
| `qd_enc_pq_lirael_after.json` | fight enc_pq_lirael | Once enc_pq_lirael is won or spared | Lirael Mossvein |
| `qd_enc_sq_region_veil_in.json` | fight enc_sq_region_veil | As enc_sq_region_veil starts (the Kin's camp, Verdant Veil) | Bryn |
| `qd_enc_sq_region_veil_after.json` | fight enc_sq_region_veil | Once enc_sq_region_veil is won or spared | Bryn |
| `qd_enc_sq_rf_earn_in.json` | fight enc_sq_rf_earn | As enc_sq_rf_earn starts (the Warren's errand, Frostshatter Peaks) | Tobin Havel |
| `qd_enc_sq_rf_earn_after.json` | fight enc_sq_rf_earn | Once enc_sq_rf_earn is won or spared | Tobin Havel |
| `qd_enc_sq_rq_peaks_anchor_in.json` | fight enc_sq_rq_peaks_anchor | As enc_sq_rq_peaks_anchor starts (the anchor stone, Frostshatter Peaks) | Warrenkin singer |
| `qd_enc_sq_rq_peaks_anchor_after.json` | fight enc_sq_rq_peaks_anchor | Once enc_sq_rq_peaks_anchor is won or spared | Warrenkin singer |
| `qd_enc_sq_rq_peaks_runner_in.json` | fight enc_sq_rq_peaks_runner | As enc_sq_rq_peaks_runner starts (the high road down, Frostshatter Peaks) | Warrenkin youth |
| `qd_enc_sq_rq_peaks_runner_after.json` | fight enc_sq_rq_peaks_runner | Once enc_sq_rq_peaks_runner is won or spared | Warrenkin youth |
| `qd_enc_sq_faction_veiled_flame_in.json` | fight enc_sq_faction_veiled_flame | As enc_sq_faction_veiled_flame starts (the cultist's hideout, for the Veiled Flame) | Veiled knight |
| `qd_enc_sq_faction_veiled_flame_after.json` | fight enc_sq_faction_veiled_flame | Once enc_sq_faction_veiled_flame is won or spared | Veiled knight |
