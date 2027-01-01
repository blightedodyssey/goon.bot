#!/usr/bin/env bash
# Play a kept build:  tools/play.sh [build] [extra arguments]     e.g. tools/play.sh look-2 -seed 7. With nothing: the newest dungeon
# Uses the faster graphics chip when the laptop has two.
set -euo pipefail
cd "$(dirname "$0")/.."
build=${1:-dungeon}; shift || true
room=1; if [ "$build" = grey ]; then room=grey; build=dungeon; fi   # tools/play.sh grey: the test room
# "dungeon" is the newest kept snapshot of the dungeon
if [ "$build" = dungeon ]; then build=$(ls -td Builds/dungeon-* | head -1); build=${build#Builds/}; fi
case $build in dungeon-*) set -- -dungeon $room "$@" ;; esac
echo "Playing $build"
run=(); command -v prime-run >/dev/null && run=(prime-run)
# While someone plays, the helpers' heavy work holds its breath, or the game stutters.
quiet() { pkill "-$1" -f 'projectPath .*gutrot-(linux|test|setup)' || true; pkill "-$1" -f 'blender .*rooms/block.py' || true; }
trap 'quiet CONT' EXIT
quiet STOP
"${run[@]}" "Builds/$build/gutrot.x86_64" "$@"
