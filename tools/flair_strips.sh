#!/usr/bin/env bash
# Turn the --powers flair frames into one strip and one slow GIF per power, plus a page with all of them.
#   tools/flair_strips.sh [SHOTS_DIR] [OUT_DIR]
# Frames come from: xvfb-run -a godot --rendering-driver vulkan --path . res://tests/screenshots.tscn -- --no-capture --powers
# (use Vulkan: GPU particles do not draw under opengl3 on a headless box). Needs ImageMagick (montage, convert).
set -euo pipefail
shots="${1:-$(find "$HOME/.local/share/godot/app_userdata" -maxdepth 2 -type d -name shots_powers | head -n 1)}"
out="$(realpath -m "${2:-flair_out}")"
mkdir -p "$out"
cd "$shots"
i=1
for p in pyre hoarfrost volt aqua thrum draw dawnlight; do
  name="$(tr '[:lower:]' '[:upper:]' <<<"${p:0:1}")${p:1}"
  montage -label "1 circle opens" "${p}_flair_1.png" -label "2 half charge" "${p}_flair_2.png" -label "3 full charge" "${p}_flair_3.png" \
    -label "4 release flash" "${p}_flair_4.png" -label "5 in flight" "${p}_flair_5.png" -label "6 lands + world" "${p}_flair_6.png" \
    -tile 6x1 -geometry 320x360+3+3 -background '#15171c' -fill '#e8e4da' -pointsize 15 -title "$name" "$out/${i}_${p}_strip.jpg"
  convert -delay 70 -loop 0 "${p}_flair_1.png" -delay 55 "${p}_flair_2.png" "${p}_flair_3.png" -delay 45 "${p}_flair_4.png" \
    -delay 80 "${p}_flair_5.png" -delay 140 "${p}_flair_6.png" -resize 480x540 -layers Optimize -colors 160 "$out/${i}_${p}.gif"
  i=$((i + 1))
done
cd "$out" && montage [1-7]_*_strip.jpg -tile 1x7 -geometry 1400x+0+4 -background '#15171c' 0_all_powers.jpg
echo "strips and gifs in $out"
