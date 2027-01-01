#!/usr/bin/env bash
# Quick look at the showcase: one picture every second of film, as one sheet. tools/look.sh [name] [more game arguments]
cd "$(dirname "$0")/.." || exit 1
tools/film.sh "${1:-look}" -showcaseevery 15 "${@:2}" 2>&1 | grep -v "GL_"
cd "Shots/${1:-look}" && montage $(for i in 0060 0135 0165 0195 0225 0270 0360 0450 0540 0615 0690 0750 0810 0870 0945 1065; do [ -f $i.png ] && echo $i.png; done) -resize 800x -tile 4x -geometry +4+4 sheet.jpg
