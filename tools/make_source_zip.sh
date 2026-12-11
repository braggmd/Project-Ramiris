#!/usr/bin/env bash
# Stability lane 12/11 (Oriid: "give me the source version so I can run it in my own Godot"). Builds a source zip of HEAD
# that opens in Godot 4.7.2 .NET as is: git archive of the commit, the real Git LFS clip models (art/anim) and the
# gitignored proxy art (art/proxy), plus RUN_IN_GODOT.md. No .godot/ cache, no build output, no logs.
#   tools/make_source_zip.sh [out_dir]      (default /mnt/project-files/v10-source)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${1:-/mnt/project-files/v10-source}"
SHA="$(git -C "$ROOT" rev-parse --short=7 HEAD)"
STAGE="$(mktemp -d)"/Ramiris_source_$SHA
mkdir -p "$STAGE" "$OUT"
git -C "$ROOT" archive HEAD | tar -x -C "$STAGE"
# LFS files in the archive are pointers when this clone skipped LFS: copy the working-tree files that are real
for f in $(git -C "$ROOT" lfs ls-files -n 2>/dev/null); do
  if [[ -f "$ROOT/$f" ]] && ! head -c 40 "$ROOT/$f" | grep -q "git-lfs"; then cp -f "$ROOT/$f" "$STAGE/$f"; fi
done
if [[ -d "$ROOT/art/proxy" ]]; then mkdir -p "$STAGE/art/proxy"; (cd "$ROOT/art/proxy" && find . -name "*.glb" -o -name "*.json" | cpio -pdm --quiet "$STAGE/art/proxy"); fi
# the clip models the proxy fetch also copies over art/anim (same files the Windows build used)
[[ -d "$ROOT/art/anim" ]] && for f in "$ROOT"/art/anim/*_anims.glb; do head -c 40 "$f" | grep -q "git-lfs" || cp -f "$f" "$STAGE/art/anim/"; done
printf 'namespace Remiris.Core;\n\n/// <summary>Written by tools/write_build_stamp.sh before each compile. Fallback when git is absent.</summary>\nstatic class BuildStampGenerated\n{\n    public const string Sha = "%s";\n}\n' "$SHA" > "$STAGE/scripts/Remiris/Core/BuildStamp.Generated.cs"
cp "$ROOT/tools/source_zip_README.md" "$STAGE/RUN_IN_GODOT.md"
left=$( (grep -rl "git-lfs.github.com" "$STAGE/art" 2>/dev/null || true) | wc -l)
if [[ "$left" -gt 0 ]]; then echo "warning: $left art files are still LFS pointers (run git lfs pull or tools/fetch_proxy_art.sh first)" >&2; fi
(cd "$(dirname "$STAGE")" && rm -f "$OUT/Ramiris_source_$SHA.zip" && zip -qr "$OUT/Ramiris_source_$SHA.zip" "Ramiris_source_$SHA")
rm -rf "$(dirname "$STAGE")"
ls -la "$OUT/Ramiris_source_$SHA.zip"
