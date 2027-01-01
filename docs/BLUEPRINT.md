# Gutrot blueprint

Gutrot is a working title. The project's codename is goon.bot; the real name
comes later and lives in one place, `PlayerSettings.productName` in `Make.cs`.

Status words: **DECIDED** came from the team. **SUGGESTED** is Claude's idea and
can be thrown out without asking why.

## The game in one breath

You are an orb that is its own mouth. You turn inside out to swallow. What you
swallow becomes a world inside you, which you can watch grow, and then have to
survive.

## Decided

- Unity, 3D, single player. No humans; every being is a concept creature.
- The creature: an orb that is its own mouth, with petal wings that are its lips.
  The petals regrow from its last meal.
- Must-have: you see the dungeon growing inside the orb as it eats.
- The belly world is generated from everything you have eaten. Every visit is
  different: a fight, a puzzle, or a place to cross. Animals turn into monsters.
- Eaten things give powers you use inside. Gains come in rarity tiers.
- Opening: a prelude that teaches the game, then an extravagant boss fight that
  you lose. The boss is the one who raised you.
- After the loss the game drops into a small, calm, cute beginning. From there
  it slowly gets darker and harder.
- Death: you burst, the world reshuffles, you keep one digested power and
  restart from your last growth stage. The power is drawn at random from the
  rarest tier you held in that life.
- Ending: great accomplishment and a sense of loss, overtaken by fulfilment.
- Never too easy to beat. Never loses the player in the first 20 to 60 minutes.
- Length: a full hour of real content, no padding (the jam minimum is 30 min).
- Look: starts as a lush, wet, luminous dusk. Daylight dies as the world rots,
  until only living things glow. (Concept A turning into concept D.)
- Lighting, camera and loop should all feel new.
- Target PC: RTX 4070 Ti. Must still run on an MX150 laptop with 16 GB RAM.
- Original work. Other games and shows are inspiration only.

## Suggested, not approved

- You lose the opening by pressing SWALLOW on the boss.
- The map is made of your own spilled guts.
- How long a meal rots sets its rarity.
- Beaten creatures can be spat out as allies.
- Living things inside you are the light source.
- The player stays the same size and the world shrinks, in about five stages.
- Belly rooms are assembled by rules from hand-made pieces.
- Foods have traits that react with each other. Start with 8 foods.
- Windows-only release. Replayable seeds and a stage-jump menu for testing.
- Sealed pods that only open when you spit something at them (slice 1 tries it).
- Belly variety comes from six traits that change how you move and fight (wet,
  sharp, alive, hot, heavy, hollow), not from more rooms.
- The whole loop should fit one uncut 35-second take, for the trailer.
- The opening loss triggers on the boss's health, not a timer.

## The loop

Eat outside -> watch rooms grow inside -> dive in and survive what you ate ->
come out with a power -> reach food you could not eat before.

## Slices

Each slice ends in something a person can play. It counts as done when the team
has played it, not when it compiles.

| # | Slice | Movie test (one sentence you can see) |
|---|---|---|
| 1 | Swallow and spit | A tiny orb turns inside out, gulps its way across a clearing, its belly fills with rooms, and it finally swallows the stone that was too big at the start. |
| 2 | The dive | The camera falls through the orb's skin and lands in the same rooms you watched grow. |
| 3 | Digest | You beat or solve the belly, gain one power with a rarity, and use it outside. |
| 4 | Burst | You die, burst, the world reshuffles, and you keep one power. |
| 5 | Prelude and the one who raised you | You learn by playing, fight something enormous, and lose. |
| 6 | The long dark | Stages get harder and darker up to the ending. |
| 7 | The ending | Triumph, loss, fulfilment, in the last ten seconds. |

Full game by 14 January. Polish, trailer and submission until 28 January.

## Slice 1 brief

**Riskiest question:** does one swallow feel good enough to do 500 times?

**In:** move, look, swallow, spit, growth, rooms appearing in the belly, a peek
view into the belly, one thing too big to eat, sealed pods, sound.

**Named cuts:** the dive, powers, rarity, enemies, death, saving, menus, final
art, music, story.

**How the swallow works**

1. Press: the front of the orb splits at a pole and its skin rolls back over
   itself until the inside is outside. The petals ride the rolling edge.
2. Hold: it breathes in. Food leans, lifts, then flies.
3. Contact: the skin snaps shut with a short freeze. A bulge travels inward.
4. The meal keeps falling, shrinks, lands in the belly and becomes a room.
5. Too big: it tugs and shivers and you are the one who gets pulled.

**One belly, one truth:** the rooms drawn in the orb come from `BellyMap`, a
plain data object. Slice 2 builds the walkable world from that same object, so
what you saw is where you land.

**Done when:** every answer on the playtest sheet is yes.

## Technical rules

- Gameplay rules live in plain C# with fast tests. Unity objects only show them.
- No physics engine in slice 1: ground height is one function.
- Everything random comes from one seed.
- Meshes, textures and sounds are made in code until the art direction is set.
- Budget: 60 fps at 1600 wide on the MX150.
