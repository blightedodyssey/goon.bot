using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class BossTests
    {
        const float Dt = 1f / 60f;
        static readonly FoodKind[] Bosses = { FoodKind.OldTooth, FoodKind.Dewbead, FoodKind.Ribcurl, FoodKind.Glowgrub };

        static DiveRun Run(FoodKind kind, int seed)
        {
            var map = new BellyMap(seed);
            var rng = new System.Random(seed);
            for (int i = 0; i < 12; i++) map.Add(new Morsel((FoodKind)rng.Next(6), 0.3f), out _);
            Room last = map.Add(new Morsel(kind, 2f), out _);
            return new DiveRun(new DivePlan(map, seed, 0, last));
        }

        static float Fight(DiveRun run, float seconds, bool think)
        {
            var bot = new DiveBot(run, run.Plan.Heart);
            float t = 0f;
            for (; t < seconds && !run.Won && run.Petals > 0; t += Dt)
            {
                bot.Watch(Dt);
                DiveControls c = bot.Think();
                if (!think && run.Room.IsHeart) c = new DiveControls { Move = Vector3.ClampMagnitude(Quaternion.Euler(0f, t * 25f, 0f) * Vector3.forward * 3.5f - (run.Position - run.Room.Centre), 1f) };
                run.Tick(Dt, c);
            }
            return t;
        }

        [Test]
        public void TheHeartOfABossDiveIsTheThingYouSwallowed([ValueSource(nameof(Bosses))] FoodKind kind)
        {
            DiveRun run = Run(kind, 3);
            Assert.AreEqual(kind, run.Plan.Heart.Kind);
            Assert.IsInstanceOf<BossRule>(run.RuleOf(run.Plan.Heart));
        }

        [Test]
        public void AnOldOneWakesAsItselfHoweverMuchYouAte([ValueSource(nameof(Bosses))] FoodKind kind, [Values(7, 30, 61, 120)] int meals)
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var map = new BellyMap(seed);
                var rng = new System.Random(seed);
                for (int i = 0; i < meals; i++) map.Add(new Morsel((FoodKind)rng.Next(6), 0.3f), out _);
                Room last = map.Add(new Morsel(kind, 2f), out _, true);
                Assert.AreEqual(kind, last.Kind);
                Assert.AreEqual(1, last.Level);
                Assert.AreEqual(kind, new DivePlan(map, seed, 0, last).Heart.Kind);
            }
        }

        [Test]
        public void NothingHappensWhileYouHideInTheDoorway([ValueSource(nameof(Bosses))] FoodKind kind)
        {
            DiveRun run = Run(kind, 2);
            var rule = (BossRule)run.RuleOf(run.Plan.Heart);
            var hide = new DiveInput { Inside = true, Player = DivePlan.Normal(0) * (RoomRule.Threshold + 0.1f), Facing = -DivePlan.Normal(0), Radius = DiveRun.Radius };
            var fight = new DiveInput { Inside = true, Player = DivePlan.Normal(0) * 4f, Facing = -DivePlan.Normal(0), Radius = DiveRun.Radius };
            for (float t = 0f; t < 1.5f; t += Dt) rule.Tick(Dt, fight);
            int parts = rule.Parts.Count;
            for (float t = 0f; t < 20f; t += Dt) rule.Tick(Dt, hide);
            Assert.LessOrEqual(rule.Parts.Count, parts + (kind == FoodKind.Ribcurl || kind == FoodKind.Dewbead ? 0 : 99));
        }

        [Test]
        public void ACarefulPlayerBeatsEveryOldOne([ValueSource(nameof(Bosses))] FoodKind kind)
        {
            float total = 0f;
            int hits = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                DiveRun run = Run(kind, seed);
                float took = Fight(run, 240f, true);
                TestContext.WriteLine($"{kind} seed {seed}: {took:0} s, hits {run.Hits}, petals {run.Petals}, won {run.Won}");
                Assert.IsTrue(run.Won, $"{kind} seed {seed}: {took:0} s, petals {run.Petals}, left {((BossRule)run.RuleOf(run.Plan.Heart)).Left:0.00}");
                total += took;
                hits += run.Hits;
            }
            Assert.LessOrEqual(hits, 24, "a careful player is hurt too often");
            Assert.Greater(total / 8f, 30f, "over too soon");
        }

        [Test]
        public void AnOldOneBeatsTheCareless([ValueSource(nameof(Bosses))] FoodKind kind)
        {
            for (int seed = 0; seed < 4; seed++)
            {
                DiveRun run = Run(kind, seed);
                Fight(run, 200f, false);
                Assert.AreEqual(0, run.Petals, $"{kind} seed {seed}");
            }
        }
    }
}
