#!/usr/bin/env bash
# Local CI for Remiris (QA plan v1, systems thread 12/02, DRAFT). Runs the stages in order, keeps going after a
# failure, prints one line per stage and a summary, and exits non-zero if any stage failed.
#
#   tools/ci.sh                 quick: build, data, core, access, routes
#   tools/ci.sh --full          also the v5..v74 regression suites and the frame bench
#   tools/ci.sh --only routes   one stage (build always runs first): build data core access routes regress bench
#   GODOT=/path/to/godot tools/ci.sh    pick the Godot 4.7.2 mono binary (default: godot on PATH)
#   REMIRIS_CI_OUT=dir          where logs go (default: $TMPDIR/remiris-ci/<stamp>)
#
# Stages
#   build   dotnet build (headless Godot only loads the built assembly)
#   data    --validate-data: every data file, every systems self-test, the save fuzz (200 seeded saves)
#   core    scripts/dev/test.sh: the headless core-loop suite
#   access  --access-test: the accessibility tab checks
#   routes  --validate-data --qa-matrix: nine ending routes (family origin) + slice_v1 x three origins,
#           table in user://qa/matrix.txt, copied next to the logs
#   regress --v5 .. --v74 regression suites, one Godot run each (full only)
#   bench   --bench on every bench path; needs a display or a GPU, skipped headless (full only).
#           On a Steam Deck set SteamDeck=1 so the bench checks the Deck budget.
set -uo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
[[ -f scripts/dev/env.sh ]] && . scripts/dev/env.sh
GODOT="${GODOT:-godot}"
STAMP="$(date +%Y%m%d-%H%M%S)"
OUT="${REMIRIS_CI_OUT:-${TMPDIR:-/tmp}/remiris-ci/$STAMP}"
mkdir -p "$OUT"

FULL=0; ONLY=""
while [[ $# -gt 0 ]]; do
  case "$1" in
    --full) FULL=1 ;;
    --only) ONLY="$2"; shift ;;
    -h|--help) sed -n 2,22p "$0"; exit 0 ;;
    *) echo "unknown option $1" >&2; exit 2 ;;
  esac
  shift
done

declare -a NAMES=() RESULTS=()
FAILED=0

want() { [[ -z "$ONLY" || "$ONLY" == "$1" ]]; }
record() { NAMES+=("$1"); RESULTS+=("$2"); [[ "$2" == FAIL* ]] && FAILED=1; printf '%-8s %s\n' "$1" "$2"; }
godot_run() { # log, timeout seconds, args...
  local log="$1" t="$2"; shift 2
  timeout "$t" "$GODOT" --headless --path . "$@" >"$log" 2>&1
}
restore_stamp() { git checkout -q -- scripts/Remiris/Core/BuildStamp.Generated.cs RemirisTest.csproj 2>/dev/null || true; }

# ---- build (always)
if timeout 600 dotnet build -nologo -v q >"$OUT/build.log" 2>&1; then
  record build "ok ($(grep -cE 'warning' "$OUT/build.log" || true) warning lines)"
else
  record build "FAIL (see $OUT/build.log)"; restore_stamp
  echo "build failed; nothing else can run"; exit 1
fi
restore_stamp

# ---- data validators, systems self-tests, save fuzz
if want data; then
  if godot_run "$OUT/data.log" 600 -- --validate-data; then
    record data "ok: $(grep -m1 '\[data\] OK' "$OUT/data.log" | cut -c1-90)"
  else
    record data "FAIL: $(grep -c '\[data\] ' "$OUT/data.log") line(s), first: $(grep -m1 -E '\[data\] .*' "$OUT/data.log" | cut -c1-120)"
  fi
fi

# ---- core-loop suite
if want core; then
  if REMIRIS_TEST_LOG="$OUT/core.log" bash scripts/dev/test.sh >"$OUT/core.summary" 2>&1; then
    record core "ok: $(grep -m1 'pass=' "$OUT/core.summary")"
  else
    record core "FAIL: $(grep -m1 'pass=' "$OUT/core.summary" || echo 'no summary') (see $OUT/core.log)"
  fi
fi

# ---- accessibility
if want access; then
  if godot_run "$OUT/access.log" 300 --fixed-fps 60 -- --access-test; then record access ok
  else record access "FAIL (see $OUT/access.log)"; fi
fi

# ---- route bots
if want routes; then
  if godot_run "$OUT/routes.log" 1200 -- --validate-data --qa-matrix; then
    record routes "ok: $(grep -m1 '\[qa\] matrix' "$OUT/routes.log" | cut -c1-140)"
  else
    record routes "FAIL: $(grep -m1 'qa matrix:' "$OUT/routes.log" | cut -c1-140)"
  fi
  ud="$("$GODOT" --headless --path . --quit -- 2>/dev/null >/dev/null; echo "${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata")"
  m="$(find "$ud" -path '*qa/matrix.txt' -newer "$OUT/build.log" 2>/dev/null | head -1)"
  [[ -n "$m" ]] && cp "$m" "$OUT/matrix.txt"
fi

# ---- regression suites (full)
if [[ $FULL -eq 1 ]] && want regress || [[ "$ONLY" == regress ]]; then
  bad=()
  for v in v5 v51 v52 v53 v54 v55 v56 v57 v6 v61 v621 v624 v625 v626 v627 v628 v629 v6210 v70 v71 v72 v73 v74; do
    godot_run "$OUT/regress_$v.log" 600 --fixed-fps 60 -- "--$v" || bad+=("$v")
  done
  if [[ ${#bad[@]} -eq 0 ]]; then record regress "ok (23 suites)"; else record regress "FAIL: ${bad[*]}"; fi
fi

# ---- frame bench (full; needs a display)
if [[ $FULL -eq 1 ]] && want bench || [[ "$ONLY" == bench ]]; then
  if [[ -z "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
    record bench "skipped (no display; run on the PC or the Deck)"
  else
    if timeout 900 "$GODOT" --path . -- --bench="$OUT/bench" >"$OUT/bench.log" 2>&1; then
      over=$(grep -ho '"drawOverPc": *true' "$OUT"/bench/bench_*.json 2>/dev/null | wc -l)
      record bench "ok: $(grep -m1 '\[bench\] wrote' "$OUT/bench.log" | cut -c1-80); draw-call budget broken on $over path(s)"
    else record bench "FAIL (see $OUT/bench.log)"; fi
  fi
fi

echo
echo "== summary ($OUT)"
for i in "${!NAMES[@]}"; do printf '  %-8s %s\n' "${NAMES[$i]}" "${RESULTS[$i]}"; done
exit $FAILED
