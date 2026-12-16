#!/usr/bin/env bash
# One command to run before you hand work over. Ends with a single RESULT line that a person or an AI agent can read.
#   scripts/dev/check.sh              build, format check, data check, then the tags for the files you changed
#   scripts/dev/check.sh quick        build + format check + data check only (about a minute)
#   scripts/dev/check.sh data         data check only: cutscene files, story overrides, writing rules
#   scripts/dev/check.sh full         everything, with the full suite (about four minutes)
#   scripts/dev/check.sh TAG [TAG..]  build + format + data, then just those test tags (campaign, devtools, lockdown, ...)
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"
# shellcheck disable=SC1091
. "$(dirname "$0")/env.sh"
mode="${1:-auto}"
build=skip; format=skip; data=skip; tests=skip; detail=""

run_data() {
  if godot --headless --path . -- --validate-data >/tmp/remiris-data.log 2>&1; then data=ok; else data=FAIL; fi
  grep -E '^\[data\]|\[data\]' /tmp/remiris-data.log | sed 's/^.*\[data\]/[data]/' | head -20
}

if [[ "$mode" != "data" ]]; then
  if dotnet build RemirisTest.sln --nologo -v q >/tmp/remiris-build.log 2>&1; then build=ok; else build=FAIL; grep -E ' error ' /tmp/remiris-build.log | sort -u | head -10; fi
  if [[ "$build" == ok ]]; then
    if dotnet format RemirisTest.sln --verify-no-changes >/tmp/remiris-format.log 2>&1; then format=ok; else format=FAIL; head -5 /tmp/remiris-format.log; echo "fix with: dotnet format RemirisTest.sln"; fi
  fi
else
  dotnet build RemirisTest.sln --nologo -v q >/tmp/remiris-build.log 2>&1 && build=ok || build=FAIL
fi
[[ "$build" == ok ]] && run_data

tags=()
case "$mode" in
  quick|data) ;;
  full) tags=("__full__") ;;
  auto)
    # pick tags from the files that differ from the last commit
    changed="$(git status --porcelain | awk '{print $NF}' | grep -v '\.uid$' || true)"
    grep -qE 'Story/|data/(cutscenes|story)/|Debug/DevTools' <<<"$changed" && tags+=(campaign devtools lockdown)
    grep -qE 'AI/'      <<<"$changed" && tags+=(ai)
    grep -qE 'PowerSync|CastPoses|EnemyAIPowers|HumanRig' <<<"$changed" && tags+=(powersync)
    grep -qE 'PowerFlair|PowerAura|FoeFlair|AquaBubble|EnemyAIFeel|EmbodiedRemiris|PyreCasts|PowerLook|HumanRig|WeatherFlair|KeeperFlair|StairFlair|KeeperArena|EndingSpots|VfxDirector|SkyDriver' <<<"$changed" && tags+=(flair powers1210)
    grep -qE 'HumanRig|SkinnedBody|CoreLoopTestBodyFeel' <<<"$changed" && tags+=(bodyfeel human rigclips)   # 12/16 body feel: the jank meter
    grep -qE 'EnemyCaster|PlayerAfflictions' <<<"$changed" && tags+=(foecast)
    grep -qE 'Combat/'  <<<"$changed" && tags+=(combat)
    grep -qE 'Combat/|Feedback/|EnemyAIFeel|EnemyAIFightFeel|EnemyPosture|EnemyMoves|PlayerControllerStyles|PlayerControllerV57' <<<"$changed" && tags+=(fightfeel)
    grep -qE 'UI/'      <<<"$changed" && tags+=(hud debug)
    grep -qE 'RemirisCamera|LockOn|HudArcs|RemirisHudSurvey|PlayerControllerLook' <<<"$changed" && tags+=(camhud camsmooth campolish)
    grep -qE 'Core/Save' <<<"$changed" && tags+=(saves)
    grep -qE 'Audio/|audio/sfx|tools/audio|ElementAudio' <<<"$changed" && tags+=(soundrt soundpass soundfeel)
    ;;
  *) tags=("$@") ;;
esac

if [[ "$build" == ok && ${#tags[@]} -gt 0 ]]; then
  tests=ok
  for t in $(printf '%s\n' "${tags[@]}" | awk '!seen[$0]++'); do
    if [[ "$t" == "__full__" ]]; then out="$(bash scripts/dev/test.sh 2>&1 | tail -1)"; t=full
    else out="$(bash scripts/dev/test.sh --tag "$t" 2>&1 | tail -1)"; fi
    detail+=" $t[$out]"
    grep -q 'fail=0' <<<"$out" || { tests=FAIL; grep -hE '^\[FAIL\]' tests/last_v6_results.txt tests/last_test_results.txt 2>/dev/null | sort -u | head -10; }
    grep -q 'pass=0 ' <<<"$out" && { tests=FAIL; echo "tag '$t' ran no checks (wrong tag name?)"; }
  done
fi

verdict=PASS
for r in "$build" "$format" "$data" "$tests"; do [[ "$r" == FAIL ]] && verdict=FAIL; done
echo "RESULT: $verdict build=$build format=$format data=$data tests=$tests$detail"
[[ "$verdict" == PASS ]]
