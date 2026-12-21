# Companion arcs: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `cb_saiya_test.json` | Saiya's arc: Test | Act 2 to 3, at her cart after cb_saiya need (a2_aqua_mercy_saiya) | Saiya |
| `cb_kaelin_need.json` | Kaelin's arc: Need | Act 3, after a3_kaelin_meet, at the Whispering Shrine | Kaelin Windreed |
| `cb_lirael_need.json` | Lirael's arc: Need | Act 3, after a3_lirael_meet, at the Verdant Heart | Lirael Mossvein |
| `pq_saiya_1.json` | Saiya's personal quest | After ct_saiya_2 and her Test, at her cart | Saiya |
| `pq_saiya_2.json` | Saiya's personal quest | At the clerk's rooms in Inkward (the Mender's tank-keeper) | Saiya |
| `pq_saiya_3.json` | Saiya's personal quest | At the end of the personal quest | Saiya |
| `pq_rhen_1.json` | Rhen Windmane's personal quest | After ct_rhen_3, in a Pack Hunter den on the Reach | Rhen Windmane |
| `pq_rhen_2.json` | Rhen Windmane's personal quest | At the Hem, in the edge storm's skirt (glass-dust; leave within 2 minutes) | Rhen Windmane |
| `pq_rhen_3.json` | Rhen Windmane's personal quest | At the end of the personal quest | Rhen Windmane |
| `pq_kaelin_1.json` | Kaelin Windreed's personal quest | After ct_kaelin_4 and a3_oath_kaelin, at rest | Kaelin Windreed |
| `pq_kaelin_2.json` | Kaelin Windreed's personal quest | At the old listening post during a Chime Storm (rq_groves_3 place) | Kaelin Windreed |
| `pq_kaelin_3.json` | Kaelin Windreed's personal quest | At the end of the personal quest | Kaelin Windreed |
| `pq_lirael_1.json` | Lirael Mossvein's personal quest | After ct_lirael_3, at the canopy village healing house | Lirael Mossvein |
| `pq_lirael_2.json` | Lirael Mossvein's personal quest | At the Mender's lab (rq_rf_5) or his hunt site, after the Mender hunt | Lirael Mossvein |
| `pq_lirael_3.json` | Lirael Mossvein's personal quest | At the end of the personal quest | Lirael Mossvein |
| `pq_wade_1.json` | Wade Merrick's personal quest | After the Wade oath, at Katrina's house in Old Castle Town | Wade Merrick (gesture card) |
| `pq_wade_2.json` | Wade Merrick's personal quest | Katrina's house | Katrina |
| `pq_wade_3.json` | Wade Merrick's personal quest | At the end of the personal quest | Katrina |
| `rm_saiya_spark.json` | Romance track | At rest after Saiya's Test, bond tier 2 or more, not romance.saiya.closed | Saiya |
| `rm_saiya_strain.json` | Romance track | First time ws.heart.band drops to evil with romance.saiya | Saiya |
| `rm_rhen_spark.json` | Romance track | At rest after Rhen Windmane's Test, bond tier 2 or more, not romance.rhen.closed | Rhen Windmane |
| `rm_rhen_strain.json` | Romance track | First time ws.heart.band drops to evil with romance.rhen | Rhen Windmane |
| `rm_kaelin_spark.json` | Romance track | At rest after Kaelin Windreed's Test, bond tier 2 or more, not romance.kaelin.closed | Kaelin Windreed |
| `rm_kaelin_strain.json` | Romance track | First time ws.heart.band drops to evil with romance.kaelin | Kaelin Windreed |
| `rm_lirael_spark.json` | Romance track | At rest after Lirael Mossvein's Test, bond tier 2 or more, not romance.lirael.closed | Lirael Mossvein |
| `rm_lirael_strain.json` | Romance track | First time ws.heart.band drops to evil with romance.lirael | Lirael Mossvein |
| `rm_wade_spark.json` | Romance track | At rest after Wade Merrick's Test, bond tier 2 or more, not romance.wade.closed | Wade Merrick (gesture card) |
| `rm_wade_strain.json` | Romance track | First time ws.heart.band drops to evil with romance.wade | Wade Merrick (gesture card) |
| `rx_saiya_virtue.json` | Companion reactions | After a heart.json major choice with pair=aqua picked good, saiya present | Saiya |
| `rx_saiya_sin.json` | Companion reactions | After a heart.json major choice with pair=aqua picked bad, saiya present | Saiya |
| `rx_rhen_virtue.json` | Companion reactions | After a heart.json major choice with pair=volt picked good, rhen present | Rhen Windmane |
| `rx_rhen_sin.json` | Companion reactions | After a heart.json major choice with pair=volt picked bad, rhen present | Rhen Windmane |
| `rx_kaelin_virtue.json` | Companion reactions | After a heart.json major choice with pair=thrum picked good, kaelin present | Kaelin Windreed |
| `rx_kaelin_sin.json` | Companion reactions | After a heart.json major choice with pair=thrum picked bad, kaelin present | Kaelin Windreed |
| `rx_lirael_virtue.json` | Companion reactions | After a heart.json major choice with pair=pyre picked good, lirael present | Lirael Mossvein |
| `rx_lirael_sin.json` | Companion reactions | After a heart.json major choice with pair=pyre picked bad, lirael present | Lirael Mossvein |
| `rx_wade_virtue.json` | Companion reactions | After a heart.json major choice with pair=hoarfrost picked good, wade present | Wade Merrick (gesture card) |
| `rx_wade_sin.json` | Companion reactions | After a heart.json major choice with pair=hoarfrost picked bad, wade present | Wade Merrick (gesture card) |
| `rx_saiya_band_up.json` | Companion reactions | The first rest after ws.heart.band rises, saiya in party | Saiya |
| `rx_saiya_band_down.json` | Companion reactions | The first rest after ws.heart.band falls, saiya in party | Saiya |
| `rx_rhen_band_up.json` | Companion reactions | The first rest after ws.heart.band rises, rhen in party | Rhen Windmane |
| `rx_rhen_band_down.json` | Companion reactions | The first rest after ws.heart.band falls, rhen in party | Rhen Windmane |
| `rx_kaelin_band_up.json` | Companion reactions | The first rest after ws.heart.band rises, kaelin in party | Kaelin Windreed |
| `rx_kaelin_band_down.json` | Companion reactions | The first rest after ws.heart.band falls, kaelin in party | Kaelin Windreed |
| `rx_lirael_band_up.json` | Companion reactions | The first rest after ws.heart.band rises, lirael in party | Lirael Mossvein |
| `rx_lirael_band_down.json` | Companion reactions | The first rest after ws.heart.band falls, lirael in party | Lirael Mossvein |
| `rx_wade_band_up.json` | Companion reactions | The first rest after ws.heart.band rises, wade in party | Wade Merrick (gesture card) |
| `rx_wade_band_down.json` | Companion reactions | The first rest after ws.heart.band falls, wade in party | Wade Merrick (gesture card) |
| `fw_saiya_dying.json` | Farewell and death | saiya falls before companion.saiya.oath, outside the healing band | Saiya |
| `fw_saiya_taken.json` | Farewell and death | saiya killed by a Cult kill after companion.saiya.oath | Saiya |
| `fw_saiya_claimed.json` | Farewell and death | After saiya's claim trial is passed at their soul rest | Saiya |
| `fw_saiya_leave.json` | Farewell and death | At the next rest after the leave condition is met, saiya in party (never on a Radiant run) | Saiya |
| `fw_rhen_dying.json` | Farewell and death | rhen falls before companion.rhen.oath, outside the healing band | Rhen Windmane |
| `fw_rhen_taken.json` | Farewell and death | rhen killed by a Cult kill after companion.rhen.oath | Rhen Windmane |
| `fw_rhen_claimed.json` | Farewell and death | After rhen's claim trial is passed at their soul rest | Rhen Windmane |
| `fw_rhen_leave.json` | Farewell and death | At the next rest after the leave condition is met, rhen in party (never on a Radiant run) | Rhen Windmane |
| `fw_kaelin_dying.json` | Farewell and death | kaelin falls before companion.kaelin.oath, outside the healing band | Kaelin Windreed |
| `fw_kaelin_taken.json` | Farewell and death | kaelin killed by a Cult kill after companion.kaelin.oath | Kaelin Windreed |
| `fw_kaelin_claimed.json` | Farewell and death | After kaelin's claim trial is passed at their soul rest | Kaelin Windreed |
| `fw_kaelin_leave.json` | Farewell and death | At the next rest after the leave condition is met, kaelin in party (never on a Radiant run) | Kaelin Windreed |
| `fw_lirael_dying.json` | Farewell and death | lirael falls before companion.lirael.oath, outside the healing band | Lirael Mossvein |
| `fw_lirael_taken.json` | Farewell and death | lirael killed by a Cult kill after companion.lirael.oath | Lirael Mossvein |
| `fw_lirael_claimed.json` | Farewell and death | After lirael's claim trial is passed at their soul rest | Lirael Mossvein |
| `fw_lirael_leave.json` | Farewell and death | At the next rest after the leave condition is met, lirael in party (never on a Radiant run) | Lirael Mossvein |
| `fw_wade_dying.json` | Farewell and death | wade falls before companion.wade.oath, outside the healing band | Wade Merrick (gesture card) |
| `fw_wade_taken.json` | Farewell and death | wade killed by a Cult kill after companion.wade.oath | Wade Merrick (gesture card) |
| `fw_wade_claimed.json` | Farewell and death | After wade's claim trial is passed at their soul rest | Wade Merrick (gesture card) |
| `fw_wade_leave.json` | Farewell and death | At the next rest after the leave condition is met, wade in party (never on a Radiant run) | Wade Merrick (gesture card) |
