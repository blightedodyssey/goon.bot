using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// How the skin turns inside out. The mouth is a pole of the ball. Skin in front of the lip line rolls back over
    /// the outside as a collar, so what shows on the collar is the inside of the skin.
    /// </summary>
    public static class OrbShape
    {
        public const float ShutLip = 7f * Mathf.Deg2Rad;
        public const float OpenLip = 92f * Mathf.Deg2Rad;
        const float CollarReach = 0.52f;
        const float CollarLift = 0.13f;

        /// <summary>Angle from the mouth axis to the fold, in radians.</summary>
        public static float Lip(float openness) => Mathf.LerpUnclamped(ShutLip, OpenLip, openness);

        /// <summary>Collar point: along 0 is the fold, 1 is the loose edge where the petals sit.</summary>
        public static void Collar(float lip, float along, out float angle, out float radius)
        {
            angle = lip + lip * CollarReach * along;
            float roll = Mathf.Clamp01(lip / (50f * Mathf.Deg2Rad));
            float a = Mathf.Clamp01(along * 2.2f);
            radius = 1f + CollarLift * roll * a * (2f - a) + 0.05f * roll * along;
        }

        public static Vector3 Point(float angle, float radius, float around)
        {
            float s = Mathf.Sin(angle) * radius;
            return new Vector3(s * Mathf.Cos(around), s * Mathf.Sin(around), Mathf.Cos(angle) * radius);
        }
    }
}
