using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class PowerTests
    {
        [Test]
        public void OddsAddUpAndLuckOnlyHelps()
        {
            float last = 0f;
            for (float luck = 0f; luck <= 1f; luck += 0.1f)
            {
                float[] odds = Power.Odds(luck);
                Assert.AreEqual(1f, odds.Sum(), 1e-4f);
                Assert.IsTrue(odds.All(o => o > 0f));
                float worth = odds[1] + odds[2] * 2f + odds[3] * 3f;
                Assert.Greater(worth, last);
                last = worth;
            }
        }

        [Test]
        public void ManyRollsMatchTheOdds()
        {
            var random = new System.Random(4);
            var count = new int[4];
            for (int i = 0; i < 20000; i++) count[(int)Power.Roll(random, FoodKind.Ribcurl, BellyMap.MaxRooms, DiveRun.MaxPetals, 9).Tier]++;
            float[] odds = Power.Odds(1f);
            for (int t = 0; t < 4; t++) Assert.AreEqual(odds[t], count[t] / 20000f, 0.02f);
        }

        [Test]
        public void TheSameKindRipensAndNeverGetsWorse()
        {
            var set = new PowerSet();
            set.Add(new Power(FoodKind.Dewbead, Tier.Ripe));
            Assert.AreEqual(Tier.Ripe, set.Add(new Power(FoodKind.Dewbead, Tier.Raw)).Tier);
            Assert.AreEqual(Tier.Rotten, set.Add(new Power(FoodKind.Dewbead, Tier.Ripe)).Tier);
            Assert.AreEqual(Tier.Hallowed, set.Add(new Power(FoodKind.Dewbead, Tier.Hallowed)).Tier);
            Assert.AreEqual(Tier.Hallowed, set.Add(new Power(FoodKind.Dewbead, Tier.Hallowed)).Tier);
            Assert.AreEqual(1, set.Held.Count);
        }

        [Test]
        public void EveryTierOfEveryPowerIsStronger([Values] FoodKind kind)
        {
            float last = Strength(new PowerSet());
            foreach (Tier t in Enum.GetValues(typeof(Tier)))
            {
                var set = new PowerSet();
                set.Add(new Power(kind, t));
                float now = Strength(set);
                Assert.Greater(now, last, $"{kind} {t}");
                last = now;
            }

            static float Strength(PowerSet s) => s.Breath + s.Speed + s.Jaw + s.Hunger + s.Shields + s.Stuck + s.Limp + s.Blast - s.Hush - s.Crack - s.Slow;
        }

        [Test]
        public void ABurstKeepsOneOfTheBest()
        {
            var seen = new bool[System.Enum.GetValues(typeof(FoodKind)).Length];
            for (int seed = 0; seed < 60; seed++)
            {
                var set = new PowerSet();
                set.Add(new Power(FoodKind.Puffcap, Tier.Raw));
                set.Add(new Power(FoodKind.Ribcurl, Tier.Rotten));
                set.Add(new Power(FoodKind.Dewbead, Tier.Rotten));
                Power? kept = set.KeepOne(new System.Random(seed));
                Assert.AreEqual(Tier.Rotten, kept.Value.Tier);
                Assert.AreEqual(1, set.Held.Count);
                seen[(int)kept.Value.Kind] = true;
            }
            Assert.IsTrue(seen[(int)FoodKind.Ribcurl] && seen[(int)FoodKind.Dewbead]);
            Assert.IsNull(new PowerSet().KeepOne(new System.Random(1)));
        }

        [Test]
        public void BarbsTakeTheFirstHits()
        {
            var map = new BellyMap(3);
            for (int i = 0; i < 4; i++) map.Add(new Morsel(FoodKind.Glowgrub, 1f), out _);
            var set = new PowerSet();
            set.Add(new Power(FoodKind.Thornbud, Tier.Ripe));
            var run = new DiveRun(new DivePlan(map, 3), set);
            // Stand in the dark corner, far from every grub that could light it.
            int blocked = 0;
            for (int i = 0; i < 60 * 120 && run.Petals == DiveRun.MaxPetals; i++)
            {
                DiveEvents e = run.Tick(1f / 60f, new DiveControls { Move = new Vector3(Mathf.Sin(i * 0.02f), 0f, Mathf.Cos(i * 0.013f)) });
                if ((e & DiveEvents.Blocked) != 0) { blocked++; Assert.AreEqual(0, run.Hits); }
            }
            if (run.Hits > 0) Assert.AreEqual(set.Shields, blocked);
        }
    }
}
