# City works: when each talk plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `cw_clerk_intro.json` | City works | At the Council Hall ledger, Act 2 on, first visit | Odile Pask |
| `cw_clerk_first_gift.json` | City works | Next time the player speaks to her after works.given | Odile Pask |
| `cw_clerk_patron.json` | City works | Next time the player speaks to her after works.patron | Odile Pask |
| `cw_ask_lamps.json` | City works | on a ladder in the Lumen Ring at dusk, Act 2 on, until stage 1 stands | Arno, lamp-trimmer |
| `cw_done_lamps_1.json` | City works | on a ladder in the Lumen Ring at dusk, once works.lamps.1 is set | Arno, lamp-trimmer |
| `cw_done_lamps_2.json` | City works | on a ladder in the Lumen Ring at dusk, once works.lamps.2 is set | Arno, lamp-trimmer |
| `cw_done_lamps_3.json` | City works | on a ladder in the Lumen Ring at dusk, once works.lamps.3 is set | Arno, lamp-trimmer |
| `cw_ask_wells.json` | City works | at a dry pump in the Veinworks, Act 2 on, until stage 1 stands | Mother Senna, well-digger |
| `cw_done_wells_1.json` | City works | at a dry pump in the Veinworks, once works.wells.1 is set | Mother Senna, well-digger |
| `cw_done_wells_2.json` | City works | at a dry pump in the Veinworks, once works.wells.2 is set | Mother Senna, well-digger |
| `cw_done_wells_3.json` | City works | at a dry pump in the Veinworks, once works.wells.3 is set | Mother Senna, well-digger |
| `cw_ask_market.json` | City works | under a leaking awning in the Civic Heart, Act 2 on, until stage 1 stands | Tilda Brack, stall-keeper |
| `cw_done_market_1.json` | City works | under a leaking awning in the Civic Heart, once works.market.1 is set | Tilda Brack, stall-keeper |
| `cw_done_market_2.json` | City works | under a leaking awning in the Civic Heart, once works.market.2 is set | Tilda Brack, stall-keeper |
| `cw_done_market_3.json` | City works | under a leaking awning in the Civic Heart, once works.market.3 is set | Tilda Brack, stall-keeper |
| `cw_ask_harbour.json` | City works | on the silted quay in the Crown Terraces, Act 2 on, until stage 1 stands | Harbourmaster Quint |
| `cw_done_harbour_1.json` | City works | on the silted quay in the Crown Terraces, once works.harbour.1 is set | Harbourmaster Quint |
| `cw_done_harbour_2.json` | City works | on the silted quay in the Crown Terraces, once works.harbour.2 is set | Harbourmaster Quint |
| `cw_done_harbour_3.json` | City works | on the silted quay in the Crown Terraces, once works.harbour.3 is set | Harbourmaster Quint |
| `cw_ask_roads.json` | City works | beside a broken cart on the Ring's rail road, Act 2 on, until stage 1 stands | Haddon Ruck, carter |
| `cw_done_roads_1.json` | City works | beside a broken cart on the Ring's rail road, once works.roads.1 is set | Haddon Ruck, carter |
| `cw_done_roads_2.json` | City works | beside a broken cart on the Ring's rail road, once works.roads.2 is set | Haddon Ruck, carter |
| `cw_done_roads_3.json` | City works | beside a broken cart on the Ring's rail road, once works.roads.3 is set | Haddon Ruck, carter |
| `cw_ask_mending.json` | City works | outside a crowded sickroom in Parkside, Act 2 on, until stage 1 stands | Mender Corra Lisk |
| `cw_done_mending_1.json` | City works | outside a crowded sickroom in Parkside, once works.mending.1 is set | Mender Corra Lisk |
| `cw_done_mending_2.json` | City works | outside a crowded sickroom in Parkside, once works.mending.2 is set | Mender Corra Lisk |
| `cw_done_mending_3.json` | City works | outside a crowded sickroom in Parkside, once works.mending.3 is set | Mender Corra Lisk |
| `cw_ask_walls.json` | City works | at a breach in the old wall on the Citadel Spine, Act 2 on, until stage 1 stands | Sergeant Wenn Hardy, of the Guard |
| `cw_done_walls_1.json` | City works | at a breach in the old wall on the Citadel Spine, once works.walls.1 is set | Sergeant Wenn Hardy, of the Guard |
| `cw_done_walls_2.json` | City works | at a breach in the old wall on the Citadel Spine, once works.walls.2 is set | Sergeant Wenn Hardy, of the Guard |
| `cw_done_walls_3.json` | City works | at a breach in the old wall on the Citadel Spine, once works.walls.3 is set | Sergeant Wenn Hardy, of the Guard |
| `cw_ask_archive.json` | City works | at the locked Archive door in Inkward, Act 2 on, until stage 1 stands | Scholar Imre Toft |
| `cw_done_archive_1.json` | City works | at the locked Archive door in Inkward, once works.archive.1 is set | Scholar Imre Toft |
| `cw_done_archive_2.json` | City works | at the locked Archive door in Inkward, once works.archive.2 is set | Scholar Imre Toft |
