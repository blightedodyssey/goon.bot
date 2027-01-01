using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>Still painted plants: one billboarded mesh per picture per 20 m block of ground. No per-frame work.</summary>
    public sealed class Scenery : MonoBehaviour
    {
        struct Plant { public float X, Y, Z, Height, Flip; }

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static Shader _shader;

        readonly Dictionary<string, Dictionary<long, List<Plant>>> _blocks = new Dictionary<string, Dictionary<long, List<Plant>>>();
        IList<Meal> _meals;
        System.Random _rng;

        static Texture2D Paint(string name) => Resources.Load<Texture2D>("Paint/" + name);

        Material Mat(string picture)
        {
            if (Mats.TryGetValue(picture, out Material known)) return known;
            if (_shader == null) _shader = Resources.Load<Shader>("GutScenery");
            Material m = null;
            if (_shader != null)
            {
                Texture2D a = Paint(picture + "_0"), c = Paint(picture + "_2");
                if (a == null) a = c;
                if (a != null)
                {
                    m = new Material(_shader) { name = "Scenery " + picture };
                    bool hasC = c != null;
                    m.SetTexture("_A", a);
                    m.SetTexture("_B", a);
                    m.SetTexture("_C", hasC ? c : a);
                    m.SetFloat("_HasB", 0f);
                    m.SetFloat("_HasC", hasC ? 1f : 0f);
                    m.SetFloat("_Aspect", a.width / (float)a.height);
                    m.SetFloat("_Sway", (picture == "tuft" || picture == "flowers" || picture == "bush" || picture == "oak") ? 1f : 0f);
                    m.SetFloat("_Light", 1f);
                }
            }
            Mats[picture] = m;
            return m;
        }

        static bool ClearZone(float x, float z, Vector3 toothSpot)
        {
            float sx = x - Meadow.Start.x, sz = z - Meadow.Start.z;
            if (sx * sx + sz * sz < 7f * 7f) return false;
            float tx = x - toothSpot.x, tz = z - toothSpot.z;
            if (tx * tx + tz * tz < 9f * 9f) return false;
            return true;
        }

        bool NearMeal(float x, float z, float gap)
        {
            if (_meals == null) return false;
            for (int i = 0; i < _meals.Count; i++)
            {
                Meal m = _meals[i];
                float dx = m.Position.x - x, dz = m.Position.z - z;
                float need = gap + m.Size * 0.5f;
                if (dx * dx + dz * dz < need * need) return true;
            }
            return false;
        }

        void Add(string picture, float x, float z, float height, float flip)
        {
            if (Mat(picture) == null) return;
            float y = Ground.Height(x, z);
            int bx = Mathf.FloorToInt(x / 20f), bz = Mathf.FloorToInt(z / 20f);
            long key = ((long)(uint)bx << 32) | (uint)bz;
            if (!_blocks.TryGetValue(picture, out Dictionary<long, List<Plant>> map))
                _blocks[picture] = map = new Dictionary<long, List<Plant>>();
            if (!map.TryGetValue(key, out List<Plant> list))
                map[key] = list = new List<Plant>();
            list.Add(new Plant { X = x, Y = y, Z = z, Height = height, Flip = flip });
        }

        public void Build(int seed, bool bare, Vector3 toothSpot, IList<Meal> meals, IList<Vector3> thickets, IList<float> thicketScales)
        {
            _meals = meals;
            _rng = new System.Random(unchecked(seed * 486187739 + 17));
            int tufts = 0;

            // Tall thickets stay where TallGrass put them, now 1.6 to 2.4 m tufts.
            if (thickets != null)
                for (int i = 0; i < thickets.Count; i++)
                {
                    Vector3 p = thickets[i];
                    if (!ClearZone(p.x, p.z, toothSpot) || NearMeal(p.x, p.z, 1.2f)) continue;
                    float scale = i < thicketScales.Count ? thicketScales[i] : 0.9f;
                    float h = Mathf.Lerp(1.6f, 2.4f, Mathf.InverseLerp(0.6f, 1.15f, scale));
                    Add("tuft", p.x, p.z, h, _rng.Next(2) == 0 ? -1f : 1f);
                    tufts++;
                }

            // About 2600 tufts in all, with clumps and clear space around Start, ToothSpot and food.
            for (int tries = 0; tufts < 2600 && tries < 200000; tries++)
            {
                float a = (float)_rng.NextDouble() * 6.28f, d = Mathf.Sqrt((float)_rng.NextDouble()) * (Ground.Edge + 3f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (!ClearZone(x, z, toothSpot)) continue;
                float h = Mathf.Lerp(0.35f, 1.05f, (float)_rng.NextDouble());
                if (h > 0.5f && NearMeal(x, z, 1.2f)) continue;
                Add("tuft", x, z, h, _rng.Next(2) == 0 ? -1f : 1f);
                tufts++;
            }

            for (int i = 0, tries = 0; i < 420 && tries < 80000; tries++)
            {
                float a = (float)_rng.NextDouble() * 6.28f, d = Mathf.Sqrt((float)_rng.NextDouble()) * (Ground.Edge + 1f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (!ClearZone(x, z, toothSpot)) continue;
                float h = Mathf.Lerp(0.35f, 0.85f, (float)_rng.NextDouble());
                if (h > 0.5f && NearMeal(x, z, 1.2f)) continue;
                Add("flowers", x, z, h, _rng.Next(2) == 0 ? -1f : 1f);
                i++;
            }

            for (int i = 0, tries = 0; i < 70 && tries < 20000; tries++)
            {
                float a = (float)_rng.NextDouble() * 6.28f, d = Mathf.Sqrt((float)_rng.NextDouble()) * (Ground.Edge - 1f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (!ClearZone(x, z, toothSpot)) continue;
                float h = Mathf.Lerp(0.35f, 1.2f, (float)_rng.NextDouble());
                if (bare && d < 30f) h = Mathf.Min(h, 0.5f);
                if (h > 0.5f && NearMeal(x, z, 1.2f)) continue;
                Add("rock", x, z, h, _rng.Next(2) == 0 ? -1f : 1f);
                i++;
            }

            for (int i = 0, tries = 0; i < 60 && tries < 20000; tries++)
            {
                float a = (float)_rng.NextDouble() * 6.28f, d = Mathf.Sqrt((float)_rng.NextDouble()) * (Ground.Edge - 4f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (bare && d < 34f || !ClearZone(x, z, toothSpot) || NearMeal(x, z, 1.2f)) continue;
                Add("bush", x, z, Mathf.Lerp(1.6f, 3.0f, (float)_rng.NextDouble()), _rng.Next(2) == 0 ? -1f : 1f);
                i++;
            }

            // 21 oaks in a broken ring near the edge, and 5 inside.
            for (int i = 0, tries = 0; i < 21 && tries < 2000; tries++)
            {
                float a = (i * Mathf.PI * 2f / 21f) + ((float)_rng.NextDouble() - 0.5f) * 0.22f;
                float d = Mathf.Lerp(Ground.Edge - 6f, Ground.Edge + 4f, (float)_rng.NextDouble());
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (!ClearZone(x, z, toothSpot) || NearMeal(x, z, 1.2f)) { if (tries > 400) i++; continue; }
                Add("oak", x, z, Mathf.Lerp(11f, 16f, (float)_rng.NextDouble()), _rng.Next(2) == 0 ? -1f : 1f);
                i++;
            }
            for (int i = 0, tries = 0; i < 5 && tries < 2000; tries++)
            {
                float a = (float)_rng.NextDouble() * 6.28f, d = Mathf.Sqrt((float)_rng.NextDouble()) * (Ground.Edge - 14f);
                if (bare) d = Mathf.Max(d, 38f); // The one who raised you needs room to play.
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (!ClearZone(x, z, toothSpot) || NearMeal(x, z, 1.2f)) { if (tries > 400) i++; continue; }
                Add("oak", x, z, Mathf.Lerp(9f, 14f, (float)_rng.NextDouble()), _rng.Next(2) == 0 ? -1f : 1f);
                i++;
            }

            if (!bare) Add("giant", 10f, 104f, 34f, 1f);

            BuildMeshes();
        }

        void BuildMeshes()
        {
            foreach (KeyValuePair<string, Dictionary<long, List<Plant>>> pic in _blocks)
            {
                string picture = pic.Key;
                Material mat = Mats[picture];
                if (mat == null) continue;
                foreach (KeyValuePair<long, List<Plant>> block in pic.Value)
                {
                    List<Plant> list = block.Value;
                    int n = list.Count;
                    if (n == 0) continue;
                    var verts = new Vector3[n * 4];
                    var data = new Vector4[n * 4];
                    var tris = new int[n * 6];
                    float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue, maxH = 0.01f;
                    for (int i = 0; i < n; i++)
                    {
                        Plant p = list[i];
                        if (p.X < minX) minX = p.X; if (p.X > maxX) maxX = p.X;
                        if (p.Z < minZ) minZ = p.Z; if (p.Z > maxZ) maxZ = p.Z;
                        if (p.Height > maxH) maxH = p.Height;
                        int v = i * 4;
                        Vector3 foot = new Vector3(p.X, p.Y, p.Z);
                        verts[v] = foot; verts[v + 1] = foot; verts[v + 2] = foot; verts[v + 3] = foot;
                        data[v] = new Vector4(0f, 0f, p.Height, p.Flip);
                        data[v + 1] = new Vector4(1f, 0f, p.Height, p.Flip);
                        data[v + 2] = new Vector4(1f, 1f, p.Height, p.Flip);
                        data[v + 3] = new Vector4(0f, 1f, p.Height, p.Flip);
                        int t = i * 6;
                        tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                        tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                    }
                    var mesh = new Mesh { name = picture };
                    if (n * 4 > 65535) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.SetVertices(verts);
                    mesh.SetUVs(0, data);
                    mesh.SetTriangles(tris, 0);
                    mesh.bounds = new Bounds(
                        new Vector3((minX + maxX) * 0.5f, Ground.Height((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f) + maxH * 0.5f, (minZ + maxZ) * 0.5f),
                        new Vector3(maxX - minX + maxH * 2.5f, maxH * 1.5f + 1f, maxZ - minZ + maxH * 2.5f));
                    var go = new GameObject(picture + " " + (int)(block.Key >> 32) + "," + (int)(block.Key & 0xffffffff));
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = picture == "oak" || picture == "bush" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                }
            }
        }
    }
}
