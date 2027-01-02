using UnityEngine;

namespace Gutrot
{
    /// <summary>Fixed yaw 45, pitch 42, an orthographic lens. It leads the run and kicks on a hit, within the feel limits. It never owns gameplay.</summary>
    public sealed class DungeonEye : MonoBehaviour
    {
        public const float Yaw = Feel.CamYaw, Pitch = Feel.CamPitch, Size = Feel.CamSize, Back = Feel.CamBack;
        public Camera Cam { get; private set; }
        public float NowSize => _size;
        Vector3 _focus, _kick;
        bool _have;
        float _size = Feel.CamSize;
        int _sizeStep;
        PaintedRoom _room;
        Vector3 _boundsCentre;
        float _boundsWide;
        bool _hasBounds;

        public void Bind(PaintedRoom room) { _room = room; _hasBounds = false; }
        public void BindBounds(Vector3 centre, float wide) { _room = null; _boundsCentre = centre; _boundsWide = wide; _hasBounds = wide > 0f; }

        public void Build(Camera cam)
        {
            Cam = cam;
            cam.orthographic = true;
            cam.orthographicSize = _size;
            cam.nearClipPlane = Feel.CamNear;
            cam.farClipPlane = Feel.CamFar;
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        }

        public void CycleSize()
        {
            _sizeStep = (_sizeStep + 1) % 3;
            _size = _sizeStep == 0 ? Feel.CamSize : _sizeStep == 1 ? Feel.CamSizeSmall : Feel.CamSizeBig;
            if (Cam != null) Cam.orthographicSize = _size;
        }

        public void Snap()
        {
            _have = false;
            _kick = Vector3.zero;
        }

        public void Kick(Vector2 dir, float amount)
        {
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            Vector3 world = new Vector3(dir.x, 0f, dir.y);
            Vector3 right = transform.right;
            right.y = 0f;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (right.sqrMagnitude > 1e-4f) right.Normalize();
            if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            float kick = Feel.CamKickBase + amount * Feel.CamKickGain;
            _kick += right * (Vector3.Dot(world, right) * kick) + Vector3.up * (Mathf.Abs(Vector3.Dot(world, fwd)) * kick * Feel.CamKickUp);
            if (_kick.sqrMagnitude > Feel.CamShake * Feel.CamShake) _kick = _kick.normalized * Feel.CamShake;
        }

        public void Tick(float real, float scaled, Ring ring)
        {
            Vector2 p = ring.Hero.P;
            Vector2 lead = ring.Hero.V * (Feel.CamLead / Feel.Top);
            if (lead.sqrMagnitude > Feel.CamLead * Feel.CamLead) lead = lead.normalized * Feel.CamLead;
            float feet = ring.Hero.Feet;
            var want = new Vector3(p.x + lead.x, feet + Feel.CamFocusHeight, p.y + lead.y);
            if (!_have) { _focus = want; _have = true; }
            else _focus = Vector3.Lerp(_focus, want, 1f - Mathf.Exp(-Mathf.Max(0f, scaled) / Feel.CamLag));
            _kick = Vector3.Lerp(_kick, Vector3.zero, 1f - Mathf.Exp(-Mathf.Max(0f, scaled) / Feel.CamKickDecay));
            Vector3 focus = _room != null ? _room.Hold(_focus, _size * 2f, Cam.aspect)
                : _hasBounds ? HoldBounds(_focus, _boundsCentre, _boundsWide, _size * 2f, Cam.aspect)
                : _focus;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 fwd = rot * Vector3.forward;
            transform.rotation = rot;
            transform.position = focus - fwd * Back + _kick;
            Look.Frame(new Vector3(p.x, feet + 0.45f, p.y), 0.85f, 0.45f, 0f);
        }

        static Vector3 HoldBounds(Vector3 focus, Vector3 centre, float wide, float height, float aspect)
        {
            Quaternion eye = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 r = eye * Vector3.right, u = eye * Vector3.up, d = focus - centre;
            float x = Vector3.Dot(d, r), y = Vector3.Dot(d, u);
            float mx = Mathf.Max(0f, wide * 0.5f - height * aspect * 0.5f - 0.3f);
            float my = Mathf.Max(0f, wide * 9f / 32f - height * 0.5f - 0.3f);
            return focus + r * (Mathf.Clamp(x, -mx, mx) - x) + u * (Mathf.Clamp(y, -my, my) - y);
        }
    }
}
