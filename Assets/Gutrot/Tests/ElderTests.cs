using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class ElderTests
    {
        const float Dt = 1f / 60f, Radius = 1.2f, Speed = 8.6f;

        /// <summary>What a careful player does: leaves marked spots, sidesteps rolls, walks out of the breath.</summary>
        public static Vector3 Careful(Elder e, Vector3 me)
        {
            Vector3 to = me - e.At, dir = to.normalized, side = Vector3.Cross(Vector3.up, e.Facing);
            if (Vector3.Dot(side, to) < 0f) side = -side;
            if (e.State == Elder.Mood.Rolling || e.State == Elder.Mood.Aiming && e.Warn > 0.55f) return side;
            if (e.State == Elder.Mood.Breathing) return (side + dir * 0.4f).normalized;
            Vector3 away = Vector3.zero;
            foreach (Elder.Gob g in e.Gobs)
            {
                Vector3 gap = me - g.To;
                if (gap.magnitude < Elder.Splash + Radius + 1.5f) away += (gap + dir * 0.1f).normalized / Mathf.Max(0.3f, gap.magnitude);
            }
            if (away.sqrMagnitude > 1e-4f) return away.normalized;
            if (to.magnitude < 11f) return dir;
            return Vector3.zero;
        }

        static int Bites(int seed, float seconds, bool careful, bool shoot, out Elder e, out float fell)
        {
            e = new Elder(seed);
            Vector3 me = new Vector3(0f, 0f, -14f);
            int bites = 0;
            float next = 2f;
            fell = -1f;
            for (float t = 0f; t < seconds && fell < 0f; t += Dt)
            {
                Vector3 go = careful ? Careful(e, me) * Speed : Vector3.zero;
                me = Ground.Contain(me + (go + e.Pull(me, Speed)) * Dt, 3f);
                me.y = 0f;
                e.Tick(Dt, me, go, Radius, Speed);
                bites += e.Bite;
                if (shoot && t > next) { next = t + 1.5f; e.Hit(me); }
                if (e.State == Elder.Mood.Fallen) fell = t;
            }
            return bites;
        }

        [Test]
        public void StandingStillGetsYouKilled()
        {
            for (int seed = 0; seed < 10; seed++) Assert.GreaterOrEqual(Bites(seed, 30f, false, false, out _, out _), 7);
        }

        [Test]
        public void ACarefulPlayerCanGetThroughNearlyUnhurt()
        {
            int total = 0;
            for (int seed = 0; seed < 20; seed++) total += Bites(seed, 90f, true, true, out _, out _);
            Assert.LessOrEqual(total / 20f, 2f);
        }

        [Test]
        public void SpittingBringsItDownThroughAllPhases()
        {
            Bites(3, 200f, true, true, out Elder e, out float fell);
            Assert.AreEqual(Elder.Mood.Fallen, e.State);
            Assert.AreEqual(0f, e.Health);
            Assert.Greater(fell, 25f);
        }

        [Test]
        public void TheOpenMouthIsTheWeakSpot()
        {
            var e = new Elder(1);
            var me = new Vector3(0f, 0f, -20f);
            float before = e.Health;
            Assert.IsFalse(e.Hit(me));
            Assert.AreEqual(before - 1f, e.Health);
            for (float t = 0f; t < 40f && !e.MouthOpen; t += Dt) e.Tick(Dt, me, Vector3.zero, Radius, Speed);
            before = e.Health;
            Assert.IsTrue(e.Hit(me));
            Assert.AreEqual(before - 3f, e.Health);
        }

        [Test]
        public void TheBreathIsSlowerThanYou()
        {
            var e = new Elder(1);
            var me = new Vector3(0f, 0f, -8f);
            for (float t = 0f; t < 40f && !e.MouthOpen; t += Dt) e.Tick(Dt, new Vector3(0f, 0f, -20f), Vector3.zero, Radius, Speed);
            float pull = e.Pull(e.At + e.Facing * 8f, Speed).magnitude;
            Assert.Greater(pull, Speed * 0.4f);
            Assert.Less(pull, Speed);
            Assert.AreEqual(Vector3.zero, e.Pull(e.At - e.Facing * 8f, Speed));
        }
    }
}
