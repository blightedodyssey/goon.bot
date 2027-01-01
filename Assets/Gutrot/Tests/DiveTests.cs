using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class DiveTests
    {
        const float Dt = 1f / 60f;

        static BellyMap Map(int seed, int rooms, FoodKind? only = null, int level = 0)
        {
            var map = new BellyMap(seed);
            var rng = new System.Random(seed);
            for (int i = 0; i < rooms; i++) map.Add(new Morsel(only ?? (FoodKind)rng.Next(7), 0.3f), out _);
            foreach (Room r in map.Rooms) r.Level = level > 0 ? level : 1 + rng.Next(4);
            return map;
        }

        static DivePlan Plan(int seed, int rooms, FoodKind? only = null, int level = 0) => new DivePlan(Map(seed, rooms, only, level), seed);

        static Vector3 Anywhere(System.Random rng, float reach)
        {
            double a = rng.NextDouble() * 6.283;
            float d = (float)rng.NextDouble() * reach;
            return new Vector3((float)System.Math.Cos(a) * d, 0f, (float)System.Math.Sin(a) * d);
        }

        [Test]
        public void ResolveNeverLetsThePlayerOut()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                DivePlan plan = Plan(seed, 1 + seed * 3);
                var rng = new System.Random(seed);
                float radius = 0.3f + seed % 4 * 0.3f;
                Vector3 p = plan.StartPoint;
                for (int i = 0; i < 600; i++)
                {
                    DiveRoom was = plan.RoomAt(p);
                    Vector3 next = plan.Resolve(p, p + Anywhere(rng, i % 50 == 0 ? 60f : 2f), radius);
                    DiveRoom now = plan.RoomAt(next);
                    Assert.IsNotNull(now);
                    float far = DivePlan.Outward(next - now.Centre, out int side);
                    if (far > DivePlan.Wall - radius + 0.01f)
                    {
                        Assert.IsTrue((now.DoorBits & 1 << side) != 0, "in a wall");
                        Vector3 n = DivePlan.Normal(side), off = next - now.Centre - n * far;
                        Assert.LessOrEqual(off.magnitude, DivePlan.DoorHalf - radius + 0.01f, "in a door post");
                    }
                    if (i % 50 != 0 && now != was)
                        Assert.IsTrue(System.Array.Exists(was.Doors, d => d.To == now.Index), "through a wall");
                    p = next;
                }
            }
        }

        [Test]
        public void ResolveSlidesAlongWallsAndRescuesFromOutside()
        {
            DivePlan plan = Plan(1, 1);
            Vector3 n = DivePlan.Normal(0), along = new Vector3(-n.z, 0f, n.x);
            Vector3 p = plan.Resolve(Vector3.zero, n * 20f, 0.6f);
            Assert.AreEqual(DivePlan.Wall - 0.6f, Vector3.Dot(p, n), 0.01f);
            Assert.AreEqual(1f, Vector3.Dot(plan.Resolve(p, p + n + along, 0.6f) - p, along), 0.05f);
            Assert.IsTrue(plan.Walkable(plan.Resolve(Vector3.one * 500f, Vector3.one * 500f, 0.6f), 0.6f));
        }

        [Test]
        public void EveryRoomAndTheGoalCanBeWalkedTo()
        {
            for (int seed = 0; seed < 19; seed++)
            {
                DivePlan plan = Plan(seed, 1 + seed * 2);
                var seen = new HashSet<int> { plan.Start.Index };
                var queue = new Queue<DiveRoom>();
                queue.Enqueue(plan.Start);
                while (queue.Count > 0)
                {
                    DiveRoom r = queue.Dequeue();
                    foreach (Doorway d in r.Doors)
                    {
                        if (!seen.Add(d.To)) continue;
                        DiveRoom to = plan.Rooms[d.To];
                        Vector3 end = plan.Resolve(r.Centre, to.Centre, 0.6f);
                        Assert.Less((end - to.Centre).magnitude, 0.01f);
                        Assert.AreEqual(r.Depth + 1, to.Depth);
                        queue.Enqueue(to);
                    }
                }
                Assert.AreEqual(plan.Rooms.Length, seen.Count);
                Assert.GreaterOrEqual(plan.Heart.Depth, System.Math.Min(DivePlan.FarEnough, plan.Rooms.Max(r => r.Depth)));
                Assert.AreEqual(plan.Heart, plan.RoomAt(plan.Goal));
                Assert.IsTrue(plan.Walkable(plan.StartPoint, 0.6f));
            }
        }

        [Test]
        public void TheSameMealsAndSeedGiveTheSameDive()
        {
            var ends = new Vector3[2];
            var hits = new int[2];
            for (int k = 0; k < 2; k++)
            {
                DiveRun run = new DiveRun(Plan(7, 14));
                Play(run, run.Plan.Heart, 25f);
                ends[k] = run.Position;
                hits[k] = run.Hits;
            }
            Assert.AreEqual(ends[0].x, ends[1].x);
            Assert.AreEqual(ends[0].z, ends[1].z);
            Assert.AreEqual(hits[0], hits[1]);
        }

        /// <summary>Crosses a dew room's line once. Slant 0 is straight across.</summary>
        static int CrossPool(int level, float slant, bool eat)
        {
            var run = new DiveRun(Plan(3, 1 + 6, FoodKind.Dewbead, level));
            Vector3 across = run.RuleOf(run.Room).Parts[0].Facing, along = new Vector3(-across.z, 0f, across.x);
            void Go(Vector3 to, float seconds, Vector3 move)
            {
                for (float t = 0f; t < seconds; t += Dt)
                {
                    Vector3 way = move == Vector3.zero ? Vector3.ClampMagnitude(to - run.Position, 1f) : move;
                    run.Tick(Dt, new DiveControls { Move = way, Aim = across, Swallow = eat && move != Vector3.zero });
                }
            }
            Go(across * -3f - along * 3f * slant, 4f, Vector3.zero);
            Go(default, 1.1f, (across + along * slant).normalized);
            return run.Hits;
        }

        [Test]
        public void TheReflectionIsBeatenByASlantOrAMouth()
        {
            for (int level = 1; level <= 4; level++)
            {
                Assert.AreEqual(1, CrossPool(level, 0f, false), $"straight, level {level}");
                Assert.AreEqual(0, CrossPool(level, 1f, false), $"slant, level {level}");
                Assert.AreEqual(0, CrossPool(level, 0f, true), $"eaten, level {level}");
            }
        }

        static float Play(DiveRun run, DiveRoom target, float seconds)
        {
            var bot = new DiveBot(run, target);
            float t = 0f;
            for (; t < seconds && !run.Won && (run.Room != target || target.IsHeart); t += Dt)
            {
                bot.Watch(Dt);
                run.Tick(Dt, bot.Think());
            }
            return t;
        }

        [Test]
        public void TheLaterRoomsCanBeFinished([Values(FoodKind.Tidebell, FoodKind.Sneezel, FoodKind.Hushmoth)] FoodKind kind, [Values(1, 2, 3, 4)] int level)
        {
            int hits = 0;
            float all = 0f;
            for (int seed = 0; seed < 6; seed++)
            {
                DiveRun run = new DiveRun(Plan(seed, 7, kind, level));
                var bot = new DiveBot(run, run.Plan.Heart) { Solve = true };
                DiveRoom room = run.Room;
                float t = 0f;
                for (; t < 90f && !run.RuleOf(room).Solved; t += Dt)
                {
                    bot.Watch(Dt);
                    DiveControls c = bot.Think();
                    run.Tick(Dt, c);
                    Assert.AreEqual(room, run.Room, "left before it was done");
                }
                Assert.IsTrue(run.RuleOf(room).Solved, $"seed {seed} not finished, hits {run.Hits}");
                hits += run.Hits;
                all += t;
            }
            TestContext.WriteLine($"{kind} level {level}: {all / 6f:0} s each, {hits} hits in 6");
            Assert.LessOrEqual(hits, 6);
            Assert.Greater(all / 6f, 3f);
        }

        [Test]
        public void AWholeBellyOfNewcomersCanBeCrossed([Values(FoodKind.Tidebell, FoodKind.Sneezel, FoodKind.Hushmoth)] FoodKind kind, [Values] bool solve)
        {
            for (int seed = 0; seed < 10; seed++)
            {
                DiveRun run = new DiveRun(Plan(seed, 12, kind, 1 + seed % 4));
                var bot = new DiveBot(run, run.Plan.Heart) { Solve = solve };
                float t = 0f;
                for (; t < 300f && !run.Won && run.Petals > 0; t += Dt) { bot.Watch(Dt); run.Tick(Dt, bot.Think()); }
                Assert.IsTrue(run.Won, $"seed {seed}, {t:0} s, petals {run.Petals}, in {run.Room.Kind} at {run.Position - run.Room.Centre}");
            }
        }

        [Test]
        public void TheSecondSneezelStillGoesOff()
        {
            DiveRun run = new DiveRun(Plan(1, 7, FoodKind.Sneezel, 1));
            var bot = new DiveBot(run, run.Plan.Heart) { Solve = true };
            for (float t = 0f; t < 20f && run.Held.Count == 0; t += Dt) { bot.Watch(Dt); run.Tick(Dt, bot.Think()); }
            RoomRule rule = run.RuleOf(run.Room);
            rule.Spat(true);
            Assert.Greater(rule.Fuse, 0f);
            rule.Spat(false);
            Assert.AreEqual(0f, rule.Fuse);
        }

        [Test]
        public void ASneezelHeldTooLongGoesOffAndIsGone()
        {
            DiveRun run = new DiveRun(Plan(1, 7, FoodKind.Sneezel, 1));
            var bot = new DiveBot(run, run.Plan.Heart) { Solve = true };
            for (float t = 0f; t < 20f && run.Held.Count == 0; t += Dt) { bot.Watch(Dt); run.Tick(Dt, bot.Think()); }
            Assert.AreEqual(1, run.Held.Count);
            int before = run.Hits;
            for (float t = 0f; t < 5f && run.Held.Count > 0; t += Dt) run.Tick(Dt, new DiveControls());
            Assert.AreEqual(0, run.Held.Count);
            Assert.Greater(run.Hits, before);
        }

        /// <summary>Runs to and fro in a straight line between a doorway and the far wall, mouth shut. May dawdle at each end.</summary>
        static int Careless(DiveRun run, float seconds, float dawdle)
        {
            DiveRoom room = run.Room;
            Vector3 n = DivePlan.Normal(room.Doors[0].Side);
            float way = 1f, wait = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                float at = Vector3.Dot(run.Position - room.Centre, n);
                if (at * way > 5.3f) { way = -way; wait = dawdle; }
                wait -= Dt;
                run.Tick(Dt, new DiveControls { Move = wait > 0f ? Vector3.zero : n * way });
            }
            return run.Hits;
        }

        [Test]
        public void EveryRoomCanHurtTheCarelessAndSparesTheCareful(
            [Values] FoodKind kind, [Values(1, 2, 3, 4)] int level)
        {
            int careless = 0;
            for (int seed = 0; seed < 3; seed++)
            {
                // Shut stones push a steady runner along in time with them, so the dawdler counts too.
                foreach (float dawdle in new[] { 0f, 0.5f, 1.1f, 2f }) careless += Careless(new DiveRun(Plan(seed, 7, kind, level)), 10f, dawdle);

                // Crosses every room on the way, stopping at the heart's doorway unless this is the guardian's own test.
                DiveRun run = new DiveRun(Plan(seed, 9, kind, level));
                DiveRoom target = run.Plan.Heart;
                if (kind != FoodKind.OldTooth) { Play(run, target.Doors.Length > 0 ? run.Plan.Rooms[target.Doors[0].To] : target, 60f); Assert.AreNotEqual(run.Plan.Start, run.Room); }
                else
                {
                    float took = Play(run, target, 120f);
                    Assert.IsTrue(run.Won, $"seed {seed} not won after {took:0} s");
                }
                Assert.AreEqual(0, run.Hits, $"careful bot hurt, seed {seed}");
            }
            Assert.Greater(careless, 0, "never hurt anyone");
        }
    }
}
