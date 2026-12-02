#!/usr/bin/env bash
# Take one picture of the running game, with no screen attached. For people on a server and for AI agents.
#   scripts/dev/shot.sh OUT.png [SECONDS] [game args...]
# Examples:
#   scripts/dev/shot.sh /tmp/act3.png 6 --chapter=3
#   scripts/dev/shot.sh /tmp/speech.png 9 --cutscene=festival_speech
#   scripts/dev/shot.sh /tmp/trial.png 5 --trial=2
# Also writes OUT.json beside the picture: the game state at that moment (docs/dev/STATE_DUMP.md).
# Needs xvfb-run (apt-get install xvfb). On a desktop, run the game with "-- --shot=OUT.png" instead.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"
# shellcheck disable=SC1091
. "$(dirname "$0")/env.sh"
if [[ $# -lt 1 ]]; then sed -n '2,10p' "$0" >&2; exit 2; fi
out="$(realpath -m "$1")"; shift
secs="${1:-3}"; if [[ $# -gt 0 ]]; then shift; fi
if ! command -v xvfb-run >/dev/null 2>&1; then echo "xvfb-run is missing. Install it: apt-get install xvfb" >&2; exit 127; fi
[[ "${SKIP_BUILD:-0}" == "1" ]] || dotnet build RemirisTest.sln --nologo -v q >/dev/null
log="${TMPDIR:-/tmp}/remiris-shot.log"
set +e
timeout "${SHOT_TIMEOUT:-120}" xvfb-run -a -s "-screen 0 ${SHOT_SIZE:-1280x720}x24" \
  godot --path . --rendering-driver opengl3 --resolution "${SHOT_SIZE:-1280x720}" -- \
  "--shot=$out" "--shot-after=$secs" "--dump-state=${out%.png}.json" "--dump-after=$secs" "$@" >"$log" 2>&1
code=$?
set -e
grep -E '^\[(shot|state)\]' "$log" || true
if [[ ! -s "$out" ]]; then echo "no picture written (exit=$code). Log: $log" >&2; exit 1; fi
echo "picture=$out state=${out%.png}.json"
