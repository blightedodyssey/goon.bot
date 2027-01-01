using UnityEngine;

namespace Gutrot
{
    public enum YardLayout : byte { Arena, Grey }

    /// <summary>The floor: the 22 m arena pit, or the 30 m grey test room. Same questions either way. No scene objects.</summary>
    public static class Yard
    {
        public const float ArenaSize = 22f, ArenaHalf = 11f, Yaw = Feel.CamYaw;
        public const float Low = 0f, ArenaHigh = 1.65f, PoolY = -1.4f, Step = 0.7f;
        public const float PillarR = 0.85f;
        public static YardLayout Layout { get; private set; } = YardLayout.Arena;
        public static bool GreyMode => Layout == YardLayout.Grey;
        public static void Use(YardLayout layout) { Layout = layout; }
        public static void UseArena() { Layout = YardLayout.Arena; }
        public static void UseGrey() { Layout = YardLayout.Grey; }

        public static float Size => GreyMode ? Grey.Size : ArenaSize;
        public static float Half => GreyMode ? Grey.Half : ArenaHalf;
        public static float High => GreyMode ? Grey.LedgeHigh : ArenaHigh;

        public static readonly Vector2[] PillarAt =
        {
            new Vector2(-7.2f, 6.6f), new Vector2(7.6f, 7.4f), new Vector2(-6.6f, -6.8f), new Vector2(8.0f, -7.4f),
        };

        public static readonly Vector2[] RingAt =
        {
            new Vector2(10.15f, 6.2f), new Vector2(-10.15f, 0.4f), new Vector2(0.2f, 10.15f),
            new Vector2(10.15f, -7.6f), new Vector2(-10.15f, -8.2f),
        };

        public static Vector2[] Pillar => GreyMode ? Grey.Posts : PillarAt;
        public static Vector2[] Ring => GreyMode ? Grey.Rings : RingAt;

        public static bool Inside(float x, float z) => GreyMode ? Grey.Inside(x, z) : x > -ArenaHalf && x < ArenaHalf && z > -ArenaHalf && z < ArenaHalf;

        public static bool OnShelf(float x, float z) => GreyMode ? Grey.OnLedge(x, z) : x >= 1.2f && x <= ArenaHalf && z >= 4f && z <= ArenaHalf;

        public static bool OnSteps(float x, float z) => GreyMode ? Grey.OnSteps(x, z) : x >= -1f && x < 1.2f && z >= 4f && z <= 8.2f;

        public static bool OnBridge(float x, float z) => !GreyMode && Mathf.Abs(x) <= 0.9f && z >= -8.1f && z <= -0.5f;

        public static bool InGap(float x, float z) => GreyMode && Grey.InGap(x, z);

        public static bool InPool(float x, float z)
        {
            if (GreyMode) return Grey.InPool(x, z);
            if (x < -4.2f || x > 4.8f || z < -7.2f || z > -1.2f) return false;
            return !OnBridge(x, z);
        }

        public static bool Voids(float x, float z) => InPool(x, z) || InGap(x, z);

        public static float Height(float x, float z)
        {
            if (GreyMode) return Grey.Height(x, z);
            if (InPool(x, z)) return PoolY;
            if (OnSteps(x, z)) return Mathf.Lerp(Low, ArenaHigh, Mathf.InverseLerp(-1f, 1.2f, x));
            if (OnShelf(x, z)) return ArenaHigh;
            return Low;
        }

        /// <summary>True when the step down is a ledge, not the slate stair.</summary>
        public static bool Drops(Vector2 from, Vector2 to)
        {
            float drop = Height(from.x, from.y) - Height(to.x, to.y);
            if (drop <= Step) return false;
            if (OnSteps(from.x, from.y) || OnSteps(to.x, to.y)) return false;
            return true;
        }

        /// <summary>Water, or nothing at all: a fall. A ledge onto solid floor is only a hop.</summary>
        public static bool Swallows(Vector2 from, Vector2 to) => Voids(to.x, to.y) && Drops(from, to);

        /// <summary>A wall seen from below. Walking into it slides along it.</summary>
        public static bool Climbs(Vector2 from, Vector2 to) => Drops(to, from);

        public static Vector2 Slide(Vector2 from, Vector2 to)
        {
            if (!Climbs(from, to)) return to;
            var x = new Vector2(to.x, from.y);
            if (!Climbs(from, x)) return x;
            var z = new Vector2(from.x, to.y);
            return Climbs(from, z) ? from : z;
        }

        public static Vector2 FromScreen(Vector2 move)
        {
            float y = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(y), c = Mathf.Cos(y);
            return new Vector2(c * move.x + s * move.y, -s * move.x + c * move.y);
        }

        public static Vector2 ScreenMove(Vector2 world)
        {
            float y = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(y), c = Mathf.Cos(y);
            return new Vector2(c * world.x - s * world.y, s * world.x + c * world.y);
        }

        /// <summary>Keeps a body inside the walls and off the columns. Normal points back into the pit.</summary>
        public static Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal)
        {
            if (GreyMode) return Grey.Push(to, r, out hit, out normal);
            hit = false;
            normal = Vector2.zero;
            float lim = ArenaHalf - r;
            if (to.x > lim) { to.x = lim; normal += Vector2.left; hit = true; }
            if (to.x < -lim) { to.x = -lim; normal += Vector2.right; hit = true; }
            if (to.y > lim) { to.y = lim; normal += Vector2.down; hit = true; }
            if (to.y < -lim) { to.y = -lim; normal += Vector2.up; hit = true; }
            for (int i = 0; i < PillarAt.Length; i++)
            {
                Vector2 d = to - PillarAt[i];
                float need = r + PillarR;
                if (d.sqrMagnitude >= need * need) continue;
                float m = Mathf.Sqrt(d.sqrMagnitude);
                Vector2 n = m > 1e-4f ? d / m : Vector2.right;
                to = PillarAt[i] + n * need;
                normal += n;
                hit = true;
            }
            if (normal.sqrMagnitude > 1e-6f) normal.Normalize();
            return to;
        }
    }
}
