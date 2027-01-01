#!/usr/bin/env bash
# Play a kept build:  tools/play.sh [build] [extra arguments]     e.g. tools/play.sh slice-2 -seed 7
# Uses the faster graphics chip when the laptop has two.
set -euo pipefail
cd "$(dirname "$0")/.."
build=${1:-linux}; shift || true
run=(); command -v prime-run >/dev/null && run=(prime-run)
exec "${run[@]}" "Builds/$build/gutrot.x86_64" "$@"
