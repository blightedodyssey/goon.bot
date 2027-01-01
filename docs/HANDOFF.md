# Handoff, January 1, 15:10

For whoever picks this up with no memory of it. The goal, calendar and rules are in `BOARD.md`. The story is the owner's own and is not in this public repo: on the work computer it is the folder `gutrot-story/canon` beside this one. It outranks everything.

## Where it stands
- The dungeon is the game. A man with white hair and a violet petal cloak (the orb reborn) explores what the orb swallowed. Five dungeons: Tooth, Drop, Rib, Lamp, the one who raised you. Each has a boss.
- Rooms are paintings laid back onto plain 3D blocks. This works and runs at 60 fps.
- `tools/play.sh grey` starts the grey test room, `tools/play.sh` the painted arena: sprint, dodges, petal blink, guards, three weapons with their own moves, and his 26 painted moves. Newest snapshot: `dungeon-8-frames`.
- No sound at all until the owner says so. Music tests live outside this repo.
- Everything outside the dungeon (meadow, growth, hunger, prelude, ending) is from before, works, and waits for the story.

## Bottleneck
Gate 1 in `BOARD.md`: the owner plays the grey room for ten minutes and answers five questions. Any no is fixed before phase 2.

## Next slices, in this order
1. D1: swallow an attack, spit it back. Brief: `gutrot-deepseek/notes/3-feel.md`.
2. Tooth, rooms: `tooth_tower`, `tooth_boss` (blocks in `tools/rooms`). Walk them with heights read from `room.bytes`, doors between rooms, black-out between them.
3. Tooth, the boss: one body, parts break off, each part lost is an attack lost and a thing to use. Mouth-scar at the end.
4. Runs differ: what was eaten outside picks rooms, foes, traps and boss parts. Eaten littermates are rooms.
5. Drop, Rib, Lamp, the parent: same method, one rule each.
6. Story and ending around it. 7. Sound (not before January 2).

## The helpers (folders beside this one)
- **DeepSeek through OpenCode**, `gutrot-deepseek`: works in its own copy, `game/`. Write `briefs/N-name.md`, then run `./work.sh briefs/N-name.md`. It edits, builds, gets its errors back (four tries), runs tests, plays a bot, leaves pictures in `logs/N-name.jpg`. Good at wiring and filling in, weak at design: give it exact numbers. `snap.sh` keeps each clean build in `Builds/`.
- **Grok**, `gutrot-grok`: all painting, hard code. `room.sh NAME` paints, lines up, sharpens and installs a room. `foes.sh`, `art3.sh`: sprites. `style-rules.txt` is the look.
- **If Claude and Grok are both out:** DeepSeek does slices 2 and 4 with plain grey rooms (`tools/rooms/block.py` makes them), no boss design, no paintings. Anyone can paint over a `grey.png` later, with any picture tool, as long as no outline moves.

## Bringing a helper's work in
Look at its picture and its diff, copy only `Assets/Gutrot` code from its commit, check `git diff --cached` for home paths, commit, push branch `look`. Never let a helper write here directly.

## Known gaps
No Windows build since the dungeon began. The Intel chip runs the arena at about 40 fps. `Assets/Gutrot/Shell` is the owner's own settings menu work, not ours, not in git.

## Update 17:00: Claude stood down, Gemini orchestrates
- All jobs Claude started are stopped (Grok is out of usage). Nothing of Claude's is running.
- Unbuilt, untested code is committed only in the local copy `gutrot-deepseek/game`: 12-moves (Grok), 10-ground partial (DeepSeek). 11-join not started. Build and test before merging here.
- Cloud build file: `.github/workflows/unity-build.yml` (never run; needs the Unity licence secrets).
- Music: owner judged the first clips not good enough; other agents own music now. `opencode.json` and `AGENTS.md` in `gutrot-grok/out/music` are switched off (`.off`).
