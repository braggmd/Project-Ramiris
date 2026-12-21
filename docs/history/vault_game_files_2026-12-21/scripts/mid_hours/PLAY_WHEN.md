# Acts 2 to 3 connectors and Rhen's first-companion lines: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `mh_rh_first_ride.json` | sc_2_07 | First time travelling with Rhen in the party | Rhen Windmane |
| `mh_rh_volt_door.json` | sc_2_03 | At the Stormheart door, Rhen in the party, first time | Rhen Windmane |
| `mh_rh_aqua_door.json` | sc_2_04 | At the Shallows door, Rhen in the party, first time | Rhen Windmane |
| `mh_rh_thrum_door.json` | sc_2_05 | At the Ironroot door, Rhen in the party, first time | Rhen Windmane |
| `mh_rh_board.json` | sc_2_07 | At any work board with Rhen, first time | Rhen Windmane |
| `mh_rh_watched.json` | sc_2_07 | Within 300 m of a watched settlement, Rhen present, once per settlement | Rhen Windmane |
| `mh_rh_burned.json` | sc_2_07 | Entering a burned settlement, Rhen present, once | Rhen Windmane |
| `mh_rh_herd.json` | sc_2_07 | During rd_reach_herd_crossing with Rhen present | Rhen Windmane |
| `mh_rh_storm.json` | sc_2_07 | First Thunderstep storm with Rhen in the party | Rhen Windmane |
| `mh_rh_city.json` | sc_2_07 | Entering the city with Rhen in the party, once | Rhen Windmane |
| `mh_rh_tavern.json` | sc_2_07 | Leaving any tavern with Rhen, first time | Rhen Windmane |
| `mh_rh_saiya.json` | sc_2_07 | Rhen and Saiya both in the party, first rest | Rhen Windmane |
| `mh_rh_white_wall.json` | sc_2_07 | In sight of the edge storm with Rhen, once | Rhen Windmane |
| `mh_caravan_widow.json` | sc_2_06 | House route gate, after cult.shepherd_trace, once | Carter's widow |
| `mh_trophy_stall.json` | sc_2_06 | Crown Terraces black market, after cult.shepherd_trace | Trophy seller |
| `mh_handler_after.json` | sc_2_08 | Dustveil cells, after handler.talked_down | Cell guard |
| `mh_warrenrow_quiet.json` | sc_2_09 | Warrenrow, after rf.state=open | Warrenrow porter |
| `mh_warrenrow_shut.json` | sc_2_09 | Warrenrow, after rf.state=closed | Warrenrow porter |
| `mh_wade_rumour.json` | sc_2_11 | The household, after wade.rumor, once | Katrina |
| `mh_crane_line.json` | sc_2_13 | Veinworks arteries, after quest.main_sc_2_13.done | Veinworks foreman |
| `mh_spine_after.json` | sc_2_14 | The Spine gate, after quest.main_sc_2_14.done | Spine gate Guard |
| `mh_cells_open.json` | sc_3_01 | The first vault, after vault.key | Inkward Scholar |
| `mh_kaelin_market.json` | sc_3_03 | Whispering Groves market, after companion.kaelin.recruited | Grove stall-keeper |
| `mh_lirael_veil.json` | sc_3_04 | Verdant Veil canopy, after companion.lirael.recruited | Canopy warden |
| `mh_peaks_road.json` | sc_3_06 | The ice range, on the road to the white pass, once | Ice cutter |
| `mh_archive_after.json` | sc_3_09 | Inkward archive, after quest.main_sc_3_09.done | Inkward copyist |
| `mh_old_castle_town.json` | sc_3_12 | Old Castle Town, in Act 3, before wade.thread | Old Castle Town baker |
| `mh_board_raid_watched.json` | sc_2_07 | Any outside work board while ws.settle.any.state=watched, once a day | Board clerk |
| `mh_board_raid_burned.json` | sc_2_07 | Any outside work board while ws.settle.any.state=burned, once a day | Board clerk |
| `mh_board_raid_safe.json` | sc_2_07 | Any outside work board the dawn after ws.settle.any.state=safe, once | Board clerk |
