using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Gutrot.Tests
{
    public class BellyMapTests
    {
        static readonly int Kinds = Enum.GetValues(typeof(FoodKind)).Length;

        static Morsel RandomMeal(Random random) =>
            new Morsel((FoodKind)random.Next(Kinds), 0.1f + (float)random.NextDouble() * 2f);

        static string Describe(BellyMap map) =>
            string.Join("|", map.Rooms.Select(r => $"{r.Cell.Q},{r.Cell.R},{r.Kind},{r.Level},{r.Seed},{r.Doors}"));

        static BellyMap Fill(int seed, int meals, int mealSeed)
        {
            var map = new BellyMap(seed);
            var random = new Random(mealSeed);
            for (int i = 0; i < meals; i++) map.Add(RandomMeal(random), out _);
            return map;
        }

        static void AssertSound(BellyMap map, string when)
        {
            var cells = new HashSet<Hex>();
            foreach (Room room in map.Rooms)
            {
                if (!cells.Add(room.Cell)) Assert.Fail($"{when}: two rooms in one cell");
                if (room.Cell.Ring > BellyMap.Rings) Assert.Fail($"{when}: room outside the belly");
                if (room.Level < 1) Assert.Fail($"{when}: room level {room.Level}");
                if (!ReferenceEquals(map.At(room.Cell), room)) Assert.Fail($"{when}: At() disagrees with Rooms");
                if ((room.Doors & ~0b111111) != 0) Assert.Fail($"{when}: door bits {room.Doors}");
                for (int side = 0; side < 6; side++)
                {
                    if ((room.Doors >> side & 1) == 0) continue;
                    Room next = map.At(room.Cell.Step(side));
                    if (next == null) Assert.Fail($"{when}: door into nothing");
                    if ((next.Doors >> (side + 3) % 6 & 1) == 0) Assert.Fail($"{when}: one-way door");
                }
            }
            if (map.Rooms.Count == 0) return;

            var seen = new HashSet<Hex> { map.Rooms[0].Cell };
            var queue = new Queue<Room>();
            queue.Enqueue(map.Rooms[0]);
            while (queue.Count > 0)
            {
                Room room = queue.Dequeue();
                for (int side = 0; side < 6; side++)
                    if ((room.Doors >> side & 1) != 0 && seen.Add(room.Cell.Step(side)))
                        queue.Enqueue(map.At(room.Cell.Step(side)));
            }
            if (seen.Count != map.Rooms.Count) Assert.Fail($"{when}: {map.Rooms.Count - seen.Count} rooms cut off");
        }

        [Test]
        public void SameSeedAndMealsGiveTheSameMap()
        {
            for (int seed = 0; seed < 20; seed++)
                Assert.AreEqual(Describe(Fill(seed, 60, 5)), Describe(Fill(seed, 60, 5)));
        }

        [Test]
        public void DifferentSeedsGiveDifferentMaps() =>
            Assert.Greater(Enumerable.Range(0, 20).Select(s => Describe(Fill(s, 12, 5))).Distinct().Count(), 15);

        [Test]
        public void OppositeSidesOfAHexLeadBack()
        {
            var start = new Hex(1, -2);
            for (int side = 0; side < 6; side++)
                Assert.AreEqual(start, start.Step(side).Step((side + 3) % 6));
        }

        [Test]
        public void AnyMixOfMealsAndSpitsKeepsTheMazeSound()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var random = new Random(seed);
                var map = new BellyMap(seed * 31);
                var eaten = new Stack<Morsel>();
                for (int step = 0; step < 150; step++)
                {
                    string when = $"seed {seed} step {step}";
                    int before = map.Rooms.Count;
                    if (random.Next(10) < 7)
                    {
                        Morsel food = RandomMeal(random);
                        bool grows = map.WillGrow(food.Kind);
                        Room room = map.Add(food, out _);
                        eaten.Push(food);
                        if (!ReferenceEquals(map.At(room.Cell), room)) Assert.Fail($"{when}: returned room is not in the map");
                        if (map.Rooms.Count != before + (grows ? 1 : 0)) Assert.Fail($"{when}: room count");
                    }
                    else
                    {
                        bool took = map.TryTakeLast(out Morsel food, out Room room, out bool gone, out _);
                        if (took != eaten.Count > 0) Assert.Fail($"{when}: take-back returned {took}");
                        if (took)
                        {
                            Morsel expected = eaten.Pop();
                            if (food.Kind != expected.Kind || food.Size != expected.Size) Assert.Fail($"{when}: wrong meal back");
                            if (map.Rooms.Count != before - (gone ? 1 : 0)) Assert.Fail($"{when}: room count");
                            if (gone == ReferenceEquals(map.At(room.Cell), room)) Assert.Fail($"{when}: roomGone is {gone}");
                        }
                    }
                    if (map.Meals != eaten.Count) Assert.Fail($"{when}: meal count");
                    AssertSound(map, when);
                }
            }
        }

        [Test]
        public void AFullBellyEnrichesRoomsInsteadOfAdding()
        {
            var map = Fill(3, 200, 9);
            if (map.WillGrow(FoodKind.OldTooth)) map.Add(new Morsel(FoodKind.OldTooth, 2f), out _);
            Assert.AreEqual(BellyMap.MaxRooms, map.Rooms.Count);
            string full = Describe(map);

            for (int i = 1; i <= 50; i++)
            {
                int levels = map.Rooms.Sum(r => r.Level);
                Room richer = map.Add(new Morsel(FoodKind.Dewbead, i), out Room neighbour);
                Assert.IsNull(neighbour);
                Assert.Greater(richer.Level, 1);
                Assert.AreEqual(levels + 1, map.Rooms.Sum(r => r.Level));
                Assert.AreEqual(BellyMap.MaxRooms, map.Rooms.Count);
            }
            AssertSound(map, "overfull");

            for (int i = 50; i >= 1; i--)
            {
                Assert.IsTrue(map.TryTakeLast(out Morsel food, out _, out bool gone, out _));
                Assert.AreEqual((float)i, food.Size);
                Assert.IsFalse(gone);
            }
            Assert.AreEqual(full, Describe(map));
        }

        [Test]
        public void TheBellyIsStillGrowingLateAndKeepsAPlaceForTheTooth()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var map = new BellyMap(seed);
                for (int i = 0; i < 55; i++) map.Add(new Morsel((FoodKind)(i % 6), 1f), out _);
                Assert.Less(map.Rooms.Count, BellyMap.MaxRooms - 1);
                for (int i = 0; i < 200; i++) map.Add(new Morsel((FoodKind)(i % 6), 1f), out _);
                int before = map.Rooms.Count;
                Assert.AreEqual(FoodKind.OldTooth, map.Add(new Morsel(FoodKind.OldTooth, 2f), out _).Kind);
                Assert.AreEqual(before + 1, map.Rooms.Count);
            }
        }

        [Test]
        public void TakingAMealBackRestoresTheMapBeforeIt()
        {
            var map = new BellyMap(77);
            var random = new Random(4);
            var history = new Stack<string>();
            for (int i = 0; i < 60; i++) { history.Push(Describe(map)); map.Add(RandomMeal(random), out _); }
            while (history.Count > 0)
            {
                Assert.IsTrue(map.TryTakeLast(out _, out _, out _, out _));
                Assert.AreEqual(history.Pop(), Describe(map));
            }
        }

        [Test]
        public void AnEmptiedBellyIsEmptyAndCanBeFilledAgain()
        {
            var map = Fill(8, 50, 2);
            while (map.TryTakeLast(out _, out _, out _, out _)) { }
            Assert.AreEqual(0, map.Meals);
            Assert.AreEqual(0, map.Rooms.Count);
            Assert.IsNull(map.At(new Hex(0, 0)));
            foreach (FoodKind kind in Enum.GetValues(typeof(FoodKind))) Assert.AreEqual(0, map.Count(kind));
            Assert.IsFalse(map.TryTakeLast(out _, out _, out _, out _));

            map.Add(new Morsel(FoodKind.OldTooth, 1f), out _);
            Assert.AreEqual(0, map.Rooms[0].Doors);
            map.Add(new Morsel(FoodKind.OldTooth, 1f), out _);
            AssertSound(map, "refilled");
        }

        [Test]
        public void EveryMealIsCountedByKind()
        {
            var map = new BellyMap(1);
            var expected = new int[Kinds];
            for (int i = 0; i < 80; i++)
            {
                Morsel food = new Morsel((FoodKind)(i % Kinds), 1f);
                // Only while rooms are being added: an enriched room may be of another kind.
                if (map.Rooms.Count < BellyMap.EarlyRooms) expected[i % Kinds]++;
                else break;
                map.Add(food, out _);
            }
            for (int k = 0; k < Kinds; k++) Assert.AreEqual(expected[k], map.Count((FoodKind)k));
        }

        [Test]
        public void ExtentCoversEveryRoom()
        {
            var map = new BellyMap(6);
            for (int i = 0; i < 100; i++)
            {
                map.Add(new Morsel(FoodKind.Ribcurl, 1f), out _);
                foreach (Room r in map.Rooms) Assert.LessOrEqual(r.Cell.Centre.magnitude + 1f, map.Extent + 1e-4f);
            }
        }
    }
}
