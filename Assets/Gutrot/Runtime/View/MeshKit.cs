using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>Builds meshes out of simple solids with the colour stored in the vertices.</summary>
    public sealed class MeshKit
    {
        public Matrix4x4 At = Matrix4x4.identity;
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Color> _colours = new List<Color>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _tris = new List<int>();

        public MeshKit Move(Vector3 p, Quaternion r, Vector3 s) { At = Matrix4x4.TRS(p, r, s); return this; }
        public MeshKit Move(Vector3 p, float s = 1f) => Move(p, Quaternion.identity, Vector3.one * s);

        public static Color Tone(Color c, float glow = 0f, float bright = 1f)
        {
            Color l = c.linear * bright;
            l.a = glow;
            return l;
        }

        int Add(Vector3 p, Color c, float uvY = 0f)
        {
            _points.Add(At.MultiplyPoint3x4(p));
            _colours.Add(c);
            _uvs.Add(new Vector2(0f, uvY));
            return _points.Count - 1;
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, float ua = 0f, float ub = 0f, float uc = 0f)
        {
            int i = Add(a, ca, ua); Add(b, cb, ub); Add(c, cc, uc);
            _tris.Add(i); _tris.Add(i + 1); _tris.Add(i + 2);
        }

        /// <summary>Spins (radius, height) points, listed from bottom to top, around the up axis.</summary>
        public void Lathe(int sides, Func<int, Color> colour, params Vector2[] profile)
        {
            int start = _points.Count;
            for (int i = 0; i < profile.Length; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x), colour(i));
                }
            for (int i = 0; i < profile.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + i * sides + s, b = start + i * sides + (s + 1) % sides;
                    Quad(a, b, b + sides, a + sides);
                }
        }

        void Quad(int a, int b, int c, int d)
        {
            _tris.Add(a); _tris.Add(c); _tris.Add(b);
            _tris.Add(a); _tris.Add(d); _tris.Add(c);
        }

        /// <summary>A lumpy ball of radius 1.</summary>
        public void Blob(Color low, Color high, float lumps, float seed, int rows = 7, int sides = 10)
        {
            int start = _points.Count;
            for (int r = 0; r <= rows; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = Mathf.PI * r / rows, b = s * Mathf.PI * 2f / sides;
                    var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), -Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    float n = Mathf.PerlinNoise(d.x * 1.3f + seed, d.y * 1.3f + d.z * 1.1f + seed * 1.7f) - 0.5f;
                    Add(d * (1f + n * lumps), Color.Lerp(low, high, d.y * 0.5f + 0.5f));
                }
            for (int r = 0; r < rows; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + r * sides + s, b = start + r * sides + (s + 1) % sides;
                    Quad(a, b, b + sides, a + sides);
                }
        }

        /// <summary>A tapering tube along a curve.</summary>
        public void Tube(Func<float, Vector3> path, Func<float, float> radius, Func<float, Color> colour, int rows = 8, int sides = 6)
        {
            int start = _points.Count;
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                Vector3 ahead = path(Mathf.Min(1f, t + 0.02f)) - path(Mathf.Max(0f, t - 0.02f));
                Quaternion q = Quaternion.FromToRotation(Vector3.up, ahead);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Add(path(t) + q * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius(t), colour(t));
                }
            }
            for (int r = 0; r < rows; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + r * sides + s, b = start + r * sides + (s + 1) % sides;
                    Quad(a, b, b + sides, a + sides);
                }
        }

        /// <summary>A straight-sided column with flat faces.</summary>
        public void Prism(int sides, float bottom, float top, float height, Color side, Color cap, float turn = 0f)
        {
            for (int s = 0; s < sides; s++)
            {
                float a = turn + s * Mathf.PI * 2f / sides, b = turn + (s + 1) * Mathf.PI * 2f / sides;
                Vector3 a0 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), b0 = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 up = Vector3.up * height;
                Tri(a0 * bottom, b0 * top + up, b0 * bottom, side, side, side);
                Tri(a0 * bottom, a0 * top + up, b0 * top + up, side, side, side);
                if (top > 0.001f) Tri(up, b0 * top + up, a0 * top + up, cap, cap, cap);
            }
        }

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            if (_points.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_points);
            m.SetColors(_colours);
            m.SetUVs(0, _uvs);
            m.SetTriangles(_tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
