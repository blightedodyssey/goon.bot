using UnityEngine;

namespace Gutrot
{
    public enum YardLayout : byte { Arena, Grey }

    /// <summary>The arena pit and the 30 m grey room. The static face stays for old callers; the actual floor is an IGround.</summary>
    public static class Yard
    {
        public const float ArenaSize = 22f, ArenaHalf = 11f, Yaw = Feel.CamYaw;
        public const float Low = 0f, ArenaHigh = 1.65f, PoolY = -1.4f, Step = 0.7f;
        public const float PillarR = 0.85f;
        static readonly IGround Default = new YardFloor();
        public static IGround Floor { get; private set; } = Default;
        public static YardLayout Layout { get; private set; } = YardLayout.Arena;
        public static bool GreyMode => Layout == YardLayout.Grey;
        public static void Use(YardLayout layout) { Layout = layout; }
        public static void UseArena() { Layout = YardLayout.Arena; }
        public static void UseGrey() { Layout = YardLayout.Grey; }
        public static void UseGround(IGround ground) { Floor = ground ?? Default; }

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

        public static bool Inside(float x, float z) => Floor.Inside(x, z);
        public static bool OnShelf(float x, float z) => GreyMode ? Grey.OnLedge(x, z) : x >= 1.2f && x <= ArenaHalf && z >= 4f && z <= ArenaHalf;
        public static bool OnSteps(float x, float z) => GreyMode ? Grey.OnSteps(x, z) : x >= -1f && x < 1.2f && z >= 4f && z <= 8.2f;
        public static bool OnBridge(float x, float z) => !GreyMode && Mathf.Abs(x) <= 0.9f && z >= -8.1f && z <= -0.5f;
        public static bool InGap(float x, float z) => GreyMode && Grey.InGap(x, z);
        public static bool InPool(float x, float z) => Floor.InPool(x, z);
        public static bool Voids(float x, float z) => Floor.Voids(x, z);
        public static float Height(float x, float z) => Floor.Height(x, z, 0f);
        public static float Height(float x, float z, float near) => Floor.Height(x, z, near);
        public static bool Drops(Vector2 from, Vector2 to) => Floor.Drops(from, to);
        public static bool Drops(Vector2 from, Vector2 to, float near) => Floor.Drops(from, to, near);
        public static bool Swallows(Vector2 from, Vector2 to) => Floor.Swallows(from, to);
        public static bool Swallows(Vector2 from, Vector2 to, float near) => Floor.Swallows(from, to, near);
        public static bool Climbs(Vector2 from, Vector2 to) => Floor.Climbs(from, to);
        public static bool Climbs(Vector2 from, Vector2 to, float near) => Floor.Climbs(from, to, near);
        public static Vector2 Slide(Vector2 from, Vector2 to) => Floor.Slide(from, to);
        public static Vector2 Slide(Vector2 from, Vector2 to, float near) => Floor.Slide(from, to, near);
        public static Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal) => Floor.Push(to, r, out hit, out normal);
        public static Vector2 Push(Vector2 to, float r, float near, out bool hit, out Vector2 normal) => Floor.Push(to, r, near, out hit, out normal);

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
    }

    sealed class YardFloor : IGround
    {
        public float Height(float x, float z, float near)
        {
            if (Yard.GreyMode) return Grey.Height(x, z);
            if (InPool(x, z)) return Yard.PoolY;
            if (Yard.OnSteps(x, z)) return Mathf.Lerp(Yard.Low, Yard.ArenaHigh, Mathf.InverseLerp(-1f, 1.2f, x));
            if (Yard.OnShelf(x, z)) return Yard.ArenaHigh;
            return Yard.Low;
        }

        public bool Inside(float x, float z)
        {
            if (Yard.GreyMode) return Grey.Inside(x, z);
            return x > -Yard.ArenaHalf && x < Yard.ArenaHalf && z > -Yard.ArenaHalf && z < Yard.ArenaHalf;
        }

        public bool InPool(float x, float z)
        {
            if (Yard.GreyMode) return Grey.InPool(x, z);
            if (x < -4.2f || x > 4.8f || z < -7.2f || z > -1.2f) return false;
            return !Yard.OnBridge(x, z);
        }

        public bool Voids(float x, float z) => InPool(x, z) || Yard.InGap(x, z);

        public bool Drops(Vector2 from, Vector2 to)
        {
            float drop = Height(from.x, from.y, 0f) - Height(to.x, to.y, 0f);
            if (drop <= Yard.Step) return false;
            if (Yard.OnSteps(from.x, from.y) || Yard.OnSteps(to.x, to.y)) return false;
            return true;
        }

        public bool Swallows(Vector2 from, Vector2 to) => Voids(to.x, to.y) && Drops(from, to);
        public bool Climbs(Vector2 from, Vector2 to) => Drops(to, from);

        public Vector2 Slide(Vector2 from, Vector2 to)
        {
            if (!Climbs(from, to)) return to;
            var x = new Vector2(to.x, from.y);
            if (!Climbs(from, x)) return x;
            var z = new Vector2(from.x, to.y);
            return Climbs(from, z) ? from : z;
        }

        public Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal)
        {
            if (Yard.GreyMode) return Grey.Push(to, r, out hit, out normal);
            hit = false;
            normal = Vector2.zero;
            float lim = Yard.ArenaHalf - r;
            if (to.x > lim) { to.x = lim; normal += Vector2.left; hit = true; }
            if (to.x < -lim) { to.x = -lim; normal += Vector2.right; hit = true; }
            if (to.y > lim) { to.y = lim; normal += Vector2.down; hit = true; }
            if (to.y < -lim) { to.y = -lim; normal += Vector2.up; hit = true; }
            for (int i = 0; i < Yard.PillarAt.Length; i++)
            {
                Vector2 d = to - Yard.PillarAt[i];
                float need = r + Yard.PillarR;
                if (d.sqrMagnitude >= need * need) continue;
                float m = Mathf.Sqrt(d.sqrMagnitude);
                Vector2 n = m > 1e-4f ? d / m : Vector2.right;
                to = Yard.PillarAt[i] + n * need;
                normal += n;
                hit = true;
            }
            if (normal.sqrMagnitude > 1e-6f) normal.Normalize();
            return to;
        }

        public bool Drops(Vector2 from, Vector2 to, float near) => Drops(from, to);
        public bool Swallows(Vector2 from, Vector2 to, float near) => Swallows(from, to);
        public bool Climbs(Vector2 from, Vector2 to, float near) => Climbs(from, to);
        public Vector2 Slide(Vector2 from, Vector2 to, float near) => Slide(from, to);
        public Vector2 Push(Vector2 to, float r, float near, out bool hit, out Vector2 normal) => Push(to, r, out hit, out normal);
    }
}
