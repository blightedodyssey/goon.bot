using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public class OrbShapeTests
    {
        /// <summary>The widest the mouth ever gets, found by playing one swallow slowly.</summary>
        static float WidestOpenness()
        {
            var mouth = new Swallow();
            float widest = 0f;
            for (int i = 0; i < 1000; i++)
            {
                mouth.Tick(0.001f, true, false);
                widest = Mathf.Max(widest, mouth.Openness);
            }
            return widest;
        }

        [Test]
        public void BodyAndCollarMeetAtTheFold()
        {
            for (float open = 0f; open <= 1.1f; open += 0.01f)
            {
                float lip = OrbShape.Lip(open);
                OrbShape.Collar(lip, 0f, out float angle, out float radius);
                Vector3 body = OrbShape.Point(lip, 1f, 0.7f), collar = OrbShape.Point(angle, radius, 0.7f);
                Assert.Less((body - collar).magnitude, 1e-4f, $"openness {open}");
            }
        }

        [Test]
        public void CollarNeverWrapsPastTheBackPole()
        {
            float widest = WidestOpenness();
            Assert.Greater(widest, 1f, "the overshoot is part of the feel");
            for (int i = 0; i <= 100; i++)
            {
                OrbShape.Collar(OrbShape.Lip(widest * i / 100f), 1f, out float angle, out _);
                Assert.Less(angle, Mathf.PI, $"openness {widest * i / 100f}");
            }
        }

        [Test]
        public void CollarRollsBackOutsideTheBody()
        {
            for (float open = 0f; open <= 1.05f; open += 0.05f)
            {
                float lastAngle = -1f;
                for (int i = 0; i <= 20; i++)
                {
                    OrbShape.Collar(OrbShape.Lip(open), i / 20f, out float angle, out float radius);
                    Assert.Greater(angle, lastAngle);
                    Assert.GreaterOrEqual(radius, 1f - 1e-5f, "collar cuts into the body");
                    Assert.Less(radius, 1.5f);
                    lastAngle = angle;
                }
            }
        }

        [Test]
        public void ShutIsNearlyAClosedBall()
        {
            float lip = OrbShape.Lip(0f);
            Assert.Greater(lip, 0f);
            Assert.Less(lip, 10f * Mathf.Deg2Rad);
            OrbShape.Collar(lip, 1f, out float angle, out float radius);
            Assert.Less(angle, 15f * Mathf.Deg2Rad);
            Assert.AreEqual(1f, radius, 0.05f);
        }

        [Test]
        public void OpeningWidensTheMouthPastHalfTheBall()
        {
            for (float open = 0f; open < 1f; open += 0.05f)
                Assert.Greater(OrbShape.Lip(open + 0.05f), OrbShape.Lip(open));
            Assert.GreaterOrEqual(OrbShape.Lip(1f), Mathf.PI / 2f);
        }

        [Test]
        public void PointSitsAtItsRadiusAndAngleFromTheMouthAxis()
        {
            for (float around = 0f; around < 6.28f; around += 0.5f)
            {
                Vector3 p = OrbShape.Point(1.1f, 1.2f, around);
                Assert.AreEqual(1.2f, p.magnitude, 1e-4f);
                Assert.AreEqual(Mathf.Cos(1.1f) * 1.2f, p.z, 1e-4f);
            }
        }
    }
}
