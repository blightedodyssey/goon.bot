using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public class GroundTests
    {
        static float Flat(Vector3 p) => Mathf.Sqrt(p.x * p.x + p.z * p.z);

        [Test]
        public void ContainKeepsPointsInside()
        {
            var random = new System.Random(1);
            for (int i = 0; i < 2000; i++)
            {
                var p = new Vector3(Roll(200f), Roll(10f), Roll(200f));
                float margin = (float)random.NextDouble() * 5f;
                Vector3 held = Ground.Contain(p, margin);
                Assert.LessOrEqual(Flat(held), Ground.Edge - margin + 1e-3f);
                Assert.AreEqual(p.y, held.y);
                if (Flat(p) < Ground.Edge - margin - 1e-3f) Assert.AreEqual(p, held, "moved a point that was inside");
                else Assert.Greater(p.x * held.x + p.z * held.z, 0f, "pushed to the other side");
            }

            float Roll(float reach) => ((float)random.NextDouble() * 2f - 1f) * reach;
        }

        [Test]
        public void ContainHandlesTheExactCentre() =>
            Assert.AreEqual(Vector3.zero, Ground.Contain(Vector3.zero, 2f));

        [Test]
        public void NormalsAreUnitLengthAndPointUp()
        {
            for (float x = -Ground.Edge; x <= Ground.Edge; x += 2f)
                for (float z = -Ground.Edge; z <= Ground.Edge; z += 2f)
                {
                    Vector3 n = Ground.Normal(new Vector3(x, 0f, z));
                    if (!(Mathf.Abs(n.magnitude - 1f) < 1e-3f && n.y > 0f)) Assert.Fail($"normal {n} at {x}, {z}");
                }
        }

        [Test]
        public void NormalLeansDownhill()
        {
            for (float x = -40f; x <= 40f; x += 3.7f)
            {
                var p = new Vector3(x, 0f, x * 0.5f);
                Vector3 n = Ground.Normal(p);
                var lean = new Vector3(n.x, 0f, n.z);
                if (lean.magnitude < 0.02f) continue;
                Assert.Less(Ground.Height(p + lean.normalized * 0.1f), Ground.Height(p));
            }
        }

        [Test]
        public void TheRimRisesSoftlySoTheHorizonShows()
        {
            for (float a = 0f; a < 6.28f; a += 0.2f)
            {
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float noRim = Ground.Height(d * (Ground.Edge + 14f)) - Ground.Height(d * (Ground.Edge - 8f));
                Assert.That(noRim, Is.InRange(2f, 9f));
            }
        }
    }
}
