using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class HungerTests
    {
        const float R = 1f;

        static HungerEvent Step(Hunger h, float dt, float bite = 0f, float radius = R, bool again = false, int meals = 10, int petals = 7) =>
            h.Tick(dt, bite, radius, again, meals, petals);

        [Test]
        public void TheClocksAreTheOnesThatWereSettled()
        {
            Assert.AreEqual(5, Hunger.EmptyIn.Length);
            Assert.AreEqual(0f, Hunger.EmptyIn[0]);
            Assert.AreEqual(75f, Hunger.EmptyIn[1]);
            Assert.AreEqual(60f, Hunger.EmptyIn[2]);
            Assert.AreEqual(48f, Hunger.EmptyIn[3]);
            Assert.AreEqual(38f, Hunger.EmptyIn[4]);
            Assert.AreEqual(0.25f, Hunger.WarnAt);
            Assert.AreEqual(4f, Hunger.FirstGnaw);
            Assert.AreEqual(5f, Hunger.GnawEvery);
            Assert.AreEqual(0.5f, Hunger.GnawTighten);
            Assert.AreEqual(2.5f, Hunger.GnawFastest);
            Assert.AreEqual(3, Hunger.MealsKept);
        }

        [Test]
        public void TheFirstEveningNeverHungersAndTheRestEmptyOnTime()
        {
            var calm = new Hunger(0);
            Step(calm, 600f, meals: 1, petals: 0);
            Assert.AreEqual(1f, calm.Level, 1e-4f);
            Assert.IsFalse(calm.Empty);
            Assert.IsFalse(calm.Gnawing);
            Assert.AreEqual(HungerEvent.None, Step(calm, 4f, meals: 1, petals: 0));

            float[] clocks = { 75f, 60f, 48f, 38f };
            for (int i = 0; i < clocks.Length; i++)
            {
                int evening = i + 1;
                var early = new Hunger(evening);
                Step(early, clocks[i] - 0.05f);
                Assert.IsFalse(early.Empty, "evening " + (evening + 1));
                Assert.Greater(early.Level, 0f);
                Assert.LessOrEqual(early.Level, 1f);

                var h = new Hunger(evening);
                Step(h, clocks[i]);
                Assert.IsTrue(h.Empty, "evening " + (evening + 1));
                Assert.AreEqual(0f, h.Level, 1e-4f);
                Assert.IsTrue(h.Gnawing);
                Assert.AreEqual(HungerEvent.None, Step(h, 3.9f));
                Assert.AreEqual(HungerEvent.GnawMeal, Step(h, 0.1f));
            }
        }

        [Test]
        public void ItWarnsOnceWhenAQuarterIsLeft()
        {
            var h = new Hunger(2);
            Assert.AreEqual(HungerEvent.None, Step(h, 45f - 0.1f));
            Assert.Greater(h.Level, 0.25f);
            Assert.AreEqual(HungerEvent.Warn, Step(h, 0.2f));
            Assert.LessOrEqual(h.Level, 0.25f);
            Assert.AreEqual(HungerEvent.None, Step(h, 1f));

            Step(h, 0f, bite: 1f);
            Assert.AreEqual(1f, h.Level, 1e-4f);
            Assert.AreEqual(HungerEvent.Warn, Step(h, 45.1f));
            Assert.AreEqual(HungerEvent.None, Step(h, 1f));
        }

        [Test]
        public void ABiteAsBigAsYouFillsYouAndASpatOneDoesNot()
        {
            var full = new Hunger(1);
            Step(full, 30f);
            Step(full, 0f, bite: 1.4f, radius: 1.4f);
            Assert.AreEqual(1f, full.Level, 1e-4f);

            var crumb = new Hunger(4);
            Step(crumb, 38f);
            Step(crumb, 0f, bite: 0.05f, radius: 1f);
            Assert.AreEqual(0.05f, crumb.Level, 1e-4f);
            Assert.Less(crumb.Level, 0.1f);
            Assert.IsFalse(crumb.Gnawing);

            var share = new Hunger(3);
            Step(share, 48f);
            Step(share, 0f, bite: 0.3f, radius: 1.5f);
            Assert.AreEqual(0.2f, share.Level, 1e-4f);

            var spat = new Hunger(1);
            Step(spat, 75f * 0.5f);
            float at = spat.Level;
            Step(spat, 0f, bite: 4f, radius: 1f, again: true);
            Assert.AreEqual(at, spat.Level, 1e-4f);

            var g = new Hunger(1);
            Step(g, 75f);
            Step(g, 3f);
            Step(g, 0f, bite: 2f, again: true);
            Assert.IsTrue(g.Empty);
            Assert.IsTrue(g.Gnawing);
            Assert.AreEqual(HungerEvent.None, Step(g, 0.9f));
            Assert.AreEqual(HungerEvent.GnawMeal, Step(g, 0.1f));
        }

        [Test]
        public void GnawingSpeedsUpAndThenHolds()
        {
            var h = new Hunger(1);
            Step(h, 75f);
            float[] waits = { 4f, 5f, 4.5f, 4f, 3.5f, 3f, 2.5f, 2.5f, 2.5f };
            foreach (float w in waits)
            {
                Assert.AreEqual(HungerEvent.None, Step(h, w - 0.05f), "early " + w);
                Assert.AreEqual(HungerEvent.GnawMeal, Step(h, 0.05f), "on " + w);
            }
        }

        [Test]
        public void ARealMealResetsTheGnawing()
        {
            var h = new Hunger(1);
            Step(h, 75f);
            Assert.AreEqual(HungerEvent.GnawMeal, Step(h, 4f));
            Assert.AreEqual(HungerEvent.None, Step(h, 4.9f));
            Step(h, 0f, bite: 0.2f);
            Assert.AreEqual(0.2f, h.Level, 1e-4f);
            Assert.IsFalse(h.Gnawing);
            Step(h, 15f);
            Assert.IsTrue(h.Empty);
            Assert.AreEqual(HungerEvent.None, Step(h, 3.9f));
            Assert.AreEqual(HungerEvent.GnawMeal, Step(h, 0.1f));
        }

        [Test]
        public void ItWillNotEatTheLastThreeMeals()
        {
            Hunger Fresh() { var h = new Hunger(1); Step(h, 75f); return h; }

            Assert.AreEqual(HungerEvent.GnawMeal, Step(Fresh(), 4f, meals: 4, petals: 0));
            Assert.AreEqual(HungerEvent.GnawPetal, Step(Fresh(), 4f, meals: 3, petals: 2));
            Assert.AreEqual(HungerEvent.GnawPetal, Step(Fresh(), 4f, meals: 0, petals: 1));
            Assert.AreEqual(HungerEvent.Starved, Step(Fresh(), 4f, meals: 3, petals: 0));
            Assert.AreEqual(HungerEvent.Starved, Step(Fresh(), 4f, meals: 0, petals: 0));
        }

        [Test]
        public void AFairBiteEveryTwelveSecondsSurvivesTheLastEvening()
        {
            var h = new Hunger(4);
            // Half of you. Those 12 seconds spend 12/38 of a full belly, so a hunter stays ahead.
            const float radius = 1.4f, fair = radius * 0.5f, dt = 1f / 60f;
            float due = 0f;
            for (float t = 0f; t < 600f; t += dt)
            {
                due -= dt;
                float bite = 0f;
                if (due <= 0f) { bite = fair; due += 12f; }
                HungerEvent e = h.Tick(dt, bite, radius, false, 8, 7);
                Assert.AreNotEqual(HungerEvent.GnawMeal, e);
                Assert.AreNotEqual(HungerEvent.GnawPetal, e);
                Assert.AreNotEqual(HungerEvent.Starved, e);
                Assert.GreaterOrEqual(h.Level, 0f);
                Assert.LessOrEqual(h.Level, 1f);
            }
            Assert.IsFalse(h.Empty);
            Assert.IsFalse(h.Gnawing);
        }

        [Test]
        public void AnOldSaveIsStillFull()
        {
            const string json = "{\"Version\":1,\"Evening\":2,\"Won\":0,\"Bursts\":0,\"Dives\":1,\"Since\":8,\"Clock\":3,\"Base\":0.5,\"Radius\":0.72,\"Seed\":1,\"PowerKinds\":[],\"PowerTiers\":[],\"Litter\":[0,0,0,0],\"Meals\":[1],\"Sizes\":[0.4]}";
            SaveFile s = SaveFile.Parse(json);
            Assert.IsNotNull(s);
            Assert.AreEqual(1f, s.Hunger);
            s.Hunger = 0.4f;
            SaveFile again = SaveFile.Parse(JsonUtility.ToJson(s));
            Assert.AreEqual(0.4f, again.Hunger);
            s.Hunger = 2f;
            Assert.IsNull(SaveFile.Parse(JsonUtility.ToJson(s)));
            s.Hunger = float.NaN;
            Assert.IsNull(SaveFile.Parse(JsonUtility.ToJson(s)));
        }
    }
}
