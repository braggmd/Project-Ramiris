# Faction line dialogue, batch 2: when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `qd_fac_guard_errand.json` | faction line guard | Once fl_guard.door is set, at the Citadel gate | Aldric Sterling |
| `qd_fac_guard_oath.json` | faction line guard | After the caravan is through and the fence test is done | Aldric Sterling |
| `qd_fac_guard_turn.json` | faction line guard | Act 4, once the Guard oath is sworn | Aldric Sterling |
| `qd_fac_houses_errand.json` | faction line houses | Once fl_houses.door is set, at the House counting desk | House steward |
| `qd_fac_houses_oath.json` | faction line houses | After the credit war (sq_crown_credit) is finished | House steward |
| `qd_fac_houses_seal.json` | faction line houses | After the yard duel is won | House steward |
| `qd_fac_scholars_errand.json` | faction line scholars | Once fl_scholars.door is set, at the old stacks | Scholar |
| `qd_fac_scholars_test.json` | faction line scholars | After the vault fight | Scholar |
| `qd_fac_scholars_oath.json` | faction line scholars | After the reading | Scholar |
| `qd_fac_synd_errand.json` | faction line syndicates | Once fl_syndicate.door is set, in Dustveil | Pickpocket |
| `qd_fac_synd_heist.json` | faction line syndicates | After the trophy errand | Pickpocket |
| `qd_fac_synd_oath.json` | faction line syndicates | After the escape from the House vault | Pickpocket |
| `qd_fac_synd_turn.json` | faction line syndicates | Act 4, once the Syndicate oath is sworn | Pickpocket |
| `qd_fac_wind_door.json` | faction line windborne | Act 2, on the outer roads, seeded by the AI director | Wounded rider |
| `qd_fac_wind_errand.json` | faction line windborne | After the wounded rider is brought to camp | Khaness Stormrider |
| `qd_fac_wind_test.json` | faction line windborne | After the herd is brought in, if Rhen is not with the player | Khaness Stormrider |
| `qd_fac_wind_oath.json` | faction line windborne | After the herd-rights test (or Rhen's version of it) | Khaness Stormrider |
| `qd_fac_grove_door.json` | faction line grove_wardens | Act 2, on the grove road | Grove Warden |
| `qd_fac_grove_errand.json` | faction line grove_wardens | Once the grove road is cleared | Matron Silverwhisper |
| `qd_fac_grove_test.json` | faction line grove_wardens | After the Shard-carrier is through, if Kaelin is not with the player | Matron Silverwhisper |
| `qd_fac_grove_oath.json` | faction line grove_wardens | After the Shard test (or Kaelin's version of it) | Matron Silverwhisper |
| `qd_fac_sea_door.json` | faction line sea_groups | Act 2, on the shore below the Shallows | Narration |
| `qd_fac_sea_errand.json` | faction line sea_groups | After the wreck | Reefborn diver |
| `qd_fac_sea_oath.json` | faction line sea_groups | After the wreck meeting (fl_sea_wreck) | Reefborn diver |
| `qd_fac_sea_turn.json` | faction line sea_groups | Act 4 to 5, once sworn | Reefborn diver |
