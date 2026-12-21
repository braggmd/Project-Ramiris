# Act 3: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a3_warren_key.json` | sc_3_01 | Start of Act 3 at the Aurora Warren; speaker is a Rabbit Folk keeper if ws.rf.state=open, else a Scholar | Warren keeper |
| `a3_scout_groves.json` | sc_3_03 | On the road to Kaelin in the Whispering Groves, before the scout fight (3 cultists, no ward), once the player has Act 3's open map | Cult scout |
| `a3_scout_veil.json` | sc_3_04 | On the road to Lirael in the Verdant Veil, before the scout fight (3 cultists, no ward) | Cult scout |
| `a3_kaelin_meet.json` | sc_3_03 | In the Whispering Groves when a Whisper Shard plays near the player | Kaelin Windreed |
| `a3_kaelin_test.json` | sc_3_03 | After the Grove Wardens' errand, if companion.kaelin.recruited | Kaelin Windreed |
| `a3_lirael_meet.json` | sc_3_04 | At Ironroot Cathedral (Act 2 or 3) | Lirael Mossvein |
| `a3_lirael_test.json` | sc_3_04 | After the Verdant Kin errand, if companion.lirael.recruited | Lirael Mossvein |
| `a3_saiya_clock.json` | sc_3_05 | When the monastery clock reaches stage 1 and Saiya finds the player | Saiya |
| `a3_warrenkin.json` | sc_3_06 | Arriving at the Warrenkin camp in Frostshatter | Warrenkin elder |
| `a3_six_faces.json` | sc_3_08 | At the Gate Ward Office, start of the hunts | Guard captain |
| `a3_first_king_scrap.json` | sc_3_09 | In the Inkward archive | Scholar |
| `a3_oath_saiya.json` | sc_3_10 | When Saiya's loyalty passes the oath line | Saiya |
| `a3_oath_rhen.json` | sc_3_10 | When Rhen Windmane's loyalty passes the oath line | Rhen Windmane |
| `a3_oath_kaelin.json` | sc_3_10 | When Kaelin Windreed's loyalty passes the oath line | Kaelin Windreed |
| `a3_oath_lirael.json` | sc_3_10 | When Lirael Mossvein's loyalty passes the oath line | Lirael Mossvein |
| `a3_wade_thread.json` | sc_3_12 | At the Gate Ward Office in Act 3; must finish before the bell | Katrina |
| `a3_old_castle_invite.json` | sc_3_12a | After the Almoner's First Face, if the player is Known with the Guard (moved from the Vestal, cut by Oriid's card 17:07) | Veiled knight |
| `a3_bell_push_pre.json` | sc_3_13 | At the Citadel bell, before the Vow: the plaza push starts here | Bell-keeper |
| `a3_bell_push_post.json` | sc_3_13 | After the third wave on the plaza stair is down, before the Vow | Bell-keeper |
| `a3_vow.json` | sc_3_13 | At the Citadel bell, when the player starts Act 4 | Bell-keeper |
| `a3_stand_varn.json` | sc_3_08 | At Ysolde Varn's Stand, once the boss phase ends | Ysolde Varn |
| `a3_stand_kessel.json` | sc_3_08 | At Radomir Kessel's Stand, once the boss phase ends | Radomir Kessel |
| `a3_stand_ondrak.json` | sc_3_08 | At Baltasar Ondrák's Stand, once the boss phase ends | Baltasar Ondrák |
| `a3_stand_ruhl.json` | sc_3_08 | At Konstantin Ruhl's Stand, once the boss phase ends | Konstantin Ruhl |
| `a3_stand_saur.json` | sc_3_08 | At Mathilde Saur's Stand, once the boss phase ends | Mathilde Saur |
