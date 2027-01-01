using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
namespace Gutrot
{
    /// <summary>A self-playing 36 second film of Gutrot's painted-card art style. Started by -showcase before the normal game.</summary>
    public sealed class Showcase : MonoBehaviour
    {
        const float Length = 36f, Fps = 30f, GiantX = 9.5f, GiantZ = 23.5f;
        const int ShotW = 1280, ShotH = 720, Frames = 1080;
        sealed class Pulse { public Transform T; public Vector3 From, Dir; public float Age, Life, Speed; }
        sealed class Pop { public float At, Up; public Card C; public bool Done; }
        // x = time, y = world x, z = world z.
        static readonly Vector3[] OrbKeys =
        {
            new Vector3(0f, -1.3f, -5.6f), new Vector3(1.5f, -0.6f, -5.0f), new Vector3(3.0f, -1.7f, -4.0f), new Vector3(4.5f, -0.7f, -3.2f), new Vector3(5.2f, -0.9f, -3.4f),
            new Vector3(5.6f, 11.5f, -3.0f), new Vector3(6.9f, 12.0f, -2.8f), new Vector3(7.5f, 2.0f, -2.6f), new Vector3(8.5f, -0.5f, -1.2f), new Vector3(9.5f, 1.8f, -4.5f),
            new Vector3(10.4f, 0.6f, -1.2f), new Vector3(12f, 1.8f, 0.4f), new Vector3(14f, 0.2f, 1.8f),
            new Vector3(16f, -1.6f, 0.6f), new Vector3(18f, -0.8f, -0.8f), new Vector3(20f, 0.4f, 0.2f), new Vector3(22f, -1.0f, 2.2f), new Vector3(24f, 1.2f, 3.8f), new Vector3(25.6f, 0.2f, 1.2f),
            new Vector3(26f, 0.0f, -1.0f), new Vector3(27.1f, -3.2f, 4.0f), new Vector3(28.2f, 3.2f, 6.0f), new Vector3(29.3f, 7.0f, 1.2f), new Vector3(30.4f, 3.2f, -4.2f), new Vector3(31.5f, -2.2f, -6.0f),
            new Vector3(32.6f, 2.0f, -7.2f), new Vector3(33.7f, 0.0f, -5.2f), new Vector3(34.6f, 0.4f, -5.4f), new Vector3(36f, 0.4f, -5.4f)
        };
        static readonly Vector3[] GrazerKeys =
        {
            new Vector3(0f, 7.4f, -4.2f), new Vector3(4.6f, 7.4f, -4.2f), new Vector3(5.4f, 7.4f, -4.2f), new Vector3(6.4f, 9.6f, -1.6f), new Vector3(7.4f, 11.4f, 2.0f), new Vector3(8.5f, 12.1f, 4.4f),
            new Vector3(9.4f, 12.2f, 4.8f), new Vector3(25.9f, 12.2f, 4.8f), new Vector3(27f, 10.6f, 1.6f), new Vector3(28.1f, 8.4f, -1.8f), new Vector3(29.2f, 6.2f, -5.0f), new Vector3(30.3f, 4.6f, -7.2f),
            new Vector3(31.4f, 3.6f, -8.6f), new Vector3(32.5f, 4.4f, -8.8f), new Vector3(33.6f, 5.6f, -7.8f), new Vector3(34.6f, 5.2f, -6.6f), new Vector3(36f, 5.0f, -6.4f)
        };
        static readonly Vector2[] StreamPts =
        {
            new Vector2(10.5f, -13f), new Vector2(8.2f, -9f), new Vector2(6.0f, -5.5f), new Vector2(5.0f, -2.5f), new Vector2(6.2f, 1f),
            new Vector2(6.5f, 4.5f), new Vector2(4.2f, 8f), new Vector2(4.6f, 12f), new Vector2(7.5f, 16.5f), new Vector2(8.5f, 21f)
        };
        static readonly float[] JoltAt = { 20.3f, 21.5f, 22.4f, 23.6f, 24.8f, 25.6f };
        static readonly float[] JoltRot = { 0.62f, 0.70f, 0.79f, 0.88f, 0.95f, 1f };
        Camera _cam; Meadow _meadow; Orb _orb;
        Transform _water; Mesh _streamMesh; Material _waterMat;
        Card _oakNear, _oakFarA, _oakFarB, _giant, _grazer;
        readonly List<Pop> _pops = new List<Pop>();
        readonly List<Pulse> _pulses = new List<Pulse>();
        float _t, _camYaw, _fixedRot = -1f;
        int _trackStage = -1, _frame, _lastIndex = -1, _pendingIndex = -1;
        string _grazerPose; bool _grazerFlip;
        string _shots; RenderTexture _canvas; bool _done;
        public static bool Requested => Has("-showcase");
        public static bool Begin(Camera cam, Transform parent)
        {
            if (!Requested) return false;
            var go = new GameObject("Showcase"); go.transform.SetParent(parent, false);
            go.AddComponent<Showcase>().Build(cam, parent); return true;
        }
        void Build(Camera cam, Transform parent)
        {
            _cam = cam; _fixedRot = Arg("-showcaserot", -1f); _shots = Text("-showcaseshots"); Time.timeScale = 1f;
            if (_shots != null)
            {
                Directory.CreateDirectory(_shots);
                _canvas = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = _canvas; QualitySettings.vSyncCount = 0; Time.captureFramerate = (int)Fps;
            }
            Ground.Shift = Vector2.zero; Ground.Steep = 1f; Ground.Water = -99f;
            _meadow = new GameObject("Meadow").AddComponent<Meadow>(); _meadow.Build(7, Evening.All[0], true);
            // The showcase has its own stage: keep the meadow's scenery out of the film.
            foreach (Scenery s in _meadow.GetComponentsInChildren<Scenery>(true)) { s.gameObject.SetActive(false); Destroy(s.gameObject); }
            foreach (MeshRenderer r in _meadow.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == Look.Grass) r.enabled = false; // The painted grass takes over.
            // The painted meadow has no rib arches.
            foreach (Transform t in _meadow.GetComponentsInChildren<Transform>(true))
                if (t.name == "Rib") { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            BuildStream();
            _orb = new GameObject("Orb").AddComponent<Orb>(); _orb.Build(_meadow, 11); _orb.Grow(1.5f, 12);
            _orb.Place(new Vector3(OrbKeys[0].y, 0f, OrbKeys[0].z));
            BuildStage();
        }
        void BuildStage()
        {
            // Near oak close on the left so its trunk fills the edge; two far oaks, eight bushes, giant behind.
            _oakNear = Card.Make("oak", 13f, new Vector3(-7.2f, 0f, -4.8f), true);
            _oakFarA = Card.Make("oak", 11.5f, new Vector3(-16.5f, 0f, 12f), true);
            _oakFarB = Card.Make("oak", 11f, new Vector3(24f, 0f, 14f), true);
            _giant = Card.Make("giant", 21.5f, new Vector3(GiantX, 0f, GiantZ), false);
            _grazer = Card.Make("grazer", 2.8f, new Vector3(GrazerKeys[0].y, 0f, GrazerKeys[0].z), false);
            Vector3[] bushes =
            {
                new Vector3(-9.5f, 0f, -1.5f), new Vector3(-11.5f, 0f, 5.5f), new Vector3(-7f, 0f, 9.5f), new Vector3(-12.5f, 0f, 13f),
                new Vector3(11.8f, 0f, -6.5f), new Vector3(13.2f, 0f, 0.5f), new Vector3(9.5f, 0f, 6.5f), new Vector3(14.5f, 0f, 11f)
            };
            var rnd = new System.Random(31);
            for (int i = 0; i < bushes.Length; i++)
            {
                Card b = Card.Make("bush", Mathf.Lerp(1.9f, 3.0f, (float)rnd.NextDouble()), bushes[i], true);
                if (rnd.Next(2) == 0) b.Flip();
            }
            Scatter(rnd);
            _pops.Add(new Pop { At = 20.35f, C = _oakNear, Up = 0.45f });
            _pops.Add(new Pop { At = 21.55f, C = _giant, Up = 0.45f });
            _pops.Add(new Pop { At = 22.45f, C = _grazer, Up = 0.45f });
            _pops.Add(new Pop { At = 23.65f, C = _oakFarA, Up = 0.45f });
            _pops.Add(new Pop { At = 24.85f, C = _oakFarB, Up = 0.45f });
        }
        static float Corner(float x, float z) =>
            Mathf.Clamp01((Mathf.Abs(x) - 3.5f) / 5.5f) * Mathf.Clamp01((-z - 1f) / 7f);
        static float PathDistance(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 1; i < OrbKeys.Length; i++)
            {
                Vector2 a = new Vector2(OrbKeys[i - 1].y, OrbKeys[i - 1].z), b = new Vector2(OrbKeys[i].y, OrbKeys[i].z);
                Vector2 ab = b - a, ap = new Vector2(x, z) - a;
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                float d = (ap - ab * t).magnitude;
                if (d < best) best = d;
            }
            return best;
        }
        static bool Clear(float x, float z, float margin)
        {
            if (x * x + z * z > (Ground.Edge - 3f) * (Ground.Edge - 3f)) return false;
            if (Mathf.Abs(x - StreamX(z)) < margin) return false;
            if (PathDistance(x, z) < margin) return false;
            float gx = x - GrazerKeys[0].y, gz = z - GrazerKeys[0].z;
            if (gx * gx + gz * gz < 6.5f) return false;
            return true;
        }
        void Scatter(System.Random rnd)
        {
            // Thick in the foreground corners, clear along the orb's path and the stream.
            for (int i = 0, tries = 0; i < 460 && tries < 20000; tries++)
            {
                float x = Mathf.Lerp(-19f, 19f, (float)rnd.NextDouble()), z = Mathf.Lerp(-11f, 17f, (float)rnd.NextDouble());
                float r = (float)rnd.NextDouble();
                if (!Clear(x, z, 1.5f) || r > 0.5f + 0.5f * Corner(x, z)) continue;
                float h = Mathf.Lerp(0.55f, 1.2f, (float)rnd.NextDouble()) * (Corner(x, z) > 0.5f ? 1.2f : 1f);
                Card c = Card.Make("tuft", h, new Vector3(x, 0f, z), true);
                if (rnd.Next(2) == 0) c.Flip();
                i++;
            }
            for (int i = 0, tries = 0; i < 60 && tries < 5000; tries++)
            {
                float x = Mathf.Lerp(-13f, 13f, (float)rnd.NextDouble()), z = Mathf.Lerp(-11f, 7f, (float)rnd.NextDouble());
                float r = (float)rnd.NextDouble();
                if (!Clear(x, z, 2.3f) || r > 0.12f + 0.88f * Corner(x, z)) continue;
                Card c = Card.Make("flowers", Mathf.Lerp(0.45f, 0.85f, (float)rnd.NextDouble()), new Vector3(x, 0f, z), true);
                if (rnd.Next(2) == 0) c.Flip();
                i++;
            }
            for (int i = 0, tries = 0; i < 12 && tries < 600; tries++)
            {
                float x = Mathf.Lerp(-13f, 13f, (float)rnd.NextDouble()), z = Mathf.Lerp(-11f, 7f, (float)rnd.NextDouble());
                if (!Clear(x, z, 2.6f)) continue;
                Card c = Card.Make("rock", Mathf.Lerp(0.5f, 1.25f, (float)rnd.NextDouble()), new Vector3(x, 0f, z), false);
                if (rnd.Next(2) == 0) c.Flip();
                i++;
            }
        }
        void BuildStream()
        {
            Shader sh = Resources.Load<Shader>("GutWater"); if (sh == null) return;
            const int n = 72;
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector2 c = Curve(StreamPts, t), ahead = Curve(StreamPts, Mathf.Min(1f, t + 0.01f)), behind = Curve(StreamPts, Mathf.Max(0f, t - 0.01f));
                Vector2 d = (ahead - behind).normalized, side = new Vector2(-d.y, d.x); float w = 1.15f + 0.2f * Mathf.Sin(t * 19f);
                for (int s = -1; s <= 1; s += 2)
                { Vector2 q = c + side * (w * s); float h = Ground.Height(q.x, q.y); p.Add(new Vector3(q.x, h + 0.05f, q.y)); uv.Add(new Vector2(h, 0f)); }
                if (i < n) { int a = i * 2; tri.Add(a); tri.Add(a + 1); tri.Add(a + 2); tri.Add(a + 1); tri.Add(a + 3); tri.Add(a + 2); }
            }
            _streamMesh = new Mesh { name = "Stream" };
            _streamMesh.SetVertices(p); _streamMesh.SetUVs(0, uv); _streamMesh.SetTriangles(tri, 0); _streamMesh.RecalculateBounds();
            _waterMat = new Material(sh); _water = DiveParts.Make("Stream", transform, _streamMesh, _waterMat, false);
        }
        static float StreamX(float z)
        {
            for (int i = 1; i < StreamPts.Length; i++)
                if (z <= StreamPts[i].y) return Mathf.Lerp(StreamPts[i - 1].x, StreamPts[i].x, Mathf.InverseLerp(StreamPts[i - 1].y, StreamPts[i].y, z));
            return StreamPts[StreamPts.Length - 1].x;
        }
        static Vector2 Curve(Vector2[] p, float t)
        {
            float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); float u = f - i;
            Vector2 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
            return 0.5f * (2f * b + (-a + c) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (-a + 3f * b - 3f * c + d) * u * u * u);
        }
        void Update()
        {
            if (_shots != null && _frame >= Frames) { _lastIndex = -1; return; }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Application.Quit(); return; }
            float dt;
            if (_shots != null) { _t = _frame / Fps; dt = 1f / Fps; }
            else { dt = Mathf.Min(Time.deltaTime, 1f / 15f); _t += dt; if (_t >= Length) { _t -= Length; ResetFilm(); } }
            float t = _t, rot = RotAt(t);
            Look.SetRot(rot); SetTracking(t < 10f ? 0 : t < 20f ? 1 : t < 26f ? 2 : 3);
            Vector3 ot = OrbTarget(t), pos = _orb.Position, to = new Vector3(ot.x - pos.x, 0f, ot.z - pos.z);
            float mag = Mathf.Clamp01(to.magnitude / 1.2f); Vector3 dir = to.sqrMagnitude > 1e-4f ? to.normalized : Vector3.zero;
            Quaternion yawQ = Quaternion.Euler(0f, _camYaw, 0f);
            Vector3 right = yawQ * Vector3.right, fwd = yawQ * Vector3.forward;
            var intent = new Intent { Move = new Vector2(Vector3.Dot(dir, right), Vector3.Dot(dir, fwd)) * mag };
            _orb.Tick(dt, intent, _camYaw, 0f);
            CameraPose(t, _orb.Position, out Vector3 cp, out Vector3 ct, out float fov);
            float shake = 0f;
            if (t >= 20f && t < 26.5f) foreach (float j in JoltAt) if (t >= j) shake = Mathf.Max(shake, 0.3f * Mathf.Exp(-(t - j) * 16f));
            Quaternion look = Quaternion.LookRotation((ct - cp).normalized);
            if (shake > 0.0005f)
            {
                cp += look * new Vector3(Mathf.Sin(t * 97f), Mathf.Sin(t * 83f + 1.3f), 0f) * shake;
                look *= Quaternion.Euler(0f, 0f, Mathf.Sin(t * 71f) * shake * 2.5f);
            }
            _cam.transform.SetPositionAndRotation(cp, look); _cam.fieldOfView = fov; _camYaw = _cam.transform.eulerAngles.y;
            AnimateStage(t, rot, dt);
            if (_shots != null) { _lastIndex = _frame; _frame++; }
        }
        void GrazerPose(float t)
        {
            string a, c;
            if (t < 4.6f) { a = "grazer_0"; c = "grazer_2"; }
            else if (t < 5.4f) { a = "grazer_0b"; c = "grazer_2"; }
            else if (t < 9.6f) { a = "grazer_0c"; c = "grazer_2"; }
            else if (t < 25.6f) { a = "grazer_0b"; c = "grazer_2"; }
            else if (t < 26f) { a = "grazer_2"; c = "grazer_2"; }
            else if (t < 32f) { a = "grazer_2b"; c = "grazer_2b"; }
            else { a = "grazer_2c"; c = "grazer_2c"; }
            if (a == _grazerPose) return;
            _grazerPose = a;
            _grazer.Pose(a, c);
        }
        void AnimateStage(float t, float rot, float dt)
        {
            // Grazer: drinks, looks up at 4.6 s, gallops off; flayed after rot 1: 2, 2b, 2c leaping at the camera.
            Vector2 g = Sample(GrazerKeys, t), ga = Sample(GrazerKeys, t + 0.06f), gb = Sample(GrazerKeys, t - 0.06f), gd = ga - gb;
            bool gait = t > 5.4f && t < 9.6f || t >= 25.9f && t < 35.2f;
            float bob = gait ? Mathf.Abs(Mathf.Sin(t * (t > 20f ? 12f : 7.6f))) * 0.07f : 0f;
            _grazer.transform.position = new Vector3(g.x, Ground.Height(g.x, g.y) + bob, g.y);
            bool flip = _grazerFlip;
            if (gd.x > 0.05f) flip = true; else if (gd.x < -0.05f) flip = false;
            if (t < 5.4f || t > 35.2f) flip = false;
            if (flip != _grazerFlip) { _grazerFlip = flip; _grazer.Flip(); }
            GrazerPose(t);

            // Giant: 0, then 1, then 2 rises with a lurch, in step with the rot jolts.
            float k = Mathf.Clamp01((rot - 0.55f) / 0.45f);
            float gx = GiantX + (rot > 0.55f ? Mathf.Sin(t * 61f) * 0.06f * (1f - k) : 0f);
            _giant.transform.position = new Vector3(gx, Ground.Height(GiantX, GiantZ) - (1f - k) * 1.2f, GiantZ);
            _giant.transform.localScale = new Vector3(_giant.Width, _giant.Height * Mathf.Lerp(0.82f, 1f, k), 1f);

            for (int i = 0; i < _pops.Count; i++)
            {
                Pop p = _pops[i];
                if (p.Done || t < p.At) continue;
                p.Done = true;
                Burst(p.C.transform.position + Vector3.up * p.C.Height * p.Up, Mathf.Clamp(p.C.Width * 0.07f, 0.35f, 1f), rot);
            }
            for (int i = _pulses.Count - 1; i >= 0; i--)
            {
                Pulse p = _pulses[i]; p.Age += dt;
                if (p.Age >= p.Life) { Smear.Untrack(p.T); Destroy(p.T.gameObject); _pulses.RemoveAt(i); continue; }
                p.T.position = p.From + p.Dir * (p.Speed * p.Age);
            }
        }
        void Burst(Vector3 at, float size, float rot)
        {
            float mix = Mathf.InverseLerp(0.55f, 1f, rot);
            Color a = Color.Lerp(new Color(0.62f, 0.38f, 0.78f), new Color(0.72f, 0.05f, 0.04f), mix);
            Color b = Color.Lerp(new Color(0.88f, 0.55f, 0.62f), Look.Bone, mix);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 2.39996f + rot * 3f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0.35f + 0.3f * Mathf.Sin(i * 2.1f), Mathf.Sin(ang));
                var go = new GameObject("BurstPixel"); go.transform.SetParent(transform, false); go.transform.position = at + dir * 0.25f;
                Smear.Track(go.transform, size, a, b);
                _pulses.Add(new Pulse { T = go.transform, From = go.transform.position, Dir = dir.normalized, Age = 0f, Life = 0.28f + 0.02f * (i % 3), Speed = 10f + (i % 3) * 4f });
            }
        }
        void SetTracking(int stage)
        {
            if (stage == _trackStage) return;
            _trackStage = stage;
            Color a, b; float os, gs;
            if (stage == 0) { a = new Color(0.72f, 0.52f, 1f); b = new Color(0.96f, 0.84f, 1f); os = 1.05f; gs = 0.34f; }
            else if (stage == 1) { a = new Color(0.62f, 0.38f, 0.78f); b = new Color(0.88f, 0.55f, 0.62f); os = 0.85f; gs = 0.28f; }
            else if (stage == 2) { a = new Color(0.68f, 0.08f, 0.05f); b = Look.Bone; os = 1.0f; gs = 0.48f; }
            else { a = new Color(0.72f, 0.05f, 0.04f); b = Look.Bone; os = 1.3f; gs = 0.65f; }
            Smear.Untrack(_orb.transform); Smear.Untrack(_grazer.transform);
            Smear.Track(_orb.transform, os, a, b); Smear.Track(_grazer.transform, gs, a, b);
        }
        void ResetFilm()
        {
            _orb.Place(new Vector3(OrbKeys[0].y, 0f, OrbKeys[0].z)); _camYaw = 0f; _trackStage = -1; _grazerPose = null;
            if (_grazerFlip) { _grazer.Flip(); _grazerFlip = false; }
            foreach (Pop p in _pops) p.Done = false;
            foreach (Pulse p in _pulses) { Smear.Untrack(p.T); Destroy(p.T.gameObject); }
            _pulses.Clear();
        }
        float RotAt(float t)
        {
            if (_fixedRot >= 0f) return Mathf.Clamp01(_fixedRot);
            if (t < 10f) return 0f;
            if (t < 20f) return 0.55f * Smooth(10f, 20f, t);
            if (t >= 26f) return 1f;
            float r = 0.55f, prev = 0.55f;
            for (int i = 0; i < JoltAt.Length; i++)
            {
                if (t < JoltAt[i]) break;
                r = Mathf.Lerp(prev, JoltRot[i], Smooth(JoltAt[i], JoltAt[i] + 0.12f, t)); prev = JoltRot[i];
            }
            return r;
        }
        void CameraPose(float t, Vector3 orb, out Vector3 pos, out Vector3 target, out float fov)
        {
            float late = Smooth(18.5f, 22.5f, t), push = Smooth(0f, 10f, t), fin = Smooth(20f, 34.5f, t);
            float wx = Mathf.Lerp(0f, 0.35f, fin) + 0.22f * Mathf.Sin(t * 0.21f) * (1f - fin);
            float wz = Mathf.Lerp(Mathf.Lerp(-14.6f, -13.4f, push), Mathf.Lerp(-15.8f, -13.8f, fin), late);
            float wy = Ground.Height(wx, wz) + Mathf.Lerp(Mathf.Lerp(2.6f, 2.45f, push), Mathf.Lerp(3.0f, 2.2f, fin), late);
            float tx = Mathf.Lerp(0.8f, 1.6f, fin) + 0.22f * Mathf.Sin(t * 0.17f + 0.6f) * (1f - fin);
            float tz = Mathf.Lerp(4.0f, 7.5f, fin), ty = Ground.Height(tx, tz) + Mathf.Lerp(1.5f, 3.2f, fin);
            float dart = Bump(t, 5.4f, 8f); tx += 1.5f * dart; wx += 0.35f * dart;
            Vector3 widePos = new Vector3(wx, wy, wz), wideAt = new Vector3(tx, ty, tz);
            // At most 50 degrees of arc around the orb, so the painted cards never look flat.
            float ang = Mathf.Lerp(-25f, 25f, Mathf.Clamp01((t - 10f) / 10f));
            Vector3 op = orb + Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, -7.5f) + Vector3.up * 2.2f;
            op.y = Mathf.Max(op.y, Ground.Height(op.x, op.z) + 1.4f);
            Vector3 oa = orb + Vector3.up * 0.2f;
            float ow = Smooth(9.4f, 10.6f, t) * (1f - Smooth(20f, 21.8f, t));
            pos = Vector3.Lerp(widePos, op, ow); target = Vector3.Lerp(wideAt, oa, ow); fov = Mathf.Lerp(54f, 50f, ow);
            pos.y = Mathf.Max(pos.y, Ground.Height(pos.x, pos.z) + 1.1f);
        }
        void LateUpdate()
        {
            if (_shots == null || _done) return;
            if (_pendingIndex >= 0)
            {
                SaveShot(_pendingIndex);
                if (_pendingIndex == Frames - 1) { _done = true; Application.Quit(); return; }
            }
            _pendingIndex = _lastIndex;
        }
        void SaveShot(int index)
        {
            if (index % Mathf.Max(1, (int)Arg("-showcaseevery", 1f)) != 0 && index != Frames - 1) return;
            RenderTexture.active = _canvas; var tex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_shots, index.ToString("0000") + ".png"), tex.EncodeToPNG()); Destroy(tex);
        }
        void OnDestroy()
        {
            if (_orb != null) Smear.Untrack(_orb.transform);
            if (_grazer != null) Smear.Untrack(_grazer.transform);
            foreach (Pulse p in _pulses) if (p.T != null) Smear.Untrack(p.T);
            if (_cam != null) _cam.targetTexture = null;
            if (_canvas != null) _canvas.Release();
            if (_streamMesh != null) Destroy(_streamMesh);
            if (_waterMat != null) Destroy(_waterMat);
        }
        static Vector3 OrbTarget(float t)
        { Vector2 p = Sample(OrbKeys, t); return new Vector3(p.x, 0f, p.y); }
        static Vector2 Sample(Vector3[] keys, float t)
        {
            if (t <= keys[0].x) return new Vector2(keys[0].y, keys[0].z);
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].x) continue;
                float u = Mathf.InverseLerp(keys[i - 1].x, keys[i].x, t);
                return new Vector2(Mathf.Lerp(keys[i - 1].y, keys[i].y, u), Mathf.Lerp(keys[i - 1].z, keys[i].z, u));
            }
            Vector3 l = keys[keys.Length - 1]; return new Vector2(l.y, l.z);
        }
        static float Smooth(float a, float b, float x)
        { float u = Mathf.Clamp01((x - a) / Mathf.Max(1e-5f, b - a)); return u * u * (3f - 2f * u); }
        static float Bump(float t, float a, float b) => Mathf.Sin(Mathf.Clamp01((t - a) / (b - a)) * Mathf.PI);
        static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
        static string Text(string name)
        { string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static float Arg(string name, float fallback) =>
            float.TryParse(Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }
}
