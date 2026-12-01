#!/usr/bin/env bash
# Headless core-loop suite.
#   scripts/dev/test.sh                 full suite
#   scripts/dev/test.sh --tag <name>    checks with that tag (combat, powers, saves, ...)
#   scripts/dev/test.sh <name>          same as --tag <name>
#   scripts/dev/test.sh -- --v6-only    extra Godot user args after --
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"
# shellcheck disable=SC1091
. "$(dirname "$0")/env.sh"

if ! command -v godot >/dev/null 2>&1 || ! command -v dotnet >/dev/null 2>&1; then
  echo "godot or dotnet is not on PATH. Run: bash scripts/dev/setup.sh" >&2
  exit 127
fi

# Headless Godot loads the built assembly; it does not compile C# itself.
dotnet build RemirisTest.sln --nologo -v q

extra=()
if [[ $# -eq 0 ]]; then
  :
elif [[ "$1" == "--" ]]; then
  extra=("$@")
elif [[ "$1" == "--tag" ]]; then
  if [[ $# -lt 2 ]]; then
    echo "usage: scripts/dev/test.sh --tag <name>" >&2
    exit 2
  fi
  extra=(-- --tag "$2")
else
  extra=(-- --tag "$1")
fi

log="${REMIRIS_TEST_LOG:-${TMPDIR:-/tmp}/remiris-test.log}"
start=$(date +%s)
set +e
godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn "${extra[@]}" >"$log" 2>&1
code=$?
set -e
end=$(date +%s)

echo "log=$log"
echo "elapsed_sec=$((end - start)) exit=$code"
if grep -E 'CORE LOOP TEST:' "$log" >/dev/null 2>&1; then
  grep -E 'CORE LOOP TEST:' "$log" | tail -n 1
fi
pass=$(grep -c '\[PASS\]' "$log" || true)
fail=$(grep -c '\[FAIL\]' "$log" || true)
errors=$(grep -cE '(^| )ERROR:' "$log" || true)
echo "pass=$pass fail=$fail error_lines=$errors"
exit "$code"
