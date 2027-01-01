using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>A painted cutout standing in the world. Still is clean; moving tears into square blocks; _GutRot peels it.</summary>
    public sealed class Card : MonoBehaviour
    {
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly int TearId = Shader.PropertyToID("_Tear"), SwayId = Shader.PropertyToID("_Sway");
        static Shader _shader;
        static Mesh _quad;
        static Camera _cam;

        MeshRenderer _r;
        MaterialPropertyBlock _mpb;
        Vector3 _prev, _vel;
        float _width = 1f, _height = 1f, _flip = 1f;
        bool _live;
        float _tall, _pixels;

        public float Width => _width;
        public float Height => _height;
        public bool Flipped => _flip < 0f;

        static Texture2D Paint(string name) =>
            string.IsNullOrEmpty(name) ? null : Resources.Load<Texture2D>("Paint/" + name);

        /// <summary>Loads name_0/_1/_2, sizes the quad from the texture's shape, stands it on the ground.</summary>
        public static Card Make(string name, float height, Vector3 foot, bool sway)
        {
            var go = new GameObject("Card " + name);
            var c = go.AddComponent<Card>();
            c._height = Mathf.Max(0.05f, height);
            c.Setup(Paint(name + "_0"), Paint(name + "_1"), Paint(name + "_2"), sway);
            go.transform.position = new Vector3(foot.x, Ground.Height(foot.x, foot.z), foot.z);
            c._prev = go.transform.position;
            return c;
        }

        void Setup(Texture2D a, Texture2D b, Texture2D c, bool sway)
        {
            _r = gameObject.AddComponent<MeshRenderer>();
            gameObject.AddComponent<MeshFilter>().sharedMesh = Quad();
            _mpb = new MaterialPropertyBlock();
            _mpb.SetVector(TearId, Vector4.zero);
            _mpb.SetFloat(SwayId, sway ? 1f : 0f);
            if (a == null) a = c;
            if (a == null) { _r.enabled = false; return; }
            bool hasB = b != null, hasC = c != null;
            Material m = MaterialFor(a, hasB ? b : a, hasC ? c : a, hasB, hasC);
            if (m == null) { _r.enabled = false; return; }
            _r.sharedMaterial = m;
            _r.shadowCastingMode = ShadowCastingMode.On;
            _r.receiveShadows = false;
            _r.lightProbeUsage = LightProbeUsage.Off;
            _r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _r.SetPropertyBlock(_mpb);
            _tall = _height; _pixels = a.height;
            _width = _height * (a.width / (float)a.height);
            transform.localScale = new Vector3(_width, _height, 1f);
            _live = true;
        }

        /// <summary>Swaps the clean and flayed pictures (resource names under Paint/, e.g. "grazer_0b").</summary>
        public void Pose(string a, string c)
        {
            if (!_live) return;
            Texture2D ta = Paint(a), tc = Paint(c);
            if (ta == null) ta = tc;
            if (ta == null) return;
            bool hasC = tc != null;
            if (!hasC) tc = ta;
            Material m = MaterialFor(ta, ta, tc, false, hasC);
            if (m == null) return;
            _r.sharedMaterial = m;
            _height = _tall * ta.height / _pixels; // Same animal, same size, whatever the pose.
            _width = _height * (ta.width / (float)ta.height);
            transform.localScale = new Vector3(_width * _flip, _height, 1f);
        }

        /// <summary>Mirrors the picture left to right.</summary>
        public void Flip()
        {
            _flip = -_flip;
            transform.localScale = new Vector3(_width * _flip, _height, 1f);
        }

        static Material MaterialFor(Texture2D a, Texture2D b, Texture2D c, bool hasB, bool hasC)
        {
            string key = a.name + (hasB ? "+" + b.name : "") + (hasC ? "+" + c.name : "") + (hasB ? "B" : "") + (hasC ? "C" : "");
            if (Mats.TryGetValue(key, out Material m) && m != null) return m;
            if (_shader == null) _shader = Resources.Load<Shader>("GutCard");
            if (_shader == null) return null;
            m = new Material(_shader) { name = "Card " + key };
            m.SetTexture("_A", a);
            m.SetTexture("_B", b);
            m.SetTexture("_C", c);
            m.SetFloat("_HasB", hasB ? 1f : 0f);
            m.SetFloat("_HasC", hasC ? 1f : 0f);
            m.SetFloat("_Aspect", a.width / (float)a.height);
            m.SetFloat("_Sway", 0f);
            m.SetVector("_Tear", Vector4.zero);
            Mats[key] = m;
            return m;
        }

        static Mesh Quad()
        {
            if (_quad != null) return _quad;
            _quad = new Mesh { name = "CardQuad" };
            _quad.SetVertices(new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) });
            _quad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            _quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            _quad.RecalculateBounds();
            return _quad;
        }

        void LateUpdate()
        {
            if (!_live) return;
            if (_cam == null) _cam = Camera.main;
            Vector3 p = transform.position;
            if (_cam != null)
            {
                // Turn about Y to the camera; the quad's front is local -Z.
                Vector3 to = _cam.transform.position - p; to.y = 0f;
                if (to.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(-to);
            }
            float dt = Time.deltaTime;
            if (dt > 1e-5f)
            {
                Vector3 step = p - _prev;
                // A jump (film loop) is not motion; do not tear across a teleport.
                if (step.sqrMagnitude > 4f) _vel = Vector3.zero;
                else _vel = Vector3.Lerp(_vel, step / dt, 1f - Mathf.Exp(-12f * dt));
                _prev = p;
            }
            // _Tear is the card's own speed in card space: zero when still, clean.
            float u = Vector3.Dot(_vel, transform.right) / Mathf.Max(_width, 0.01f) * _flip; // A mirrored picture still tears at the back.
            float v = Vector3.Dot(_vel, transform.up) / Mathf.Max(_height, 0.01f);
            if (Mathf.Abs(u) + Mathf.Abs(v) < 0.01f) { u = 0f; v = 0f; }
            _mpb.SetVector(TearId, new Vector4(u, v, 0f, 0f));
            _r.SetPropertyBlock(_mpb);
        }
    }
}
