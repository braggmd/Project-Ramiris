# First hours after the Pyre slice: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `fh_city_lamps.json` | sc_1_08 | Lower Ring streets, after labyrinth.pyre.cleared, once per area visit | Woman at a well |
| `fh_city_gates_open.json` | sc_1_08 | Near the east gate, after labyrinth.pyre.cleared, once | Porter |
| `fh_board_intro.json` | sc_1_08 | The Guard post by the Ring, after quest.main_sc_1_08.done, first time | Sergeant Holm |
| `fh_board_first_paid.json` | sc_1_08 | Handing in the first notice at any Guard post, once | Sergeant Holm |
| `fh_road_west.json` | sc_1_09 | Passing the west gate, after labyrinth.hoarfrost.known, once | West gate Guard |
| `fh_cutters_welcome.json` | sc_1_10 | The cutting pond, first time, on the way to the Ice Dungeon | Tally-man Orsk |
| `fh_tavern_first.json` | sc_1_10 | The Lumen Ring tavern, first visit after labyrinth.hoarfrost.cleared | Tavern keeper Brannoc |
| `fh_saiya_book.json` | sc_1_11 | Saiya's cart, the second visit after companion.saiya.met | Saiya |
| `fh_saiya_join.json` | sc_2_02 | The outer gate as the map opens; again at the gate while comp.saiya.waiting | Saiya |
| `fh_sy_gate_out.json` | sc_2_02 | Passing the outer gate with Saiya in the party, once | Saiya |
| `fh_sy_first_statue.json` | sc_2_02 | Right after a2_open_map_warden ends, Saiya in the party | Saiya |
| `fh_sy_board.json` | sc_2_02 | At any work board with Saiya, first time | Saiya |
| `fh_sy_cap.json` | sc_2_02 | The first time notice or sale pay halves at the daily cap, Saiya present | Saiya |
| `fh_sy_road.json` | sc_2_02 | After the first road encounter resolves, Saiya present | Saiya |
| `fh_sy_rumour.json` | sc_2_02 | Leaving a tavern after a Lead rumour played, Saiya present, once | Saiya |
| `fh_sy_lead_marked.json` | sc_2_02 | The first time any lead.*.tier=3, Saiya present | Saiya |
| `fh_sy_watched.json` | sc_2_02 | Within 300 m of a settlement in the watched state, Saiya present, once per settlement | Saiya |
| `fh_sy_volt_door.json` | sc_2_03 | At the Stormheart door, Saiya in the party, first time | Saiya |
| `fh_sy_aqua_door.json` | sc_2_04 | At the Shallows door, Saiya in the party, first time | Saiya |
| `fh_sy_thrum_door.json` | sc_2_05 | At the Ironroot door, Saiya in the party, first time | Saiya |
| `fh_sy_reach.json` | sc_2_02 | Entering the Endless Reach, Saiya in the party, once | Saiya |
| `fh_sy_azure.json` | sc_2_02 | Entering the Azure Expanse, Saiya in the party, once | Saiya |
| `fh_sy_market.json` | sc_2_02 | Selling at any market outside the city with Saiya, first time | Saiya |
