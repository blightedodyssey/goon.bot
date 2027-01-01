using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>Holds and draws Fx's square blocks with Smear's mesh layout and shader. No garbage per frame.</summary>
    public sealed class FxHost : MonoBehaviour
    {
        const int Pool = 1200;

        struct Bit
        {
            public Vector3 P, V, From, To;
            public float Age, Life, Size, Seed, Wave;
            public Color A, B;
            public bool Suck;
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

        Bit[] _bits;
        Vert[] _verts;
        int _bitN, _next;
        Mesh _mesh;
        MeshRenderer _rend;

        public void Init()
        {
            _bits = new Bit[Pool];
            _verts = new Vert[Pool * 4];
            _mesh = new Mesh { name = "Puffs" };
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
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _rend = gameObject.AddComponent<MeshRenderer>();
            _rend.sharedMaterial = sh != null ? new Material(sh) { name = "Puffs" } : null;
            _rend.shadowCastingMode = ShadowCastingMode.Off;
            _rend.receiveShadows = false;
            _rend.lightProbeUsage = LightProbeUsage.Off;
            _rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _rend.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _rend.enabled = false;
            if (sh == null) enabled = false;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_rend != null && _rend.sharedMaterial != null) Destroy(_rend.sharedMaterial);
        }

        int Slot()
        {
            if (_bitN < Pool) return _bitN++;
            int i = _next;
            _next = (_next + 1) % Pool;
            return i;
        }

        public void Spawn(Vector3 at, Vector3 velocity, float size, float life, Color a, Color b)
        {
            if (_bits == null) return;
            int i = Slot();
            _bits[i] = new Bit
            {
                P = at, V = velocity, Life = life, Size = Mathf.Max(0.01f, size),
                Seed = Random.value, Wave = Random.value * 6.2832f, A = a, B = b
            };
        }

        /// <summary>A block that travels from its start to a point and vanishes there, for a room torn out of the belly.</summary>
        public void SpawnSuck(Vector3 at, Vector3 to, float size, float life, Color a, Color b)
        {
            if (_bits == null) return;
            int i = Slot();
            _bits[i] = new Bit
            {
                P = at, From = at, To = to, Suck = true, Life = life, Size = Mathf.Max(0.01f, size),
                Seed = Random.value, Wave = Random.value * 6.2832f, A = a, B = b
            };
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_bitN == 0) { if (_rend.enabled) _rend.enabled = false; return; }
            float gravity = 9.81f * 0.9f;
            for (int i = 0; i < _bitN;)
            {
                Bit b = _bits[i];
                b.Age += dt;
                if (b.Age >= b.Life) { _bits[i] = _bits[--_bitN]; continue; }
                if (b.Suck)
                {
                    float u = Mathf.Clamp01(b.Age / b.Life);
                    b.P = b.From + (b.To - b.From) * (u * u);
                }
                else
                {
                    b.V.y -= gravity * dt;
                    b.P += b.V * dt;
                }
                _bits[i] = b;
                i++;
            }
            if (_bitN == 0) { if (_rend.enabled) _rend.enabled = false; return; }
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
            _rend.enabled = true;
        }

        void Put(int v, Bit b, float cx, float cy, float age)
        {
            _verts[v] = new Vert
            {
                Px = b.P.x, Py = b.P.y, Pz = b.P.z, Pw = 1f,
                Cx = cx, Cy = cy, Age = age, Seed = b.Seed,
                Wave = b.Wave, Size = b.Size,
                Ar = b.A.r, Ag = b.A.g, Ab = b.A.b, Aa = 1f,
                Br = b.B.r, Bg = b.B.g, Bb = b.B.b, Ba = 1f
            };
        }
    }
}
