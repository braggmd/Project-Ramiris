#!/usr/bin/env bash
# The full test suite, split over several processes so it finishes sooner: the untagged checks in one,
# the powers checks in one, the other tags in PARTS more.
#   scripts/dev/suite_split.sh [PARTS=2] [OUTDIR=/tmp/suite]
# Prints each part's count and every failure. A failure that only a loaded machine gives (chem CPU p99) or that needs an earlier
# tag's leftovers is run again alone, by its tag, before it is believed.
set -uo pipefail
cd "$(dirname "$0")/../.."
. scripts/dev/env.sh
parts="${1:-2}"; out="${2:-/tmp/suite}"; mkdir -p "$out"; rm -f "$out"/part_*.log
mapfile -t tags < <(grep -ohE 'TagOn\("[A-Za-z0-9_]+"\)' scripts/Remiris/Tests/CoreLoopTestV6.cs $(ls scripts/Remiris/Tests/*.cs | grep -v TestV6.cs) | sed 's/.*"\(.*\)".*/\1/' | awk '!s[$0]++')
most=4   # processes at once: the rest wait for a free place
run() { XDG_DATA_HOME="$out/data_$1" godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn -- "${@:2}" > "$out/part_$1.log" 2>&1; }
run legacy --legacy-only &
# "powers", "hud" and what follows them run the practice-yard checks, which want a fresh yard (a long run before them leaves it
# without its dummies), so they get their own process
# "breakin" and what follows it are long bot rounds that need nothing from before them: cut into three more processes
last=(hud); rest=(); late=(); past=0
for t in "${tags[@]}"; do
  [ "$t" = powers ] && past=1
  [ "$t" = hud ] && continue
  [ "$t" = breakin ] && past=2
  if [ "$past" = 2 ]; then late+=("$t"); elif [ "$past" = 1 ]; then last+=("$t"); else rest+=("$t"); fi
done
tags=("${rest[@]}"); n=${#tags[@]}
run powers --tag "$(IFS=,; echo "${last[*]}")" &
for ((p = 0; p < parts; p++)); do
  from=$((n * p / parts)); to=$((n * (p + 1) / parts))
  run "$p" --tag "$(IFS=,; echo "${tags[*]:from:to-from}")" &
done
n=${#late[@]}
for ((p = 0; p < 3; p++)); do
  while [ "$(jobs -rp | wc -l)" -ge "$most" ]; do sleep 2; done
  from=$((n * p / 3)); to=$((n * (p + 1) / 3))
  run "late$p" --tag "$(IFS=,; echo "${late[*]:from:to-from}")" &
done
wait
for f in "$out"/part_*.log; do echo "$(basename "$f"): $(grep -ac '^\[PASS\]' "$f") passed, $(grep -ac '^\[FAIL\]' "$f") failed, $(grep -ac 'CORE LOOP TEST' "$f") finished"; done
for f in "$out"/part_*.log; do grep -aq 'CORE LOOP TEST' "$f" || { echo "NOT RUN TO THE END: $f"; died=1; }; done
[ "${died:-0}" = 0 ] || { grep -ah '^\[FAIL\]' "$out"/part_*.log; exit 1; }
grep -ah '^\[FAIL\]' "$out"/part_*.log || { echo "all green"; exit 0; }
[ "$(grep -ac '^\[FAIL\]' "$out/part_legacy.log")" = 0 ] || exit 1
bad=0
for t in $(grep -ah '^\[FAIL\]' "$out"/part_[0-9pl]*.log | grep -oE '\[[a-z0-9_]+\] ::' | tr -d '[]: ' | sort -u); do
  run "again_$t" --tag "$t"; f="$out/part_again_$t.log"
  echo "alone, $t: $(grep -ac '^\[PASS\]' "$f") passed, $(grep -ac '^\[FAIL\]' "$f") failed"
  grep -a 'CORE LOOP TEST' "$f" | grep -q ', 0 failed' || bad=1
done
exit $bad
