using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Gutrot.Tests
{
    public class SwallowTests
    {
        static readonly int[] FrameRates = { 30, 60, 144 };

        /// <summary>Runs a mouth and logs each event with the time it happened. Inputs are functions of time.</summary>
        static List<(MouthEvent What, float Time)> Run(Swallow mouth, int fps, float seconds,
            Func<float, bool> held, Func<float, bool> touching, Action afterTick = null)
        {
            var log = new List<(MouthEvent, float)>();
            int frames = (int)Math.Round(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                float time = i / (float)fps;
                MouthEvent e = mouth.Tick(1f / fps, held(time), touching(time));
                if (e != MouthEvent.None) log.Add((e, time));
                afterTick?.Invoke();
            }
            return log;
        }

        static int Count(List<(MouthEvent What, float Time)> log, MouthEvent e) => log.FindAll(x => x.What == e).Count;

        [Test]
        public void TapOpensFullyThenShutsOnce([ValueSource(nameof(FrameRates))] int fps)
        {
            var mouth = new Swallow();
            float widest = 0f;
            var log = Run(mouth, fps, 2f, t => t == 0f, _ => false, () => widest = Math.Max(widest, mouth.Openness));

            Assert.AreEqual(2, log.Count);
            Assert.AreEqual(MouthEvent.Opened, log[0].What);
            Assert.AreEqual(MouthEvent.ClosedEmpty, log[1].What);
            Assert.GreaterOrEqual(widest, 1f);
            Assert.AreEqual(MouthPhase.Shut, mouth.Phase);
            Assert.AreEqual(0f, mouth.Openness);
        }

        [Test]
        public void TapStillBitesFoodInReach([ValueSource(nameof(FrameRates))] int fps)
        {
            var log = Run(new Swallow(), fps, 2f, t => t == 0f, _ => true);
            CollectionAssert.AreEqual(new[] { MouthEvent.Opened, MouthEvent.Bit, MouthEvent.ClosedFull },
                log.ConvertAll(x => x.What));
        }

        [Test]
        public void HoldingChainsBites([ValueSource(nameof(FrameRates))] int fps)
        {
            var log = Run(new Swallow(), fps, 3f, _ => true, _ => true);
            Assert.GreaterOrEqual(Count(log, MouthEvent.Bit), 8);
            Assert.AreEqual(0, Count(log, MouthEvent.ClosedEmpty));
        }

        [Test]
        public void TouchBeforeTheMouthIsWideDoesNotBite()
        {
            const int fps = 1000;
            var mouth = new Swallow();
            var log = Run(mouth, fps, 1f, t => t < 0.05f, t => t < 0.01f);
            Assert.AreEqual(0, Count(log, MouthEvent.Bit));
            Assert.AreEqual(1, Count(log, MouthEvent.ClosedEmpty));

            mouth = new Swallow();
            float before = 0f, atBite = -1f;
            for (int i = 0; i < fps && atBite < 0f; i++)
            {
                if (mouth.Tick(1f / fps, true, true) == MouthEvent.Bit) atBite = mouth.Openness;
                else before = mouth.Openness;
            }
            Assert.Greater(atBite, 0.5f, "bit while barely open");
            Assert.Less(before, 0.6f, "ignored food while wide open");
        }

        [Test]
        public void ShutMouthIgnoresTouch()
        {
            var mouth = new Swallow();
            Assert.IsEmpty(Run(mouth, 60, 1f, _ => false, _ => true));
            Assert.AreEqual(0f, mouth.Openness);
        }

        [Test]
        public void OutOfBreathNeedsLettingGo([ValueSource(nameof(FrameRates))] int fps)
        {
            var mouth = new Swallow();
            var log = Run(mouth, fps, 10f, _ => true, _ => false);
            Assert.AreEqual(1, Count(log, MouthEvent.Opened), "reopened without letting go");
            Assert.AreEqual(1, Count(log, MouthEvent.ClosedEmpty));
            Assert.AreEqual(Swallow.LongestBreath, log[1].Time, 0.25f);

            mouth.Tick(1f / fps, false, false);
            Assert.AreEqual(MouthEvent.Opened, mouth.Tick(1f / fps, true, false));
        }

        [Test]
        public void LettingGoWhileTheMouthShutsAlsoRestoresBreath()
        {
            var mouth = new Swallow();
            for (int i = 0; i < 6000 && mouth.Phase != MouthPhase.Snapping; i++) mouth.Tick(1f / 60f, true, false);
            Assert.AreEqual(MouthPhase.Snapping, mouth.Phase);
            mouth.Tick(1f / 60f, false, false);
            var log = Run(mouth, 60, 1f, _ => true, _ => false);
            Assert.AreEqual(1, Count(log, MouthEvent.Opened));
        }

        [Test]
        public void TapTakesTheSameTimeAtAnyFrameRate()
        {
            float reference = ClosedAt(1000);
            foreach (int fps in FrameRates)
                Assert.AreEqual(reference, ClosedAt(fps), 2.5f / fps, $"{fps} fps");

            static float ClosedAt(int fps) => Run(new Swallow(), fps, 2f, t => t == 0f, _ => false)[1].Time;
        }

        [Test]
        public void HoldingEatsAtTheSamePaceAtAnyFrameRate()
        {
            const float seconds = 20f;
            float reference = Count(Run(new Swallow(), 144, seconds, _ => true, _ => true), MouthEvent.Bit);
            foreach (int fps in new[] { 30, 60 })
            {
                int bites = Count(Run(new Swallow(), fps, seconds, _ => true, _ => true), MouthEvent.Bit);
                Assert.AreEqual(reference, bites, reference * 0.15f, $"bites in {seconds} s at {fps} fps against 144 fps");
            }
        }

        [Test]
        public void AnyInputKeepsOpennessSaneAndClosesEveryOpening()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var random = new Random(seed);
                var mouth = new Swallow();
                bool open = false, bitten = false, held = false, touching = false;
                for (int i = 0; i < 1500; i++)
                {
                    if (random.Next(12) == 0) held = !held;
                    if (random.Next(8) == 0) touching = !touching;
                    // Mostly ordinary frames, now and then a long hitch.
                    float dt = random.Next(100) == 0 ? 0.5f : 0.004f + (float)random.NextDouble() * 0.03f;
                    Check(mouth.Tick(dt, held, touching));
                }
                for (int i = 0; i < 120; i++) Check(mouth.Tick(1f / 60f, false, false));
                Assert.IsFalse(open, $"seed {seed}: stuck open");
                Assert.AreEqual(MouthPhase.Shut, mouth.Phase, $"seed {seed}");

                void Check(MouthEvent e)
                {
                    if (!(mouth.Openness >= 0f && mouth.Openness <= 1.1f)) Assert.Fail($"seed {seed}: openness {mouth.Openness}");
                    switch (e)
                    {
                        case MouthEvent.Opened:
                            if (open) Assert.Fail($"seed {seed}: opened twice");
                            open = true; bitten = false;
                            break;
                        case MouthEvent.Bit:
                            if (!open || bitten) Assert.Fail($"seed {seed}: stray bite");
                            bitten = true;
                            break;
                        case MouthEvent.ClosedFull:
                        case MouthEvent.ClosedEmpty:
                            if (!open) Assert.Fail($"seed {seed}: closed twice");
                            if (bitten != (e == MouthEvent.ClosedFull)) Assert.Fail($"seed {seed}: {e} but bitten is {bitten}");
                            open = false;
                            break;
                    }
                }
            }
        }
    }
}
