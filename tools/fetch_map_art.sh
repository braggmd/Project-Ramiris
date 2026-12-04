#!/usr/bin/env bash
# Map sheet art (DRAFT, art thread): copies the hand-drawn map sheet, fog paper and icons into res://art/ui/map/.
# They are Git LFS-sized binaries that live in project files (and Drive) until they are pushed with LFS.
#   tools/fetch_map_art.sh [/mnt/project-files/v9-map/art]
# Then run: godot --headless --path . --import
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${1:-${REMIRIS_MAP_ART_SRC:-/mnt/project-files/v9-map/art}}"
[[ -f "$SRC/map_sheet_2048.png" ]] || { echo "no map art at $SRC" >&2; exit 1; }
mkdir -p "$ROOT/art/ui/map/icons"
cp -f "$SRC/map_sheet_2048.png" "$SRC/map_fog_1024.png" "$ROOT/art/ui/map/"
cp -f "$SRC"/icons/*.png "$ROOT/art/ui/map/icons/"
echo "map art: $(find "$ROOT/art/ui/map" -name '*.png' | wc -l) png in art/ui/map/. Now run: godot --headless --path . --import"
