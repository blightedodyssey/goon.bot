# Bottleneck board

**The one thing limiting us now:** the game has no reason yet. Nobody knows who you are,
what you lost or what you are growing towards.
**So the next effort goes to:** slice 5, the prelude and the boss who raised you.

| Ready to test | Sheet | Run |
|---|---|---|
| Slice 1: swallow and spit | [PLAYTEST.md](PLAYTEST.md) | `tools/play.sh slice-2 -slice 1 -seed 5` |
| Slice 2: the dive | [PLAYTEST2.md](PLAYTEST2.md) | `tools/play.sh slice-2 -seed 7` |
| Slice 3: powers | [PLAYTEST3.md](PLAYTEST3.md) | `tools/play.sh slice-3 -seed 21` |
| Slice 4: hunters and the burst | [PLAYTEST4.md](PLAYTEST4.md) | `tools/play.sh slice-4 -seed 42` |

| Next | Waiting behind it |
|---|---|
| Slice 5: prelude and boss | The long dark, the ending |

**Not now:** menus, saving, settings, music, final art, Windows packaging, trailer.

**Rule:** building goes on while tests wait. Every slice keeps a build that runs, its own
sheet and a seed. A "no" on any sheet goes to the front of the line.
