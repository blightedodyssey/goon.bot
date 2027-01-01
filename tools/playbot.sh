#!/usr/bin/env bash
# Bot plays the Linux build and takes pictures, on the agent's own hidden desktop so nothing pops up.
# Usage: tools/playbot.sh [seconds] [seed] [rot, or - for the evening's own] [dives] [more game arguments]. Runs on both graphics chips at once.
set -euo pipefail
cd "$(dirname "$0")/.."
secs=${1:-45} seed=${2:-3} rot=${3:--} dives=${4:-0} more=(${@:5})
[ "$rot" = - ] || more+=(-rot "$rot")
game=$PWD/Builds/linux/gutrot.x86_64
out=$PWD/Shots/bot-$seed
rm -rf "$out"; mkdir -p "$out"
start() { # chip-prefix log extra...
  local pre=$1 log=$2; shift 2
  local cmd=($pre timeout $((secs + 100)) "$game" -screen-fullscreen 0 -screen-width 1600 -screen-height 900
    -pilot "$secs" -dives "$dives" -logFile "$log" "${more[@]}" "$@")
  omarchy agent computer launch "${cmd[@]}" > "$log.launch" 2>&1 &
}
start "prime-run" "$out/mx150.log" -seed "$seed" -shots "$out" -every ${EVERY:-2}
start "" "$out/intel.log" -seed "$((seed + 1))" -shots "$out/intel" -every 9
for _ in $(seq $((secs + 100))); do
  sleep 1
  [ "$(cat "$out"/*.log 2>/dev/null | grep -c '^PILOT: done')" = 2 ] && break
done
grep -hE '^PILOT|Exception|Shader .*(error|unsupported)|^  at Gutrot' "$out"/*.log | sort | uniq -c | head -20 || true
montage "$out"/0*.png -resize 640x -tile 4x -geometry +4+4 "$out/sheet.jpg"
echo "$out/sheet.jpg"
