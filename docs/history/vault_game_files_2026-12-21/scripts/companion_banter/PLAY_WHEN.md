# Companion banter: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `bk_saiya_road.json` | Companion barks | Meeting Saiya again on the road; once per area visit | Saiya |
| `bk_saiya_cult_lamp.json` | Companion barks | Near a Cult censer with Saiya in the party; once per area visit | Saiya |
| `bk_saiya_lantern.json` | Companion barks | After a Lantern-road choice she saw; once per area visit | Saiya |
| `bk_saiya_iron.json` | Companion barks | After an Iron-road choice she saw; once per area visit | Saiya |
| `bk_saiya_evil.json` | Companion barks | After an evil-tagged choice she saw; once per area visit | Saiya |
| `bk_saiya_good.json` | Companion barks | After a good-tagged choice she saw; once per area visit | Saiya |
| `bk_saiya_hurt.json` | Companion barks | Player at low health; once per area visit | Saiya |
| `bk_saiya_monastery.json` | Companion barks | At each monastery warning stage; once per area visit | Saiya |
| `bk_rhen_road.json` | Companion barks | Open road; once per area visit | Rhen Windmane |
| `bk_rhen_storm.json` | Companion barks | A storm coming; once per area visit | Rhen Windmane |
| `bk_rhen_edge.json` | Companion barks | The edge storm in sight; once per area visit | Rhen Windmane |
| `bk_rhen_echo.json` | Companion barks | Stormheart Echo room; once per area visit | Rhen Windmane |
| `bk_rhen_lantern.json` | Companion barks | After a Lantern-road choice he saw; once per area visit | Rhen Windmane |
| `bk_rhen_iron.json` | Companion barks | After an Iron-road choice he saw; once per area visit | Rhen Windmane |
| `bk_rhen_evil.json` | Companion barks | After an evil-tagged choice he saw; once per area visit | Rhen Windmane |
| `bk_rhen_good.json` | Companion barks | After a good-tagged choice he saw; once per area visit | Rhen Windmane |
| `bk_rhen_laugh.json` | Companion barks | Pack Hunters laughing nearby; once per area visit | Rhen Windmane |
| `bk_kaelin_shard.json` | Companion barks | A Whisper Shard nearby; once per area visit | Kaelin Windreed |
| `bk_kaelin_inkward.json` | Companion barks | Entering Inkward; once per area visit | Kaelin Windreed |
| `bk_kaelin_ironroot.json` | Companion barks | Ironroot Cathedral; once per area visit | Kaelin Windreed |
| `bk_kaelin_tomb.json` | Companion barks | The tomb; once per area visit | Kaelin Windreed |
| `bk_kaelin_lantern.json` | Companion barks | After a Lantern-road choice she saw; once per area visit | Kaelin Windreed |
| `bk_kaelin_iron.json` | Companion barks | After an Iron-road choice she saw; once per area visit | Kaelin Windreed |
| `bk_kaelin_evil.json` | Companion barks | After an evil-tagged choice she saw; once per area visit | Kaelin Windreed |
| `bk_kaelin_good.json` | Companion barks | After a good-tagged choice she saw; once per area visit | Kaelin Windreed |
| `bk_kaelin_hurt.json` | Companion barks | Player at low health; once per area visit | Kaelin Windreed |
| `bk_lirael_burned.json` | Companion barks | A burned field; once per area visit | Lirael Mossvein |
| `bk_lirael_city.json` | Companion barks | A city street; once per area visit | Lirael Mossvein |
| `bk_lirael_wound.json` | Companion barks | Near the Veil's Wound; once per area visit | Lirael Mossvein |
| `bk_lirael_aqua.json` | Companion barks | Azure Shallows; once per area visit | Lirael Mossvein |
| `bk_lirael_lantern.json` | Companion barks | After a Lantern-road choice she saw; once per area visit | Lirael Mossvein |
| `bk_lirael_iron.json` | Companion barks | After an Iron-road choice she saw; once per area visit | Lirael Mossvein |
| `bk_lirael_evil.json` | Companion barks | After an evil-tagged choice she saw; once per area visit | Lirael Mossvein |
| `bk_lirael_good.json` | Companion barks | After a good-tagged choice she saw; once per area visit | Lirael Mossvein |
| `bk_lirael_stone.json` | Companion barks | Calcified bodies on the road; once per area visit | Lirael Mossvein |
| `bk_wade_symbol.json` | Companion barks | A Cult symbol on a wall (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_katrina.json` | Companion barks | Katrina's name spoken nearby (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_wound.json` | Companion barks | A companion wounded (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_lantern.json` | Companion barks | After a Lantern-road choice he saw (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_evil.json` | Companion barks | After an evil-tagged choice he saw (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_spare.json` | Companion barks | The player spares a cultist (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bk_wade_names.json` | Companion barks | At the names stair (Good branch, Act 4 on) | Wade Merrick (gesture card) |
| `bt_rhen_kaelin_1.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 1 of rhen_kaelin | see nodes |
| `bt_rhen_kaelin_2.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 2 of rhen_kaelin | see nodes |
| `bt_rhen_kaelin_3.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 3 of rhen_kaelin | see nodes |
| `bt_rhen_lirael_1.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 1 of rhen_lirael | see nodes |
| `bt_rhen_lirael_2.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 2 of rhen_lirael | see nodes |
| `bt_rhen_lirael_3.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 3 of rhen_lirael | see nodes |
| `bt_kaelin_lirael_1.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 1 of kaelin_lirael | see nodes |
| `bt_kaelin_lirael_2.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 2 of kaelin_lirael | see nodes |
| `bt_kaelin_lirael_3.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 3 of kaelin_lirael | see nodes |
| `bt_rhen_wade_1.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 1 of rhen_wade | see nodes |
| `bt_rhen_wade_2.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 2 of rhen_wade | see nodes |
| `bt_rhen_wade_3.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 3 of rhen_wade | see nodes |
| `bt_wade_saiya_1.json` | Pair banter | Both in party, walking 20 seconds with no fight; exchange 1 of wade_saiya | see nodes |
| `ct_saiya_1.json` | Camp talks | At rest with Saiya, bond tier 1 | Saiya |
| `ct_saiya_2.json` | Camp talks | At rest with Saiya, bond tier 2 | Saiya |
| `ct_saiya_3.json` | Camp talks | At rest with Saiya, bond tier 3 | Saiya |
| `ct_saiya_4.json` | Camp talks | At rest with Saiya, bond tier 4 and companion.saiya.oath | Saiya |
| `ct_rhen_1.json` | Camp talks | At rest with Rhen Windmane, bond tier 1 | Rhen Windmane |
| `ct_rhen_2.json` | Camp talks | At rest with Rhen Windmane, bond tier 2 | Rhen Windmane |
| `ct_rhen_3.json` | Camp talks | At rest with Rhen Windmane, bond tier 3 | Rhen Windmane |
| `ct_rhen_4.json` | Camp talks | At rest with Rhen Windmane, bond tier 4 and companion.rhen.oath | Rhen Windmane |
| `ct_kaelin_1.json` | Camp talks | At rest with Kaelin Windreed, bond tier 1 | Kaelin Windreed |
| `ct_kaelin_2.json` | Camp talks | At rest with Kaelin Windreed, bond tier 2 | Kaelin Windreed |
| `ct_kaelin_3.json` | Camp talks | At rest with Kaelin Windreed, bond tier 3 | Kaelin Windreed |
| `ct_kaelin_4.json` | Camp talks | At rest with Kaelin Windreed, bond tier 4 and companion.kaelin.oath | Kaelin Windreed |
| `ct_lirael_1.json` | Camp talks | At rest with Lirael Mossvein, bond tier 1 | Lirael Mossvein |
| `ct_lirael_2.json` | Camp talks | At rest with Lirael Mossvein, bond tier 2 | Lirael Mossvein |
| `ct_lirael_3.json` | Camp talks | At rest with Lirael Mossvein, bond tier 3 | Lirael Mossvein |
| `ct_lirael_4.json` | Camp talks | At rest with Lirael Mossvein, bond tier 4 and companion.lirael.oath | Lirael Mossvein |
