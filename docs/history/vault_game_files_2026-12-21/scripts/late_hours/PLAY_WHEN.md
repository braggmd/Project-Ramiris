# Acts 4 to 5 connectors, Kaelin's and Lirael's first-companion lines: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `lh_ka_first_walk.json` | sc_3_03 | First time travelling with Kaelin in the party | Kaelin Windreed |
| `lh_ka_shard_road.json` | sc_3_03 | Within 20 m of any Whisper Shard with Kaelin, once | Kaelin Windreed |
| `lh_ka_archive.json` | sc_3_09 | Inkward archive with Kaelin, first time | Kaelin Windreed |
| `lh_ka_draw_door.json` | sc_3_07 | At the Draw door, Kaelin in the party, first time | Kaelin Windreed |
| `lh_ka_tavern.json` | sc_3_03 | Leaving any tavern with Kaelin, first time | Kaelin Windreed |
| `lh_ka_clock.json` | sc_4_01 | After clock.on, Kaelin present, once | Kaelin Windreed |
| `lh_ka_lost_district.json` | sc_4_02 | Entering any district in the lost state with Kaelin, once | Kaelin Windreed |
| `lh_ka_split_moon.json` | sc_4_06 | After quest.main_sc_4_06.done, at night, Kaelin present, once | Kaelin Windreed |
| `lh_ka_trials.json` | sc_4_09 | At any King's Trial door with Kaelin, first time | Kaelin Windreed |
| `lh_ka_tomb.json` | sc_5_01 | At the tomb door with Kaelin, once | Kaelin Windreed |
| `lh_li_first_walk.json` | sc_3_04 | First time travelling with Lirael in the party | Lirael Mossvein |
| `lh_li_burned.json` | sc_3_04 | Entering a burned settlement with Lirael, once | Lirael Mossvein |
| `lh_li_sludge.json` | sc_3_04 | At any site with ws.sludge spread, Lirael present, once | Lirael Mossvein |
| `lh_li_city.json` | sc_3_04 | Entering the city with Lirael, once | Lirael Mossvein |
| `lh_li_peaks.json` | sc_3_06 | On the white pass with Lirael, once | Lirael Mossvein |
| `lh_li_tense.json` | sc_4_02 | Entering a tense district with Lirael, once | Lirael Mossvein |
| `lh_li_infected.json` | sc_4_04 | First infection enemy seen with Lirael present | Lirael Mossvein |
| `lh_li_wound.json` | sc_4_02 | Verdant Veil in Act 4, after the Wound was healed, Lirael present | Lirael Mossvein |
| `lh_li_trials.json` | sc_4_09 | At any King's Trial door with Lirael, first time | Lirael Mossvein |
| `lh_li_tomb.json` | sc_5_01 | At the tomb door with Lirael, once | Lirael Mossvein |
| `lh_lost_citadel_spine.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.citadel_spine.state=lost, once | Spine Guard |
| `lh_lost_warrenrow.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.warrenrow.state=lost, once | Warrenrow porter |
| `lh_lost_dustveil.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.dustveil.state=lost, once | Dustveil stall-keeper |
| `lh_lost_inkward.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.inkward.state=lost, once | Inkward copyist |
| `lh_lost_veinworks.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.veinworks.state=lost, once | Veinworks foreman |
| `lh_lost_crown_terraces.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.crown_terraces.state=lost, once | Terrace gardener |
| `lh_lost_lumen_ring.json` | sc_4_02 | Nearest relief hall or gate, after ws.district.lumen_ring.state=lost, once | Lamp-tender |
| `lh_tense_any.json` | sc_4_02 | Any district in the tense state, at dusk, once per district | Mother at a door |
| `lh_lockdown_any.json` | sc_4_02 | At any barricade of a locked-down district | Barricade Guard |
| `lh_clock_bell.json` | sc_4_01 | The Citadel bell, after clock.on, once | Bell-keeper |
| `lh_hunts_board.json` | sc_4_03 | Any Guard post board during the hunts | Guard clerk |
| `lh_after_seal.json` | sc_4_06 | The household, the morning after quest.main_sc_4_06.done, once | Katrina |
| `lh_overtime_ready.json` | sc_4_07 | The Veinworks yard, when overtime is set, once | Veinworks mechanic |
| `lh_late_key.json` | sc_4_08 | Any labyrinth shrine, after key.late, once | Shrine-keeper |
| `lh_tomb_road.json` | sc_5_01 | The NW temple steps, Act 5, once | Old pilgrim |
| `lh_before_door.json` | sc_5_02 | The Lumen Ring, Act 5, before moon.entered, once | Lamp-tender |
| `lh_after_accounts.json` | sc_5_03 | Any city street after quest.main_sc_5_03.done, once | Stranger |
