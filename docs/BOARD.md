# Bottleneck board

**The one thing limiting us now:** it is not fun yet. First live test (look-2): the look passes, but the belly is
lifeless, its rooms are all alike, and swallowing has no depth.
**So the next effort goes to:** one large belly room where everything flows, grows, burns and reacts, and a new
generator for the whole belly. Then depth for swallow and spit, then a living meadow. Length waits behind fun.

| Ready to test | Sheet | Run |
|---|---|---|
| **Start here: the whole game, painted** | [PLAYTEST8.md](PLAYTEST8.md) | `tools/play.sh look-2` |
| Slice 1: swallow and spit | [PLAYTEST.md](PLAYTEST.md) | `tools/play.sh slice-2 -slice 1 -seed 5` |
| Slice 2: the dive | [PLAYTEST2.md](PLAYTEST2.md) | `tools/play.sh slice-2 -seed 7` |
| Slice 3: powers | [PLAYTEST3.md](PLAYTEST3.md) | `tools/play.sh slice-3 -seed 21` |
| Slice 4: hunters and the burst | [PLAYTEST4.md](PLAYTEST4.md) | `tools/play.sh slice-4 -seed 42` |
| Slice 5: the one who raised you | [PLAYTEST5.md](PLAYTEST5.md) | `tools/play.sh slice-5 -seed 7` |
| Slice 6: the long dark | [PLAYTEST6.md](PLAYTEST6.md) | `tools/play.sh slice-6 -seed 3 -prelude 0` |
| Slice 7: the ending | [PLAYTEST7.md](PLAYTEST7.md) | `tools/play.sh slice-7 -seed 75 -prelude 0 -evening 5` |
| Slice 9: it wakes up inside | [PLAYTEST9.md](PLAYTEST9.md) | `tools/play.sh slice-9 -prelude 0 -size 2.3 -evening 1` |
| Slice 10: saving | [PLAYTEST10.md](PLAYTEST10.md) | `tools/play.sh slice-10` |
| Slice 11: three newcomers | [PLAYTEST11.md](PLAYTEST11.md) | `tools/play.sh slice-11 -prelude 0 -seed 127 -evening 2 -belly 7` |

| Next | Waiting behind it |
|---|---|
| New creatures and rooms | Settings menu (written, parked), music, polish |

**Not now:** giant beasts ([slice 14](SLICE14_BRIEF.md)), menus, saving, settings, music, final art, Windows packaging, trailer.

**Rule:** building goes on while tests wait. Every slice keeps a build that runs, its own
sheet and a seed. A "no" on any sheet goes to the front of the line.

**Decided after the first live test:** the belly is seen from a tilted camera above, densely built from oversized
things you swallowed, with our own layouts. You are not the orb in there. Who goes in is the owner's choice (pending).

## The goal
A finished game of 1 to 3 hours that is never the same twice and worth playing again after the ending. Every feature answers three questions: does it help finish the game, does it look like the paintings, does it make the next run different?

What changes each run: what you ate outside decides which rooms, creatures and traps the dungeon is made of; the boss is fused from those same creatures, so its parts and attacks differ; the weapons you find; the power you keep after death. What changes after the ending: it has to open something new, not only repeat harder.

## The calendar
Complete and rough by January 15, polish, fixes and testing until January 28. Until the 15th nothing gets polished that is not in the way.

| Days | Done when |
|---|---|
| Jan 1 to 3 | One arena fight that is fun |
| Jan 4 to 6 | Dungeon 1 playable from first room to boss |
| Jan 7 to 11 | Dungeons 2 to 5, one every day or so |
| Jan 12 to 13 | The outside feeds the dungeons, story and ending in |
| Jan 14 to 15 | Whole game playable start to finish, what opens after the ending |

## How work is cut
Hard things go in atomic slices: one movie test, named cuts, a ten-minute yes/no sheet, riskiest idea first. Everything else goes out in one big batch. Hard right now: how the fight feels, the fused boss, joining rooms so that no two dungeons are alike. Batch: room paintings, props, creatures two to twenty, sounds, menus.

**Slice D1, the arena.** Movie test: he swallows a charging slate beast, spits it back as a rolling stone and it bowls over the other two. Named cuts: no loot, no doors to other rooms, no boss, three weapons only. Any "no" gets fixed first: Is he fun to move with nobody around? Did you see every hit coming? Did you swallow something on purpose? Did a hit feel heavy? Did you restart without thinking?
