# Prologue and Act 1: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `pro_origin_family.json` | sc_p_01 | New game, Loving family origin, at the front door before the Festival | The parent's name from the origin |
| `pro_origin_orphan.json` | sc_p_01 | New game, Orphan origin, in the shelter yard | Shelter kid |
| `pro_origin_escaped.json` | sc_p_01 | New game, Escaped slave origin, in the hiding room | none (narration card) |
| `pro_ring_friend.json` | sc_p_02 | Entering the plaza from the west spoke street | Tam (a friend, any origin) |
| `pro_ring_lamp.json` | sc_p_02 | Talking to the lamp-tender by the halo stair, before the speech | Lamp-tender |
| `pro_stall_tag.json` | sc_p_02 | At the stall rows, when the tag children call over | Stall kid |
| `pro_bell_game.json` | sc_p_02 | At the bell post by the stall rows | Stall keeper |
| `pro_ring_guard.json` | sc_p_02 | Walking near the Dais before the speech | King's Guard |
| `pro_ring_stall.json` | sc_p_02 | Looking at the moon near the stalls | Stall keeper |
| `pro_speech.json` | sc_p_03 | The speech cutscene, triggered by entering the crawl-gap under the Dais; sets fest.heard_speech | Cassius, the Cult, narration |
| `pro_cascade.json` | sc_p_04 | As the grates open and the crowd breaks | Crowd |
| `pro_hooded.json` | sc_p_05 | Right after the Cascade starts, when the player hides near the stalls | Hooded child |
| `pro_lamp_row.json` | Escape, the lamp row | Entering the west spoke street as the south lamps go out | Guard on a balcony |
| `pro_bell_alley.json` | Escape, the bell alley | Entering the bell alley | Narration |
| `pro_spine_call.json` | Escape, the Spine street | Entering the Spine street | Guard on the wall |
| `pro_spare.json` | sc_p_06 | Passing the collapsed stall on the way to the Citadel approach | Cult runner |
| `pro_bell_miss.json` | sc_p_02 | Bell game, after the third miss | Stall keeper |
| `pro_run_crowd.json` | sc_p_04 | Cascade run, 2 s after control returns | Crowd |
| `pro_run_east.json` | sc_p_04 | Cascade run, 4 s after control returns, from the Guard at the west spoke mouth | King's Guard |
| `pro_lamp_row_lit.json` | Escape, the lamp row | On the lit side for 3 s with a Thrall near, once | Guard on a balcony |
| `pro_grab_free.json` | Escape, the blind corner | When the child breaks free of the grab | Voice at a window |
| `pro_spare_wait.json` | sc_p_06 | Near the runner for 12 s with no action, once | Cult runner |
| `pro_spare_lift.json` | sc_p_06 | At 1 s of the lift hold | Cult runner |
| `pro_lockdown_gate.json` | sc_p_07 | The Lockdown gate room, after the Citadel stair cutscene | Gate Guard, then Katrina |
| `pro_stair.json` | sc_p_07 | The cutscene at the Citadel approach after the Pack Hunter bite | Armoured man (Wade, unnamed), then Katrina |
| `a1_door_brin.json` | sc_1_01 | Lockdown Day 1, at Brin Calder's door | Brin Calder |
| `a1_door_pell.json` | sc_1_01 | Lockdown Day 1, at Esen Pell's door | Esen Pell |
| `a1_door_rook.json` | sc_1_01 | Lockdown Day 1, at Rook Vane's door | Rook Vane |
| `a1_door_tovik.json` | sc_1_01 | Lockdown Day 1, at Tovik Reed's door (night only; the hidden fourth door) | Tovik Reed |
| `a1_plaza_word.json` | sc_1_02 | Lockdown, Day 1 or 2, at the plaza edge | Neighbour |
| `a1_plaza_word_test.json` | sc_1_02 | Carrying the medicine through the plaza, only if the promise medicine_neighbor is open | Buyer |
| `a1_varn_hall.json` | sc_1_03 | Lockdown, visiting the relief hall in Warrenrow | Ysolde Varn |
| `a1_skip_brin.json` | sc_1_04 | The time skip, if household.brin | Brin Calder |
| `a1_skip_pell.json` | sc_1_04 | The time skip, if household.pell | Esen Pell |
| `a1_skip_rook.json` | sc_1_04 | The time skip, if household.rook | Rook Vane |
| `a1_skip_tovik.json` | sc_1_04 | The time skip, if household.tovik | Tovik Reed |
| `a1_job_brin.json` | sc_1_05 | Teen job start, Brin's household, at the Muster Stair; the runner child line plays at the first crowd | Brin Calder |
| `a1_job_brin_pay.json` | sc_1_05 | Back at the north post with the message delivered | Muster sergeant |
| `a1_job_pell.json` | sc_1_05 | Teen job start, if household.pell, at Pell's door; the clerk's boy line plays at the Inkward foot | Esen Pell |
| `a1_job_pell_pay.json` | sc_1_05 | Back at Pell's door with the ledger delivered | Tax clerk |
| `a1_job_rook.json` | sc_1_05 | Teen job start, if household.rook, in Rook's back room; refusing switches to the fish run (same wage step) | Rook Vane |
| `a1_job_rook_pay.json` | sc_1_05 | Back in Rook's back room with the parcel (or the fish money) | Rook Vane |
| `a1_job_tovik.json` | sc_1_05 | Teen job start, if household.tovik, at the night door after curfew. Patrols are out: walk him through the shadows, shrine to shrine | Tovik Reed |
| `a1_job_tovik_pay.json` | sc_1_05 | At the green door with the old man home | Old man's daughter |
| `a1_job_warned.json` | sc_1_05 | The first warrant 1 during the teen job | King's Guard |
| `a1_job_shrine.json` | sc_1_05 | The first crystal shrine the teen reaches (its keeper is the Festival's lamp-tender, grown older) | Shrine-keeper |
| `a1_awaken.json` | sc_1_06 | The Awakening at the temple, after the teen job | Temple keeper |
| `a1_chandler_lamps.json` | sc_1_08 | After Pyre is cleared, passing the new lamps in the lower Ring | Mathilde Saur |
| `a1_named_brin.json` | sc_1_09 | After Pyre, at home, if household.brin | Brin Calder |
| `a1_named_pell.json` | sc_1_09 | After Pyre, at home, if household.pell | Esen Pell |
| `a1_named_rook.json` | sc_1_09 | After Pyre, at home, if household.rook | Rook Vane |
| `a1_named_tovik.json` | sc_1_09 | After Pyre, at home, if household.tovik | Tovik Reed |
| `a1_named_none.json` | sc_1_09 | After Pyre, at home, if household.none | Shelter elder |
| `a1_frost_guide.json` | sc_1_10 | Entering the Ice Dungeon | Frozen guide |
| `a1_frost_bottom.json` | sc_1_10 | After the Rime Bride falls, at the bottom of the Ice Dungeon | Frozen guide (voice) |
| `a1_saiya_stall.json` | sc_1_11 | Open world, at Saiya's stall on her first seeded stop | Saiya |
| `a1_choke2_brin.json` | sc_1_12 | Start of the Second Cascade, if household.brin | Brin Calder |
| `a1_choke2_pell.json` | sc_1_12 | Start of the Second Cascade, if household.pell | Esen Pell |
| `a1_choke2_rook.json` | sc_1_12 | Start of the Second Cascade, if household.rook | Rook Vane |
| `a1_choke2_tovik.json` | sc_1_12 | Start of the Second Cascade, if household.tovik | Tovik Reed |
| `a1_choke2_none.json` | sc_1_12 | Start of the Second Cascade, if household.none | Shelter elder |
| `a1_choke2_moment.json` | sc_1_12 | Mid Choke 2, when the Warden's line forms | The household parent, or Shelter elder |
