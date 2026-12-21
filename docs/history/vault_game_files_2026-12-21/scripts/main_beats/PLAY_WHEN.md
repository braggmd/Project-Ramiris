# Main quest fills from the audit: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `mb_mender_face.json` | sc_2_10 | On reaching the sickbed row in the lab's outer room (cult.mender_lab) | Narration |
| `mb_mender_tank.json` | sc_2_10 | When the player moves toward him at the sickbed | Narration |
| `mb_preview.json` | sc_2_12 | Entering the Preview Chamber | Narration |
| `mb_preview_flood.json` | sc_2_12 | When the flood starts in the Preview Chamber | Narration |
| `mb_preview_done.json` | sc_2_12 | Solving the Preview Chamber | Narration |
| `mb_choke3_assault.json` | sc_2_14 | Choke 3 start, on the gate wall | Narration |
| `mb_choke3_moment.json` | sc_2_14 | Choke 3, as the assault reaches the gate | Guard captain |
| `mb_choke3_warden.json` | sc_2_14 | The first sight of the Warden in Choke 3 | Narration |
| `mb_choke3_hulk.json` | sc_2_14 | Breaking the Warden in Choke 3 | Narration |
| `mb_choke3_rhen.json` | sc_2_14 | Choke 3 start with Rhen in the party | Rhen |
| `mb_vaults_in.json` | sc_3_02 | Entering the first of the three vaults (vault.key held) | Narration |
| `mb_vault_veil.json` | sc_3_02 | Entering the Whispering Veil | Narration |
| `mb_vault_sunscar.json` | sc_3_02 | Entering the Sunscar Depths | Narration |
| `mb_vault_mire.json` | sc_3_02 | Entering the Abyssal Mire | Narration |
| `mb_vaults_out.json` | sc_3_02 | Leaving the third vault | Narration |
| `mb_vaults_kaelin.json` | sc_3_02 | Entering the first vault with Kaelin in the party | Kaelin |
| `mb_lattice.json` | sc_3_11 | Entering the Lattice after sc_3_01 (vault.key held) | Narration |
| `mb_lattice_choice.json` | sc_3_11 | Before the last Lattice quest (the Warrior or Soldier choice is in its quest) | Lattice clerk |
| `mb_clock_hunts.json` | sc_4_03 | Act 4, the Clock starts (clock.on), if any priest lives | Narration |
| `mb_clock_almoner.json` | sc_4_03 | Reaching the almoner's Clock site, if campaign.priest.dead.almoner and campaign.priest.spared.almoner are both unset | Ysolde Varn, the Almoner |
| `mb_clock_shepherd.json` | sc_4_03 | Reaching the shepherd's Clock site, if campaign.priest.dead.shepherd and campaign.priest.spared.shepherd are both unset | Radomir Kessel, the Shepherd |
| `mb_clock_mender.json` | sc_4_03 | Reaching the mender's Clock site, if campaign.priest.dead.mender and campaign.priest.spared.mender are both unset | Baltasar Ondrák, the Mender |
| `mb_clock_reader.json` | sc_4_03 | Reaching the reader's Clock site, if campaign.priest.dead.reader and campaign.priest.spared.reader are both unset | Konstantin Ruhl, the Reader |
| `mb_clock_chandler.json` | sc_4_03 | Reaching the chandler's Clock site, if campaign.priest.dead.chandler and campaign.priest.spared.chandler are both unset | Mathilde Saur, the Chandler |
| `mb_clock_kneel.json` | sc_4_03 | At the Clock start, once, if any campaign.priest.spared.* is set | Narration |
| `mb_pressure.json` | sc_4_04 | Act 4, the first district the infection reaches | Narration |
| `mb_pressure_clean.json` | sc_4_04 | The first infected street cleared | Narration |
| `mb_saiya_clock_2.json` | sc_3_05 | When the monastery clock reaches stage 2, if neither the run nor the fall has happened | Saiya |
| `mb_saiya_clock_3.json` | sc_3_05 | When the monastery clock reaches stage 3, if neither the run nor the fall has happened | Saiya |
| `mb_saiya_clock_4.json` | sc_3_05 | When the monastery clock reaches stage 4, if neither the run nor the fall has happened | Saiya |
| `mb_saiya_saved.json` | sc_3_05 | Reaching the monastery before stage 4 runs out (saiya.monastery_early) | Narration |
| `mb_saiya_late.json` | sc_3_05 | Reaching the monastery after stage 4 has run out | Narration |
| `mb_rebuild.json` | sc_e_06 | Epilogue, after the other Epilogue scenes; the Ring rebuild hub opens | Narration |
| `mb_last_image_ended.json` | sc_e_06 | The last image, if ws.ending=best | Narration |
| `mb_last_image_sealed.json` | sc_e_06 | The last image, if ws.ending is set and is not best | Narration |
