using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public class AudioBusTests
    {
        [SetUp]
        public void SetUp() => AudioBus.ClearAll();

        [TearDown]
        public void TearDown() => AudioBus.ClearAll();

        [Test]
        public void LinearToDecibelsClampsQuietAndFullScale()
        {
            Assert.AreEqual(AudioMixMath.MinDecibels, AudioMixMath.LinearToDecibels(0f));
            Assert.AreEqual(AudioMixMath.MinDecibels, AudioMixMath.LinearToDecibels(-0.5f));
            Assert.AreEqual(0f, AudioMixMath.LinearToDecibels(1f), 1e-4f);
            Assert.AreEqual(0f, AudioMixMath.LinearToDecibels(2f), 1e-4f);
            Assert.Less(AudioMixMath.LinearToDecibels(0.5f), -5.5f);
            Assert.Greater(AudioMixMath.LinearToDecibels(0.5f), -6.5f);
        }

        [Test]
        public void StemWeightsScaleWithCombatIntensity()
        {
            StemWeights explore = AudioMixMath.TargetStemWeights(AudioMood.Explore);
            StemWeights tension = AudioMixMath.TargetStemWeights(AudioMood.Tension);
            StemWeights combat = AudioMixMath.TargetStemWeights(AudioMood.Combat);
            StemWeights boss = AudioMixMath.TargetStemWeights(AudioMood.Boss);

            Assert.Greater(explore.Explore, 0.5f);
            Assert.AreEqual(0f, explore.Combat);
            Assert.Greater(tension.Combat, 0f);
            Assert.Less(tension.Combat, combat.Combat);
            Assert.AreEqual(1f, combat.Combat);
            Assert.AreEqual(0f, combat.Boss);
            Assert.AreEqual(1f, boss.Boss);
        }

        [Test]
        public void EmitFromRingDispatchesCombatNotesAndMoodTransitions()
        {
            var ring = new Ring(1, false);
            ring.FoeN = 1;
            ring.Foes[0].Live = true;
            ring.Hero.SwingId = 1;
            ring.Hero.SwingKind = WeaponKind.Jaw;
            ring.Hero.Move = WeaponBook.Heavy;
            ring.Hero.Act = HeroAct.Sprint;
            ring.Notes[0] = new Note { What = Note.Hit, Who = 0, At = new Vector2(1f, 2f), Push = 4f };
            ring.Notes[1] = new Note { What = Note.Roll, At = Vector2.zero, Dir = Vector2.up };
            ring.Notes[2] = new Note { What = Note.Swallow, At = Vector2.zero, Push = 2f };
            ring.NoteN = 3;

            int hits = 0, blinks = 0, swallows = 0, swings = 0, steps = 0, moodChanges = 0;
            bool heavySwing = false;
            AudioMood lastMood = AudioMood.Silent;

            AudioBus.OnHitLanded += (_, _, _, _) => hits++;
            AudioBus.OnBlink += (_, _) => blinks++;
            AudioBus.OnSwallow += (_, _) => swallows++;
            AudioBus.OnAttackSwing += (_, heavy) => { swings++; heavySwing = heavy; };
            AudioBus.OnFootstep += (_, _) => steps++;
            AudioBus.OnCombatStateChanged += (_, next) => { moodChanges++; lastMood = next; };

            AudioMood mood = AudioMood.Silent;
            int lastSwing = 0;
            float stepClock = 0f;

            AudioBus.EmitFromRing(ring, false, ref mood, ref lastSwing, ref stepClock, 0.30f);

            Assert.AreEqual(1, hits);
            Assert.AreEqual(1, blinks);
            Assert.AreEqual(1, swallows);
            Assert.AreEqual(1, swings);
            Assert.IsTrue(heavySwing);
            Assert.AreEqual(1, steps);
            Assert.AreEqual(1, moodChanges);
            Assert.AreEqual(AudioMood.Combat, lastMood);

            // Second tick with same mood and same SwingId should not duplicate mood or swing events
            ring.NoteN = 0;
            AudioBus.EmitFromRing(ring, false, ref mood, ref lastSwing, ref stepClock, 0.05f);
            Assert.AreEqual(1, swings);
            Assert.AreEqual(1, moodChanges);

            // Victory transitions cleanly
            ring.Won = true;
            AudioBus.EmitFromRing(ring, false, ref mood, ref lastSwing, ref stepClock, 0.05f);
            Assert.AreEqual(AudioMood.Victory, lastMood);
            Assert.AreEqual(2, moodChanges);
        }

        [Test]
        public void ZoneAndPartBrokenEventsFireCleanly()
        {
            string zone = null;
            string part = null;
            AudioBus.OnZoneEntered += z => zone = z;
            AudioBus.OnPartBroken += (p, _) => part = p;

            AudioBus.ZoneEntered("grey_room");
            AudioBus.PartBroken("Tooth_Shell", Vector3.up);

            Assert.AreEqual("grey_room", zone);
            Assert.AreEqual("Tooth_Shell", part);
        }
    }
}
