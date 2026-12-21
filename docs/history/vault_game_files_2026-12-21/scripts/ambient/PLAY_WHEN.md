# Ambient chatter: where and when each exchange plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `amb_lumen_ring_dawn_1.json` | Ambient chatter | Passing two idle NPCs in lumen_ring at dawn | Lamplighter / Baker |
| `amb_lumen_ring_day_1.json` | Ambient chatter | Passing two idle NPCs in lumen_ring at day | Arcade kid / Other kid |
| `amb_lumen_ring_night_1.json` | Ambient chatter | Passing two idle NPCs in lumen_ring at night | Old man / Old woman |
| `amb_lumen_ring_rain_1.json` | Ambient chatter | Passing two idle NPCs in lumen_ring at rain | Stall-keeper / Shopper |
| `amb_citadel_spine_day_1.json` | Ambient chatter | Passing two idle NPCs in citadel_spine at day | Guard / Guard |
| `amb_citadel_spine_night_1.json` | Ambient chatter | Passing two idle NPCs in citadel_spine at night | Bell-keeper / Guard |
| `amb_citadel_spine_dusk_1.json` | Ambient chatter | Passing two idle NPCs in citadel_spine at dusk | Prisoner's wife / Guard |
| `amb_crown_terraces_day_1.json` | Ambient chatter | Passing two idle NPCs in crown_terraces at day | House steward / Gardener |
| `amb_crown_terraces_night_1.json` | Ambient chatter | Passing two idle NPCs in crown_terraces at night | Footman / Maid |
| `amb_crown_terraces_rain_1.json` | Ambient chatter | Passing two idle NPCs in crown_terraces at rain | Retainer / Courier |
| `amb_inkward_day_1.json` | Ambient chatter | Passing two idle NPCs in inkward at day | Student / Student |
| `amb_inkward_night_1.json` | Ambient chatter | Passing two idle NPCs in inkward at night | Astronomer / Apprentice |
| `amb_inkward_dawn_1.json` | Ambient chatter | Passing two idle NPCs in inkward at dawn | Librarian / Scholar |
| `amb_warrenrow_day_1.json` | Ambient chatter | Passing two idle NPCs in warrenrow at day | Hall cook / Porter |
| `amb_warrenrow_night_1.json` | Ambient chatter | Passing two idle NPCs in warrenrow at night | Child / Mother |
| `amb_warrenrow_rain_1.json` | Ambient chatter | Passing two idle NPCs in warrenrow at rain | Stall-keeper / Neighbour |
| `amb_dustveil_day_1.json` | Ambient chatter | Passing two idle NPCs in dustveil at day | Trader / Buyer |
| `amb_dustveil_night_1.json` | Ambient chatter | Passing two idle NPCs in dustveil at night | Runner / Fence |
| `amb_dustveil_dusk_1.json` | Ambient chatter | Passing two idle NPCs in dustveil at dusk | Gate guard / Carter |
| `amb_veinworks_day_1.json` | Ambient chatter | Passing two idle NPCs in veinworks at day | Crew boss / Cutter |
| `amb_veinworks_night_1.json` | Ambient chatter | Passing two idle NPCs in veinworks at night | Night crew / Night crew |
| `amb_veinworks_rain_1.json` | Ambient chatter | Passing two idle NPCs in veinworks at rain | Docker / Docker |
| `amb_civic_heart_day_1.json` | Ambient chatter | Passing two idle NPCs in civic_heart at day | Clerk / Clerk |
| `amb_civic_heart_dusk_1.json` | Ambient chatter | Passing two idle NPCs in civic_heart at dusk | Petitioner / Petitioner |
| `amb_parkside_day_1.json` | Ambient chatter | Passing two idle NPCs in parkside at day | Father / Child |
| `amb_parkside_night_1.json` | Ambient chatter | Passing two idle NPCs in parkside at night | Courting girl / Courting boy |
| `amb_east_farms_dawn_1.json` | Ambient chatter | Passing two idle NPCs in east_farms at dawn | Farmer / Farmer's son |
| `amb_east_farms_rain_1.json` | Ambient chatter | Passing two idle NPCs in east_farms at rain | Farmer / Farmer's wife |
| `amb_outskirts_day_1.json` | Ambient chatter | Passing two idle NPCs in outskirts at day | Settler / Gate guard |
| `amb_outskirts_night_1.json` | Ambient chatter | Passing two idle NPCs in outskirts at night | Gate guard / Gate guard |
| `amb_old_castle_town_day_1.json` | Ambient chatter | Passing two idle NPCs in old_castle_town at day | Pilgrim / Townsman |
| `amb_old_castle_town_night_1.json` | Ambient chatter | Passing two idle NPCs in old_castle_town at night | Townswoman / Townsman |
| `amb_city_act4_1.json` | Ambient chatter | Passing two idle NPCs in city at act4 (Act 4, a dark district) | Neighbour / Neighbour |
| `amb_city_act4_2.json` | Ambient chatter | Passing two idle NPCs in city at act4 (Act 4, a dark district) | Lamp-tender / Guard |
| `amb_city_act4_3.json` | Ambient chatter | Passing two idle NPCs in city at act4 (Act 4, a dark district) | Child / Grandmother |
| `amb_quarry_village_day_1.json` | Ambient chatter | Passing two idle NPCs in quarry_village at day | Quarryman / Quarryman |
| `amb_quarry_village_dusk_1.json` | Ambient chatter | Passing two idle NPCs in quarry_village at dusk | Widow / Neighbour |
| `amb_warden_village_chime_1.json` | Ambient chatter | Passing two idle NPCs in warden_village at chime | Warden / Warden |
| `amb_warden_village_night_1.json` | Ambient chatter | Passing two idle NPCs in warden_village at night | Old Warden / Young Warden |
| `amb_cutters_hamlet_blizzard_1.json` | Ambient chatter | Passing two idle NPCs in cutters_hamlet at blizzard | Cutter / Cutter |
| `amb_cutters_hamlet_day_1.json` | Ambient chatter | Passing two idle NPCs in cutters_hamlet at day | Cutter / Cutter's girl |
| `amb_windborne_camp_thunderstep_1.json` | Ambient chatter | Passing two idle NPCs in windborne_camp at thunderstep | Rider / Rider |
| `amb_windborne_camp_night_1.json` | Ambient chatter | Passing two idle NPCs in windborne_camp at night | Clan elder / Child |
| `amb_windborne_camp_dawn_1.json` | Ambient chatter | Passing two idle NPCs in windborne_camp at dawn | Rider / Rider |
| `amb_reefborn_village_day_1.json` | Ambient chatter | Passing two idle NPCs in reefborn_village at day | Net-mender / Diver |
| `amb_reefborn_village_fog_1.json` | Ambient chatter | Passing two idle NPCs in reefborn_village at fog | Fisher / Fisher |
| `amb_reefborn_village_night_1.json` | Ambient chatter | Passing two idle NPCs in reefborn_village at night | Child / Mother |
| `amb_canopy_village_veil_1.json` | Ambient chatter | Passing two idle NPCs in canopy_village at veil | Weaver / Kin elder |
| `amb_canopy_village_day_1.json` | Ambient chatter | Passing two idle NPCs in canopy_village at day | Kin child / Kin child |
| `amb_canopy_village_dusk_1.json` | Ambient chatter | Passing two idle NPCs in canopy_village at dusk | Healer / Weaver |
| `amb_outskirts_city_day_1.json` | Ambient chatter | Passing two idle NPCs in outskirts_city at day | Clerk / Trader |
| `amb_outskirts_city_night_1.json` | Ambient chatter | Passing two idle NPCs in outskirts_city at night | Settler / Settler |
| `amb_deep_warren_village_day_1.json` | Ambient chatter | Passing two idle NPCs in deep_warren_village at day | Listener / Listener |
| `amb_deep_warren_village_night_1.json` | Ambient chatter | Passing two idle NPCs in deep_warren_village at night | Warrenkin elder / Warrenkin singer |
| `amb_road_crowns_day_1.json` | Ambient chatter | Passing two idle NPCs in road_crowns at day | Pilgrim / Quarryman |
| `amb_road_crowns_rain_1.json` | Ambient chatter | Passing two idle NPCs in road_crowns at rain | Carter / Walker |
| `amb_herds_highway_day_1.json` | Ambient chatter | Passing two idle NPCs in herds_highway at day | Trader / Rider |
| `amb_herds_highway_thunderstep_1.json` | Ambient chatter | Passing two idle NPCs in herds_highway at thunderstep | Hollis Dray / Carter |
| `amb_herds_highway_night_1.json` | Ambient chatter | Passing two idle NPCs in herds_highway at night | Rider / Trader |
| `amb_coast_road_day_1.json` | Ambient chatter | Passing two idle NPCs in coast_road at day | Fisher / Fisher's wife |
| `amb_coast_road_rain_1.json` | Ambient chatter | Passing two idle NPCs in coast_road at rain | Pilgrim / Reefborn |
| `amb_grove_road_chime_1.json` | Ambient chatter | Passing two idle NPCs in grove_road at chime | Pilgrim / Warden |
| `amb_grove_road_dawn_1.json` | Ambient chatter | Passing two idle NPCs in grove_road at dawn | Warden / Warden |
| `amb_veil_floor_veil_1.json` | Ambient chatter | Passing two idle NPCs in veil_floor at veil | Kin scout / Kin scout |
| `amb_veil_floor_night_1.json` | Ambient chatter | Passing two idle NPCs in veil_floor at night | Kin scout / Kin scout |
