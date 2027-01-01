#!/usr/bin/env bash
# Starts a build many times in the same world and compares the words on screen. Usage: tools/starts.sh [times] [build]
# Every start must show the same letters: one that differs had broken text.
set -euo pipefail
cd "$(dirname "$0")/.."
times=${1:-20} game=$PWD/Builds/${2:-linux}/gutrot.x86_64 out=$PWD/Shots/starts
rm -rf "$out"; mkdir -p "$out"
for n in $(seq "$times"); do
  d=$out/$n; mkdir "$d"
  omarchy agent computer launch timeout 60 "$game" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 \
    -pilot 3 -seed 12 -shots "$d" -every 1 -logFile "$d/log" > /dev/null 2>&1 &
  for _ in $(seq 40); do sleep 1; if grep -q '^PILOT: done' "$d/log" 2>/dev/null; then break; fi; done
  first=$(ls "$d"/0*.png | head -1)
  # The world number in the corner is on every picture. It is the same letters in the same place each time.
  magick "$first" -crop 90x24+20+868 +repage "$d/corner.png"
  magick "$d/corner.png" -colorspace Gray -threshold 50% "$d/ink.png"
done
bad=0
for n in $(seq "$times"); do
  ink=$(magick "$out/$n/ink.png" -format '%[fx:int(mean*w*h)]' info:)
  diff=$(compare -metric AE "$out/1/ink.png" "$out/$n/ink.png" null: 2>&1 || true); diff=${diff%% *}
  log=$(grep -ciE 'text system|no letters|exception' "$out/$n/log" || true)
  [ "$ink" -gt 20 ] && [ "$diff" -lt 30 ] && [ "$log" = 0 ] || { bad=$((bad + 1)); echo "start $n: ink $ink, differs by $diff, complaints $log"; }
done
magick montage "$out"/*/corner.png -resize 300% -tile 5x -geometry +6+6 "$out/words.png"
echo "$times starts, $bad bad"
