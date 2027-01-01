using System.IO;
using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// Plays the game on its own and takes pictures, so agents can check a build without a person.
    /// gutrot -batchmode -pilot 60 -shots folder -seed 3
    /// </summary>
    public sealed class Pilot
    {
        readonly string _folder;
        readonly float _length;
        readonly float _every;
        RenderTexture _canvas;
        Camera _cam;
        float _clock, _nextShot = 0.4f, _stuck, _spitAt = 9f, _worst;
        int _shot, _frames, _slow;
        Vector3 _was;

        public Pilot(Camera cam, Hud hud, string folder, float length, float every)
        {
            _cam = cam; _folder = folder; _length = length; _every = every;
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            _canvas = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = _canvas;
            hud.Panel.targetTexture = _canvas;
        }

        public Intent Think(Orb orb, Meadow meadow, Eye eye, float dt)
        {
            var i = new Intent();
            bool big = Growth.CanSwallow(orb.Radius, Meadow.ToothSize);
            Meal goal = null;
            float best = float.MaxValue;
            bool spitting = _clock > _spitAt && orb.Map.Meals > 2 && orb.PetalCount > 0;
            foreach (Meal m in meadow.Meals)
            {
                bool wanted = spitting ? m.IsPod : !m.IsPod && Growth.CanSwallow(orb.Radius, m.Size);
                if (!wanted) continue;
                float d = Vector3.Distance(m.Position, orb.Position) / (spitting ? 1f : 0.4f + m.Size / orb.Radius);
                if (big && m.Food.Kind == FoodKind.OldTooth) d = 0f;
                if (d < best) { best = d; goal = m; }
            }
            if (goal == null) { _spitAt = _clock + 10f; return i; }

            Vector3 to = goal.Position - orb.Position;
            float turn = Mathf.DeltaAngle(eye.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            i.Look.x = Mathf.Clamp(turn, -220f * dt, 220f * dt);
            i.Move = new Vector2(0f, 1f);
            if (spitting)
            {
                if (to.magnitude < orb.Radius * 6f + 3f && Mathf.Abs(turn) < 8f) { i.Spit = true; _spitAt = _clock + 11f; }
            }
            else i.Swallow = to.magnitude < orb.Reach * 0.9f;

            _stuck = (orb.Position - _was).magnitude < 0.3f * dt ? _stuck + dt : Mathf.Max(0f, _stuck - dt * 0.5f);
            _was = orb.Position;
            if (_stuck > 1f) i.Move = new Vector2(Mathf.Sin(_clock) > 0f ? 1f : -1f, 0.2f);
            i.Peek = _clock % 20f > 17f;
            return i;
        }

        /// <summary>Returns true when the run is over.</summary>
        public bool After(Orb orb)
        {
            float dt = Time.unscaledDeltaTime;
            bool settled = _clock > 3f;
            _clock = Mathf.Min(_clock + dt, _clock + 0.5f);
            if (settled) { _frames++; _worst = Mathf.Max(_worst, dt); if (dt > 1f / 45f) _slow++; }
            if (_canvas != null && _clock >= _nextShot)
            {
                _nextShot = _clock + _every;
                Save(orb);
            }
            if (_clock < _length) return false;
            Debug.Log($"PILOT: {SystemInfo.graphicsDeviceName}, {_frames / (_clock - 3f):0} fps, worst {_worst * 1000f:0} ms, slow frames {_slow}/{_frames}, " +
                      $"radius {orb.Radius:0.00}, swallowed {orb.Swallowed}, spat {orb.Spat}, pods {orb.PodsOpened}, rooms {orb.Map.Rooms.Count}, tooth {orb.AteTooth}");
            return true;
        }

        void Save(Orb orb)
        {
            RenderTexture.active = _canvas;
            var t = new Texture2D(_canvas.width, _canvas.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_folder, $"{_shot++:000}.png"), t.EncodeToPNG());
            Object.Destroy(t);
        }
    }
}
