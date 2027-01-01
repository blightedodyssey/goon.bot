using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class DungeonTests
    {
        const float Step = 1f / 60f;

        static DungeonWant Want(bool light = false, bool roll = false, Vector2 move = default, Vector2 aim = default)
        {
            if (aim == default) aim = Vector2.up;
            return new DungeonWant { Light = light, Roll = roll, Move = move, Aim = aim };
        }

        static void Frames(Ring ring, DungeonWant want, int n)
        {
            for (int i = 0; i < n; i++) ring.Tick(want, Step);
        }

        static void UntilIdle(Ring ring, DungeonWant want)
        {
            for (int i = 0; i < 180 && ring.Hero.Phase != HeroPhase.Idle; i++) ring.Tick(want, Step);
        }

        static int Tap(Ring ring)
        {
            ring.Tick(Want(light: true), Step);
            DungeonWant up = Want();
            ring.Tick(up, Step);
            UntilIdle(ring, up);
            return ring.Hero.Move;
        }

        [Test]
        public void ARollIsSafeForTheFirstWindowAndOpenBeforeItEnds()
        {
            var ring = new Ring(1, false);
            ring.Tick(Want(roll: true, move: Vector2.up), 0.02f);
            Assert.AreEqual(HeroPhase.Roll, ring.Hero.Phase);
            Assert.AreEqual(5, ring.Hero.Petals);

            DungeonWant coast = Want();
            for (int i = 0; i < 5; i++) ring.Tick(coast, 0.02f);
            ring.TryHitHero(ring.Hero.P + Vector2.left, 3f);
            Assert.AreEqual(5, ring.Hero.Petals);
            Assert.Greater(ring.Hero.SafeLeft, 0f);

            for (int i = 0; i < 6; i++) ring.Tick(coast, 0.02f);
            Assert.AreEqual(HeroPhase.Roll, ring.Hero.Phase);
            Assert.LessOrEqual(ring.Hero.SafeLeft, 0f);
            ring.TryHitHero(ring.Hero.P + Vector2.left, 3f);
            Assert.AreEqual(4, ring.Hero.Petals);
        }

        [Test]
        public void ALightPressedAtTheStartOfARollExpiresAndOneAtTheEndFires()
        {
            var early = new Ring(1, false);
            early.Tick(Want(roll: true, move: Vector2.up), 0.02f);
            early.Tick(Want(light: true), 0.02f);
            DungeonWant coast = Want();
            for (int i = 0; i < 40 && early.Hero.Phase == HeroPhase.Roll; i++) early.Tick(coast, 0.02f);
            Assert.AreEqual(HeroPhase.Idle, early.Hero.Phase);
            Assert.AreEqual(0, early.Hero.Swings);

            var late = new Ring(1, false);
            late.Tick(Want(roll: true, move: Vector2.up), 0.02f);
            DungeonWant wait = Want();
            for (int i = 0; i < 40 && late.Hero.RollLeft > 0.10f; i++) late.Tick(wait, 0.02f);
            Assert.AreEqual(HeroPhase.Roll, late.Hero.Phase);
            late.Tick(Want(light: true), 0.02f);
            for (int i = 0; i < 40 && late.Hero.Phase == HeroPhase.Roll; i++) late.Tick(wait, 0.02f);
            Assert.Greater(late.Hero.Swings, 0);
            Assert.AreNotEqual(HeroPhase.Roll, late.Hero.Phase);
        }

        [Test]
        public void RibLightsChainAndAHoldBecomesTheHeavy()
        {
            var ring = new Ring(3, false);
            Assert.AreEqual(0, Tap(ring));
            Assert.AreEqual(1, Tap(ring));
            Assert.AreEqual(2, Tap(ring));
            Assert.AreEqual(0, Tap(ring));

            Swing rib = WeaponBook.Get(WeaponKind.Rib, 0);
            float sum = rib.Wind + rib.Live + rib.Back;
            Assert.AreEqual(0.26f, sum, 0.001f);
            Assert.GreaterOrEqual(rib.Freeze, 0.05f);
            Assert.LessOrEqual(WeaponBook.Get(WeaponKind.Jaw, WeaponBook.Heavy).Freeze, 0.11f);

            var held = new Ring(3, false);
            DungeonWant down = Want(light: true);
            for (int i = 0; i < 15; i++) held.Tick(down, Step);
            Assert.AreEqual(WeaponBook.Heavy, held.Hero.Move);
            Assert.AreEqual(HeroPhase.Windup, held.Hero.Phase);
        }

        [Test]
        public void AtMostTwoFoesAttackAtOnce()
        {
            var ring = new Ring(2, false);
            ring.Wipe();
            Vector2 home = ring.Hero.P;
            ring.Add(FoeKind.Nurse, home + new Vector2(1.4f, 0.2f));
            ring.Add(FoeKind.Roller, home + new Vector2(0.2f, 1.5f));
            ring.Add(FoeKind.Hinge, home + new Vector2(-1.3f, 0.4f));
            ring.Add(FoeKind.Roller, home + new Vector2(0.5f, -1.4f));
            int peak = 0;
            bool told = false;
            DungeonWant still = Want();
            for (int i = 0; i < 180; i++)
            {
                ring.Tick(still, Step);
                int hot = ring.Hot();
                Assert.LessOrEqual(hot, 2);
                if (hot > peak) peak = hot;
                for (int f = 0; f < ring.FoeN; f++)
                    if (ring.Foes[f].TellDur > 0f)
                    {
                        told = true;
                        Assert.GreaterOrEqual(ring.Foes[f].TellDur, 0.40f);
                    }
            }
            Assert.GreaterOrEqual(peak, 1);
            Assert.IsTrue(told);
        }

        [Test]
        public void AHitStaggersAndAWallStopsTheBody()
        {
            var ring = new Ring(4, false);
            ring.Wipe();
            int i = ring.Add(FoeKind.Nurse, new Vector2(2f, 2f));
            int parts = ring.Foes[i].Parts;
            ring.Strike(i, Vector2.right, 4f, 1);
            Assert.Less(ring.Foes[i].Parts, parts);
            Assert.AreEqual(FoeMode.Stagger, ring.Foes[i].Mode);
            Assert.Greater(ring.Foes[i].Stun, 0f);

            ring.Wipe();
            i = ring.Add(FoeKind.Nurse, new Vector2(10.2f, 0f));
            ring.Strike(i, Vector2.right, 30f, 1);
            ring.Tick(Want(), 0.05f);
            float lim = Yard.Half - ring.Foes[i].Radius;
            Assert.LessOrEqual(ring.Foes[i].P.x, lim + 0.001f);
        }

        [Test]
        public void TheShelfIsAHopItsWallHoldsAndWaterCostsAPetal()
        {
            var hop = new Ring(5, false);
            hop.Hero.P = new Vector2(3f, 4.4f);
            hop.Hero.V = Vector2.zero;
            Frames(hop, Want(move: Yard.ScreenMove(new Vector2(0f, -1f))), 40);
            Assert.AreEqual(5, hop.Hero.Petals);
            Assert.Less(hop.Hero.P.y, 4f);
            Assert.AreEqual(0f, hop.Hero.Feet, 0.01f);
            hop.Hero.P = new Vector2(6f, 3.4f);
            Frames(hop, Want(move: Yard.ScreenMove(new Vector2(0f, 1f))), 40);
            Assert.Less(hop.Hero.P.y, 4f);

            var wet = new Ring(5, false);
            wet.Hero.P = new Vector2(-4.8f, -4f);
            wet.Hero.V = Vector2.zero;
            DungeonWant east0 = Want(move: Yard.ScreenMove(Vector2.right));
            for (int i = 0; i < 180 && (wet.Hero.Falling || wet.Hero.Petals == 5); i++) wet.Tick(east0, Step);
            Assert.AreEqual(4, wet.Hero.Petals);
            for (int i = 0; i < 12; i++) { wet.Tick(east0, Step); Assert.IsTrue(wet.Hero.Falling || !Yard.InPool(wet.Hero.P.x, wet.Hero.P.y)); }

            var stair = new Ring(5, false);
            stair.Hero.P = new Vector2(-0.2f, 6f);
            stair.Hero.V = Vector2.zero;
            DungeonWant east = Want(move: Yard.ScreenMove(Vector2.right));
            Frames(stair, east, 90);
            Assert.AreEqual(5, stair.Hero.Petals);
            Assert.IsFalse(stair.Hero.Falling);
            Assert.Greater(stair.Hero.P.x, 1.2f);
        }

        [Test]
        public void WavesEnterThroughGatesAndTheFirstTeachesWithTwoSlowOnes()
        {
            var ring = new Ring(1);
            Assert.AreEqual(2, ring.FoeN);
            for (int i = 0; i < ring.FoeN; i++)
            {
                Assert.AreEqual(FoeKind.Nurse, ring.Foes[i].Kind);
                Assert.Greater(ring.Foes[i].Enter, 0f);
                bool atGate = false;
                for (int g = 0; g < Yard.Ring.Length; g++)
                    if ((ring.Foes[i].P - Yard.Ring[g]).sqrMagnitude < 0.05f) atGate = true;
                Assert.IsTrue(atGate);
            }
            Vector2 start = ring.Foes[0].P;
            DungeonWant still = Want();
            Frames(ring, still, 24);
            Assert.Greater((ring.Foes[0].P - start).magnitude, 0.5f);

            for (int i = 0; i < ring.FoeN; i++) ring.HurtFoe(i, Vector2.right, 0f, 99, 0f, true);
            ring.Tick(still, Step);
            Assert.IsTrue(ring.Between);
            for (int i = 0; i < 220 && ring.Wave == 0; i++) ring.Tick(still, Step);
            Assert.AreEqual(1, ring.Wave);
            Assert.GreaterOrEqual(ring.FoeN, 3);
            bool nurse = false, roller = false, hinge = false;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (ring.Foes[i].Kind == FoeKind.Nurse) nurse = true;
                else if (ring.Foes[i].Kind == FoeKind.Roller) roller = true;
                else hinge = true;
            }
            Assert.IsTrue(nurse && roller && hinge);
        }

        [Test]
        public void TheThirdWaveComesFromTheShelfAndPoolGates()
        {
            var ring = new Ring(1);
            ring.Wave = 2;
            ring.BeginWave();
            bool shelf = false, pool = false;
            for (int i = 0; i < ring.FoeN; i++)
            {
                Assert.Greater(ring.Foes[i].Enter, 0f);
                for (int g = 0; g < Yard.Ring.Length; g++)
                {
                    Vector2 gate = Yard.Ring[g];
                    if ((ring.Foes[i].P - gate).sqrMagnitude > 0.05f) continue;
                    if (Yard.OnShelf(gate.x, gate.y)) shelf = true;
                    if (gate.y < -5f) pool = true;
                }
            }
            Assert.IsTrue(shelf);
            Assert.IsTrue(pool);
        }

        [Test]
        public void ClearingWaveFourGivesAWonMomentThenWavesKeepGoingAndGetHarder()
        {
            var ring = new Ring(1);
            ring.Wave = 3;
            ring.BeginWave();
            Assert.AreEqual(5, ring.FoeN);
            for (int i = 0; i < ring.FoeN; i++) ring.HurtFoe(i, Vector2.right, 0f, 99, 0f, true);
            DungeonWant still = Want();
            ring.Tick(still, Step);
            Assert.IsTrue(ring.Won);
            bool heard = false;
            for (int i = 0; i < ring.NoteN; i++) if (ring.Notes[i].What == Note.Win) heard = true;
            Assert.IsTrue(heard);

            for (int i = 0; i < 400 && ring.Wave == 3; i++) ring.Tick(still, Step);
            Assert.AreEqual(4, ring.Wave);
            Assert.IsFalse(ring.Won);
            Assert.AreEqual(1, ring.Loop);
            Assert.AreEqual(5, ring.FoeN);
            for (int i = 0; i < ring.FoeN; i++) ring.HurtFoe(i, Vector2.right, 0f, 99, 0f, true);
            for (int i = 0; i < 400 && ring.Wave == 4; i++) ring.Tick(still, Step);
            Assert.AreEqual(5, ring.Wave);
            Assert.AreEqual(6, ring.FoeN);
        }

        [Test]
        public void DeathFallsBrieflyAndRestartsFromWaveOne()
        {
            var ring = new Ring(1);
            ring.Wave = 2;
            ring.BeginWave();
            ring.Hero.Petals = 1;
            ring.TryHitHero(ring.Hero.P + Vector2.right, 3f);
            Assert.IsTrue(ring.Hero.Dead);
            float t = 0f;
            DungeonWant still = Want();
            while (ring.Hero.Dead && t < 2f) { ring.Tick(still, Step); t += Step; }
            Assert.IsFalse(ring.Hero.Dead);
            Assert.Less(t, 2f);
            Assert.AreEqual(0, ring.Wave);
            Assert.AreEqual(0, ring.Loop);
            Assert.AreEqual(1, ring.Deaths);
            Assert.AreEqual(2, ring.FoeN);
            for (int i = 0; i < ring.FoeN; i++) Assert.AreEqual(FoeKind.Nurse, ring.Foes[i].Kind);
        }

        static DungeonWant Mouth() => new DungeonWant { Swallow = true, Aim = Vector2.up };

        static void OpenAt(Ring ring, float openFor)
        {
            ring.Hero.Open = true;
            ring.Hero.OpenFor = openFor;
            ring.Hero.Face = Vector2.up;
            ring.Hero.Phase = HeroPhase.Idle;
        }

        static Vector2 Cone(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        static void Still(Foe[] foes, int i, Vector2 at)
        {
            Foe f = foes[i];
            f.P = at;
            f.V = Vector2.zero;
            f.Stun = 2f;
            f.Attacking = false;
            f.Mode = FoeMode.Stagger;
            foes[i] = f;
        }

        [Test]
        public void AnOpenHoleSwallowsTheFrontAndAMissKeepsHimOpen()
        {
            var front = new Ring(1, false);
            OpenAt(front, 0.05f);
            Assert.IsTrue(front.TryHitHero(front.Hero.P + Vector2.up, 4.5f, Gullet.Stone));
            Assert.AreEqual(5, front.Hero.Petals);
            Assert.AreEqual(Gullet.Stone, front.Hero.Gullet);
            Assert.IsTrue(front.Hero.Perfect);
            Assert.IsFalse(front.Hero.Open);
            Assert.AreEqual(1, front.Swallows);

            var late = new Ring(1, false);
            OpenAt(late, 0.22f);
            Assert.IsTrue(late.TryHitHero(late.Hero.P + Cone(50f), 4.5f, Gullet.Bolt));
            Assert.IsFalse(late.Hero.Perfect);
            Assert.AreEqual(0f, late.MoodLeft);
            Assert.AreEqual(5, late.Hero.Petals);

            var wide = new Ring(1, false);
            OpenAt(wide, 0.05f);
            Assert.IsFalse(wide.TryHitHero(wide.Hero.P + Cone(80f), 4.5f, Gullet.Jaw));
            Assert.AreEqual(4, wide.Hero.Petals);
            Assert.AreEqual(Gullet.Empty, wide.Hero.Gullet);

            var behind = new Ring(1, false);
            OpenAt(behind, 0.05f);
            Assert.IsFalse(behind.TryHitHero(behind.Hero.P + Vector2.down, 4.5f, Gullet.Spore));
            Assert.AreEqual(4, behind.Hero.Petals);

            var safe = new Ring(1, false);
            OpenAt(safe, 0.05f);
            safe.Hero.SafeLeft = 0.1f;
            Assert.IsFalse(safe.TryHitHero(safe.Hero.P + Vector2.up, 4.5f, Gullet.Stone));
            Assert.AreEqual(5, safe.Hero.Petals);
            Assert.AreEqual(Gullet.Empty, safe.Hero.Gullet);

            var whiff = new Ring(1, false);
            whiff.Tick(Mouth(), Step);
            Assert.IsTrue(whiff.Hero.Open);
            int n = 1;
            DungeonWant shut = Want();
            while (whiff.Hero.Open && n < 80) { whiff.Tick(shut, Step); n++; }
            Assert.IsFalse(whiff.Hero.Open);
            Assert.AreEqual(0.35f, n * Step, 0.02f);
            Assert.AreEqual(Gullet.Empty, whiff.Hero.Gullet);
            Assert.AreEqual(5, whiff.Hero.Petals);
        }

        [Test]
        public void APerfectSwallowSlowsTimeAndTheSpitIsTwiceAsHard()
        {
            var perfect = new Ring(1, false);
            OpenAt(perfect, 0.05f);
            perfect.TryHitHero(perfect.Hero.P + Vector2.up, 4.5f, Gullet.Spore);
            Assert.IsTrue(perfect.Hero.Perfect);
            Assert.Greater(perfect.MoodLeft, 0.2f);
            Assert.AreEqual(0.3f, perfect.MoodScale, 0.001f);
            Vector2 from = perfect.Hero.P;
            DungeonWant go = Want(move: Yard.ScreenMove(Vector2.up));
            for (int i = 0; i < 14; i++) perfect.Tick(go, Step);
            float slowed = (perfect.Hero.P - from).magnitude;

            var plain = new Ring(1, false);
            Vector2 start = plain.Hero.P;
            for (int i = 0; i < 14; i++) plain.Tick(go, Step);
            float full = (plain.Hero.P - start).magnitude;
            Assert.Greater(full, 0.4f);
            Assert.Less(slowed, full * 0.55f);

            perfect.Spit();
            float hard = perfect.TossPower;
            var late = new Ring(1, false);
            OpenAt(late, 0.22f);
            late.TryHitHero(late.Hero.P + Vector2.up, 4.5f, Gullet.Spore);
            Assert.IsFalse(late.Hero.Perfect);
            late.Spit();
            Assert.AreEqual(4.5f * 1.5f, late.TossPower, 0.05f);
            Assert.AreEqual(late.TossPower * 2f, hard, 0.05f);
            Assert.AreEqual(Gullet.Spore, perfect.TossKind);
            Assert.AreEqual(Gullet.Empty, perfect.Hero.Gullet);
        }

        [Test]
        public void SpitComesBackAsACloudAStoneOrAJaw()
        {
            var cloud = new Ring(2, false);
            int c = cloud.Add(FoeKind.Nurse, new Vector2(3.2f, 1.2f));
            Still(cloud.Foes, c, new Vector2(3.2f, 1.2f));
            Foe seeded = cloud.Foes[c];
            seeded.V = Vector2.right * 4f;
            cloud.Foes[c] = seeded;
            Gulp.Launch(cloud, Gullet.Spore, seeded.P, Vector2.right, 6f);
            cloud.TossP = seeded.P;
            cloud.TossV = Vector2.zero;
            var free = new Ring(2, false);
            int d = free.Add(FoeKind.Nurse, new Vector2(3.2f, 1.2f));
            Still(free.Foes, d, new Vector2(3.2f, 1.2f));
            Foe loose = free.Foes[d];
            loose.V = Vector2.right * 4f;
            free.Foes[d] = loose;
            Vector2 a = cloud.Foes[c].P, b = free.Foes[d].P;
            DungeonWant still = Want();
            for (int i = 0; i < 21; i++) { cloud.Tick(still, Step); free.Tick(still, Step); }
            float held = (cloud.Foes[c].P - a).magnitude;
            float open = (free.Foes[d].P - b).magnitude;
            Assert.Greater(open, 0.25f);
            Assert.Less(held, open * 0.75f);
            Assert.Less(cloud.Foes[c].Slow, 0.7f);

            float nearY = Bowl(false);
            float farY = Bowl(true);
            Assert.Greater(farY, nearY + 0.35f);

            var jaw = new Ring(3, false);
            jaw.Hero.P = new Vector2(0f, 2.2f);
            jaw.Hero.V = Vector2.zero;
            jaw.Hero.Face = Vector2.up;
            int j = jaw.Add(FoeKind.Nurse, new Vector2(0f, 3.35f));
            int parts = jaw.Foes[j].Parts;
            jaw.Hero.Gullet = Gullet.Jaw;
            jaw.Hero.HeldPower = 5f;
            jaw.Hero.Perfect = false;
            jaw.Tick(Mouth(), Step);
            Assert.IsTrue(jaw.Foes[j].Pinned);
            Assert.IsTrue(jaw.TossLatched);
            Assert.Less(jaw.Foes[j].Parts, parts);
            Assert.Greater(jaw.Foes[j].Parts, 0);
            for (int i = 0; i < 60; i++)
            {
                jaw.Tick(Want(), Step);
                Assert.IsTrue(jaw.Foes[j].Pinned);
            }
            for (int i = 0; i < 40; i++) jaw.Tick(Want(), Step);
            Assert.IsFalse(jaw.Foes[j].Pinned);
            Assert.IsTrue(jaw.Foes[j].Live);
        }

        static float Bowl(bool perfect)
        {
            var ring = new Ring(4, false);
            ring.Hero.P = new Vector2(0f, 2.2f);
            ring.Hero.V = Vector2.zero;
            ring.Hero.Face = Vector2.up;
            int a = ring.Add(FoeKind.Nurse, new Vector2(0f, 3.4f));
            int b = ring.Add(FoeKind.Nurse, new Vector2(0f, 5f));
            int pa = ring.Foes[a].Parts, pb = ring.Foes[b].Parts;
            Still(ring.Foes, a, new Vector2(0f, 3.4f));
            Still(ring.Foes, b, new Vector2(0f, 5f));
            ring.Hero.Gullet = Gullet.Stone;
            ring.Hero.HeldPower = 4.5f;
            ring.Hero.Perfect = perfect;
            ring.Tick(Mouth(), Step);
            Assert.IsTrue(ring.TossOn);
            Assert.AreEqual(Gullet.Stone, ring.TossKind);
            Assert.AreEqual(Gullet.Empty, ring.Hero.Gullet);
            for (int i = 0; i < 24; i++) ring.Tick(Want(), Step);
            Assert.Less(ring.Foes[a].Parts, pa);
            Assert.Less(ring.Foes[b].Parts, pb);
            return ring.Foes[a].P.y;
        }

        [Test]
        public void ASwallowBuffersAndARollCancelsAfterTheHit()
        {
            var buffered = new Ring(1, false);
            buffered.Tick(Want(light: true), Step);
            buffered.Tick(Want(), Step);
            Assert.AreEqual(HeroPhase.Windup, buffered.Hero.Phase);
            buffered.Tick(Mouth(), Step);
            Assert.IsFalse(buffered.Hero.Open);
            Assert.AreEqual(Btn.Swallow, buffered.Hero.Buf);
            bool opened = false;
            for (int i = 0; i < 12 && !opened; i++)
            {
                buffered.Tick(Want(), Step);
                opened = buffered.Hero.Open;
            }
            Assert.IsTrue(opened);
            Assert.AreEqual(Gullet.Empty, buffered.Hero.Gullet);

            var roll = new Ring(1, false);
            int foe = roll.Add(FoeKind.Nurse, roll.Hero.P + Vector2.up * 1.15f);
            Still(roll.Foes, foe, roll.Hero.P + Vector2.up * 1.15f);
            int parts = roll.Foes[foe].Parts;
            roll.Tick(Want(light: true), Step);
            roll.Tick(Want(), Step);
            Assert.AreEqual(HeroPhase.Windup, roll.Hero.Phase);
            bool cancelled = false, seen = false;
            DungeonWant mash = Want(roll: true);
            for (int i = 0; i < 30 && !cancelled; i++)
            {
                HeroPhase start = roll.Hero.Phase;
                roll.Tick(mash, Step);
                if (start == HeroPhase.Windup) Assert.AreNotEqual(HeroPhase.Roll, roll.Hero.Phase);
                if (start == HeroPhase.Active) seen = true;
                if (roll.Hero.Phase == HeroPhase.Roll) cancelled = true;
            }
            Assert.IsTrue(seen);
            Assert.IsTrue(cancelled);
            Assert.Less(roll.Foes[foe].Parts, parts);

            var heavy = new Ring(1, false);
            heavy.Hero.Gullet = Gullet.Stone;
            heavy.Hero.HeldPower = 4.5f;
            Frames(heavy, Want(light: true), 15);
            Assert.IsTrue(heavy.TossOn);
            Assert.AreEqual(Gullet.Empty, heavy.Hero.Gullet);
            Assert.AreEqual(Gullet.Stone, heavy.TossKind);
        }

        [Test]
        public void TheLastEnemySlowsTimeAndTheNextWaveStillComes()
        {
            var ring = new Ring(1);
            Assert.AreEqual(2, ring.FoeN);
            ring.HurtFoe(0, Vector2.right, 1f, 99, 0f, true);
            Assert.AreEqual(0f, ring.MoodLeft);
            ring.HurtFoe(1, Vector2.up, 1f, 99, 0f, true);
            Assert.GreaterOrEqual(ring.MoodLeft, 0.5f);
            Assert.Less(ring.MoodScale, 0.5f);
            DungeonWant still = Want();
            ring.Tick(still, Step);
            Assert.IsTrue(ring.Between);
            for (int i = 0; i < 220 && ring.Wave == 0; i++) ring.Tick(still, Step);
            Assert.AreEqual(1, ring.Wave);
        }
    }
}
