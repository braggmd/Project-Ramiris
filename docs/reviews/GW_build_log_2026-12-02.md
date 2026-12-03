# GW build log, 2026-12-02

Branch: `cursor/v9-slice-1-review-75d1` (the review branch, continued). Base of the review: `5f421cb`. Nothing was pushed to `claude/*`, `main`, PR #10, or PR #12.

## Step 1. SL-6 hand-merge of patches 0024 and 0025

DONE. Commit is the one that adds this section's first code (see the tip after the push).

`0024` applied with `git apply` except `BlockoutScene.cs`, which was merged by hand: two shadow cascades on the world sun, the draw-call census, and the batched-box keys on the perf dictionary. `0025` then applied except the same file. The hand edit adds `SliceSpawn["festival"] = "shelter_cots"` and the named-spawn teleport after the level start.

Fresh `dotnet build --nologo -v q`: succeeded, 5 pre-existing warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag levels`: `pass=34 fail=0` in 7 seconds, exit 0. Includes `levels (Rabbit Folk valley)` and `levels (Festival in the slice run)`.

Oriid can see, once a level is launched with `--level=festival` or `--level=rabbit_valley`: the Festival course has the three origin starts and the Lockdown gate hand-off, and the valley has the Warrenkin gate, Nim's run, and the outer runs. The campaign still starts on talk cards. That is SL-1.

## Step 2. CR-1 stamina gate

DONE earlier on this same branch, commit `1ea51a4`. Sprint, dodge, and swings do not spend or refuse. The stamina bar stays hidden. Heat, sludge, carry weight, and Long Breath still use the pool.

Fresh suite that covers it: `bash scripts/dev/test.sh` after that commit, `pass=917 fail=0`, exit 0, 5 warnings, 0 errors. Not rebuilt in this step because the files did not change again.
