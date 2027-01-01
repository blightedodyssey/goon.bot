#!/usr/bin/env bash
# ./build.sh setup|test|linux|windows
# Tests run in their own mirror of the project, so "./build.sh test & ./build.sh linux & wait" works.
set -euo pipefail
cd "$(dirname "$0")"
UNITY=${UNITY:-$HOME/Unity/Hub/Editor/$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)/Editor/Unity}
mkdir -p Logs TestResults
what=${1:-linux}
log=$PWD/Logs/$what.log
start=$SECONDS
project=$PWD
results=$PWD/TestResults/edit.xml
lock=Logs/unity.lock
[ "$what" = test ] && lock=Logs/unity-test.lock
exec 9>"$lock"
flock 9
if [ "$what" = test ]; then
  project=${XDG_CACHE_HOME:-$HOME/.cache}/gutrot-test
  mkdir -p "$project"
  [ -d "$project/Library" ] || cp -r --reflink=auto Library "$project/Library"
  rsync -a --delete Assets Packages ProjectSettings "$project/"
  rm -f "$results"
fi
args=(-batchmode -projectPath "$project" -logFile "$log")
case $what in
  setup)   args+=(-quit -nographics -executeMethod Gutrot.EditorTools.Make.Setup) ;;
  linux)   args+=(-quit -buildTarget Linux64 -executeMethod Gutrot.EditorTools.Make.Linux) ;;
  windows) args+=(-quit -buildTarget Win64 -executeMethod Gutrot.EditorTools.Make.Windows) ;;
  test)    args+=(-nographics -runTests -testPlatform EditMode -testResults "$results") ;;
  *) echo "usage: $0 setup|test|linux|windows" >&2; exit 2 ;;
esac
ok=0
"$UNITY" "${args[@]}" || ok=$?
grep -hE 'error CS[0-9]+|Shader error|^MAKE:' "$log" | sort -u | head -30 || true
if [ "$what" = test ] && [ -f TestResults/edit.xml ]; then
  grep -m1 -oE '<test-run [^>]*' TestResults/edit.xml | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A6 '<failure>' TestResults/edit.xml | grep -oE 'CDATA\[.*' | head -20 || true
fi
echo "$what: exit $ok, $((SECONDS - start))s"
exit $ok
