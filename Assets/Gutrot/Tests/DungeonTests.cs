using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class DungeonTests
    {
        const float Step = 1f / 60f;

        static DungeonWant Want(bool light = false, bool roll = false, Vector2 move = default, Vector2 aim = default, bool second = false, bool swallow = false)
        {
            if (aim == default) aim = Vector2.up;
            return new DungeonWant { Light = light, Roll = roll, Move = move, Aim = aim, Second = second, Swallow = swallow };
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
            Assert.GreaterOrEqual(rib.Wind, 0.10f);
            Assert.LessOrEqual(rib.Wind, 0.18f);
            Assert.AreEqual(Feel.LightStop, rib.Freeze, 0.001f);
            Assert.AreEqual(Feel.HeavyStop, WeaponBook.Get(WeaponKind.Jaw, WeaponBook.Heavy).Freeze, 0.001f);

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

        static int FindFoe(Ring ring, FoeKind kind)
        {
            for (int i = 0; i < ring.FoeN; i++) if (ring.Foes[i].Kind == kind) return i;
            return -1;
        }

        static bool Standable(Vector2 p)
        {
            if (!Yard.Inside(p.x, p.y) || Yard.Voids(p.x, p.y)) return false;
            Vector2 q = Yard.Push(p, Hero.Radius, out _, out _);
            return (q - p).sqrMagnitude < 1e-6f;
        }

        [Test]
        public void TheGreyRoomLoadsWithItsPropsAndDummies()
        {
            YardLayout prev = Yard.Layout;
            Yard.Use(YardLayout.Grey);
            try
            {
                Assert.AreEqual(30f, Yard.Size, 0.001f);
                Assert.AreEqual(15f, Yard.Half, 0.001f);
                Assert.AreEqual(4, Yard.Pillar.Length);
                Assert.AreEqual(4f, Grey.PoolX1 - Grey.PoolX0, 0.001f);
                Assert.AreEqual(3f, Grey.PoolZ1 - Grey.PoolZ0, 0.001f);
                Assert.AreEqual(1.2f, Grey.LedgeHigh, 0.001f);
                Assert.AreEqual(2f, Grey.GapX1 - Grey.GapX0, 0.001f);
                Assert.AreEqual(4, Grey.Doors.Length);
                Assert.AreEqual(1.5f, Grey.DoorWidths[0], 0.001f);
                Assert.AreEqual(2f, Grey.DoorWidths[1], 0.001f);
                Assert.AreEqual(3f, Grey.DoorWidths[2], 0.001f);
                Assert.AreEqual(4f, Grey.DoorWidths[3], 0.001f);
                Assert.Greater(Grey.Marks.Length, 100);

                var ring = new Ring(7, false);
                Grey.Start(ring);
                Assert.IsFalse(ring.Waves);
                Assert.AreEqual(3, ring.FoeN);
                int still = FindFoe(ring, FoeKind.DummyStill);
                int strike = FindFoe(ring, FoeKind.DummyStrike);
                int walk = FindFoe(ring, FoeKind.DummyWalk);
                Assert.GreaterOrEqual(still, 0);
                Assert.GreaterOrEqual(strike, 0);
                Assert.GreaterOrEqual(walk, 0);

                Vector2 start = ring.Hero.P;
                DungeonWant go = Want(move: Yard.ScreenMove(Vector2.right));
                for (int i = 0; i < 60; i++) ring.Tick(go, Step);
                Assert.Greater((ring.Hero.P - start).magnitude, 1.5f);
                Assert.IsTrue(ring.Foes[still].Live);

                Grey.Reset(ring);
                Assert.AreEqual(3, ring.FoeN);
                Assert.AreEqual(Grey.HeroStart, ring.Hero.P);
                Assert.AreEqual(Hero.Full, ring.Hero.Petals);
            }
            finally { Yard.Use(prev); }
        }

        [Test]
        public void HeCanReachEveryGreyMark()
        {
            YardLayout prev = Yard.Layout;
            Yard.Use(YardLayout.Grey);
            try
            {
                const float h = 0.25f;
                int n = Mathf.RoundToInt(Grey.Size / h);
                bool[] seen = new bool[n * n];
                int[] queue = new int[n * n];
                int head = 0, tail = 0;
                float half = Grey.Half;
                int CellX(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt((p.x + half) / h), 0, n - 1);
                int CellZ(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt((p.y + half) / h), 0, n - 1);
                Vector2 Centre(int ix, int iz) => new Vector2(-half + (ix + 0.5f) * h, -half + (iz + 0.5f) * h);
                int start = CellX(Grey.HeroStart) + CellZ(Grey.HeroStart) * n;
                seen[start] = true;
                queue[tail++] = start;
                int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
                while (head < tail)
                {
                    int c = queue[head++];
                    int ix = c % n, iz = c / n;
                    Vector2 a = Centre(ix, iz);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = ix + dx[d], nz = iz + dz[d];
                        if (nx < 0 || nx >= n || nz < 0 || nz >= n) continue;
                        int ni = nx + nz * n;
                        if (seen[ni]) continue;
                        Vector2 b = Centre(nx, nz);
                        if (!Standable(b) || Yard.Climbs(a, b) || Yard.Swallows(a, b)) continue;
                        seen[ni] = true;
                        queue[tail++] = ni;
                    }
                }
                foreach (Vector2 mark in Grey.Marks)
                {
                    int cx = CellX(mark), cz = CellZ(mark);
                    bool ok = false;
                    for (int ox = -2; ox <= 2 && !ok; ox++)
                        for (int oz = -2; oz <= 2 && !ok; oz++)
                        {
                            int ix = cx + ox, iz = cz + oz;
                            if (ix < 0 || ix >= n || iz < 0 || iz >= n) continue;
                            if (seen[ix + iz * n] && (Centre(ix, iz) - mark).magnitude <= 0.42f) ok = true;
                        }
                    Assert.IsTrue(ok, "unreachable mark " + mark);
                }
            }
            finally { Yard.Use(prev); }
        }

        [Test]
        public void HeGoesThroughEveryGreyDoor()
        {
            YardLayout prev = Yard.Layout;
            Yard.Use(YardLayout.Grey);
            try
            {
                foreach (Grey.Door door in Grey.Doors)
                {
                    var ring = new Ring(1, false);
                    Grey.Start(ring);
                    ring.Wipe();
                    ring.Hero.P = new Vector2(door.Centre.x, -1.5f);
                    ring.Hero.V = Vector2.zero;
                    DungeonWant north = Want(move: Yard.ScreenMove(Vector2.up));
                    Frames(ring, north, 90);
                    Assert.Greater(ring.Hero.P.y, 1f, "door " + door.Width);
                    Assert.Less(Mathf.Abs(ring.Hero.P.x - door.Centre.x), 0.7f, "door " + door.Width);
                }
            }
            finally { Yard.Use(prev); }
        }

        [Test]
        public void TheGreyLedgePoolAndGapWorkLikeTheArena()
        {
            YardLayout prev = Yard.Layout;
            Yard.Use(YardLayout.Grey);
            try
            {
                var hop = new Ring(5, false);
                Grey.Start(hop);
                hop.Wipe();
                hop.Hero.P = new Vector2(7f, 5.6f);
                hop.Hero.V = Vector2.zero;
                Frames(hop, Want(move: Yard.ScreenMove(Vector2.down)), 50);
                Assert.AreEqual(5, hop.Hero.Petals);
                Assert.Less(hop.Hero.P.y, 5f);
                Assert.AreEqual(0f, hop.Hero.Feet, 0.02f);

                var wall = new Ring(5, false);
                Grey.Start(wall);
                wall.Wipe();
                wall.Hero.P = new Vector2(7f, 4.2f);
                wall.Hero.V = Vector2.zero;
                Frames(wall, Want(move: Yard.ScreenMove(Vector2.up)), 50);
                Assert.AreEqual(5, wall.Hero.Petals);
                Assert.Less(wall.Hero.P.y, 5f);
                Assert.AreEqual(0f, wall.Hero.Feet, 0.02f);

                var stair = new Ring(5, false);
                Grey.Start(stair);
                stair.Wipe();
                stair.Hero.P = new Vector2(2f, 9f);
                stair.Hero.V = Vector2.zero;
                Frames(stair, Want(move: Yard.ScreenMove(Vector2.right)), 90);
                Assert.AreEqual(5, stair.Hero.Petals);
                Assert.Greater(stair.Hero.P.x, 5f);
                Assert.IsFalse(stair.Hero.Falling);
                Assert.AreEqual(1.2f, stair.Hero.Feet, 0.02f);

                var wet = new Ring(5, false);
                Grey.Start(wet);
                wet.Wipe();
                wet.Hero.P = new Vector2(-10f, -6f);
                wet.Hero.V = Vector2.zero;
                DungeonWant south = Want(move: Yard.ScreenMove(Vector2.down));
                for (int i = 0; i < 180 && (wet.Hero.Falling || wet.Hero.Petals == 5); i++) wet.Tick(south, Step);
                Assert.AreEqual(4, wet.Hero.Petals);
                for (int i = 0; i < 12; i++) { wet.Tick(south, Step); Assert.IsTrue(wet.Hero.Falling || !Yard.InPool(wet.Hero.P.x, wet.Hero.P.y)); }

                var gap = new Ring(5, false);
                Grey.Start(gap);
                gap.Wipe();
                gap.Hero.P = new Vector2(-1f, -3f);
                gap.Hero.V = Vector2.zero;
                for (int i = 0; i < 180 && (gap.Hero.Falling || gap.Hero.Petals == 5); i++) gap.Tick(south, Step);
                Assert.AreEqual(4, gap.Hero.Petals);
                Assert.IsFalse(Yard.InPool(gap.Hero.P.x, gap.Hero.P.y));
            }
            finally { Yard.Use(prev); }
        }

        [Test]
        public void TheGreyDummiesStandStrikeWalkAndReset()
        {
            YardLayout prev = Yard.Layout;
            Yard.Use(YardLayout.Grey);
            try
            {
                var ring = new Ring(3, false);
                Grey.Start(ring);
                int still = FindFoe(ring, FoeKind.DummyStill);
                int strike = FindFoe(ring, FoeKind.DummyStrike);
                int walk = FindFoe(ring, FoeKind.DummyWalk);
                Vector2 stillAt = ring.Foes[still].P;
                for (int i = 0; i < 20; i++) ring.HurtFoe(still, Vector2.right, 5f, 99, 0.06f, true);
                Assert.IsTrue(ring.Foes[still].Live);
                Assert.AreEqual(1, ring.Foes[still].Parts);
                Assert.AreEqual(stillAt, ring.Foes[still].P);

                Vector2 walkStart = ring.Foes[walk].P;
                float walkFar = 0f, lastStart = -1f, lastDur = 0f;
                int strikes = 0;
                FoeMode prevStrikeMode = ring.Foes[strike].Mode;
                for (int i = 0; i < 720; i++)
                {
                    ring.Tick(Want(), Step);
                    float t = i * Step;
                    walkFar = Mathf.Max(walkFar, (ring.Foes[walk].P - walkStart).magnitude);
                    Foe sf = ring.Foes[strike];
                    if (sf.Mode == FoeMode.Tell && prevStrikeMode != FoeMode.Tell)
                    {
                        if (lastStart >= 0f) Assert.AreEqual(2f, t - lastStart, 0.06f);
                        lastStart = t;
                        lastDur = 0f;
                    }
                    if (sf.Mode == FoeMode.Tell)
                    {
                        lastDur += Step;
                        Assert.AreEqual(0.6f, sf.TellDur, 0.001f);
                    }
                    if (sf.Mode == FoeMode.Strike && prevStrikeMode != FoeMode.Strike) strikes++;
                    prevStrikeMode = sf.Mode;
                }
                Assert.Greater(walkFar, 1f);
                Assert.GreaterOrEqual(strikes, 5);
                Assert.AreEqual(0.6f, lastDur, 0.06f);

                int roll = Grey.AddReal(ring, FoeKind.Roller);
                int nurse = Grey.AddReal(ring, FoeKind.Nurse);
                int hinge = Grey.AddReal(ring, FoeKind.Hinge);
                Assert.AreEqual(FoeKind.Roller, ring.Foes[roll].Kind);
                Assert.AreEqual(FoeKind.Nurse, ring.Foes[nurse].Kind);
                Assert.AreEqual(FoeKind.Hinge, ring.Foes[hinge].Kind);
                Assert.IsFalse(ring.Foes[roll].Immortal);
                Grey.Clear(ring);
                Assert.AreEqual(0, ring.FoeN);
                ring.Hero.Petals = 2;
                ring.Hero.P = new Vector2(5f, -5f);
                Grey.Reset(ring);
                Assert.AreEqual(3, ring.FoeN);
                Assert.AreEqual(Hero.Full, ring.Hero.Petals);
                Assert.AreEqual(Grey.HeroStart, ring.Hero.P);

                var fight = new Ring(3, false);
                Grey.Start(fight);
                int target = FindFoe(fight, FoeKind.DummyStill);
                fight.Hero.P = fight.Foes[target].P + new Vector2(-1.8f, 0f);
                fight.Hero.V = Vector2.zero;
                fight.Hero.Face = Vector2.right;
                fight.Hero.Aim = Vector2.right;
                fight.Tick(Want(light: true, aim: Vector2.right), Step);
                fight.Tick(Want(aim: Vector2.right), Step);
                UntilIdle(fight, Want(aim: Vector2.right));
                Assert.AreEqual(target, fight.LastHitWho);
                Assert.Greater(fight.LastHitDamage, 0);
                Assert.Greater(fight.LastHitDist, 0f);
                Assert.IsTrue(fight.Foes[target].Live);
            }
            finally { Yard.Use(prev); }
        }

        [Test]
        public void JawHasThreeAttacksAHeavyARunAndAClamp()
        {
            Winds(WeaponKind.Jaw, 0.22f, 0.34f);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Jaw, 0).Shape);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Jaw, 1).Shape);
            Assert.AreEqual(SwingShape.Shock, WeaponBook.Get(WeaponKind.Jaw, 2).Shape);
            Assert.AreEqual(SwingShape.Bite, WeaponBook.Get(WeaponKind.Jaw, WeaponBook.Heavy).Shape);
            Assert.AreEqual(SwingShape.Upper, WeaponBook.Get(WeaponKind.Jaw, WeaponBook.Run).Shape);
            Assert.AreEqual(SwingShape.Clamp, WeaponBook.Get(WeaponKind.Jaw, WeaponBook.Second).Shape);
            var chain = Arm(WeaponKind.Jaw);
            ChainMoves(chain);
            for (int m = 0; m < 6; m++) Leaves(Arm(WeaponKind.Jaw), m);

            var shock = Arm(WeaponKind.Jaw);
            int near = FoeAt(shock, new Vector2(0f, 4.5f));
            int far = FoeAt(shock, new Vector2(0f, 8.2f));
            int nearParts = shock.Foes[near].Parts;
            int farParts = shock.Foes[far].Parts;
            shock.Hero.Begin(shock, 2, 0f);
            for (int i = 0; i < 70; i++) shock.Tick(Want(aim: Vector2.up), Step);
            Assert.IsTrue(shock.ShockOn || shock.ShockAge > 0f);
            Assert.Less(shock.Foes[near].Parts, nearParts);
            Assert.AreEqual(farParts, shock.Foes[far].Parts);

            var bite = Arm(WeaponKind.Jaw);
            int held = FoeAt(bite, new Vector2(0f, 3.35f));
            HoldUntilHeavy(bite);
            for (int i = 0; i < 50 && bite.JawWho != held; i++) bite.Tick(Want(light: true, aim: Vector2.up), Step);
            Assert.AreEqual(held, bite.JawWho);
            Assert.IsTrue(bite.Foes[held].Pulled);

            var run = Arm(WeaponKind.Jaw);
            int cut = FoeAt(run, new Vector2(0f, 3.8f));
            int cutParts = run.Foes[cut].Parts;
            RunAt(run);
            for (int i = 0; i < 60 && run.Foes[cut].Parts == cutParts; i++) run.Tick(Want(aim: Vector2.up), Step);
            Assert.AreEqual(WeaponBook.Run, run.Hero.Move);
            Assert.Less(run.Foes[cut].Parts, cutParts);

            var clamp = Arm(WeaponKind.Jaw);
            float y0 = clamp.Hero.P.y;
            clamp.Tick(Want(second: true, aim: Vector2.up), Step);
            Assert.AreEqual(WeaponBook.Second, clamp.Hero.Move);
            for (int i = 0; i < 80; i++) clamp.Tick(Want(aim: Vector2.up), Step);
            float gain = clamp.Hero.P.y - y0;
            Assert.Greater(gain, 4.6f);
            Assert.Less(gain, 6.2f);
            Assert.IsFalse(clamp.Hero.Falling);
            Assert.IsFalse(Yard.InPool(clamp.Hero.P.x, clamp.Hero.P.y));
        }

        [Test]
        public void RibHasThreeAttacksAHeavyARunAndAGrapple()
        {
            Winds(WeaponKind.Rib, 0.10f, 0.18f);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Rib, 0).Shape);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Rib, 1).Shape);
            Assert.AreEqual(SwingShape.Pull, WeaponBook.Get(WeaponKind.Rib, 2).Shape);
            Assert.AreEqual(SwingShape.Yank, WeaponBook.Get(WeaponKind.Rib, WeaponBook.Heavy).Shape);
            Assert.AreEqual(SwingShape.Slide, WeaponBook.Get(WeaponKind.Rib, WeaponBook.Run).Shape);
            Assert.AreEqual(SwingShape.Grapple, WeaponBook.Get(WeaponKind.Rib, WeaponBook.Second).Shape);
            ChainMoves(Arm(WeaponKind.Rib));
            for (int m = 0; m < 6; m++) Leaves(Arm(WeaponKind.Rib), m);

            var spin = Arm(WeaponKind.Rib);
            int back = FoeAt(spin, new Vector2(0f, 0.7f));
            float backY = spin.Foes[back].P.y;
            bool pulled = false;
            float bestY = backY;
            spin.Hero.Begin(spin, 2, 0f);
            for (int i = 0; i < 70; i++)
            {
                spin.Tick(Want(aim: Vector2.up), Step);
                if (spin.Foes[back].Pulled) pulled = true;
                if (spin.Foes[back].P.y > bestY) bestY = spin.Foes[back].P.y;
            }
            Assert.IsTrue(pulled);
            Assert.Greater(bestY, backY + 0.3f);

            var yank = Arm(WeaponKind.Rib);
            int body = FoeAt(yank, new Vector2(0f, 4.4f));
            int bodyParts = yank.Foes[body].Parts;
            float bodyY = yank.Foes[body].P.y;
            bool hooked = false;
            HoldUntilHeavy(yank);
            for (int i = 0; i < 70; i++)
            {
                yank.Tick(Want(aim: Vector2.up), Step);
                if (yank.HookOn || yank.Foes[body].Pulled) hooked = true;
            }
            Assert.Less(yank.Foes[body].Parts, bodyParts);
            Assert.IsTrue(hooked);
            Assert.Less(yank.Foes[body].P.y, bodyY);

            var run = Arm(WeaponKind.Rib);
            int leg = FoeAt(run, new Vector2(0f, 3.7f));
            int legParts = run.Foes[leg].Parts;
            RunAt(run);
            for (int i = 0; i < 60 && run.Foes[leg].Parts == legParts; i++) run.Tick(Want(aim: Vector2.up), Step);
            Assert.AreEqual(WeaponBook.Run, run.Hero.Move);
            Assert.Less(run.Foes[leg].Parts, legParts);

            var hook = Arm(WeaponKind.Rib);
            hook.Hero.P = new Vector2(7.2f, 6.2f);
            hook.Hero.Face = Vector2.right;
            hook.Hero.Aim = Vector2.right;
            float x0 = hook.Hero.P.x;
            hook.Tick(Want(second: true, aim: Vector2.right), Step);
            Assert.AreEqual(WeaponBook.Second, hook.Hero.Move);
            for (int i = 0; i < 70; i++) hook.Tick(Want(aim: Vector2.right), Step);
            Assert.Greater(hook.Hero.P.x, x0 + 1f);
            Assert.IsFalse(hook.Hero.Falling);
            Assert.IsTrue(Yard.OnShelf(hook.Hero.P.x, hook.Hero.P.y));
        }

        [Test]
        public void BellHasThreeAttacksAHeavyARunAndAHalt()
        {
            Winds(WeaponKind.Bell, 0.16f, 0.24f);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Bell, 0).Shape);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Bell, 1).Shape);
            Assert.AreEqual(SwingShape.Arc, WeaponBook.Get(WeaponKind.Bell, 2).Shape);
            Assert.AreEqual(SwingShape.Whirl, WeaponBook.Get(WeaponKind.Bell, WeaponBook.Heavy).Shape);
            Assert.AreEqual(SwingShape.BellThrow, WeaponBook.Get(WeaponKind.Bell, WeaponBook.Run).Shape);
            Assert.AreEqual(SwingShape.Halt, WeaponBook.Get(WeaponKind.Bell, WeaponBook.Second).Shape);
            ChainMoves(Arm(WeaponKind.Bell));
            for (int m = 0; m < 6; m++) Leaves(Arm(WeaponKind.Bell), m);

            var halt = Arm(WeaponKind.Bell);
            int close = FoeAt(halt, new Vector2(0f, 6.2f));
            int away = FoeAt(halt, new Vector2(0f, 10.2f));
            halt.Tick(Want(second: true, aim: Vector2.up), Step);
            Assert.AreEqual(WeaponBook.Second, halt.Hero.Move);
            float held = 0f;
            for (int i = 0; i < 50; i++)
            {
                halt.Tick(Want(aim: Vector2.up), Step);
                if (halt.Foes[close].Stun > held) held = halt.Foes[close].Stun;
                Assert.AreEqual(0f, halt.Foes[away].Stun, 0.001f);
            }
            Assert.Greater(held, 0.5f);
            Assert.IsFalse(halt.Foes[close].Attacking);

            var whirl = Arm(WeaponKind.Bell);
            HoldUntilHeavy(whirl);
            Assert.IsTrue(whirl.Hero.Warding);
            int petals = whirl.Hero.Petals;
            Assert.IsFalse(whirl.TryHitHero(whirl.Hero.P + Vector2.up, 3f));
            Assert.AreEqual(petals, whirl.Hero.Petals);
            var hold = Want(light: true, aim: Vector2.up);
            for (int i = 0; i < 30; i++) whirl.Tick(hold, Step);
            Assert.AreEqual(HeroPhase.Active, whirl.Hero.Phase);
            Assert.AreEqual(WeaponBook.Heavy, whirl.Hero.Move);
            Assert.IsFalse(whirl.TryHitHero(whirl.Hero.P + Vector2.up, 3f, Gullet.Bolt, 1, -1, false, true));
            Assert.AreEqual(petals - 1, whirl.Hero.Petals);

            var run = Arm(WeaponKind.Bell);
            int ahead = FoeAt(run, new Vector2(0f, 5.2f));
            int aheadParts = run.Foes[ahead].Parts;
            bool flew = false;
            RunAt(run);
            if (run.BellOn) flew = true;
            for (int i = 0; i < 60; i++)
            {
                run.Tick(Want(aim: Vector2.up), Step);
                if (run.BellOn) flew = true;
            }
            Assert.AreEqual(WeaponBook.Run, run.Hero.Move);
            Assert.IsTrue(flew);
            Assert.Less(run.Foes[ahead].Parts, aheadParts);
        }

        [Test]
        public void AFinisherSwallowsARipeFoeForAPetalAndAFreeSpit()
        {
            var low = new Foe { Live = true, Parts = 14, Max = 100 };
            var high = new Foe { Live = true, Parts = 16, Max = 100 };
            var dummy = new Foe { Live = true, Immortal = true, Stun = 1f, Parts = 1, Max = 1 };
            Assert.IsTrue(Foe.Ripe(low));
            Assert.IsFalse(Foe.Ripe(high));
            Assert.IsFalse(Foe.Ripe(dummy));

            var ring = Arm(WeaponKind.Rib);
            int i = FoeAt(ring, new Vector2(0f, 3.1f));
            Foe f = ring.Foes[i];
            f.Stun = 1f;
            ring.Foes[i] = f;
            Assert.IsTrue(Foe.Ripe(ring.Foes[i]));
            ring.Hero.Petals = 3;
            int petals = ring.Hero.Petals;
            ring.Tick(Want(second: true, aim: Vector2.up), Step);
            Assert.Greater(ring.Hero.FinishLeft, 0.5f);
            Assert.GreaterOrEqual(ring.Stop, Feel.FinishStop);
            Assert.IsTrue(ring.Foes[i].Gulped);
            Assert.AreEqual(HeroAct.Finish, ring.Hero.Act);
            Assert.IsFalse(ring.TryHitHero(ring.Hero.P + Vector2.up, 4f));
            Assert.AreEqual(petals, ring.Hero.Petals);
            for (int n = 0; n < 120 && ring.Hero.Gullet == Gullet.Empty; n++) ring.Tick(Want(aim: Vector2.up), Step);
            Assert.IsFalse(ring.Foes[i].Live);
            Assert.AreEqual(petals + 1, ring.Hero.Petals);
            Assert.AreEqual(Gullet.Spore, ring.Hero.Gullet);
            ring.Tick(Want(swallow: true, aim: Vector2.up), Step);
            Assert.IsTrue(ring.TossOn);
            Assert.AreEqual(Gullet.Empty, ring.Hero.Gullet);
            Assert.AreEqual(Gullet.Spore, ring.TossKind);
        }

        [Test]
        public void AnAttackBendsStepsAndStopsAtWaterAndLedges()
        {
            var bend = Arm(WeaponKind.Rib);
            Vector2 dir = Cone(40f);
            FoeAt(bend, bend.Hero.P + dir * 1.2f);
            Vector2 start = bend.Hero.P;
            bend.Hero.Begin(bend, 0, 0f);
            float left = Vector2.Angle(bend.Hero.Face, dir);
            Assert.Greater(left, 15f);
            Assert.Less(left, 25f);
            Assert.LessOrEqual(Vector2.Angle(Vector2.up, bend.Hero.Face), Feel.AimBend + 0.1f);
            Assert.Greater((bend.Hero.P - start).magnitude, 0.3f);
            Assert.LessOrEqual((bend.Hero.P - start).magnitude, Feel.StepMax + 0.05f);

            var wet = Arm(WeaponKind.Rib);
            wet.Hero.P = new Vector2(-4.6f, -4f);
            wet.Hero.Face = Vector2.right;
            wet.Hero.Aim = Vector2.right;
            wet.Hero.Begin(wet, WeaponBook.Run, 0f);
            Assert.IsFalse(Yard.InPool(wet.Hero.P.x, wet.Hero.P.y));
            Assert.IsFalse(wet.Hero.Falling);
            Assert.Greater(wet.Hero.P.x, -4.6f);
            Assert.Less(wet.Hero.P.x, -4.2f);

            var lip = Arm(WeaponKind.Rib);
            lip.Hero.P = new Vector2(3f, 4.3f);
            lip.Hero.Face = Vector2.down;
            lip.Hero.Aim = Vector2.down;
            lip.Hero.Begin(lip, WeaponBook.Run, 0f);
            Assert.IsTrue(Yard.OnShelf(lip.Hero.P.x, lip.Hero.P.y));
            Assert.IsFalse(lip.Hero.Falling);
            Assert.Less(lip.Hero.P.y, 4.3f);
        }

        [Test]
        public void ALightLeavesATellAndAHeavyOrCounterBreaksIt()
        {
            var ring = Arm(WeaponKind.Rib);
            int light = FoeAt(ring, new Vector2(0f, 3.4f));
            Tell(ring, light);
            ring.Hero.Move = 0;
            ring.Hero.SwingKind = WeaponKind.Rib;
            ring.HurtFoe(light, Vector2.up, 2.4f, 1, Feel.LightStop, true);
            Assert.AreEqual(FoeMode.Tell, ring.Foes[light].Mode);
            Assert.IsTrue(ring.Foes[light].Attacking);
            Assert.Greater(ring.Foes[light].V.magnitude, 0.2f);
            Assert.Less(ring.Foes[light].Parts, 40);

            int heavy = FoeAt(ring, new Vector2(1.2f, 3.4f));
            Tell(ring, heavy);
            ring.Hero.Move = WeaponBook.Heavy;
            ring.HurtFoe(heavy, Vector2.up, 6f, 1, Feel.HeavyStop, true);
            Assert.AreEqual(FoeMode.Stagger, ring.Foes[heavy].Mode);
            Assert.IsFalse(ring.Foes[heavy].Attacking);
            Assert.Greater(ring.Foes[heavy].Down, 0f);

            int counter = FoeAt(ring, new Vector2(-1.2f, 3.4f));
            Tell(ring, counter);
            ring.Hero.Move = 0;
            ring.Hero.CounterLeft = 1f;
            ring.HurtFoe(counter, Vector2.up, 2.4f, 1, Feel.LightStop, true);
            Assert.AreEqual(2, ring.LastHitDamage);
            Assert.AreEqual(FoeMode.Stagger, ring.Foes[counter].Mode);
            Assert.IsFalse(ring.Foes[counter].Attacking);
        }

        [Test]
        public void ABellHitOnTheBeatRingsGoldAndEveryThirdDoubles()
        {
            var ring = Arm(WeaponKind.Bell);
            int i = FoeAt(ring, new Vector2(0f, 3.4f));
            ring.Hero.SwingKind = WeaponKind.Bell;
            ring.Hero.SwingId = 4;
            ring.Hero.Move = 0;
            ring.Beat = 0.45f;
            Assert.IsTrue(ring.OnBeat);
            int[] got = new int[3];
            for (int n = 0; n < 3; n++)
            {
                ring.HurtFoe(i, Vector2.up, 2f, 1, Feel.LightStop, true);
                got[n] = ring.LastHitDamage;
                Assert.AreEqual(ring.Hero.SwingId, ring.GoldSwing);
            }
            Assert.AreEqual(1, got[0]);
            Assert.AreEqual(1, got[1]);
            Assert.AreEqual(2, got[2]);
            Assert.AreEqual(3, ring.BeatHits);

            ring.Beat = 0.1f;
            ring.GoldSwing = -1;
            int hits = ring.BeatHits;
            Assert.IsFalse(ring.OnBeat);
            ring.HurtFoe(i, Vector2.up, 2f, 1, Feel.LightStop, true);
            Assert.AreEqual(1, ring.LastHitDamage);
            Assert.AreEqual(-1, ring.GoldSwing);
            Assert.AreEqual(hits, ring.BeatHits);
        }

        [Test]
        public void HisPicturesFollowActAndActT()
        {
            var h = new Hero();
            int move, frame;
            bool weapon;
            h.Act = HeroAct.Idle;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveIdle, move);
            Assert.AreEqual(0, frame);
            HeroView.ChooseFrame(h, 0f, 0.36f, out move, out frame, out weapon);
            Assert.AreEqual(1, frame);
            HeroView.ChooseFrame(h, 0f, 1.36f, out move, out frame, out weapon);
            Assert.AreEqual(4, frame);

            h.Act = HeroAct.Run;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunA, move);
            Assert.AreEqual(0, frame);
            HeroView.ChooseFrame(h, 1.30f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunA, move);
            Assert.AreEqual(3, frame);
            HeroView.ChooseFrame(h, 1.70f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunB, move);
            Assert.AreEqual(0, frame);
            HeroView.ChooseFrame(h, 3.40f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunA, move);
            Assert.AreEqual(0, frame);

            h.Act = HeroAct.Skid;
            h.ActT = 0.2f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunA, move);
            Assert.AreEqual(4, frame);
            h.ActT = 0.8f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveRunB, move);
            Assert.AreEqual(4, frame);

            h.Act = HeroAct.Flinch;
            h.ActT = 0.2f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveHurt, move);
            Assert.AreEqual(0, frame);
            h.ActT = 0.8f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(1, frame);
            h.Act = HeroAct.Down;
            h.Stun = 0.55f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(2, frame);
            h.Stun = 0.3f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(3, frame);
            h.Act = HeroAct.Rise;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(4, frame);

            h.Act = HeroAct.Attack;
            h.SwingKind = WeaponKind.Jaw;
            h.Move = WeaponBook.Heavy;
            h.Phase = HeroPhase.Windup;
            h.Wind = 0.32f;
            h.At = 0.10f;
            h.Live = 0.18f;
            h.Back = 0.34f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveJawHeavy, move);
            Assert.IsTrue(weapon);
            Assert.AreEqual(0, frame);
            h.At = 0.24f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(1, frame);
            h.Phase = HeroPhase.Active;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(2, frame);
            h.Phase = HeroPhase.Recover;
            h.At = 0.55f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(3, frame);
            h.At = 0.78f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(4, frame);

            h.Act = HeroAct.Plunge;
            h.ActT = 0.5f;
            HeroView.ChooseFrame(h, 0f, 0f, out move, out frame, out weapon);
            Assert.AreEqual(HeroView.MoveJawPlunge, move);
            Assert.IsTrue(weapon);
        }

        static Ring Arm(WeaponKind kind)
        {
            var ring = new Ring(9, false);
            ring.Hero.A = kind;
            ring.Hero.B = kind;
            ring.Hero.Slot = 0;
            Home(ring);
            return ring;
        }

        static void Home(Ring ring)
        {
            Hero h = ring.Hero;
            h.P = new Vector2(0f, 2.2f);
            h.V = Vector2.zero;
            h.Face = Vector2.up;
            h.Aim = Vector2.up;
            h.Phase = HeroPhase.Idle;
            h.RunFor = 0f;
            h.FinishLeft = 0f;
            h.FinishWho = -1;
            h.Gullet = Gullet.Empty;
            h.Falling = false;
            h.Dead = false;
            h.Open = false;
            h.Stun = 0f;
            h.Downed = false;
            h.Air = 0f;
            h.SkidLeft = 0f;
            h.Plunging = false;
            h.Buf = Btn.None;
            h.BufLeft = 0f;
            h.SafeLeft = 0f;
            h.Fired = false;
            h.At = 0f;
        }

        static int FoeAt(Ring ring, Vector2 p)
        {
            int i = ring.Add(FoeKind.Nurse, p);
            Foe f = ring.Foes[i];
            f.Parts = 40;
            f.Max = 40;
            f.Stun = 0f;
            f.Down = 0f;
            f.P = p;
            f.V = Vector2.zero;
            f.Mode = FoeMode.Idle;
            f.Attacking = false;
            f.Live = true;
            f.Enter = 30f;
            f.Goal = p;
            f.Pinned = false;
            f.Pulled = false;
            f.Gulped = false;
            ring.Foes[i] = f;
            return i;
        }

        static void Tell(Ring ring, int i)
        {
            Foe f = ring.Foes[i];
            f.Mode = FoeMode.Tell;
            f.Attacking = true;
            f.ModeT = 0.4f;
            f.Stun = 0f;
            f.Down = 0f;
            ring.Foes[i] = f;
        }

        static void Winds(WeaponKind kind, float lo, float hi)
        {
            float arc = -1f, reach = -1f, wind = -1f;
            for (int m = 0; m < 6; m++)
            {
                Swing s = WeaponBook.Get(kind, m);
                Assert.GreaterOrEqual(s.Wind, lo, kind + " " + m);
                Assert.LessOrEqual(s.Wind, hi, kind + " " + m);
                Assert.GreaterOrEqual(s.Step, Feel.StepMin, kind + " " + m);
                Assert.LessOrEqual(s.Step, Feel.StepMax, kind + " " + m);
                float stop = m == WeaponBook.Heavy ? Feel.HeavyStop : Feel.LightStop;
                Assert.AreEqual(stop, s.Freeze, 0.001f, kind + " " + m);
                if (m >= 3) continue;
                if (m > 0)
                {
                    Assert.AreNotEqual(arc, s.Arc, kind + " arc " + m);
                    Assert.AreNotEqual(reach, s.Reach, kind + " reach " + m);
                    Assert.AreNotEqual(wind, s.Wind, kind + " wind " + m);
                }
                arc = s.Arc;
                reach = s.Reach;
                wind = s.Wind;
            }
        }

        static void ChainMoves(Ring ring)
        {
            Assert.AreEqual(0, Tap(ring));
            Assert.AreEqual(1, Tap(ring));
            Assert.AreEqual(2, Tap(ring));
        }

        static void HoldUntilHeavy(Ring ring)
        {
            var hold = Want(light: true, aim: Vector2.up);
            ring.Tick(hold, Step);
            for (int i = 0; i < 90 && ring.Hero.Move != WeaponBook.Heavy; i++) ring.Tick(hold, Step);
            Assert.AreEqual(WeaponBook.Heavy, ring.Hero.Move);
        }

        static void RunAt(Ring ring)
        {
            ring.Hero.V = Vector2.up * Hero.SprintSpeed;
            ring.Hero.RunFor = Hero.SprintTime;
            ring.Tick(Want(light: true, aim: Vector2.up), Step);
            ring.Tick(Want(aim: Vector2.up), Step);
            Assert.AreEqual(WeaponBook.Run, ring.Hero.Move);
        }

        static void Leaves(Ring ring, int move)
        {
            Home(ring);
            ring.Hero.Begin(ring, move, 0f);
            bool armed = false;
            bool left = false;
            for (int i = 0; i < 160 && !left; i++)
            {
                bool rolling = armed && ring.Hero.Fired;
                HeroPhase start = ring.Hero.Phase;
                ring.Tick(Want(roll: rolling, move: Vector2.right, aim: Vector2.up), Step);
                if (start == HeroPhase.Windup) Assert.AreNotEqual(HeroPhase.Roll, ring.Hero.Phase, move.ToString());
                if (ring.Hero.Phase == HeroPhase.Active && ring.Hero.Fired) armed = true;
                if (ring.Hero.Phase == HeroPhase.Roll) left = true;
            }
            Assert.IsTrue(left, move.ToString());
        }
    }
}
