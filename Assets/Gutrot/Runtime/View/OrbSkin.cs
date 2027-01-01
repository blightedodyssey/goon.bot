using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The skin and petals, rebuilt every frame from OrbShape so the skin really does roll inside out.</summary>
    public sealed class OrbSkin : MonoBehaviour
    {
        public const int Petals = 7;
        const int Sides = 40, BodyRows = 26, CollarRows = 9, PetalRows = 13, PetalCols = 7;
        const float WiltTime = 0.30f, WiltGrey = 0.12f, WiltCurl = 0.22f;
        static readonly int HollowId = Shader.PropertyToID("_GutHollow"), GreyId = Shader.PropertyToID("_Grey");

        public float Openness;
        /// <summary>0 to 1 while a meal travels from the lips to the back; anything else is no bulge.</summary>
        public float BulgeAt = -1f;
        public float BulgeSize, Jelly, Lift;
        /// <summary>1 tucks the petals away so they do not cover the belly when you look inside.</summary>
        public float Tuck;
        /// <summary>0..1 darkness closing in from the glass rim when the belly is empty.</summary>
        public float Hollow;

        readonly float[] _petalSize = new float[Petals], _petalGoal = new float[Petals], _petalSpeed = new float[Petals], _wilt = new float[Petals];
        readonly Color[] _petalColour = new Color[Petals];
        Mesh _body, _collar, _petals;
        Vector3[] _bodyP, _bodyN, _collarP, _collarN, _petalP;
        Color[] _petalC;
        float[] _cos, _sin;
        Material _outerMat, _petalMat;
        bool _ownPetal;
        float _hollowSet = -1f, _greySet = -1f, _cave, _caveSpeed;

        public int PetalCount { get; private set; } = Petals;

        public void Build()
        {
            _cos = new float[Sides + 1]; _sin = new float[Sides + 1];
            for (int s = 0; s <= Sides; s++) { float a = s * Mathf.PI * 2f / Sides; _cos[s] = Mathf.Cos(a); _sin[s] = Mathf.Sin(a); }

            _bodyP = new Vector3[BodyRows * (Sides + 1)]; _bodyN = new Vector3[_bodyP.Length];
            _collarP = new Vector3[CollarRows * (Sides + 1)]; _collarN = new Vector3[_collarP.Length];
            _petalP = new Vector3[Petals * PetalRows * PetalCols]; _petalC = new Color[_petalP.Length];
            _body = Sheet("Skin", BodyRows, Sides + 1, 1, _bodyP.Length, false);
            _collar = Sheet("Collar", CollarRows, Sides + 1, 1, _collarP.Length, true);
            _petals = Sheet("Petals", PetalRows, PetalCols, Petals, _petalP.Length, false);

            var edge = new Color[_collarP.Length];
            for (int i = 0; i < edge.Length; i++) edge[i] = new Color(1f, 1f, 1f, i / (Sides + 1) / (CollarRows - 1f));
            _collar.colors = edge;

            _outerMat = new Material(Look.OuterSkin) { name = "Orb outer skin" };
            _outerMat.renderQueue = Look.OuterSkin.renderQueue;
            _petalMat = Look.Petal != null ? new Material(Look.Petal) { name = "Orb petals" } : Look.TwoSided;
            if (Look.Petal != null) _petalMat.renderQueue = Look.Petal.renderQueue;
            _ownPetal = Look.Petal != null;

            Show("Inner wall", _body, Look.InnerWall, false);
            Show("Outer skin", _body, _outerMat, false);
            Show("Collar", _collar, Look.Collar, false);
            var uv = new Vector2[_petalP.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(i % PetalCols / (PetalCols - 1f), i / PetalCols % PetalRows / (PetalRows - 1f));
            _petals.uv = uv;
            Show("Petals", _petals, _petalMat, true);
            for (int i = 0; i < Petals; i++) { _petalSize[i] = _petalGoal[i] = 1f; _petalColour[i] = Look.Skin; }
            Refresh(0f);
        }

        static Mesh Sheet(string name, int rows, int cols, int copies, int count, bool flip)
        {
            var m = new Mesh { name = name };
            m.MarkDynamic();
            m.vertices = new Vector3[count];
            var tris = new int[copies * (rows - 1) * (cols - 1) * 6];
            int t = 0;
            for (int k = 0; k < copies; k++)
                for (int r = 0; r < rows - 1; r++)
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int a = k * rows * cols + r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                        tris[t++] = a; tris[t++] = flip ? b : d; tris[t++] = flip ? d : b;
                        tris[t++] = b; tris[t++] = flip ? e : d; tris[t++] = flip ? d : e;
                    }
            m.triangles = tris;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);
            return m;
        }

        MeshRenderer Show(string name, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return r;
        }

        /// <summary>A meal puts one petal back, in that meal's colour. If none are missing it recolours the oldest.</summary>
        public void Regrow(Color colour)
        {
            int at = -1;
            for (int i = 0; i < Petals; i++) if (_petalGoal[i] == 0f) { at = i; PetalCount++; break; }
            if (at < 0)
                foreach (int i in Fall)
                    if (_wilt[i] > 0f) { at = i; _wilt[i] = 0f; PetalCount++; _petalSize[i] = Mathf.Max(_petalSize[i], 0.25f); break; }
            if (at < 0) { at = _next; _next = (_next + 1) % Petals; _petalSize[at] = 0.25f; }
            _petalGoal[at] = 1f;
            _petalColour[at] = Color.Lerp(colour, Look.Skin, 0.25f);
        }
        int _next;

        // The wings go early, so a loss can be seen.
        static readonly int[] Fall = { 6, 1, 5, 4, 0, 3, 2 };

        public bool Shed()
        {
            foreach (int i in Fall)
                if (_petalGoal[i] > 0f && _wilt[i] <= 0f) { _petalGoal[i] = 0f; PetalCount--; return true; }
            return false;
        }

        /// <summary>The belly takes a petal: it goes grey, curls, and then tears away in grey blocks.</summary>
        public void Wilt()
        {
            foreach (int i in Fall)
                if (_petalGoal[i] > 0f && _wilt[i] <= 0f)
                {
                    _wilt[i] = 0.0001f;
                    PetalCount--;
                    return;
                }
        }

        /// <summary>The glass caves in for a moment and springs back.</summary>
        public void Cave(float strength = 1f)
        {
            _caveSpeed -= 2.8f * Mathf.Clamp(strength, -2f, 2f);
        }

        void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            if (_outerMat != null) Destroy(_outerMat);
            if (_ownPetal && _petalMat != null) Destroy(_petalMat);
        }

        public void Refresh(float dt)
        {
            float lip = OrbShape.Lip(Openness);
            float time = Time.time;
            if (dt > 0f)
            {
                _caveSpeed += (-_cave * 170f - _caveSpeed * 11f) * dt;
                _cave += _caveSpeed * dt;
                if (_cave * _cave + _caveSpeed * _caveSpeed < 1e-8f) { _cave = 0f; _caveSpeed = 0f; }
            }
            if (_outerMat != null && Hollow != _hollowSet) { _hollowSet = Hollow; _outerMat.SetFloat(HollowId, Hollow); }
            for (int r = 0; r < BodyRows; r++)
            {
                float t = r / (BodyRows - 1f), angle = Mathf.Lerp(lip, Mathf.PI, t);
                float bulge = BulgeAt >= 0f && BulgeAt <= 1f ? BulgeSize * Mathf.Exp(-Sq((t - BulgeAt) / 0.17f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, BulgeAt + 0.25f)) : 0f;
                float fade = Mathf.Sin(angle);
                for (int s = 0; s <= Sides; s++)
                {
                    float wave = (_cos[s * 3 % Sides] * 0.6f + _sin[s * 2 % Sides] * 0.4f) * Mathf.Sin(angle * 2f + time * 13f) * Jelly * fade
                               + Mathf.Sin(time * 1.9f + angle * 3f) * 0.008f;
                    float rad = 1f + bulge + wave + _cave * fade;
                    int i = r * (Sides + 1) + s;
                    var dir = new Vector3(fade * _cos[s], fade * _sin[s], Mathf.Cos(angle));
                    _bodyN[i] = dir;
                    _bodyP[i] = dir * rad;
                }
            }
            for (int r = 0; r < CollarRows; r++)
            {
                OrbShape.Collar(lip, r / (CollarRows - 1f), out float angle, out float rad);
                float sn = Mathf.Sin(angle), cs = Mathf.Cos(angle);
                float frill = r / (CollarRows - 1f) * 0.05f * Mathf.Clamp01(Openness);
                for (int s = 0; s <= Sides; s++)
                {
                    int i = r * (Sides + 1) + s;
                    var dir = new Vector3(sn * _cos[s], sn * _sin[s], cs);
                    _collarN[i] = r == 0 ? (dir + Vector3.forward).normalized : dir;
                    _collarP[i] = dir * (rad + 0.012f + frill * _sin[s * Petals % Sides]);
                }
            }
            RefreshPetals(lip, dt, time);

            _body.vertices = _bodyP; _body.normals = _bodyN;
            _collar.vertices = _collarP; _collar.normals = _collarN;
            _petals.vertices = _petalP; _petals.colors = _petalC;
            _petals.RecalculateNormals();
        }

        static readonly float[] Frills = { 90f, 180f, 234f, 306f, 0f };

        /// <summary>Petals 0 and 1 are the two broad wings. The rest are the small frill of the lips between them.</summary>
        static void Plan(int p, out float around, out float length, out float breadth)
        {
            if (p < 2)
            {
                around = (90f + (p == 0 ? 48f : -48f)) * Mathf.Deg2Rad;
                length = 1.65f; breadth = 0.66f;
                return;
            }
            around = Frills[p - 2] * Mathf.Deg2Rad;
            length = 0.5f; breadth = 0.25f;
        }

        void TearPetal(int p)
        {
            int start = p * PetalRows * PetalCols, count = PetalRows * PetalCols;
            Vector3 local = Vector3.zero;
            for (int i = 0; i < count; i++) local += _petalP[start + i];
            local /= count;
            float scale = transform.lossyScale.x;
            if (scale < 1e-4f || float.IsNaN(scale)) return;
            Fx.Fall(transform.TransformPoint(local), new Color(0.56f, 0.55f, 0.53f), 30, scale * 0.075f, scale * 1.7f, scale * 0.65f);
        }

        void RefreshPetals(float lip, float dt, float time)
        {
            OrbShape.Collar(lip, 1f, out float baseAngle, out float baseRadius);
            float sn = Mathf.Sin(baseAngle), cs = Mathf.Cos(baseAngle);
            float greyMax = 0f;
            for (int p = 0; p < Petals; p++)
            {
                // A springy size, so a regrown petal overshoots and settles.
                _petalSpeed[p] += ((_petalGoal[p] - _petalSize[p]) * 160f - _petalSpeed[p] * 13f) * dt;
                _petalSize[p] = Mathf.Max(0f, _petalSize[p] + _petalSpeed[p] * dt);
                float wilt = 0f, grey = 0f;
                if (_wilt[p] > 0f)
                {
                    _wilt[p] += dt;
                    if (_wilt[p] >= WiltTime)
                    {
                        TearPetal(p);
                        _wilt[p] = 0f;
                        _petalGoal[p] = 0f;
                        _petalSize[p] = 0f;
                        _petalSpeed[p] = 0f;
                    }
                    else
                    {
                        wilt = Mathf.Clamp01(_wilt[p] / WiltCurl);
                        grey = Mathf.Clamp01(_wilt[p] / WiltGrey);
                    }
                }
                greyMax = Mathf.Max(greyMax, grey);
                float size = _petalSize[p] * (1f - 0.6f * Tuck);
                Plan(p, out float around, out float length, out float breadth);
                bool wing = p < 2;

                var outward = new Vector3(Mathf.Cos(around), Mathf.Sin(around), 0f);
                var sideways = new Vector3(-outward.y, outward.x, 0f);
                Vector3 normal = outward * sn + Vector3.forward * cs;
                Vector3 back = outward * cs - Vector3.forward * sn;
                float beat = Mathf.Sin(time * 2.3f + (wing ? 0f : p)) * 0.08f + Mathf.Sin(time * 12f + (wing ? 0f : p * 2.1f)) * (wing ? 0.16f : 0.05f) * Lift;
                float lift = Mathf.LerpUnclamped(wing ? 0.75f : 0.6f, 1.05f, Openness) + beat - Lift * 0.2f;
                Vector3 pos = normal * (baseRadius + 0.01f);
                float step = length * size / (PetalRows - 1f);
                Color c = _petalColour[p];
                for (int r = 0; r < PetalRows; r++)
                {
                    float t = r / (PetalRows - 1f);
                    float curl = lift - t * t * 0.8f * (1f - Openness * 0.7f);
                    if (wilt > 0f) curl -= wilt * t * t * 2.4f;
                    Vector3 dir = back * Mathf.Cos(curl) + normal * Mathf.Sin(curl);
                    Vector3 up = normal * Mathf.Cos(curl) - back * Mathf.Sin(curl);
                    float width = (0.08f + breadth * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.15f) * 0.95f)) * size;
                    if (Look.Petal != null) width = 0.5f * length * size * Look.PetalShape; // The painting has its own outline.
                    if (wilt > 0f) width *= 1f - 0.25f * wilt;
                    for (int q = 0; q < PetalCols; q++)
                    {
                        float side = q / (PetalCols - 1f) * 2f - 1f, rim = Mathf.Max(Mathf.Abs(side), t * t);
                        float ruffle = Mathf.Sin(t * 11f + side * 3.5f + p * 2f + time * 1.6f) * 0.05f * rim * rim * length * size;
                        float round = Look.Petal != null ? 1f : 1f - 0.45f * side * side * t;
                        int i = (p * PetalRows + r) * PetalCols + q;
                        _petalP[i] = pos + sideways * (side * width) + up * (side * side * width * 0.3f + ruffle) - dir * ((1f - round) * length * size * 0.6f);
                        // Hot at the root, the meal's colour outward, with paler veins.
                        float vein = Mathf.Pow(Mathf.Abs(Mathf.Cos(side * 7f)), 6f) * (1f - t);
                        Color shade = Color.Lerp(Color.Lerp(Look.Honey, Look.Skin, Mathf.Clamp01(t * 3.2f)), c, Mathf.Clamp01(t * 2.2f - 0.25f));
                        if (grey > 0f) shade = Color.Lerp(shade, new Color(0.58f, 0.57f, 0.55f), grey * 0.92f);
                        Color tone = MeshKit.Tone(Color.Lerp(shade, Look.Butter, vein * 0.45f), Mathf.Lerp(0.5f, 0.06f, Mathf.Clamp01(t * 2f)) + vein * 0.12f);
                        if (grey > 0f) tone.a *= 1f - grey;
                        _petalC[i] = tone;
                    }
                    pos += dir * step;
                }
            }
            if (_ownPetal && _petalMat != null && Mathf.Abs(greyMax - _greySet) > 0.0005f)
            {
                _greySet = greyMax;
                _petalMat.SetFloat(GreyId, greyMax);
            }
        }

        static float Sq(float v) => v * v;
    }
}
