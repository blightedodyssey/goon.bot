using NUnit.Framework;

namespace Gutrot.Tests
{
    public class GrowthTests
    {
        const float Giant = 2f;

        [Test]
        public void StartsAtTheStartRadius()
        {
            Assert.AreEqual(Growth.StartRadius, Growth.Radius(Growth.StartBulk), 1e-4f);
            Assert.AreEqual(Growth.StartRadius, Growth.Radius(0f), 1e-4f);
        }

        [Test]
        public void MoreBulkNeverShrinksAndStopsAtTheCap()
        {
            float last = 0f;
            for (float bulk = 0f; bulk < 60f; bulk += 0.05f)
            {
                float radius = Growth.Radius(bulk);
                Assert.GreaterOrEqual(radius, last);
                Assert.LessOrEqual(radius, Growth.MaxRadius);
                last = radius;
            }
            Assert.AreEqual(Growth.MaxRadius, last, 1e-4f);
            Assert.AreEqual(Growth.MaxRadius, Growth.Radius(1e9f), 1e-4f);
        }

        [Test]
        public void AMealMakesASmallOrbVisiblyBigger()
        {
            float meal = Growth.StartRadius * Growth.Fits;
            Assert.Greater(Growth.Radius(Growth.StartBulk + Growth.BulkFrom(meal)), Growth.StartRadius * 1.01f);
        }

        [Test]
        public void TheGiantFitsOnlyOnceGrown()
        {
            Assert.IsFalse(Growth.CanSwallow(Growth.StartRadius, Giant));
            Assert.IsTrue(Growth.CanSwallow(Growth.MaxRadius, Giant));
        }

        [Test]
        public void BiggerMealsGiveMoreBulk()
        {
            for (float size = 0.1f; size < 2.5f; size += 0.1f)
                Assert.Greater(Growth.BulkFrom(size + 0.1f), Growth.BulkFrom(size));
        }

        [Test]
        public void SpittingThenEatingAgainReturnsToTheSameBulk()
        {
            float[] meals = { 0.2f, 0.31f, 0.45f, 0.8f, 1.3f, Giant };
            float bulk = Growth.StartBulk;
            foreach (float m in meals) bulk += Growth.BulkFrom(m);
            float full = bulk;

            var map = new BellyMap(5);
            foreach (float m in meals) map.Add(new Morsel(FoodKind.Pebblet, m), out _);
            for (int cycle = 0; cycle < 100; cycle++)
            {
                map.TryTakeLast(out Morsel food, out _, out _, out _);
                bulk -= Growth.BulkFrom(food.Size);
                Assert.Less(bulk, full);
                map.Add(food, out _);
                bulk += Growth.BulkFrom(food.Size);
            }
            Assert.AreEqual(full, bulk, full * 1e-4f);
            while (map.TryTakeLast(out Morsel food, out _, out _, out _)) bulk -= Growth.BulkFrom(food.Size);
            Assert.AreEqual(Growth.StartBulk, bulk, 1e-3f);
        }
    }
}
