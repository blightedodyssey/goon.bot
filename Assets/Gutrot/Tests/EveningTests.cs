using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class EveningTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void EachEveningIsDarkerAndHarder()
        {
            for (int i = 1; i < Evening.All.Length; i++)
            {
                Evening a = Evening.All[i - 1], b = Evening.All[i];
                Assert.Greater(b.Rot, a.Rot);
                Assert.Greater(b.Bold, a.Bold);
                Assert.GreaterOrEqual(b.Hunters, a.Hunters);
                Assert.IsTrue(b.Tide || b.Breath || b.Lamp, b.Name + " has no rule of its own");
            }
        }

        [Test]
        public void EveryGoalFitsBeforeYouStopGrowing()
        {
            foreach (Evening e in Evening.All) Assert.IsTrue(Growth.CanSwallow(Growth.MaxRadius, e.GoalSize));
        }

        [Test]
        public void TheWaterStartsLowAndComesBack()
        {
            var w = new Weather(new Evening { Tide = true }, 1);
            w.Tick(Dt);
            Assert.Less(w.Water, Weather.Low + 0.1f);
            for (float t = 0f; t < Weather.TideTime * 0.5f; t += Dt) w.Tick(Dt);
            Assert.Greater(w.Water, Weather.High - 0.1f);
            for (float t = 0f; t < Weather.TideTime * 0.5f; t += Dt) w.Tick(Dt);
            Assert.Less(w.Water, Weather.Low + 0.1f);
        }

        [Test]
        public void TheCurrentNeverBeatsYou()
        {
            var w = new Weather(new Evening { Tide = true }, 1);
            for (float t = 0f; t < Weather.TideTime * 0.5f; t += Dt) w.Tick(Dt);
            Assert.AreEqual(Vector3.zero, w.Current(new Vector3(20f, 0f, 0f), 3f, 6f));
            float pull = w.Current(new Vector3(20f, 0f, 0f), -1.5f, 6f).magnitude;
            Assert.Greater(pull, 1f);
            Assert.Less(pull, 4f);
        }

        [Test]
        public void EveryBreathIsAnnounced()
        {
            var w = new Weather(new Evening { Breath = true }, 4);
            int gusts = 0;
            float warned = 0f;
            bool was = false;
            for (float t = 0f; t < 120f; t += Dt)
            {
                Vector3 wind = w.Wind;
                w.Tick(Dt);
                if (w.Warn > 0f && !w.Gusting) warned += Dt;
                if (w.Gusting && !was) { gusts++; Assert.Greater(warned, 2f); Assert.AreEqual(wind, w.Wind); warned = 0f; }
                was = w.Gusting;
            }
            Assert.GreaterOrEqual(gusts, 4);
        }

        [Test]
        public void TheLampRunsDownAndFoodBringsItBack()
        {
            var w = new Weather(new Evening { Lamp = true }, 1);
            Assert.IsTrue(w.Bright);
            for (float t = 0f; t < Weather.LampTime * 0.8f; t += Dt) w.Tick(Dt);
            Assert.IsFalse(w.Bright);
            w.Feed(0.3f);
            Assert.IsTrue(w.Bright);
        }
    }
}
