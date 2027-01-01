using UnityEngine;

namespace Gutrot
{
    /// <summary>How big the orb is and what fits in it. Bulk is radius cubed.</summary>
    public static class Growth
    {
        public const float StartRadius = 0.5f;
        public const float MaxRadius = 2.6f;
        public const float Fits = 0.92f;
        const float Kept = 0.2f;
        static readonly float[] Stages = { StartRadius, 0.72f, 1f, 1.4f, 1.85f };

        /// <summary>The size a burst sends you back to.</summary>
        public static float LastStage(float radius)
        {
            float last = StartRadius;
            foreach (float s in Stages) if (radius >= s) last = s;
            return last;
        }

        public static float StartBulk => StartRadius * StartRadius * StartRadius;
        public static float Radius(float bulk) => Mathf.Min(MaxRadius, Mathf.Pow(Mathf.Max(bulk, StartBulk), 1f / 3f));
        public static float BulkFrom(float size) => size * size * size * Kept;
        public static bool CanSwallow(float radius, float size) => size <= radius * Fits;
    }
}
