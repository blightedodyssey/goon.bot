using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>The grey test room: a 30 m floor with marks, one ledge and stair, one pool, four posts, one gap and a wall with four doors.</summary>
    public static class Grey
    {
        public const float Size = 30f, Half = 15f, Low = 0f, LedgeHigh = 1.2f, PoolY = -1.4f, GapY = -2.4f, Step = 0.7f, PillarR = 0.85f;
        public const float LedgeX0 = 5f, LedgeX1 = 13f, LedgeZ0 = 5f, LedgeZ1 = 13f;
        public const float StairX0 = 2.5f, StairX1 = 5f, StairZ0 = 7.5f, StairZ1 = 10.5f;
        public const float PoolX0 = -12f, PoolX1 = -8f, PoolZ0 = -9.5f, PoolZ1 = -6.5f;
        public const float GapX0 = -2f, GapX1 = 0f, GapZ0 = -10f, GapZ1 = -4f;

        public static readonly Vector2 HeroStart = new Vector2(0f, 2.2f);
        public static readonly Vector2[] Posts =
        {
            new Vector2(-12f, 4f), new Vector2(-4f, 6f), new Vector2(-6f, -5f), new Vector2(8f, -6f),
        };
        public static readonly Vector2[] Rings = Posts;

        public struct WallBox { public float X0, X1, Z0, Z1; }
        public static readonly WallBox[] Walls =
        {
            new WallBox { X0 = -10f, X1 = -8.75f, Z0 = -0.2f, Z1 = 0.2f },
            new WallBox { X0 = -7.25f, X1 = -5f, Z0 = -0.2f, Z1 = 0.2f },
            new WallBox { X0 = -3f, X1 = -1f, Z0 = -0.2f, Z1 = 0.2f },
            new WallBox { X0 = 2f, X1 = 4f, Z0 = -0.2f, Z1 = 0.2f },
            new WallBox { X0 = 8f, X1 = 10f, Z0 = -0.2f, Z1 = 0.2f },
        };

        public struct Door { public float Width, X0, X1, Z; public Vector2 Centre; }
        public static readonly Door[] Doors =
        {
            new Door { Width = 1.5f, X0 = -8.75f, X1 = -7.25f, Z = 0f, Centre = new Vector2(-8f, 0f) },
            new Door { Width = 2f, X0 = -5f, X1 = -3f, Z = 0f, Centre = new Vector2(-4f, 0f) },
            new Door { Width = 3f, X0 = -1f, X1 = 2f, Z = 0f, Centre = new Vector2(0.5f, 0f) },
            new Door { Width = 4f, X0 = 4f, X1 = 8f, Z = 0f, Centre = new Vector2(6f, 0f) },
        };
        public static readonly float[] DoorWidths = { 1.5f, 2f, 3f, 4f };

        public static readonly Vector2[] Dummies =
        {
            new Vector2(-3.2f, 3.6f), new Vector2(3.2f, 3.6f), new Vector2(0f, 4.2f),
        };

        public static readonly Vector2[] Marks = BuildMarks();

        public static Vector2 RealSpawn(FoeKind kind)
        {
            if (kind == FoeKind.Roller) return new Vector2(-9f, 4f);
            if (kind == FoeKind.Nurse) return new Vector2(9f, 3f);
            return new Vector2(3f, -4f);
        }

        public static float Tall(FoeKind kind)
        {
            if (kind == FoeKind.Nurse || kind == FoeKind.DummyStill) return 1.9f;
            if (kind == FoeKind.Roller || kind == FoeKind.DummyWalk) return 1.5f;
            return 1.3f;
        }

        public static string Name(FoeKind kind)
        {
            if (kind == FoeKind.Nurse) return "nurse";
            if (kind == FoeKind.Roller) return "roller";
            if (kind == FoeKind.Hinge) return "hinge";
            if (kind == FoeKind.DummyStill) return "stand dummy";
            if (kind == FoeKind.DummyStrike) return "strike dummy";
            return "walk dummy";
        }

        public static bool Inside(float x, float z) => x > -Half && x < Half && z > -Half && z < Half;
        public static bool OnLedge(float x, float z) => x >= LedgeX0 && x <= LedgeX1 && z >= LedgeZ0 && z <= LedgeZ1;
        public static bool OnSteps(float x, float z) => x >= StairX0 && x < StairX1 && z >= StairZ0 && z <= StairZ1;
        public static bool InPool(float x, float z) => x >= PoolX0 && x <= PoolX1 && z >= PoolZ0 && z <= PoolZ1;
        public static bool InGap(float x, float z) => x >= GapX0 && x <= GapX1 && z >= GapZ0 && z <= GapZ1;

        public static float Height(float x, float z)
        {
            if (InPool(x, z)) return PoolY;
            if (InGap(x, z)) return GapY;
            if (OnSteps(x, z)) return Mathf.Lerp(Low, LedgeHigh, Mathf.InverseLerp(StairX0, StairX1, x));
            if (OnLedge(x, z)) return LedgeHigh;
            return Low;
        }

        public static Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal)
        {
            hit = false;
            normal = Vector2.zero;
            float lim = Half - r;
            if (to.x > lim) { to.x = lim; normal += Vector2.left; hit = true; }
            if (to.x < -lim) { to.x = -lim; normal += Vector2.right; hit = true; }
            if (to.y > lim) { to.y = lim; normal += Vector2.down; hit = true; }
            if (to.y < -lim) { to.y = -lim; normal += Vector2.up; hit = true; }
            for (int i = 0; i < Posts.Length; i++)
            {
                Vector2 d = to - Posts[i];
                float need = r + PillarR;
                if (d.sqrMagnitude >= need * need) continue;
                float m = Mathf.Sqrt(d.sqrMagnitude);
                Vector2 n = m > 1e-4f ? d / m : Vector2.right;
                to = Posts[i] + n * need;
                normal += n;
                hit = true;
            }
            for (int i = 0; i < Walls.Length; i++)
            {
                WallBox w = Walls[i];
                float qx = Mathf.Clamp(to.x, w.X0, w.X1), qz = Mathf.Clamp(to.y, w.Z0, w.Z1);
                Vector2 d = to - new Vector2(qx, qz);
                float sq = d.sqrMagnitude;
                if (sq >= r * r) continue;
                Vector2 n;
                if (sq > 1e-8f)
                {
                    float m = Mathf.Sqrt(sq);
                    n = d / m;
                    to = new Vector2(qx, qz) + n * r;
                }
                else
                {
                    float dl = to.x - w.X0, dr = w.X1 - to.x, dz0 = to.y - w.Z0, dz1 = w.Z1 - to.y;
                    float mn = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(dz0, dz1));
                    if (mn == dl) { n = Vector2.left; to.x = w.X0 - r; }
                    else if (mn == dr) { n = Vector2.right; to.x = w.X1 + r; }
                    else if (mn == dz0) { n = Vector2.down; to.y = w.Z0 - r; }
                    else { n = Vector2.up; to.y = w.Z1 + r; }
                }
                normal += n;
                hit = true;
            }
            if (normal.sqrMagnitude > 1e-6f) normal.Normalize();
            return to;
        }

        public static void Start(Ring ring)
        {
            ring.Waves = false;
            Clear(ring);
            Populate(ring);
        }

        public static void Reset(Ring ring)
        {
            Hero h = ring.Hero;
            h.Calm();
            h.Dead = false;
            h.Petals = Hero.Full;
            h.P = HeroStart;
            h.V = Vector2.zero;
            h.Face = Vector2.up;
            h.Aim = Vector2.up;
            h.SafeSpot = HeroStart;
            h.FallFrom = HeroStart;
            h.Phase = HeroPhase.Idle;
            h.Falling = false;
            h.SafeLeft = 0.55f;
            h.Down = 0f;
            h.Hurt = 0f;
            h.Open = false;
            h.Perfect = false;
            h.Gullet = Gullet.Empty;
            h.WhiffLeft = 0f;
            h.OpenFor = 0f;
            h.HeldPower = 0f;
            h.HoldT = 0f;
            h.Buf = Btn.None;
            h.BufLeft = 0f;
            h.ChargeT = 0f;
            h.At = 0f;
            h.Wind = 0f;
            h.Live = 0f;
            h.Back = 0f;
            h.Fired = false;
            h.Move = -1;
            h.LastMove = -1;
            h.Chain = 0;
            h.IdleFor = 0f;
            h.RollLeft = 0f;
            h.FallT = 0f;
            h.NoFall = 0f;
            h.HurtWho = -1;
            h.HurtSwing = -1;
            h.Swings = 0;
            h.Slot = 0;
            h.A = WeaponKind.Rib;
            h.B = WeaponKind.Jaw;
            h.LastKind = WeaponKind.Rib;
            h.LastMove = -1;
            ring.Waves = false;
            ring.Between = false;
            ring.Won = false;
            ring.Wave = 0;
            ring.Loop = 0;
            ring.Stop = 0f;
            ring.MoodLeft = 0f;
            ring.MoodScale = 1f;
            ring.Breath = 0f;
            ring.PackIn = 0f;
            ring.TradeIn = 1.2f;
            ring.Hits = 0;
            ring.Rolls = 0;
            ring.Deaths = 0;
            ring.Swallows = 0;
            ring.Spits = 0;
            ring.NoteN = 0;
            ring.WasLight = ring.WasRoll = ring.WasSecond = ring.WasSwap = ring.WasSwallow = false;
            ring.LastHitWho = -1;
            ring.LastHitDamage = 0;
            ring.LastHitDist = 0f;
            ring.LastHitFromHero = false;
            Clear(ring);
            Populate(ring);
        }

        public static void Clear(Ring ring)
        {
            ring.Wipe();
            for (int i = 0; i < ring.Spores.Length; i++) ring.Spores[i].On = false;
            ring.HookOn = false;
            ring.HookPull = false;
            ring.ShotOn = false;
            ring.JawWho = -1;
            ring.TossOn = false;
            ring.TossLatched = false;
            ring.TossWho = -1;
            ring.Popping = false;
            ring.LastHitWho = -1;
            ring.LastHitDamage = 0;
            ring.LastHitDist = 0f;
            ring.LastHitFromHero = false;
        }

        public static void Populate(Ring ring)
        {
            ring.Wipe();
            AddDummy(ring, FoeKind.DummyStill, Dummies[0]);
            AddDummy(ring, FoeKind.DummyStrike, Dummies[1]);
            AddDummy(ring, FoeKind.DummyWalk, Dummies[2]);
        }

        static void AddDummy(Ring ring, FoeKind kind, Vector2 p)
        {
            int i = ring.Add(kind, p);
            if (i < 0) return;
            Foe f = ring.Foes[i];
            f.Snap = p;
            f.Face = Vector2.up;
            f.Mode = FoeMode.Idle;
            f.ModeT = kind == FoeKind.DummyStrike ? Feel.DummyStrikeEvery - Feel.DummyTell : 0f;
            f.Wait = 0f;
            f.Enter = 0f;
            f.Attacking = false;
            ring.Foes[i] = f;
        }

        public static int AddReal(Ring ring, FoeKind kind)
        {
            if (kind != FoeKind.Roller && kind != FoeKind.Nurse && kind != FoeKind.Hinge) return -1;
            int i = ring.Add(kind, RealSpawn(kind));
            if (i < 0) return -1;
            Foe f = ring.Foes[i];
            f.Enter = 0f;
            f.Wait = 0f;
            f.Attacking = false;
            ring.Foes[i] = f;
            return i;
        }

        static Vector2[] BuildMarks()
        {
            var list = new List<Vector2>();
            float r = Feel.Radius + 0.02f;
            for (int x = -14; x <= 14; x++)
                for (int z = -14; z <= 14; z++)
                {
                    var p = new Vector2(x, z);
                    if (!Inside(p.x, p.y) || InPool(p.x, p.y) || InGap(p.x, p.y)) continue;
                    Vector2 q = Push(p, r, out bool hit, out _);
                    if (hit && (q - p).sqrMagnitude > 1e-6f) continue;
                    list.Add(p);
                }
            return list.ToArray();
        }
    }
}
