#!/usr/bin/env bash
# The two packaged games: Windows (to give away) and Linux (the same package, to prove it here with a bot).
#   scripts/dev/export_builds.sh [OUTDIR=/tmp/ramiris_builds]
# Needs the export templates (scripts/dev/setup.sh) and the models in art/proxy/ (tools/fetch_proxy_art.sh). Don't run it beside the
# test suite: both use the same compiled files. Replaces OUTDIR/windows and OUTDIR/linux.
set -euo pipefail
cd "$(dirname "$0")/../.."
. scripts/dev/env.sh
out="${1:-/tmp/ramiris_builds}"; rm -rf "$out/windows" "$out/linux"; mkdir -p "$out/windows" "$out/linux"
[ -d art/proxy/cast ] || echo "WARNING: no models in art/proxy/, people will be plain grey figures"
bash tools/write_build_stamp.sh
godot --headless --path . --export-release "Windows Desktop" "$out/windows/RemirisCoreLoopTest.exe" > "$out/windows.log" 2>&1
godot --headless --path . --export-release "Linux" "$out/linux/RemirisCoreLoopTest.x86_64" > "$out/linux.log" 2>&1
git checkout -- scripts/Remiris/Core/BuildStamp.Generated.cs
ls -la "$out/windows" "$out/linux" | grep -E "exe|pck|x86_64"
