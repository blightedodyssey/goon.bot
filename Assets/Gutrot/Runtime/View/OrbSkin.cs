using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The skin and petals, rebuilt every frame from OrbShape so the skin really does roll inside out.</summary>
    public sealed class OrbSkin : MonoBehaviour
    {
        public const int Petals = 7;
        const int Sides = 40, BodyRows = 26, CollarRows = 9, PetalRows = 13, PetalCols = 7;

        public float Openness;
        /// <summary>0 to 1 while a meal travels from the lips to the back; anything else is no bulge.</summary>
        public float BulgeAt = -1f;
        public float BulgeSize, Jelly, Lift;
        /// <summary>1 tucks the petals away so they do not cover the belly when you look inside.</summary>
        public float Tuck;

        readonly float[] _petalSize = new float[Petals], _petalGoal = new float[Petals], _petalSpeed = new float[Petals];
        readonly Color[] _petalColour = new Color[Petals];
        Mesh _body, _collar, _petals;
        Vector3[] _bodyP, _bodyN, _collarP, _collarN, _petalP;
        Color[] _petalC;
        float[] _cos, _sin;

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

            Show("Inner wall", _body, Look.InnerWall, false);
            Show("Outer skin", _body, Look.OuterSkin, false);
            Show("Collar", _collar, Look.Collar, false);
            var uv = new Vector2[_petalP.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(i % PetalCols / (PetalCols - 1f), i / PetalCols % PetalRows / (PetalRows - 1f));
            _petals.uv = uv;
            Show("Petals", _petals, Look.Petal != null ? Look.Petal : Look.TwoSided, true);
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

        void Show(string name, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>A meal puts one petal back, in that meal's colour. If none are missing it recolours the oldest.</summary>
        public void Regrow(Color colour)
        {
            int at = -1;
            for (int i = 0; i < Petals; i++) if (_petalGoal[i] == 0f) { at = i; break; }
            if (at < 0) { at = _next; _next = (_next + 1) % Petals; _petalSize[at] = 0.25f; }
            else PetalCount++;
            _petalGoal[at] = 1f;
            _petalColour[at] = Color.Lerp(colour, Look.Skin, 0.25f);
        }
        int _next;

        // The wings go early, so a loss can be seen.
        static readonly int[] Fall = { 6, 1, 5, 4, 0, 3, 2 };

        public bool Shed()
        {
            foreach (int i in Fall)
                if (_petalGoal[i] > 0f) { _petalGoal[i] = 0f; PetalCount--; return true; }
            return false;
        }

        void OnDestroy() { foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh); }

        public void Refresh(float dt)
        {
            float lip = OrbShape.Lip(Openness);
            float time = Time.time;
            for (int r = 0; r < BodyRows; r++)
            {
                float t = r / (BodyRows - 1f), angle = Mathf.Lerp(lip, Mathf.PI, t);
                float bulge = BulgeAt >= 0f && BulgeAt <= 1f ? BulgeSize * Mathf.Exp(-Sq((t - BulgeAt) / 0.17f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, BulgeAt + 0.25f)) : 0f;
                float fade = Mathf.Sin(angle);
                for (int s = 0; s <= Sides; s++)
                {
                    float wave = (_cos[s * 3 % Sides] * 0.6f + _sin[s * 2 % Sides] * 0.4f) * Mathf.Sin(angle * 2f + time * 13f) * Jelly * fade
                               + Mathf.Sin(time * 1.9f + angle * 3f) * 0.008f;
                    float rad = 1f + bulge + wave;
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

        void RefreshPetals(float lip, float dt, float time)
        {
            OrbShape.Collar(lip, 1f, out float baseAngle, out float baseRadius);
            float sn = Mathf.Sin(baseAngle), cs = Mathf.Cos(baseAngle);
            for (int p = 0; p < Petals; p++)
            {
                // A springy size, so a regrown petal overshoots and settles.
                _petalSpeed[p] += ((_petalGoal[p] - _petalSize[p]) * 160f - _petalSpeed[p] * 13f) * dt;
                _petalSize[p] = Mathf.Max(0f, _petalSize[p] + _petalSpeed[p] * dt);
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
                    Vector3 dir = back * Mathf.Cos(curl) + normal * Mathf.Sin(curl);
                    Vector3 up = normal * Mathf.Cos(curl) - back * Mathf.Sin(curl);
                    float width = (0.08f + breadth * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.15f) * 0.95f)) * size;
                    if (Look.Petal != null) width = 0.5f * length * size * Look.PetalShape; // The painting has its own outline.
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
                        _petalC[i] = MeshKit.Tone(Color.Lerp(shade, Look.Butter, vein * 0.45f), Mathf.Lerp(0.5f, 0.06f, Mathf.Clamp01(t * 2f)) + vein * 0.12f);
                    }
                    pos += dir * step;
                }
            }
        }

        static float Sq(float v) => v * v;
    }
}
