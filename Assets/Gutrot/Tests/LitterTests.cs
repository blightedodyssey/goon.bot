using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class LitterTests
    {
        const float Dt = 1f / 60f, R = 1f, Top = 7.5f;

        [SetUp] public void Flat() { Ground.Shift = Vector2.zero; Ground.Steep = 1f; }

        static MateInput At(Vector3 p, bool swallow = false, bool bright = true, bool peek = false) => new MateInput { Player = p, Radius = R, TopSpeed = Top, Bright = bright, Swallow = swallow, Peek = peek };

        /// <summary>Plays the game straight. Returns the seconds it took.</summary>
        static float Play(Littermate m, ref Vector3 you, float limit, System.Random rng)
        {
            m.Come(you);
            float t = 0f, chew = 0f;
            for (; t < limit && m.Now != Littermate.Stage.Trusting; t += Dt)
            {
                MateEvents e = m.Tick(Dt, At(you));
                if (m.Now != Littermate.Stage.Playing) continue;
                Vector3 goal = you;
                switch (m.Plays)
                {
                    case Littermate.Game.Tag: goal = m.At; break;
                    // Finding the right food and eating it takes a while.
                    case Littermate.Game.Feed: chew += Dt; if (chew > 6f) { chew = 0f; Assert.AreNotEqual(MateEvents.None, m.Offer(m.Wants)); } break;
                    case Littermate.Game.Hide:
                        if (m.Hidden < 0) break;
                        goal = m.At;
                        if ((m.At - you).magnitude < 5f) { Assert.AreEqual(MateEvents.None, m.Open((m.Hidden + 1) % Littermate.Spots)); m.Open(m.Hidden); }
                        break;
                    case Littermate.Game.Lead: goal = (m.At - you).magnitude > 8f ? m.At : m.Goal; break;
                }
                you = Ground.Contain(Vector3.MoveTowards(you, new Vector3(goal.x, 0f, goal.z), Top * Dt), R + 2f);
            }
            return t;
        }

        [Test]
        public void EveryGameCanBeWonAnywhere([Values] Littermate.Game game, [Values(0f, 30f, 52f)] float out_)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var rng = new System.Random(seed);
                Vector3 you = Quaternion.Euler(0f, seed * 31f, 0f) * Vector3.forward * out_;
                var m = new Littermate(game, seed);
                float t = Play(m, ref you, 150f, rng);
                Assert.AreEqual(Littermate.Stage.Trusting, m.Now, $"{game} seed {seed}, {m.Count} of {m.Need} after {t:0} s");
                Assert.Greater(t, 5f, $"{game} seed {seed} is over too soon");
                Assert.Less(m.At.magnitude, Ground.Edge);
                if (seed == 0) TestContext.WriteLine($"{game} from {out_}: {t:0} s");
            }
        }

        static Littermate Trusting(out Vector3 you)
        {
            you = Vector3.zero;
            var m = new Littermate(Littermate.Game.Tag, 4);
            Play(m, ref you, 150f, new System.Random(1));
            Assert.AreEqual(Littermate.Stage.Trusting, m.Now);
            return m;
        }

        [Test]
        public void FeedingItKeepsIt()
        {
            Littermate m = Trusting(out Vector3 you);
            Assert.IsTrue((m.Offer(FoodKind.Pebblet) & MateEvents.Kept) != 0);
            for (float t = 0f; t < 20f; t += Dt) { you += Vector3.forward * (Top * Dt * (t < 4f ? 1f : 0f)); m.Follow(Dt, At(you, true), 0, 1f, false); }
            Assert.AreEqual(Littermate.Stage.Kept, m.Now);
            Assert.Less((m.At - Ground.Contain(you, 7f)).magnitude, 5f);
        }

        [Test]
        public void YouNeverEatItByAccident()
        {
            Littermate m = Trusting(out Vector3 you);
            // The mouth was open when it came to trust you, and stays open.
            for (float t = 0f; t < 20f; t += Dt) m.Tick(Dt, At(you, true));
            Assert.AreEqual(Littermate.Stage.Trusting, m.Now);
            // Short breaths, the way you eat anything else.
            for (float t = 0f; t < 40f; t += Dt) m.Tick(Dt, At(you, t % 2f < 1f));
            Assert.AreEqual(Littermate.Stage.Trusting, m.Now);
            for (float t = 0f; t < 1f; t += Dt) m.Tick(Dt, At(you));
            MateEvents all = MateEvents.None;
            for (float t = 0f; t < 6f; t += Dt) all |= m.Tick(Dt, At(you, true));
            Assert.IsTrue((all & MateEvents.Eaten) != 0);
        }

        [Test]
        public void LookingInsideDoesNotEatIt()
        {
            Littermate m = Trusting(out Vector3 you);
            for (float t = 0f; t < 2f; t += Dt) m.Tick(Dt, At(you));
            // Holding swallow while peeking is how you would fall in; it must not eat the littermate.
            for (float t = 0f; t < 20f; t += Dt) m.Tick(Dt, At(you, true, true, true));
            Assert.AreEqual(Littermate.Stage.Trusting, m.Now);
            Assert.AreEqual(0f, m.Going);
        }

        [Test]
        public void ItOnlyEatsWhatItAskedFor()
        {
            var m = new Littermate(Littermate.Game.Feed, 2);
            m.Come(Vector3.zero);
            for (float t = 0f; t < 15f; t += Dt) m.Tick(Dt, At(Vector3.zero));
            Assert.AreEqual(Littermate.Stage.Playing, m.Now);
            Assert.AreEqual(MateEvents.Refused, m.Offer((FoodKind)(((int)m.Wants + 1) % 6)));
            Assert.AreEqual(0, m.Count);
            FoodKind first = m.Wants;
            Assert.AreEqual(MateEvents.Took, m.Offer(first));
            Assert.AreNotEqual(first, m.Wants);
        }

        [Test]
        public void ItDoesNotMoveInTheDark()
        {
            var m = new Littermate(Littermate.Game.Lead, 2);
            m.Come(Vector3.zero);
            for (float t = 0f; t < 15f; t += Dt) m.Tick(Dt, At(Vector3.zero));
            Vector3 was = m.At;
            for (float t = 0f; t < 5f; t += Dt) m.Tick(Dt, At(Vector3.right * 9f, false, false));
            Assert.AreEqual(was, m.At);
            Assert.IsTrue(m.Tired);
        }

        [Test]
        public void AKeptOneBringsAPetalOnlyWhenYouMissOne()
        {
            Littermate m = Littermate.Old(Littermate.Game.Tag, 1, Vector3.zero, R);
            int gifts = 0;
            for (float t = 0f; t < 100f; t += Dt) if (m.Follow(Dt, At(Vector3.zero), 0, 1f, false) == MateEvents.Gift) gifts++;
            Assert.AreEqual(0, gifts);
            for (float t = 0f; t < 100f; t += Dt) if (m.Follow(Dt, At(Vector3.zero), 0, 1f, true) == MateEvents.Gift) gifts++;
            Assert.AreEqual(3, gifts);
        }
    }
}
