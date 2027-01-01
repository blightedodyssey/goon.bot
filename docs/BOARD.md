# Bottleneck board

**The one thing limiting us now:** only bots have played the whole game. Nobody knows yet
if it is fun, fair, or an hour long.
**So the next effort goes to:** live tests by people. Until then: an independent audit and a Windows build.

| Ready to test | Sheet | Run |
|---|---|---|
| Slice 1: swallow and spit | [PLAYTEST.md](PLAYTEST.md) | `tools/play.sh slice-2 -slice 1 -seed 5` |
| Slice 2: the dive | [PLAYTEST2.md](PLAYTEST2.md) | `tools/play.sh slice-2 -seed 7` |
| Slice 3: powers | [PLAYTEST3.md](PLAYTEST3.md) | `tools/play.sh slice-3 -seed 21` |
| Slice 4: hunters and the burst | [PLAYTEST4.md](PLAYTEST4.md) | `tools/play.sh slice-4 -seed 42` |
| Slice 5: the one who raised you | [PLAYTEST5.md](PLAYTEST5.md) | `tools/play.sh slice-5 -seed 7` |
| Slice 6: the long dark | [PLAYTEST6.md](PLAYTEST6.md) | `tools/play.sh slice-6 -seed 3 -prelude 0` |
| Slice 7: the ending | [PLAYTEST7.md](PLAYTEST7.md) | `tools/play.sh slice-7 -seed 75 -prelude 0 -evening 5` |

| Next | Waiting behind it |
|---|---|
| Live tests, audit, Windows build | Menus, saving, music, polish |

**Not now:** menus, saving, settings, music, final art, Windows packaging, trailer.

**Rule:** building goes on while tests wait. Every slice keeps a build that runs, its own
sheet and a seed. A "no" on any sheet goes to the front of the line.
