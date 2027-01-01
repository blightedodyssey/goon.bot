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
