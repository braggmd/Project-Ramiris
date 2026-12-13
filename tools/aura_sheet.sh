#!/usr/bin/env bash
# 12/13 flair round 3: lays out the --auras shots like Oriid's L1-L3 draft: one row per depth (Spill, Flood, Brim),
# one column per power plus Shadow, labelled. Needs ImageMagick. Usage: tools/aura_sheet.sh <out_dir>
# Shots first: VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json xvfb-run -a -s "-screen 0 480x720x24" \
#   godot --rendering-driver vulkan --path . res://tests/screenshots.tscn -- --no-capture --auras
set -euo pipefail
out="${1:?out dir}"
mkdir -p "$out"
src="$(find "$HOME/.local/share/godot/app_userdata" -maxdepth 2 -type d -name shots_auras | head -1)"
[ -n "$src" ] || { echo "no shots_auras folder: run --auras first"; exit 1; }
names=(Pyre Hoarfrost Volt Aqua Thrum Draw Dawnlight Shadow)
tmp="$(mktemp -d)"
for d in a_spill b_flood c_brim; do
  i=0
  for f in "$src"/*_"$d".png; do
    convert "$f" -crop 480x620+0+40 -resize 240x310 -background '#141218' -fill '#E8DCC8' -font DejaVu-Sans -pointsize 15 \
      label:"${names[$i]}" -gravity center -append "$tmp/${d}_$i.png"
    i=$((i + 1))
  done
  label=$(case $d in a_spill) echo "Spill (depth 1)";; b_flood) echo "Flood (depth 3)";; c_brim) echo "Brim (depth 4)";; esac)
  montage "$tmp/${d}"_*.png -tile 8x1 -geometry +2+2 -background '#141218' "$tmp/row_$d.png"
  convert "$tmp/row_$d.png" -background '#141218' -fill '#F2CF78' -font DejaVu-Sans -pointsize 20 -gravity north \
    -splice 0x34 -gravity northwest -annotate +12+6 "$label" "$tmp/row_$d.png"
  cp "$tmp/row_$d.png" "$out/aura_row_$d.jpg"
done
convert "$tmp"/row_a_spill.png "$tmp"/row_b_flood.png "$tmp"/row_c_brim.png -append -quality 88 "$out/aura_sheet_v1.jpg"
rm -rf "$tmp"
echo "wrote $out/aura_sheet_v1.jpg"
