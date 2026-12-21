# Act 2: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a2_winter_brin.json` | sc_2_01 | Start of Act 2 at home, if household.brin | Brin Calder |
| `a2_winter_pell.json` | sc_2_01 | Start of Act 2 at home, if household.pell | Esen Pell |
| `a2_winter_rook.json` | sc_2_01 | Start of Act 2 at home, if household.rook | Rook Vane |
| `a2_winter_tovik.json` | sc_2_01 | Start of Act 2 at home, if household.tovik | Tovik Reed |
| `a2_open_map_warden.json` | sc_2_02 | First time the player passes the main gate in Act 2 | Road warden |
| `a2_volt_rhen_door.json` | sc_2_03 | At the Stormheart entrance, if companion.rhen.met | Rhen Windmane |
| `a2_aqua_mercy_saiya.json` | sc_2_04 | When the Drowned Mercy rises, if Saiya is in the party | Saiya |
| `a2_aqua_mercy_after.json` | sc_2_04 | After the Drowned Mercy fight ends | none (narration card) |
| `a2_thrum_door.json` | sc_2_05 | At each of the three asking doors in Ironroot (the game swaps what is asked) | Ringing door |
| `a2_trophy_fence.json` | sc_2_06 | Missing caravans hub, at the Crown Terraces black market | Noble fence |
| `a2_rhen_meet.json` | sc_2_07 | Open map, the first time the player walks into the edge storm's skirt | Rhen Windmane |
| `a2_rhen_test.json` | sc_2_07 | After the Clans' camp quest, if companion.rhen.recruited | Rhen Windmane |
| `a2_handler.json` | sc_2_08 | In the Dustveil cells, once Varn's letters name him | Cult handler |
| `a2_listening_well.json` | sc_2_09 | Under Warrenrow, reaching the Listening Well | Elder Irena Havel |
| `a2_mender_sickbed.json` | sc_2_10 | In the Mender's lab under the Warrenrow digs | Baltasar Ondrák |
| `a2_who_you_house.json` | sc_2_11 | Finding the note at home; must be answered the same day | Ransom note |
| `a2_katrina_rumor.json` | sc_2_11 | At the Gate Ward Office after Who You House | Katrina |
| `a2_preview_scholar.json` | sc_2_12 | Entering the Preview Chamber | Scholar |
| `a2_crane_runner.json` | sc_2_13 | Start of the crane line | Vein runner |
| `a2_choke3_moment.json` | sc_2_14 | Choke 3 at the Spine gate, when the Beasts reach the road | The commanding Guard officer, or Rhen if present |
