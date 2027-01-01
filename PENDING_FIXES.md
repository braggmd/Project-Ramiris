# Pending fixes

What is open at the pause of 2027-01-01. The list of 12/16 that stood here before is in git history; nearly all of it was built since. Older
held-branch notes are in `docs/history/PENDING_FIXES_v7_held_branches.md`. Reasons and next steps: `HANDOVER.md` and the vault notes it names.

## Faults, known and not fixed
- **The House champion's duel never ends** (encounter `enc_sq_faction_houses`, a side quest). Cause and two possible fixes: vault
  `systems/Side_fight_tuning_v1_OPTION.md`.
- **The engine's sound mixer can crash** in sped-up runs (bots, tests). Never seen at normal speed. Run that part again alone.
- **The Thunderhoof** hunt takes an average bot two to four tries, a little too hard.
- The `--slice-bot` morning run sticks on the soup hall's west wall.

## Thin or unfinished
- The streets: two to six people within 30 m by day, and small events in the lanes are rare.
- 339 of 375 lane houses can't be entered. Some labyrinth pieces (sap-glass, bells, Keeper stones) are plain blocks.
- About 200 sounds are made tones waiting for recordings (`data/audio/replace_list.csv`).
- Nearly all words, names, looks and numbers are Claude's drafts. No person has played most of Chapters 2 to 5.

## Test noise
- `chapters`, `levels` and perhaps others expect what earlier tags set up, so an odd choice of tags can fail where the full suite
  passes. `suite_split.sh` runs each failed tag again alone: a tag that passes there is fine.
- anim, castanim and lefthand fail when `art/anim/*.glb` are Git LFS pointers: run `git lfs pull`.
- `openai` (enc_2_01), the chemistry CPU check, `pack` and `fightsample` sometimes fail on a loaded machine and pass alone.
- `dotnet format --verify` fails on about 100 older files.
