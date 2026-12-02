#!/usr/bin/env bash
# Print the game state as JSON after a few seconds of running. Headless: no screen or GPU needed.
#   scripts/dev/state.sh [SECONDS] [game args...]
# Examples:
#   scripts/dev/state.sh 4 --chapter=2.1               state a few seconds into Act 2
#   scripts/dev/state.sh 60 --chapter=1.1 --campaign-bot   let the bot play from Act 1 for a minute
# Field list: docs/dev/STATE_DUMP.md.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"
# shellcheck disable=SC1091
. "$(dirname "$0")/env.sh"
secs="${1:-2}"; if [[ $# -gt 0 ]]; then shift; fi
[[ "${SKIP_BUILD:-0}" == "1" ]] || dotnet build RemirisTest.sln --nologo -v q >/dev/null
out="$(mktemp --suffix=.json)"
log="${TMPDIR:-/tmp}/remiris-state.log"
set +e
timeout "$((${secs%.*} + 90))" godot --headless --path . --fixed-fps 60 -- "--dump-state=$out" "--dump-after=$secs" "$@" >"$log" 2>&1
set -e
if [[ ! -s "$out" ]]; then echo "no state written. Log: $log" >&2; exit 1; fi
cat "$out"; echo
rm -f "$out"
