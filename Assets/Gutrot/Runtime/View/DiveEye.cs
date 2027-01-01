using UnityEngine;

namespace Gutrot
{
    /// <summary>The camera inside. Close and low. When a wall is behind you it climbs over it, and only then pulls in.</summary>
    public sealed class DiveEye
    {
        const float Arm = 7f, Head = 1.1f, OverWalls = 4.4f, Gap = 0.35f, Aside = 16f, Steepest = 78f;

        readonly Camera _cam;
        readonly DivePlan _plan;
        readonly Vector3 _origin;
        float _pitch = 34f, _climb, _length = Arm, _shake, _swing;

        public float Yaw { get; private set; }
        /// <summary>The point it looks at, before any shake.</summary>
        public Vector3 Focus { get; private set; }
        public float Length => _length;
        public Quaternion Look => Quaternion.Euler(_pitch + _climb, Yaw, 0f);
        public const float View = 62f;

        public DiveEye(Camera cam, DivePlan plan, Vector3 origin, Vector3 at, float yaw)
        {
            _cam = cam; _plan = plan; _origin = origin; Yaw = yaw;
            Focus = origin + at + Vector3.up * Head;
            Fit(1000f);
        }

        public void Shake(float amount) => _shake = Mathf.Min(1f, _shake + amount);

        public void Turn(Vector2 look)
        {
            Yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, 16f, 60f);
        }

        public void Tick(float dt, DiveRun run)
        {
            Vector3 lead = _origin + run.Position + run.Velocity * 0.1f + Vector3.up * Head;
            Focus = Vector3.Lerp(Focus, lead, 1f - Mathf.Exp(-11f * dt));
            _swing = Mathf.Lerp(_swing, run.Mouth.Inhaling ? 1f : 0f, 1f - Mathf.Exp(-5f * dt));
            Fit(dt);

            _shake = Mathf.Max(0f, _shake - dt * 2.6f);
            float s = _shake * _shake, t = Time.unscaledTime * 31f;
            var jolt = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f);
            Quaternion look = Look;
            _cam.transform.SetPositionAndRotation(Focus - look * Vector3.forward * _length + look * jolt * (s * 0.9f), look * Quaternion.Euler(0f, 0f, jolt.x * s * 9f));
            _cam.fieldOfView = View - _swing * 4f;
        }

        void Fit(float dt)
        {
            // Looks a little to both sides, so it is already climbing when the view swings round to a wall.
            float climb = Mathf.Max(Needed(Yaw), Mathf.Max(Needed(Yaw - Aside), Needed(Yaw + Aside)) * 0.8f);
            _climb = Mathf.Lerp(_climb, climb, 1f - Mathf.Exp(-(climb > _climb ? 16f : 3f) * dt));
            // Near a wall, climbing at once is calmer than jumping closer.
            float want = Mathf.Lerp(_length, Arm, 1f - Mathf.Exp(-4f * dt)), free = Clear(_pitch + _climb, Yaw);
            while (free < want - 0.3f && _climb < climb) { _climb = Mathf.Min(climb, _climb + 2f); free = Clear(_pitch + _climb, Yaw); }
            _length = Mathf.Min(want, free);
        }

        /// <summary>The smallest climb that clears the walls in this direction.</summary>
        float Needed(float yaw)
        {
            float climb = 0f, best = -1f;
            for (float c = 0f; _pitch + c <= Steepest; c += 6f)
            {
                float open = Clear(_pitch + c, yaw);
                if (open <= best + 0.4f) continue;
                best = open;
                climb = c;
                if (open >= Arm * 0.8f) break;
            }
            return climb;
        }

        float Clear(float pitch, float yaw)
        {
            float a = pitch * Mathf.Deg2Rad;
            Vector3 back = DiveSteer.Turn(yaw, 0f, -Mathf.Cos(a)) + Vector3.up * Mathf.Sin(a);
            for (float d = 0.5f; d < Arm; d += 0.25f)
            {
                Vector3 p = Focus - _origin + back * d;
                if (p.y < OverWalls && !_plan.Walkable(p, Gap)) return Mathf.Max(0.5f, d - 0.25f);
            }
            return Arm;
        }
    }
}
