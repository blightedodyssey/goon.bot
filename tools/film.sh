#!/usr/bin/env bash
# Films the showcase on the agent's own hidden desktop: numbered pictures, a contact sheet and an mp4.
# Usage: tools/film.sh [name] [more game arguments]
set -euo pipefail
cd "$(dirname "$0")/.."
name=${1:-showcase}; out=$PWD/Shots/$name; rm -rf "$out"; mkdir -p "$out"
omarchy agent computer launch prime-run timeout 500 "$PWD/Builds/linux/gutrot.x86_64" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -showcase -showcaseshots "$out" -logFile "$out/game.log" "${@:2}" > "$out/launch.log" 2>&1 &
for _ in $(seq 480); do sleep 1; [ -f "$out/1079.png" ] && break; done; sleep 2
grep -E 'Exception|rror|^  at Gutrot' "$out/game.log" | sort | uniq -c | head -12 || true
ls "$out"/[0-9]*.png | wc -l
case " $* " in *" -showcaseevery "*) exit 0;; esac
ffmpeg -loglevel error -y -framerate 30 -i "$out/%04d.png" -c:v libx264 -crf 18 -pix_fmt yuv420p "$out/$name.mp4" || true
