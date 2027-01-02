using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>Grey room mesh from room.bytes with soft light, plus the F8 floor/ledge/water/door grid overlay.</summary>
    public sealed class WalkRoomView : MonoBehaviour
    {
        public Vector3 Centre { get; private set; }
        public float Wide { get; private set; }

        RoomGround _ground;
        Material _mat;
        GameObject _gridGo;
        bool _gridOn;

        static readonly Vector3 SunDir = new Vector3(0.45f, 0.82f, -0.35f).normalized;
        static readonly Color GreyBase = new Color(0.62f, 0.60f, 0.58f);
        static readonly Color WaterBase = new Color(0.22f, 0.44f, 0.56f);
        static readonly Color FloorLow = new Color(0.14f, 0.48f, 0.18f);
        static readonly Color FloorHigh = new Color(0.48f, 0.92f, 0.30f);
        static readonly Color LedgeCol = new Color(0.95f, 0.18f, 0.14f);
        static readonly Color GridWaterCol = new Color(0.16f, 0.46f, 0.92f);
        static readonly Color DoorCol = new Color(0.98f, 0.98f, 0.98f);

        public static WalkRoomView Make(RoomInfo info, RoomGround ground, Transform parent, bool showGrid)
        {
            var go = new GameObject("WalkRoom " + info.Name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<WalkRoomView>();
            view.Build(info, ground, showGrid);
            return view;
        }

        void Build(RoomInfo info, RoomGround ground, bool showGrid)
        {
            _ground = ground;
            Shader shader = Resources.Load<Shader>("GutFlat");
            _mat = shader != null ? new Material(shader) { name = "WalkFlat" } : Look.Solid;

            byte[] bytes = RoomBook.Bytes(info.Name);
            if (bytes != null && bytes.Length >= 20)
            {
                using (var r = new BinaryReader(new MemoryStream(bytes)))
                {
                    Centre = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    Wide = r.ReadSingle();
                    Vector3[] solid = ReadGroup(r);
                    Vector3[] water = ReadGroup(r);
                    if (solid.Length > 0) PutMesh("Blocks", BuildLitMesh("Blocks", solid, GreyBase, false));
                    if (water.Length > 0) PutMesh("Water", BuildLitMesh("Water", water, WaterBase, true));
                }
            }
            else
            {
                Centre = ground != null ? ground.LookCentre : Vector3.zero;
                Wide = ground != null && ground.Wide > 0f ? ground.Wide : 44f;
            }
            SetGrid(showGrid);
        }

        static Vector3[] ReadGroup(BinaryReader r)
        {
            if (r.BaseStream.Position + 4 > r.BaseStream.Length) return new Vector3[0];
            int n = r.ReadInt32();
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            return a;
        }

        static Mesh BuildLitMesh(string name, Vector3[] verts, Color baseCol, bool flat)
        {
            int n = verts.Length;
            var colors = new Color[n];
            var tris = new int[n];
            for (int i = 0; i + 2 < n; i += 3)
            {
                Vector3 a = verts[i], b = verts[i + 1], c = verts[i + 2];
                float shade = 0.85f;
                if (!flat)
                {
                    Vector3 cr = Vector3.Cross(b - a, c - a);
                    float m = cr.magnitude;
                    Vector3 norm = m > 1e-6f ? cr / m : Vector3.up;
                    float ndl = Mathf.Clamp01(Vector3.Dot(norm, SunDir));
                    float up = Mathf.Clamp01(norm.y * 0.5f + 0.5f);
                    shade = 0.42f + 0.42f * ndl + 0.16f * up;
                }
                Color col = MeshKit.Tone(new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * shade, 1f), 0f, 1f);
                colors[i] = colors[i + 1] = colors[i + 2] = col;
                tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = verts, colors = colors, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        void PutMesh(string name, Mesh mesh)
        {
            var part = new GameObject(name);
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = part.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public void SetGrid(bool on)
        {
            _gridOn = on;
            if (on && _gridGo == null && _ground != null) BuildGrid();
            if (_gridGo != null) _gridGo.SetActive(on);
        }

        void BuildGrid()
        {
            var verts = new List<Vector3>(16384);
            var cols = new List<Color>(16384);
            var tris = new List<int>(24576);
            float cell = RoomGround.Cell;
            float pad = cell * 0.44f;
            float minY = _ground.MinFloorY;
            float span = Mathf.Max(0.25f, _ground.MaxFloorY - minY);

            for (int iz = 0; iz < _ground.Nz; iz++)
                for (int ix = 0; ix < _ground.Nx; ix++)
                {
                    Vector2 c = _ground.Centre(ix, iz);
                    int n = _ground.SurfaceCount(ix, iz);
                    bool anyFloor = false;
                    for (int s = 0; s < n; s++)
                    {
                        if (!_ground.SurfaceFloor(ix, iz, s)) continue;
                        anyFloor = true;
                        float h = _ground.SurfaceHeight(ix, iz, s);
                        bool ledge = _ground.IsLedge(ix, iz, s);
                        Color col = ledge ? LedgeCol : Color.Lerp(FloorLow, FloorHigh, Mathf.Clamp01((h - minY) / span));
                        AddQuad(verts, cols, tris, c.x, h + 0.05f, c.y, pad, MeshKit.Tone(col, 0f, 1f));
                    }
                    if (!anyFloor && _ground.HasWater(ix, iz))
                    {
                        float wy = _ground.WaterAt(ix, iz);
                        AddQuad(verts, cols, tris, c.x, wy + 0.05f, c.y, pad, MeshKit.Tone(GridWaterCol, 0f, 1f));
                    }
                }

            Color dc = MeshKit.Tone(DoorCol, 0f, 1f);
            for (int d = 0; d < _ground.DoorCount; d++)
            {
                if (!_ground.DoorOk(d)) continue;
                Vector2 p = _ground.DoorAt(d);
                float y = _ground.DoorHeight(d);
                AddQuad(verts, cols, tris, p.x, y + 0.12f, p.y, 0.55f, dc);
                // Vertical white post so doors stand out clearly in ortho view
                AddPost(verts, cols, tris, p.x, y + 0.12f, p.y, 0.16f, 1.4f, dc);
            }

            var mesh = new Mesh { name = "GridOverlay", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            _gridGo = new GameObject("GridOverlay");
            _gridGo.transform.SetParent(transform, false);
            _gridGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = _gridGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _gridGo.SetActive(_gridOn);
        }

        static void AddQuad(List<Vector3> v, List<Color> c, List<int> t, float x, float y, float z, float r, Color col)
        {
            int b = v.Count;
            v.Add(new Vector3(x - r, y, z - r));
            v.Add(new Vector3(x - r, y, z + r));
            v.Add(new Vector3(x + r, y, z + r));
            v.Add(new Vector3(x + r, y, z - r));
            c.Add(col); c.Add(col); c.Add(col); c.Add(col);
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
        }

        static void AddPost(List<Vector3> v, List<Color> c, List<int> t, float x, float y0, float z, float r, float h, Color col)
        {
            float y1 = y0 + h;
            AddQuad(v, c, t, x, y1, z, r, col);
            int b = v.Count;
            v.Add(new Vector3(x - r, y0, z - r)); v.Add(new Vector3(x + r, y0, z - r));
            v.Add(new Vector3(x + r, y1, z - r)); v.Add(new Vector3(x - r, y1, z - r));
            for (int i = 0; i < 4; i++) c.Add(col);
            t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);

            b = v.Count;
            v.Add(new Vector3(x - r, y0, z - r)); v.Add(new Vector3(x - r, y0, z + r));
            v.Add(new Vector3(x - r, y1, z + r)); v.Add(new Vector3(x - r, y1, z - r));
            for (int i = 0; i < 4; i++) c.Add(col);
            t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
        }
    }

    /// <summary>Two dark curved jaws attached to the ortho camera that close (0.25 s) and open (0.35 s) across a door step.</summary>
    public sealed class MouthCurtain : MonoBehaviour
    {
        Camera _cam;
        Transform _top, _bot;
        Material _mat;

        public void Build(Camera cam)
        {
            _cam = cam;
            Shader shader = Resources.Load<Shader>("GutFlat");
            _mat = shader != null ? new Material(shader) { name = "MouthCurtain" } : Look.Solid;
            _top = MakeJaw("MouthTop", true);
            _bot = MakeJaw("MouthBot", false);
            SetClosed(0f);
        }

        Transform MakeJaw(string name, bool top)
        {
            const int segs = 24;
            var verts = new Vector3[(segs + 1) * 2];
            var cols = new Color[verts.Length];
            var tris = new int[segs * 6];
            Color dark = new Color(0.015f, 0.01f, 0.018f, 1f);
            float outerY = top ? 1.35f : -1.35f;
            float arch = top ? -0.22f : 0.22f;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs * 2f - 1f;
                float x = u * 1.15f;
                float curveY = arch * (1f - u * u);
                verts[i * 2] = new Vector3(x, curveY, 0f);
                verts[i * 2 + 1] = new Vector3(x, outerY, 0f);
                cols[i * 2] = dark;
                cols[i * 2 + 1] = dark;
            }
            int ti = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                if (top)
                {
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
                else
                {
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }
            var mesh = new Mesh { name = name, vertices = verts, colors = cols, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        public void SetClosed(float u)
        {
            if (_top == null || _bot == null || _cam == null) return;
            u = Mathf.Clamp01(u);
            bool on = u > 0.001f;
            _top.gameObject.SetActive(on);
            _bot.gameObject.SetActive(on);
            if (!on) return;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * Mathf.Max(0.5f, _cam.aspect);
            float z = _cam.nearClipPlane + 0.5f;
            float yOff = Mathf.Lerp(1.28f * halfH, 0f, u);
            _top.localPosition = new Vector3(0f, yOff, z);
            _top.localScale = new Vector3(halfW, halfH, 1f);
            _bot.localPosition = new Vector3(0f, -yOff, z);
            _bot.localScale = new Vector3(halfW, halfH, 1f);
        }
    }
}
