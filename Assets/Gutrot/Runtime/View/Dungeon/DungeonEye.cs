using UnityEngine;

namespace Gutrot
{
    /// <summary>Fixed yaw 45, pitch 42, an orthographic lens. It leads the run and the fight, and kicks on a hit. It never owns gameplay.</summary>
    public sealed class DungeonEye : MonoBehaviour
    {
        public const float Yaw = 45f, Pitch = 42f, Size = 7.2f, Back = 60f;
        public Camera Cam { get; private set; }
        Vector3 _focus, _kick;
        bool _have;
        PaintedRoom _room;

        public void Bind(PaintedRoom room) { _room = room; }

        public void Build(Camera cam)
        {
            Cam = cam;
            cam.orthographic = true;
            cam.orthographicSize = Size;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 150f;
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        }

        public void Kick(Vector2 dir, float amount)
        {
            Vector3 right = transform.right;
            right.y = 0f;
            if (right.sqrMagnitude > 1e-4f) right.Normalize();
            _kick += right * (dir.x * 0.22f + dir.y * 0.08f) + Vector3.up * (amount * 0.55f);
            if (_kick.sqrMagnitude > 0.2f) _kick = _kick.normalized * 0.45f;
        }

        public void Tick(float real, float scaled, Ring ring)
        {
            Vector2 p = ring.Hero.P;
            Vector2 lead = ring.Hero.V * 0.2f;
            float best = 64f;
            Vector2 fight = Vector2.zero;
            bool found = false;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                float d = (ring.Foes[i].P - p).sqrMagnitude;
                if (d < best) { best = d; fight = ring.Foes[i].P; found = true; }
            }
            if (found)
            {
                Vector2 to = fight - p;
                float m = to.magnitude;
                if (m > 0.2f) lead += to / m * Mathf.Clamp(m * 0.18f, 0f, 1.5f);
            }
            if (lead.sqrMagnitude > 4.8f) lead = lead.normalized * 2.2f;
            float feet = ring.Hero.Feet;
            var want = new Vector3(p.x + lead.x, feet + 0.4f, p.y + lead.y);
            if (!_have) { _focus = want; _have = true; }
            else _focus = Vector3.Lerp(_focus, want, 1f - Mathf.Exp(-7f * Mathf.Max(0f, scaled)));
            _kick = Vector3.Lerp(_kick, Vector3.zero, 1f - Mathf.Exp(-10f * real));
            Vector3 focus = _room != null ? _room.Hold(_focus, Size * 2f, Cam.aspect) : _focus;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 fwd = rot * Vector3.forward;
            transform.rotation = rot;
            transform.position = focus - fwd * Back + _kick;
            Look.Frame(new Vector3(p.x, feet + 0.45f, p.y), 0.85f, 0.45f, 0f);
        }
    }
}
