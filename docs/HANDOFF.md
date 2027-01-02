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

## Update January 2, 03:50: `10-ground` + 512 MiB fix landed on `look` & `cloud-build`
- **Current tip of `look` & `cloud-build`:** `f8e144f` (builds cleanly locally on Unity `6000.7.1f1` for both Windows and Linux; `244/244` EditMode tests pass).
- **Fixed & merged:**
  - `9aaf8b3`: fixed `Ring` constructor call in `Assets/Gutrot/Tests/AudioBusTests.cs` (`new Ring(1, false)`).
  - `f8e144f`: landed `10-ground` (5 grey Tooth room models `tooth_{aqueduct,gate,kitchen,ladder,nursery}`, `IGround`, `RoomBook`, `RoomGround`, `WalkRoomView` + mouth-curtain door transitions, `-dungeon walk`, `F7`/`F8` grid overlay, `WalkPilot`, and 6 `RoomGroundTests` — all 8 rooms pass door-to-door reachability in 15–38 ms) while preserving `AudioBus`/`AudioManager` hooks in `DungeonPlay.cs`.
  - `f8e144f`: fixed `JAM_RULES.md` 512 MiB per-file violation in `Assets/Gutrot/Editor/PaintImport.cs` (`GetVersion() => 3`, `man_*` `npotScale = ToNearest` + `maxTextureSize = 512`, `Compressed` + Crunch Q75). Windows build verified: `resources.assets.resS` = `429.01 MiB` (`<= 512 MiB`), unpacked `537.00 MiB` (`<= 2 GiB`), Deflate-6 ZIP `227.51 MiB` (`<= 512 MiB`), `192` files (`<= 10,000`). Both `StandaloneWindows64` and `StandaloneLinux64` succeed with `0` errors.
- **Held (`12-moves`):** Audited `1fa78c3` in `gutrot-deepseek/game` (Quaternius UAL 1 & 2, CC0, ~44 MiB raw). Do **not** merge raw `1fa78c3`: it had 4× `CS0119` shadowing errors, `MoveImport.cs` using `OnPreprocessModel()` instead of `OnPreprocessAnimation()`, a `WeaponMesh()` `int[48]` index crash (needs `72`), per-frame GC in `Springs()`, dead `OnAnimatorIK`, and `BodyView.Max = 48` silently dropping 42/44 clips from `ual2.fbx` (needs `Max = 128` or filtering to `MoveBook`). Held until ready to swap the painted cards for a rigged body (`Hero.fbx` + `Arm*.fbx`).
- **GitHub Actions cloud CI (`unity-build.yml`):** Still blocked on runner license activation (`Machine bindings don't match` for a workstation `.ulf`). `unity-activation.yml` on `cloud-activation` (`a43e139`) now generates a runner-bound `.alf` (`Unity_v6000.7.1f1.alf`); to enable cloud CI later, either exchange that `.alf` at Unity's manual activation page in a regular browser or switch CI to a password-based Unity ID (non-social login, 2FA off). Local Unity `6000.7.1f1` builds and EditMode tests work offline with zero sign-in.
- **Next up:**
  1. `11-join` (connect the rooms from `RoomBook` into a playable dungeon run with foes and doors).
  2. Live GPU playtest of `-dungeon walk` and Gate 1 grey room.
  3. Decide whether to wire `Hero.fbx` / `Arm*.fbx` / `Foe*.fbx` / `BossTooth.fbx` directly or land the fixed `12-moves` animation layer first.
