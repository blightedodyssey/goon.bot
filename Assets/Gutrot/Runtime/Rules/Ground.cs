using UnityEngine;

namespace Gutrot
{
    /// <summary>The shape of the clearing. One function, used by the mesh, the food and the orb alike.</summary>
    public static class Ground
    {
        public const float Edge = 56f;

        /// <summary>Each evening has its own hills: where they start and how steep they are.</summary>
        public static Vector2 Shift;
        public static float Steep = 1f;
        /// <summary>How high the water stands right now. Far below the ground when there is none.</summary>
        public static float Water = -99f;

        /// <summary>What things rest on: the ground, or the water above it.</summary>
        public static float Surface(Vector3 p) => Mathf.Max(Height(p.x, p.z), Water);

        public static float Height(float x, float z) => Hills(x + Shift.x, z + Shift.y) * Steep + Bowl(x, z);

        static float Hills(float x, float z)
        {
            return Mathf.Sin(x * 0.11f + 0.7f) * Mathf.Cos(z * 0.09f) * 1.1f
                    + Mathf.Sin((x + z) * 0.23f) * 0.28f
                    + Mathf.Sin(x * 0.41f - z * 0.37f) * 0.1f;
        }

        static float Bowl(float x, float z)
        {
            float over = Mathf.Min(26f, Mathf.Sqrt(x * x + z * z) - (Edge - 8f));
            return over > 0f ? over * over * 0.011f : 0f;
        }

        public static float Height(Vector3 p) => Height(p.x, p.z);

        public static Vector3 Normal(Vector3 p)
        {
            const float e = 0.15f;
            return new Vector3(Height(p.x - e, p.z) - Height(p.x + e, p.z), 2f * e,
                               Height(p.x, p.z - e) - Height(p.x, p.z + e)).normalized;
        }

        /// <summary>Keeps a point inside the clearing.</summary>
        public static Vector3 Contain(Vector3 p, float margin)
        {
            float max = Edge - margin;
            float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            if (r <= max) return p;
            return new Vector3(p.x / r * max, p.y, p.z / r * max);
        }
    }
}
