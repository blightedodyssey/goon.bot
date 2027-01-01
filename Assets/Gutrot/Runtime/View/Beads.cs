using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The powers you hold: small flat cutout gems, three flat tones and a dark outline, circling close and calm.</summary>
    public sealed class Beads
    {
        static Material _mat;
        static bool _tried;

        readonly Transform _parent;
        readonly List<Transform> _all = new List<Transform>();
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly List<MeshRenderer> _rend = new List<MeshRenderer>();
        readonly List<int> _tier = new List<int>();
        int _made = -1;
        float _phase;

        public Beads(Transform parent) { _parent = parent; }

        public static Color Of(Tier tier) => tier == Tier.Raw ? Look.Bone : tier == Tier.Ripe ? Look.Leaf : tier == Tier.Rotten ? new Color(0.72f, 0.42f, 1f) : Look.Honey;

        static Material Mat()
        {
            if (_tried && _mat != null) return _mat;
            _tried = true;
            Shader sh = Resources.Load<Shader>("GutFlat");
            if (sh != null) _mat = new Material(sh) { name = "Bead Gem" };
            else _mat = Look.Solid;
            return _mat;
        }

        /// <summary>Radius is the orb's, in the parent's units. Shown goes from 0 to 1.</summary>
        public void Tick(PowerSet powers, float radius, float shown)
        {
            int sign = 0;
            foreach (Power p in powers.Held) sign = sign * 31 + (int)p.Kind * 4 + (int)p.Tier + 1;
            if (sign != _made) { _phase += 1.7f; _made = sign; Make(powers); }
            if (_all.Count == 0) return;

            Camera cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            Vector3 centre = _parent.position;
            float hideR = radius * 0.97f;
            int n = _all.Count;
            for (int i = 0; i < n; i++)
            {
                float a = Time.time * 0.24f + i * 6.2832f / n + _phase;
                int tier = i < _tier.Count ? _tier[i] : 0;
                Vector3 local = new Vector3(Mathf.Cos(a) * 1.13f, -0.24f + Mathf.Sin(a + i * 1.7f) * 0.045f, Mathf.Sin(a) * 1.13f) * radius;
                _all[i].localPosition = local;
                Vector3 world = _parent.TransformPoint(local);
                bool hidden = shown <= 0.01f || radius <= 0.001f;
                if (cam != null)
                {
                    Vector3 face = camPos - world;
                    if (face.sqrMagnitude > 1e-6f) _all[i].rotation = Quaternion.LookRotation(face);
                    Vector3 rel = world - camPos;
                    float l2 = rel.sqrMagnitude;
                    if (l2 > 1e-6f)
                    {
                        float t = Vector3.Dot(centre - camPos, rel) / l2;
                        if (t > 0f && t < 0.995f)
                        {
                            Vector3 near = camPos + rel * t;
                            if ((near - centre).sqrMagnitude < hideR * hideR) hidden = true;
                        }
                    }
                }
                float s = radius * (0.08f + tier * 0.022f) * Mathf.Max(0f, shown);
                _all[i].localScale = Vector3.one * s;
                if (_rend[i] != null && _rend[i].enabled == hidden) _rend[i].enabled = !hidden;
            }
        }

        void Make(PowerSet powers)
        {
            Clear();
            Material mat = Mat();
            if (mat == null) mat = Look.Inside;
            foreach (Power p in powers.Held)
            {
                Mesh m = Gem(Look.Of(p.Kind));
                _meshes.Add(m);
                Transform t = DiveParts.Make("Bead " + p.Name, _parent, m, mat, false);
                _all.Add(t);
                _rend.Add(t.GetComponent<MeshRenderer>());
                _tier.Add((int)p.Tier);
            }
        }

        /// <summary>A flat gem in the XY plane: dark outline and three flat tones of its food's colour.</summary>
        static Mesh Gem(Color kind)
        {
            var k = new MeshKit();
            const int n = 8;
            float step = Mathf.PI * 2f / n, start = Mathf.PI * 2f / n * 0.5f;
            Color dark = new Color(0.09f, 0.04f, 0.07f);
            Color light = MeshKit.Tone(Color.Lerp(kind, Color.white, 0.42f));
            Color mid = MeshKit.Tone(kind);
            Color deep = MeshKit.Tone(Color.Lerp(kind, Color.black, 0.40f));
            Color line = MeshKit.Tone(dark);

            for (int i = 0; i < n; i++)
            {
                float a0 = start + i * step, a1 = a0 + step;
                Vector3 o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                Vector3 o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 i0 = o0 * 0.70f, i1 = o1 * 0.70f;
                k.Tri(o0, i0, i1, line, line, line);
                k.Tri(o0, i1, o1, line, line, line);
            }
            for (int i = 0; i < n; i++)
            {
                float a0 = start + i * step, a1 = a0 + step, am = (a0 + a1) * 0.5f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.70f;
                Vector3 p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.70f;
                float up = Mathf.Sin(am);
                Color tone = up > 0.3f ? light : up < -0.3f ? deep : mid;
                k.Tri(Vector3.zero, p0, p1, tone, tone, tone);
            }
            return k.Bake("BeadGem");
        }

        public void Clear()
        {
            foreach (Transform t in _all) if (t != null) Object.Destroy(t.gameObject);
            foreach (Mesh m in _meshes) Object.Destroy(m);
            _all.Clear();
            _meshes.Clear();
            _rend.Clear();
            _tier.Clear();
        }
    }
}
