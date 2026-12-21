# Law and wanted barks: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `lb_guard_l1_1.json` | Law barks | Level 1, the guard has eyes on the player | Patrol guard |
| `lb_guard_l1_2.json` | Law barks | Level 1, the guard reaches the player | Patrol guard |
| `lb_guard_l1_3.json` | Law barks | Level 1, the guard has eyes on the player | Patrol guard |
| `lb_guard_l2_1.json` | Law barks | Level 2, a guard spots the player | City guard |
| `lb_guard_l2_2.json` | Law barks | Level 2, guards closing in | City guard |
| `lb_guard_l2_3.json` | Law barks | Level 2, the search, player hidden | City guard |
| `lb_sergeant_l3_1.json` | Law barks | Level 3, the sergeant arrives | Baton sergeant |
| `lb_sergeant_l3_2.json` | Law barks | Level 3, the sergeant sees the player | Baton sergeant |
| `lb_guard_l3_1.json` | Law barks | Level 3, a guard at a bell post | City guard |
| `lb_kings_guard_l4_1.json` | Law barks | Level 4, a King's Guard squad sees the player | King's Guard |
| `lb_kings_guard_l4_2.json` | Law barks | Level 4, near a closed rail station | King's Guard |
| `lb_officer_l4_1.json` | Law barks | Level 4, the power-using officer arrives | Guard officer |
| `lb_officer_l4_2.json` | Law barks | Level 4, the officer faces the player | Guard officer |
| `lb_hunter_l5_1.json` | Law barks | Level 5, a hunter finds the player outside a safe place | Bounty hunter |
| `lb_hunter_l5_2.json` | Law barks | Level 5, a hunter finds the player | Bounty hunter |
| `lb_guard_l5_1.json` | Law barks | Level 5, a guard recognises the player | City guard |
| `lb_guard_lost_1.json` | Law barks | Heat falls a level after the search ends | City guard |
| `lb_guard_lost_2.json` | Law barks | Heat falls a level after the search ends | City guard |
| `lb_guard_caught_1.json` | Law barks | Caught at level 1 or 2 | City guard |
| `lb_guard_caught_2.json` | Law barks | Caught at level 2 with hot goods | City guard |
| `lb_sergeant_caught_1.json` | Law barks | Caught at level 3 | Baton sergeant |
| `lb_kings_guard_caught_1.json` | Law barks | Caught at level 4 | King's Guard |
| `lb_guard_bribe_yes_1.json` | Law barks | Bribe accepted | City guard |
| `lb_guard_bribe_no_1.json` | Law barks | Bribe refused (one in three) | City guard |
| `lb_guard_bribe_no_2.json` | Law barks | Bribe refused (one in three) | City guard |
| `lb_guard_unknown_1.json` | Law barks | A crime logged as an unknown person (recognition below 40%) | City guard |
| `lb_guard_watch_1.json` | Law barks | The day after an unknown-person crime, in that district | City guard |
| `lb_guard_clothes_1.json` | Law barks | Wearing clothes remembered from a crime, within 2 in-game days | City guard |
| `lb_witness_report_1.json` | Law barks | A witness runs to report | Townsperson |
| `lb_witness_report_2.json` | Law barks | A witness runs to report | Townsperson |
| `lb_witness_paid_1.json` | Law barks | The player pays a witness off | Townsperson |
| `lb_witness_scared_1.json` | Law barks | The player scares a witness off | Townsperson |
| `lb_townsfolk_l1_1.json` | Law barks | Level 1, passing a townsperson | Townsperson |
| `lb_townsfolk_l2_1.json` | Law barks | Level 2, the player runs past | Townsperson |
| `lb_townsfolk_l3_1.json` | Law barks | Level 3, townsfolk clear the street | Townsperson |
| `lb_townsfolk_l4_1.json` | Law barks | Level 4, the district bells ring | Townsperson |
| `lb_townsfolk_l5_1.json` | Law barks | Level 5, a townsperson recognises the player | Townsperson |
| `lb_townsfolk_dead_1.json` | Law barks | A citizen the player killed, the next day | Townsperson |
| `lb_townsfolk_dead_family_1.json` | Law barks | The family of a citizen the player killed, for 3 in-game days | Townsperson |
| `lb_house_retainer_l2_1.json` | Law barks | A crime on a House estate | House retainer |
| `lb_syndicate_debt_1.json` | Law barks | A level 1 or 2 crime on Syndicate turf | Syndicate collector |
| `lb_kings_guard_castle_1.json` | Law barks | Any crime in the Old Castle or the Council Hall (starts at level 3) | King's Guard |
| `lb_fire_brigade_help_1.json` | Law barks | The player helps put out a fire with Aqua | Fire brigade |
| `lb_fire_brigade_stop_1.json` | Law barks | The player gets in the brigade's way | Fire brigade |
| `lb_guard_honoured_1.json` | Law barks | Guard Standing honoured, a quiet street | City guard |
| `lb_guard_hostile_1.json` | Law barks | Guard Standing hostile, a quiet street | City guard |
| `lb_townsfolk_fame_good_1.json` | Law barks | Act 3 on, ws.fame good | Townsperson |
| `lb_townsfolk_fame_evil_1.json` | Law barks | Act 3 on, ws.fame evil | Townsperson |
| `lb_guard_coop_1.json` | Law barks | Co-op, both players seen together with one warrant | City guard |
