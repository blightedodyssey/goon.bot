#!/usr/bin/env bash
# ./build.sh setup|test|linux|windows
# Each runs in its own mirror of the project, so "./build.sh test & ./build.sh linux & wait" works.
set -euo pipefail
cd "$(dirname "$0")"
UNITY=${UNITY:-$HOME/Unity/Hub/Editor/$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)/Editor/Unity}
mkdir -p Logs TestResults
what=${1:-linux}
log=$PWD/Logs/$what.log
start=$SECONDS
results=$PWD/TestResults/edit.xml
main=$PWD
project=$main
# SKIP="path ..." leaves unfinished folders out, e.g. SKIP="Assets/Gutrot/Shell" ./build.sh linux
mirror=$what; [ "$what" = setup ] && mirror=linux
project=${XDG_CACHE_HOME:-$HOME/.cache}/gutrot-$mirror
mkdir -p "$project"
exec 9>"Logs/$mirror.lock"
flock 9
if [ "$project" != "$main" ]; then
  [ -d "$project/Library" ] || cp -r --reflink=auto Library "$project/Library"
  skip=()
  for s in ${SKIP:-}; do skip+=(--exclude="/$s"); done
  rsync -a --delete --delete-excluded "${skip[@]}" Assets Packages ProjectSettings "$project/"
  [ "$what" = test ] && rm -f "$results" || true
fi
args=(-batchmode -projectPath "$project" -logFile "$log")
case $what in
  setup)   args+=(-quit -nographics -executeMethod Gutrot.EditorTools.Make.Setup) ;;
  linux)   args+=(-quit -buildTarget Linux64 -executeMethod Gutrot.EditorTools.Make.Linux) ;;
  windows) args+=(-quit -buildTarget Win64 -executeMethod Gutrot.EditorTools.Make.Windows) ;;
  test)    args+=(-nographics -runTests -testPlatform EditMode -testResults "$results") ;;
  *) echo "usage: $0 setup|test|linux|windows" >&2; exit 2 ;;
esac
export GUTROT_OUT=$main
ok=0
"$UNITY" "${args[@]}" || ok=$?
if [ "$project" != "$main" ]; then  # keep the ids Unity gave to new files
  rsync -a --ignore-existing --include='*/' --include='*.meta' --exclude='*' --prune-empty-dirs "$project/Assets" "$main/"
  if [ "$what" = setup ]; then rsync -a "${skip[@]}" "$project/Assets" "$project/ProjectSettings" "$main/"; fi
fi
grep -hE 'error CS[0-9]+|Shader error|^MAKE:' "$log" | sort -u | head -30 || true
if [ "$what" = test ] && [ -f TestResults/edit.xml ]; then
  grep -m1 -oE '<test-run [^>]*' TestResults/edit.xml | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A6 '<failure>' TestResults/edit.xml | grep -oE 'CDATA\[.*' | head -20 || true
fi
echo "$what: exit $ok, $((SECONDS - start))s"
exit $ok
