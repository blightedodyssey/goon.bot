using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>One mesh of square pixels for every trail. Still things stay clean. What moves tears.</summary>
    public sealed class Smear : MonoBehaviour
    {
        public const int Pool = 6000;
        const int Tracks = 48;
        const float MinSpeed = 2f;
        const int Across = 9;

        struct Trail
        {
            public Transform Body;
            public float Size;
            public Color A, B;
            public Vector3 Prev;
            public float Phase;
            public bool On, Ready;
        }

        struct Bit
        {
            public Vector3 At;
            public float Age, Life, Size, Seed, Wave;
            public Color A, B;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct Vert
        {
            public float Px, Py, Pz, Pw, Cx, Cy, Age, Seed, Wave, Size, Pad0, Pad1, Ar, Ag, Ab, Aa, Br, Bg, Bb, Ba;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4),
        };

        static Smear _use;
        static readonly int RotId = Shader.PropertyToID("_GutRot");

        Trail[] _tracks;
        Bit[] _bits;
        Vert[] _verts;
        int _trackN, _bitN;
        Mesh _mesh;
        bool _laid;

        public static void Track(Transform t, float size, Color a, Color b)
        {
            if (t == null) return;
            Ensure().Add(t, size, a, b);
        }

        public static void Untrack(Transform t)
        {
            if (_use != null && t != null) _use.Drop(t);
        }

        static Smear Ensure()
        {
            if (_use != null) return _use;
            var go = new GameObject("Smear");
            go.AddComponent<Smear>();
            return _use;
        }

        void Awake()
        {
            if (_use != null && _use != this) { Destroy(gameObject); return; }
            _use = this;
            _tracks = new Trail[Tracks];
            _bits = new Bit[Pool];
            _verts = new Vert[Pool * 4];
            _mesh = new Mesh { name = "Smear" };
            _mesh.indexFormat = IndexFormat.UInt16;
            _mesh.SetVertexBufferParams(Pool * 4, Layout);
            var idx = new ushort[Pool * 6];
            for (int i = 0; i < Pool; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = (ushort)v; idx[t + 1] = (ushort)(v + 1); idx[t + 2] = (ushort)(v + 2);
                idx[t + 3] = (ushort)v; idx[t + 4] = (ushort)(v + 2); idx[t + 5] = (ushort)(v + 3);
            }
            _mesh.SetIndexBufferParams(idx.Length, IndexFormat.UInt16);
            _mesh.SetIndexBufferData(idx, 0, 0, idx.Length);
            _mesh.subMeshCount = 1;
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), MeshUpdateFlags.DontRecalculateBounds);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 800f);
            Shader sh = Resources.Load<Shader>("GutSmear");
            if (sh == null) { enabled = false; return; }
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(sh) { name = "Smear" };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnDestroy() { if (_use == this) _use = null; }

        void Add(Transform t, float size, Color a, Color b)
        {
            for (int i = 0; i < _trackN; i++)
                if (_tracks[i].On && _tracks[i].Body == t)
                {
                    _tracks[i].Size = size; _tracks[i].A = a; _tracks[i].B = b;
                    return;
                }
            if (_trackN >= Tracks) return;
            _tracks[_trackN++] = new Trail { Body = t, Size = size, A = a, B = b, Prev = t.position, On = true };
        }

        void Drop(Transform t)
        {
            for (int i = 0; i < _trackN; i++)
                if (_tracks[i].Body == t) { _tracks[i] = _tracks[--_trackN]; return; }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float rot = Mathf.Clamp01(Shader.GetGlobalFloat(RotId));
            float life = Mathf.Lerp(1.15f, 1.5f, rot);
            for (int i = 0; i < _bitN;)
            {
                _bits[i].Age += dt;
                if (_bits[i].Age >= _bits[i].Life) _bits[i] = _bits[--_bitN];
                else i++;
            }
            for (int i = 0; i < _trackN;)
            {
                Trail tr = _tracks[i];
                if (tr.Body == null) { _tracks[i] = _tracks[--_trackN]; continue; }
                Vector3 now = tr.Body.position;
                Vector3 delta = now - tr.Prev;
                float dist = delta.magnitude;
                tr.Prev = now;
                if (!tr.Ready) { tr.Ready = true; _tracks[i] = tr; i++; continue; }
                if (dist > MinSpeed * dt && dist > 0.002f)
                {
                    Vector3 dir = delta / dist;
                    float back = tr.Size * 1.15f;
                    Vector3 from = now - delta - dir * back;
                    Vector3 to = now - dir * back;
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
                    side.Normalize();
                    float gap = Mathf.Lerp(0.045f, 0.07f, rot) * Mathf.Clamp(tr.Size, 0.25f, 1.5f); // Small things leave small, tight trails.
                    float travel = 0f;
                    int guard = 0;
                    while (travel + gap < dist && guard < 16)
                    {
                        travel += gap;
                        float u = travel / dist;
                        float phase = tr.Phase + travel;
                        float bow = Mathf.Sin(phase * 2.5f) * Mathf.Lerp(0.06f, 0.2f, rot) * Mathf.Clamp(tr.Size, 0.15f, 1.4f);
                        Vector3 mid = Vector3.Lerp(from, to, u) + side * bow, over = Vector3.Cross(dir, side);
                        for (int k = 0; k < Across; k++)
                        {
                            // Dense in the middle, ragged at the edges. The edges die first, so the tail breaks up.
                            float h = Hash(mid, phase * 31f + k * 7.3f), g = Hash(mid, phase * 17f + k * 3.1f);
                            float off = (h - 0.5f) * 2f, far = Mathf.Abs(off);
                            Vector3 at = mid + (side * off * 0.5f + over * off * (g - 0.5f) * 1.6f) * far * tr.Size * 1.25f;
                            Spawn(at, tr, rot, life * Mathf.Lerp(1f, 0.35f, far) * Mathf.Lerp(0.6f, 1f, g), phase + k);
                        }
                        guard++;
                    }
                    tr.Phase += dist;
                }
                _tracks[i] = tr;
                i++;
            }
            Draw();
        }

        void Spawn(Vector3 at, Trail tr, float rot, float life, float phase)
        {
            if (_bitN >= Pool)
            {
                int old = 0;
                float age = -1f;
                for (int i = 0; i < _bitN; i++) if (_bits[i].Age > age) { age = _bits[i].Age; old = i; }
                _bits[old] = _bits[--_bitN];
            }
            Ends(tr.A, tr.B, rot, out Color a, out Color b);
            _bits[_bitN++] = new Bit
            {
                At = at,
                Life = life,
                Size = Mathf.Clamp(tr.Size * Mathf.Lerp(0.24f, 0.32f, rot), 0.04f, 0.34f),
                Seed = Hash(at, phase),
                Wave = phase,
                A = a,
                B = b
            };
        }

        static void Ends(Color a, Color b, float rot, out Color A, out Color B)
        {
            Color softA = new Color(0.46f, 0.20f, 0.80f), softB = new Color(0.93f, 0.74f, 1f);
            Color hardA = new Color(0.78f, 0.10f, 0.08f), hardB = new Color(0.93f, 0.86f, 0.74f);
            A = Color.Lerp(Color.Lerp(softA, a, 0.30f), hardA, rot).linear;
            B = Color.Lerp(Color.Lerp(softB, b, 0.22f), hardB, rot).linear;
        }

        static float Hash(Vector3 p, float n)
        {
            float x = Vector3.Dot(p, new Vector3(12.9898f, 78.233f, 37.719f)) + n * 0.17f;
            return Mathf.Abs(Mathf.Sin(x) * 43758.54f) % 1f;
        }

        void Draw()
        {
            var rend = GetComponent<MeshRenderer>();
            rend.enabled = _bitN > 0;
            if (_bitN == 0) return;
            for (int i = 0; i < _bitN; i++)
            {
                Bit b = _bits[i];
                float u = b.Life > 0f ? b.Age / b.Life : 1f;
                Put(i * 4, b, 0f, 0f, u);
                Put(i * 4 + 1, b, 1f, 0f, u);
                Put(i * 4 + 2, b, 1f, 1f, u);
                Put(i * 4 + 3, b, 0f, 1f, u);
            }
            _mesh.SetVertexBufferData(_verts, 0, 0, _bitN * 4, 0, MeshUpdateFlags.DontRecalculateBounds);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _bitN * 6), MeshUpdateFlags.DontRecalculateBounds);
            if (!_laid)
            {
                _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 800f);
                _laid = true;
            }
        }

        void Put(int v, Bit b, float cx, float cy, float age)
        {
            _verts[v] = new Vert
            {
                Px = b.At.x, Py = b.At.y, Pz = b.At.z, Pw = 1f,
                Cx = cx, Cy = cy, Age = age, Seed = b.Seed,
                Wave = b.Wave, Size = b.Size,
                Ar = b.A.r, Ag = b.A.g, Ab = b.A.b, Aa = 1f,
                Br = b.B.r, Bg = b.B.g, Bb = b.B.b, Ba = 1f
            };
        }
    }
}
