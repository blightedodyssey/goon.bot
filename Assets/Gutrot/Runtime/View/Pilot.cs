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
        readonly int _wantDives;
        RenderTexture _canvas;
        Camera _cam;
        int _dives;
        float _peekSince, _clock, _nextShot = 1f, _stuck, _spitAt = 9f, _worst;
        int _shot, _frames, _slow;
        static int _life;
        static float _spent;

        /// <summary>The world is about to start again.</summary>
        public void NextLife() { _life++; _spent += _clock; }
        bool _saved;
        int _turned;
        float _atTooth;
        Vector3 _was;

        public Pilot(Camera cam, Hud hud, string folder, float length, float every, int dives)
        {
            _wantDives = dives;
            _cam = cam; _folder = folder; _length = Mathf.Max(8f, length - _spent); _every = every;
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            _canvas = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = _canvas;
            hud.Panel.targetTexture = _canvas;
        }

        public Intent Think(Orb orb, Meadow meadow, Eye eye, float dt)
        {
            var i = new Intent();
            _turned = meadow.Turned;
            if (orb.AteTooth)
            {
                if (_atTooth == 0f) { _atTooth = _clock; Report(orb); }
                i.Restart = _clock > _atTooth + 16f;
                _dives = 0;
                if (i.Restart) NextLife();
                return i;
            }
            if (_dives < _wantDives && orb.Map.Rooms.Count >= 10 + 12 * _dives)
            {
                // Look inside, and press swallow once the camera is close.
                _peekSince += dt;
                i.Peek = true;
                i.Swallow = eye.Peek > 0.95f && _peekSince % 0.5f < 0.1f;
                return i;
            }
            bool big = meadow.Goal != null && (meadow.Goal.Hunt != null || orb.Powers.CanSwallow(orb.Radius, meadow.Goal.Size));
            Meal goal = null;
            float best = float.MaxValue;
            bool spitting = _clock > _spitAt && orb.Map.Meals > 2 && orb.PetalCount > 0;
            foreach (Meal m in meadow.Meals)
            {
                bool wanted = spitting ? m.IsPod : !m.IsPod && orb.Powers.CanSwallow(orb.Radius, m.Size);
                if (!wanted) continue;
                float d = Vector3.Distance(m.Position, orb.Position) / (spitting ? 1f : 0.4f + m.Size / orb.Radius);
                if (big && m.IsGoal) d = 0f;
                if (d < best) { best = d; goal = m; }
            }
            foreach (Meal m in meadow.Meals)
            {
                if (m.Hunt == null || orb.Fragile) continue;
                float d = Vector3.Distance(m.Position, orb.Position);
                if (d > orb.Radius * 8f + 3f) continue;
                goal = m;
                spitting = !m.Limp && orb.PetalCount > 1;
                if (_clock > _spitAt && spitting) _spitAt = _clock;
                break;
            }
            if (goal == null) { _spitAt = _clock + 10f; return i; }

            Vector3 to = goal.Position - orb.Position;
            float turn = Mathf.DeltaAngle(eye.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            i.Look.x = Mathf.Clamp(turn, -220f * dt, 220f * dt);
            i.Move = new Vector2(0f, 1f);
            if (spitting)
            {
                if (to.magnitude < orb.Radius * 6f + 3f && Mathf.Abs(turn) < 8f) { i.Spit = _clock >= _spitAt; if (i.Spit) _spitAt = _clock + (goal.Hunt != null ? 1f : 11f); }
            }
            else i.Swallow = to.magnitude < orb.Reach * 0.9f;

            _stuck = (orb.Position - _was).magnitude < 0.3f * dt ? _stuck + dt : Mathf.Max(0f, _stuck - dt * 0.5f);
            _was = orb.Position;
            if (_stuck > 1f) i.Move = new Vector2(Mathf.Sin(_clock) > 0f ? 1f : -1f, 0.2f);
            i.Peek = _clock % 20f > 17f;
            if (i.Peek && _dives >= _wantDives) i.Swallow = false;
            return i;
        }

        public void Dived(Dive dive, Orb orb)
        {
            if (dive.Run.Plan.Heart.Boss) { _atTooth = _clock; Debug.Log($"PILOT: boss {dive.Run.Plan.Heart.Kind}, won {dive.Won}, hits {dive.Run.Hits}, petals {dive.Run.Petals}, {_clock:0} s"); return; }
            _dives++;
            _peekSince = 0f;
            Debug.Log($"PILOT: dive {_dives}, won {dive.Won}, holds {string.Join(" + ", System.Linq.Enumerable.Select(orb.Powers.Held, p => p.Tier + " " + p.Name))}, rooms {dive.Run.Plan.Rooms.Length}, hits {dive.Run.Hits}, petals {dive.Run.Petals}, {_clock:0} s");
        }

        /// <summary>Returns true when the run is over.</summary>
        public bool After(Orb orb)
        {
            float dt = Time.unscaledDeltaTime;
            bool settled = _clock > 3f;
            _clock = Mathf.Min(_clock + dt, _clock + 0.5f);
            if (_saved) { _saved = false; settled = false; } // writing a picture is not the game being slow
            if (settled) { _frames++; _worst = Mathf.Max(_worst, dt); if (dt > 1f / 45f) _slow++; }
            if (_canvas != null && _clock >= _nextShot)
            {
                _nextShot = _clock + _every;
                Save(orb);
            }
            if (_clock < _length) return false;
            Report(orb);
            Debug.Log("PILOT: done");
            return true;
        }

        void Report(Orb orb) =>
            Debug.Log($"PILOT: life {_life}, {_clock:0} s, {SystemInfo.graphicsDeviceName}, {_frames / (_clock - 3f):0} fps, worst {_worst * 1000f:0} ms, slow frames {_slow}/{_frames}, " +
                      $"radius {orb.Radius:0.00}, swallowed {orb.Swallowed}, spat {orb.Spat}, pods {orb.PodsOpened}, rooms {orb.Map.Rooms.Count}, tooth {orb.AteTooth}, bites {orb.Bites}, turned {_turned}");

        void Save(Orb orb)
        {
            RenderTexture.active = _canvas;
            var t = new Texture2D(_canvas.width, _canvas.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null;
            _saved = true;
            File.WriteAllBytes(Path.Combine(_folder, $"{_life * 500 + _shot++:000}.png"), t.EncodeToPNG());
            Object.Destroy(t);
        }
    }
}
