#!/usr/bin/env bash
# A bot plays a packaged game from New Game to the credits, 20 to 50 minutes of real time.
#   scripts/dev/whole_game_bot.sh LINUX_DIR [SEED=21] [SKILL=0.6] [UNTIL=__finished] [more game flags]
# LINUX_DIR is the linux folder from export_builds.sh. Skill 0.6 is an average player, 1.0 never slips. The same seed gives the same run.
# UNTIL=quest.main_sc_1_08.done plays only the opening (about 2.5 minutes): do that on every package before giving it away.
# Writes bot_SEED.json (report) and bot_SEED.log beside LINUX_DIR, and the game's own log in LINUX_DIR/logs/.
set -uo pipefail
dir="$(cd "$1" && pwd)"; seed="${2:-21}"; skill="${3:-0.6}"; until="${4:-__finished}"; shift $(( $# < 4 ? $# : 4 ))
out="$(dirname "$dir")"; cd "$dir"; chmod +x ./RemirisCoreLoopTest.x86_64
XDG_DATA_HOME="$(mktemp -d)" ./RemirisCoreLoopTest.x86_64 --headless --fixed-fps 60 -- --new-game --origin=family \
  --fight-bot="$out/bot_$seed.json" --fight-bot-until="$until" --fight-bot-seconds=14000 --fight-bot-hunts --ending-way=auto \
  --fight-bot-skill="$skill" --fight-bot-seed="$seed" "$@" > "$out/bot_$seed.log" 2>&1
grep -aE '^\[fight-bot\] (chapter|died|done)' "$out/bot_$seed.log" | cut -c1-170 | awk '!s[$0]++'
echo "faults in the log (want 0): $(grep -acE 'xception|is null' "$out/bot_$seed.log")"
