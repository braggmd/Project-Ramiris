# GW build log, 2026-12-02

Branch: `cursor/v9-slice-1-review-75d1` (the review branch, continued). Base of the review: `5f421cb`. Nothing was pushed to `claude/*`, `main`, PR #10, or PR #12.

## Step 1. SL-6 hand-merge of patches 0024 and 0025

DONE. Commit `9c32a61`.

`0024` applied with `git apply` except `BlockoutScene.cs`, which was merged by hand: two shadow cascades on the world sun, the draw-call census, and the batched-box keys on the perf dictionary. `0025` then applied except the same file. The hand edit adds `SliceSpawn["festival"] = "shelter_cots"` and the named-spawn teleport after the level start.

Fresh `dotnet build --nologo -v q`: succeeded, 5 pre-existing warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag levels`: `pass=34 fail=0` in 7 seconds, exit 0. Includes `levels (Rabbit Folk valley)` and `levels (Festival in the slice run)`.

Oriid can see, once a level is launched with `--level=festival` or `--level=rabbit_valley`: the Festival course has the three origin starts and the Lockdown gate hand-off, and the valley has the Warrenkin gate, Nim's run, and the outer runs. The campaign still starts on talk cards. That is SL-1.

## Step 7. SL-4 slice check, then CR-3

SL-4 DONE. At the end of a quest run the game prints:

```
[slice] reached=yes forced=1
[slice] q_lab_pyre: labyrinth.pyre.echo
```

That line showed up in `bash scripts/dev/test.sh --tag campaign` (`pass=23 fail=0`, exit 0). The one forced step is the Pyre Echo flag on a headless skip, and the line names the quest. There is no `scene.pro_*` and no `course.fest.*` in the list. `dotnet build`: succeeded, 5 warnings, 0 errors.

CR-3 SKIPPED. `ThrallKind.Basic` is the def id `thrall`, a Thrall of the Unknown (`EnemyAI.cs:176-179`). Beast Tribes are a different canon entry (`data/lore/glossary.json:461-464`). `Morale.cs` was not changed.

## Step 8. SL-5 screenshots

PARTIAL. One headless frame of the slice opening was captured: the player is in the origin room, the objective reads "Get to the Festival before the horn.", and the help panel is up. A full picture per walkthrough step was not taken. The shot tool can render one moment at a time, and grey-box work still waits on Oriid's go. No new code.

## Step 6. SL-3 route switch for gating and wards (OPTION)

DONE, and flagged. A route file may set `"gating"` and `"wards"`. Absent means off. `data/tests/routes/slice_v1.json` sets both true, so the slice Oriid launches still seals powers until a labyrinth is cleared and still puts wards on the Keeper. A chapter run with no route file keeps today's behaviour: gating on, and wards follow `WardsInCampaign` (still true). The queue's C1 asked for both defaults off even on a chapter run. That was not shipped, because it would turn the Keeper ward off for the Act tests and for any chapter start. The switch is in place for routes. It is OPTION until Duke logs Oriid's words.

Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=23 fail=0`, exit 0.
`dotnet build`: succeeded, 5 warnings, 0 errors.

## Step 5. SL-2 Pyre Echo follow

DONE. `pyre_r6` echo has `"follow": true`. The walker holds at the end of the path until the player is within `Constants.EchoFollowMeters` (4, PROTOTYPE). Then it fades and sets `labyrinth.pyre.echo`. On start it plays the existing `lab_pyre_echo` line, or `lab_pyre_echo_burned` when `pyre_store_burned` is set, and `Dialogue.Ended` fires. A headless skip still forces the flag and lists it. A person standing in the room is not force-closed while that is the only open check.

Fresh `bash scripts/dev/test.sh --tag levels`: `pass=36 fail=0`, exit 0.
Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=22 fail=0`, exit 0.
`dotnet build`: succeeded, 5 warnings, 0 errors.

Oriid can see: in room six the pale figure waits at the bridge until you walk up to him, then fades. The plaque condition is the same flag.

## Step 4. SL-1 Festival course in the quest run

DONE. A slice route opens the Festival course at the origin's start mark. Course talks play as scenes. When the course ends, the player is placed at `shelter_cots`. `--quest-skip-to` past the prologue does not leave a Festival level up, and the player reaches the Pyre entry. A skip steps the course beat by beat so a headless run can finish it. Use is not held, so the spare is not taken.

Fresh `dotnet build --nologo -v q`: succeeded, 5 warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=22 fail=0`, exit 0, 10 seconds.

Oriid can see, with `godot --path . -- --chapter=1.1 --quest-campaign`: the run starts on the Festival course at the family flat (or the origin already stored), and a skip or a finished course lands in the shelter. The talk cards for the prologue are replaced while the course is up. Act 1 rooms and the Pyre labyrinth still follow.

## Step 3. DD-1 room return point

DONE. `Blockout.Track` calls `SetReturnPoint` with the room entry when the room changes (`Blockout.cs`, the room-change branch). Pits still use `Blockout.Respawn`. Campaign fights still use `RespawnAt` at the fight start.

Fresh `dotnet build --nologo -v q`: succeeded, 5 warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag levels`: `pass=35 fail=0`, exit 0, 7 seconds. The new check is "a death in pyre_r2 through pyre_r6 lands within 2 m of that room's entry".

Oriid can see: die in a Pyre room that is not the Keeper fight and wake at that room's door. The Keeper fight still restarts the fight.

## Step 2. CR-1 stamina gate

DONE earlier on this same branch, commit `1ea51a4`. Sprint, dodge, and swings do not spend or refuse. The stamina bar stays hidden. Heat, sludge, carry weight, and Long Breath still use the pool.

Fresh suite that covers it: `bash scripts/dev/test.sh` after that commit, `pass=917 fail=0`, exit 0, 5 warnings, 0 errors. Not rebuilt in this step because the files did not change again.
