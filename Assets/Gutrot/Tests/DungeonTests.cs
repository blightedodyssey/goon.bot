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
                        Assert.GreaterOrEqual(ring.Foes[f].TellDur, 0.35f);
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
        public void LeavingTheShelfCostsAPetalAndTheStepsDoNot()
        {
            var fall = new Ring(5, false);
            fall.Hero.P = new Vector2(3f, 4.4f);
            fall.Hero.V = Vector2.zero;
            DungeonWant south = Want(move: Yard.ScreenMove(new Vector2(0f, -1f)));
            for (int i = 0; i < 180 && (fall.Hero.Falling || fall.Hero.Petals == 5); i++) fall.Tick(south, Step);
            Assert.IsFalse(fall.Hero.Falling);
            Assert.AreEqual(4, fall.Hero.Petals);
            Assert.IsTrue(Yard.OnShelf(fall.Hero.P.x, fall.Hero.P.y));

            var stair = new Ring(5, false);
            stair.Hero.P = new Vector2(-0.2f, 6f);
            stair.Hero.V = Vector2.zero;
            DungeonWant east = Want(move: Yard.ScreenMove(Vector2.right));
            Frames(stair, east, 90);
            Assert.AreEqual(5, stair.Hero.Petals);
            Assert.IsFalse(stair.Hero.Falling);
            Assert.Greater(stair.Hero.P.x, 1.2f);
        }
    }
}
