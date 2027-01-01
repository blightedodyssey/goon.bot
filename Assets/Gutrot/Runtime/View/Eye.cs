using UnityEngine;

namespace Gutrot
{
    /// <summary>The camera. Follows, leans in while the mouth is open, and can move in close to look at the belly.</summary>
    public sealed class Eye : MonoBehaviour
    {
        public float Yaw { get; private set; }
        public float Peek { get; private set; }
        /// <summary>Stands further back and lower, for company that is much bigger than you.</summary>
        public float Back;
        float _pitch = 13f, _swing, _shake, _distance = 3.6f, _sinceInhale = 9f;
        Vector3 _follow;
        Camera _cam;

        public void Build(Camera cam, Vector3 at) { _cam = cam; _follow = at; }
        public void Shake(float amount) => _shake = Mathf.Min(1f, _shake + amount);

        public void Turn(Vector2 look)
        {
            Yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, -4f, 62f);
        }

        public void Tick(float dt, Orb orb, bool peek)
        {
            float R = orb.Radius;
            Peek = Mathf.MoveTowards(Peek, peek ? 1f : 0f, dt * 3.2f);
            float into = Peek * Peek * (3f - 2f * Peek);

            Vector3 lead = orb.Position + orb.Velocity * 0.12f + Vector3.up * (R * 0.55f);
            _follow = Vector3.Lerp(_follow, lead, 1f - Mathf.Exp(-9f * dt));
            _distance = Mathf.Lerp(_distance, R * 5.4f + 0.9f + Back, 1f - Mathf.Exp(-3f * dt));
            _sinceInhale = orb.Inhaling ? 0f : _sinceInhale + dt;
            _swing = Mathf.Lerp(_swing, _sinceInhale < 0.6f ? 1f : 0f, 1f - Mathf.Exp(-3.5f * dt));

            // Breathing in moves the view a little to the side, and it stays there through a chain of gulps.
            Quaternion look = Quaternion.Euler(_pitch - _swing * 3f - Mathf.Min(Back * 2.4f, 9f), Yaw + _swing * 6f, 0f);
            Vector3 at = _follow - look * Vector3.forward * (_distance * (1f - _swing * 0.1f));
            at.y = Mathf.Max(at.y, Ground.Height(at) + 0.25f);

            Quaternion closeLook = Quaternion.Euler(36f, Yaw + 15f, 0f);
            Vector3 close = orb.Position - closeLook * Vector3.forward * (R * 2.9f) + Vector3.down * (R * 0.1f);
            at = Vector3.Lerp(at, close, into);
            look = Quaternion.Slerp(look, closeLook, into);

            _shake = Mathf.Max(0f, _shake - dt * 2.6f);
            float s = _shake * _shake, t = Time.unscaledTime * 31f;
            var jolt = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f);
            transform.SetPositionAndRotation(at + look * jolt * (s * R * 1.4f), look * Quaternion.Euler(0f, 0f, jolt.x * s * 9f));
            _cam.fieldOfView = Mathf.Lerp(55f, 46f, into) - _swing * 4f;
        }
    }
}
