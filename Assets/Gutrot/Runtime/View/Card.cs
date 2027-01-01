using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>A painted cutout standing in the world. Still is clean; moving tears into square blocks; _GutRot peels it.</summary>
    public sealed class Card : MonoBehaviour
    {
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly int TearId = Shader.PropertyToID("_Tear"), SwayId = Shader.PropertyToID("_Sway"),
                                PullId = Shader.PropertyToID("_Pull"), TurnId = Shader.PropertyToID("_Turn");
        static Shader _shader;
        static Mesh _quad;
        static Camera _cam;

        MeshRenderer _r;
        MaterialPropertyBlock _mpb;
        Vector3 _prev, _vel;
        float _width = 1f, _height = 1f, _flip = 1f;
        bool _live;
        float _tall, _pixels;
        float _roll, _turn;

        public float Width => _width;
        public float Height => _height;
        /// <summary>Comes apart into blocks where it would hide you.</summary>
        public void StandAside() { _mpb.SetFloat("_Part", 1f); _r.SetPropertyBlock(_mpb); }
        public bool Flipped => _flip < 0f;

        static Texture2D Paint(string name) =>
            string.IsNullOrEmpty(name) ? null : Resources.Load<Texture2D>("Paint/" + name);

        /// <summary>Loads name_0/_1/_2, sizes the quad from the texture's shape, stands it on the ground.</summary>
        public static Card Make(string name, float height, Vector3 foot, bool sway)
        {
            var go = new GameObject("Card " + name);
            var c = go.AddComponent<Card>();
            c._height = Mathf.Max(0.05f, height);
            c.Setup(Paint(name + "_0"), Paint(name + "_1"), Paint(name + "_2"), sway, false);
            go.transform.position = new Vector3(foot.x, Ground.Height(foot.x, foot.z), foot.z);
            c._prev = go.transform.position;
            return c;
        }

        /// <summary>A meal's card: a child of its transform, driven by Meadow in one loop. Null if its picture is missing.</summary>
        public static Card MakeMeal(Transform parent, string picture, float height, bool sway)
        {
            Texture2D a = Paint(picture + "_0"), b = Paint(picture + "_1"), c = Paint(picture + "_2");
            if (a == null && c == null) return null;
            var go = new GameObject("Card " + picture);
            go.transform.SetParent(parent, false);
            var card = go.AddComponent<Card>();
            card._height = Mathf.Max(0.05f, height);
            card.Setup(a, b, c, sway, true);
            if (!card._live) { Destroy(go); return null; }
            go.transform.localPosition = new Vector3(0f, -0.5f * card._height, 0f);
            go.transform.localScale = new Vector3(card._width, card._height, 1f);
            card._prev = go.transform.position;
            card.enabled = false; // Meadow ticks every meal card together.
            return card;
        }

        void Setup(Texture2D a, Texture2D b, Texture2D c, bool sway, bool lit)
        {
            _r = gameObject.AddComponent<MeshRenderer>();
            gameObject.AddComponent<MeshFilter>().sharedMesh = Quad();
            _mpb = new MaterialPropertyBlock();
            _mpb.SetVector(TearId, Vector4.zero);
            _mpb.SetFloat(SwayId, sway ? 1f : 0f);
            _mpb.SetVector(PullId, Vector4.zero);
            _mpb.SetFloat(TurnId, 0f);
            if (a == null) a = c;
            if (a == null) { _r.enabled = false; return; }
            bool hasB = b != null, hasC = c != null;
            Material m = MaterialFor(a, hasB ? b : a, hasC ? c : a, hasB, hasC, lit);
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
            Material m = MaterialFor(ta, ta, tc, false, hasC, false);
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

        static Material MaterialFor(Texture2D a, Texture2D b, Texture2D c, bool hasB, bool hasC, bool lit)
        {
            string key = a.name + (hasB ? "+" + b.name : "") + (hasC ? "+" + c.name : "") + (hasB ? "B" : "") + (hasC ? "C" : "") + (lit ? "L" : "");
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
            m.SetVector("_Pull", Vector4.zero);
            m.SetFloat("_Turn", 0f);
            m.SetFloat("_Light", lit ? 1f : 0f);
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

        /// <summary>Drives one meal card from Meadow.Tick: billboard, travel mirror, spin roll, hunter pose, pull.</summary>
        public void MealTick(float dt, Meal m, Vector3 orb)
        {
            if (!_live) return;
            if (_cam == null) _cam = Camera.main;
            Vector3 p = transform.parent != null ? transform.parent.position : transform.position;
            Quaternion face = Quaternion.identity;
            if (_cam != null)
            {
                Vector3 to = _cam.transform.position - p; to.y = 0f;
                if (to.sqrMagnitude > 1e-6f) face = Quaternion.LookRotation(-to);
            }
            if (dt > 1e-5f)
            {
                _roll = Mathf.Repeat(_roll + m.Spin * dt, 360f);
                Vector3 step = p - _prev;
                if (step.sqrMagnitude > 4f) _vel = Vector3.zero;
                else _vel = Vector3.Lerp(_vel, step / dt, 1f - Mathf.Exp(-12f * dt));
            }
            _prev = p;

            float squash = 0f, stretch = 0f, sway = 0f;
            if (m.Hunt != null)
            {
                Hunter h = m.Hunt;
                if (h.State == Hunter.Mood.Crouching) squash = Mathf.Clamp01(h.Warn);
                else if (h.State == Hunter.Mood.Lunging) stretch = 1f;
                else if (h.State == Hunter.Mood.Tired) sway = Mathf.Sin(h.Clock * 9f) * 9f;
            }
            _turn = Mathf.MoveTowards(_turn, m.Hunt != null ? 1f : 0f, dt * 2f); // 0.5 s each way.

            Vector3 right = face * Vector3.right;
            Vector3 flat = new Vector3(_vel.x, 0f, _vel.z);
            if (flat.sqrMagnitude > 0.04f) _flip = Vector3.Dot(flat, right) > 0f ? -1f : 1f;
            float sx = (1f + 0.18f * squash) * (1f - 0.12f * stretch);
            float sy = (1f - 0.25f * squash) * (1f + 0.22f * stretch);
            transform.localScale = new Vector3(_width * _flip * sx, _height * sy, 1f);
            transform.rotation = face * Quaternion.Euler(0f, 0f, _roll + sway);

            Vector3 r = transform.right, u = transform.up;
            Vector3 toOrb = orb - p;
            Vector2 dir = new Vector2(Vector3.Dot(toOrb, r) / Mathf.Max(_width, 0.01f), Vector3.Dot(toOrb, u) / Mathf.Max(_height, 0.01f));
            float mag = dir.magnitude;
            if (mag > 1e-4f) dir /= mag; else dir = Vector2.zero;
            float pull = Mathf.Clamp01(Mathf.Max(m.Strain * 0.8f, m.Inhaled ? 0.9f : 0f));
            _mpb.SetVector(PullId, new Vector4(dir.x, dir.y, pull, 0f));
            _mpb.SetFloat(TurnId, _turn);
            float ux = Vector3.Dot(_vel, r) / Mathf.Max(_width, 0.01f) * _flip;
            float uy = Vector3.Dot(_vel, u) / Mathf.Max(_height, 0.01f);
            if (Mathf.Abs(ux) + Mathf.Abs(uy) < 0.01f) { ux = 0f; uy = 0f; }
            _mpb.SetVector(TearId, new Vector4(ux, uy, 0f, 0f));
            _mpb.SetFloat(SwayId, 0f);
            _r.SetPropertyBlock(_mpb);
        }

        /// <summary>While swallowed the card keeps facing the camera and shrinks with its parent, inside the glass.</summary>
        public void SwallowedTick(float dt, Meal m)
        {
            if (!_live) return;
            if (_r.shadowCastingMode != ShadowCastingMode.Off) _r.shadowCastingMode = ShadowCastingMode.Off;
            if (_cam == null) _cam = Camera.main;
            Vector3 p = transform.parent != null ? transform.parent.position : transform.position;
            Quaternion face = transform.rotation;
            if (_cam != null)
            {
                Vector3 to = _cam.transform.position - p; to.y = 0f;
                if (to.sqrMagnitude > 1e-6f) face = Quaternion.LookRotation(-to);
            }
            if (dt > 1e-5f) _roll = Mathf.Repeat(_roll + m.Spin * dt, 360f);
            transform.rotation = face * Quaternion.Euler(0f, 0f, _roll);
            _turn = Mathf.MoveTowards(_turn, m.Hunt != null ? 1f : 0f, dt * 2f);
            _mpb.SetFloat(TurnId, _turn);
            _mpb.SetVector(PullId, Vector4.zero);
            _mpb.SetVector(TearId, Vector4.zero);
            _mpb.SetFloat(SwayId, 0f);
            _r.SetPropertyBlock(_mpb);
        }
    }
}
