#!/usr/bin/env bash
# v9 art swap (DRAFT, art thread): unpack the proxy models the game wears in place of the greybox.
# Since 2027-01-01 the models are in git (Git LFS), so a normal clone needs only `git lfs pull`. This script is for putting in a newer set.
# Give this the art set as a folder or as the Drive zip:
#   tools/fetch_proxy_art.sh                                   # project files art/models/ (default below)
#   tools/fetch_proxy_art.sh /path/to/models                   # a folder with cast/ weapons/ foes/ keepers/ bosses/ wildlife/ pieces/ anim/
#   tools/fetch_proxy_art.sh ramiris_proxy_models_v6_DRAFT.zip # the zip from the Drive art folder
# It fills res://art/proxy/ (gitignored) and refreshes the clip models (player, foes, cast, Keepers, wildlife) in res://art/anim/ (combat's, Git LFS).
# Then run: godot --headless --path . --import
# Without art/proxy/ (or with -- --greybox, or REMIRIS_GREYBOX=1) the game stays greybox.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${1:-${REMIRIS_ART_SRC:-/mnt/project-files/art/models}}"
TMP=""
if [[ -f "$SRC" && "$SRC" == *.zip ]]; then
  TMP="$(mktemp -d)"; unzip -q "$SRC" -d "$TMP"; SRC="$TMP"
fi
if [[ ! -d "$SRC/cast" ]]; then echo "no art set at $SRC (expected cast/, weapons/, pieces/, anim/ ...)" >&2; exit 1; fi
DST="$ROOT/art/proxy"
mkdir -p "$DST"
for d in cast weapons foes keepers bosses wildlife pieces anim armour; do
  [[ -d "$SRC/$d" ]] || continue
  mkdir -p "$DST/$d"
  cp -f "$SRC/$d"/*.glb "$DST/$d/" 2>/dev/null || true
done
cp -f "$SRC"/anim/*.json "$DST/anim/" 2>/dev/null || true
# townsfolk (art 12/04): anim/folk/tf_<place>_<job>_<a|b>_anims.glb, proxy only (LivingBodies)
if [[ -d "$SRC/anim/folk" ]]; then mkdir -p "$DST/anim/folk"; cp -f "$SRC"/anim/folk/*.glb "$DST/anim/folk/"; fi
[[ -f "$SRC/manifest.json" ]] && cp -f "$SRC/manifest.json" "$DST/"
# combat's clip models (art/anim/, data/anim/clips.json): same files, kept in step
mkdir -p "$ROOT/art/anim"
for f in "$SRC"/anim/*_anims.glb; do [[ -f "$f" ]] && cp -f "$f" "$ROOT/art/anim/"; done
n=$(find "$DST" -name '*.glb' | wc -l)
[[ -n "$TMP" ]] && rm -rf "$TMP"
echo "proxy art: $n .glb in art/proxy/. Now run: godot --headless --path . --import"
