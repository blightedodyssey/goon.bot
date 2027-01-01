using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class HunterTests
    {
        const float Dt = 1f / 60f, Size = 0.6f, Radius = 0.6f, Speed = 6f;

        [Test]
        public void StandingStillGetsBitten()
        {
            var h = new Hunter(new Vector3(8f, 0f, 0f), 1);
            for (float t = 0f; t < 12f; t += Dt) if (h.Tick(Dt, Size, Vector3.zero, Vector3.zero, Radius, Speed)) return;
            Assert.Fail("never bit");
        }

        /// <summary>Runs straight, and steps aside at the jump or not.</summary>
        static bool Caught(int seed, bool dodge, out bool gaveUp)
        {
            var h = new Hunter(new Vector3(8f, 0f, seed), seed);
            Vector3 me = Vector3.zero;
            gaveUp = false;
            for (float t = 0f; t < 60f && !gaveUp; t += Dt)
            {
                bool aside = dodge && (h.Warn > 0.6f || h.State == Hunter.Mood.Lunging);
                Vector3 go = (aside ? Vector3.Cross(Vector3.up, h.Facing) : Vector3.left) * Speed;
                me += go * Dt;
                if (h.Tick(Dt, Size, me, go, Radius, Speed)) return true;
                gaveUp = h.LostInterest;
            }
            return false;
        }

        [Test]
        public void ASidestepAlwaysWorksAndThenItGivesUp()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Assert.IsFalse(Caught(seed, true, out bool gaveUp), $"seed {seed}");
                Assert.IsTrue(gaveUp, $"seed {seed} never gave up");
            }
        }

        [Test]
        public void RunningStraightIsNotEnough()
        {
            int caught = 0;
            for (int seed = 0; seed < 20; seed++) if (Caught(seed, false, out _)) caught++;
            Assert.Greater(caught, 15);
        }

        [Test]
        public void AStunnedOneStaysPut()
        {
            var h = new Hunter(new Vector3(3f, 0f, 0f), 3);
            h.Stun();
            for (float t = 0f; t < Hunter.StunTime - 0.1f; t += Dt) Assert.IsFalse(h.Tick(Dt, Size, Vector3.zero, Vector3.zero, Radius, Speed));
            Assert.AreEqual(new Vector3(3f, 0f, 0f), h.At);
        }

        [Test]
        public void StagesOnlyEverGoUp()
        {
            Assert.AreEqual(Growth.StartRadius, Growth.LastStage(Growth.StartRadius));
            float last = 0f;
            for (float r = Growth.StartRadius; r < Growth.MaxRadius; r += 0.05f)
            {
                float stage = Growth.LastStage(r);
                Assert.LessOrEqual(stage, r);
                Assert.GreaterOrEqual(stage, last);
                last = stage;
            }
        }
    }
}
