using System.Collections.Generic;
using UnityEngine;
using static Gutrot.MeshKit;

namespace Gutrot
{
    /// <summary>The belly's rooms at walking size, and everything that moves in them. Made of the same solids as Shapes.</summary>
    public static class DiveShapes
    {
        /// <summary>The one colour that means "this is about to hurt".</summary>
        public static readonly Color Danger = new Color(1f, 0.26f, 0.16f);
        public const float VineTop = 3.5f;

        static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();

        static Mesh Once(string name, System.Action<MeshKit> build)
        {
            if (Made.TryGetValue(name, out Mesh m) && m != null) return m;
            var k = new MeshKit();
            build(k);
            return Made[name] = k.Bake(name);
        }

        /// <summary>
        /// One soft skin for floor, walls and doorways: the floor curls up into the wall, and the wall sinks away at a door.
        /// It never comes further in than DivePlan.Wall, so what you see is what stops you.
        /// </summary>
        public static Mesh Shell(Room room)
        {
            const int around = 120;
            // How far out from the wall line (negative is floor, as a share), and how high as a share of the wall.
            float[] outward = { -1f, -0.7f, -0.45f, -0.25f, -0.12f, -0.04f, 0.004f, 0.018f, 0.012f, 0.02f, 0.05f, 0.09f, 0.125f, 0.135f };
            float[] height = { 0f, 0f, 0f, 0f, 0.01f, 0.05f, 0.16f, 0.4f, 0.68f, 0.88f, 1f, 0.95f, 0.6f, -0.3f };
            Color main = Look.Of(room.Kind);
            Color floor = Tone(Color.Lerp(main, Look.Flesh, 0.4f), 0f, 0.6f), wall = Tone(Color.Lerp(main, Look.Night, 0.25f), 0f, 1.15f);
            Color lip = Tone(Color.Lerp(main, Look.Butter, 0.45f), 0.1f), deep = Tone(Color.Lerp(Look.Flesh, Look.Night, 0.4f), 0f, 0.7f);
            int rows = outward.Length;
            var points = new Vector3[around * rows];
            var colours = new Color[points.Length];
            var tris = new int[around * (rows - 1) * 6];
            float seed = room.Seed % 97;
            for (int s = 0; s < around; s++)
            {
                float degrees = s * 360f / around, a = degrees * Mathf.Deg2Rad;
                int side = Mathf.RoundToInt(degrees / 60f) % 6;
                float turn = Mathf.Repeat(degrees + 30f, 60f) - 30f, along = Mathf.Abs(Mathf.Tan(turn * Mathf.Deg2Rad)) * 0.73f;
                float line = 0.73f / Mathf.Cos(turn * Mathf.Deg2Rad);
                bool door = false;
                for (int d = 0; d < 6; d++) door |= (room.Doors & 1 << d) != 0 && Mathf.Abs(Mathf.DeltaAngle(degrees, Shapes.SideAngle(d))) < 30.1f;
                float stands = door ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.32f, along)) : 1f;
                float tall = (0.37f + Mathf.PerlinNoise(seed + Mathf.Cos(a) * 2f, seed + Mathf.Sin(a) * 2f) * 0.07f) * stands;
                float fold = (0.5f + 0.5f * Mathf.Sin(a * 18f + seed)) * 0.022f * stands;
                for (int r = 0; r < rows; r++)
                {
                    float wide = outward[r] < 0f ? line * (1f + outward[r]) : line + outward[r] + fold * (r < rows - 3 ? 1f : 0f);
                    points[r * around + s] = new Vector3(Mathf.Cos(a) * wide, r == rows - 1 ? -0.12f : height[r] * tall, Mathf.Sin(a) * wide);
                    float h = height[r];
                    Color c = r >= rows - 2 ? deep : h < 0.1f ? Color.Lerp(floor, deep, h * 9f) : Color.Lerp(wall, lip, Mathf.InverseLerp(0.6f, 1f, h));
                    colours[r * around + s] = Color.Lerp(floor, c, r < 5 ? 1f : stands);
                }
            }
            for (int r = 0, n = 0; r < rows - 1; r++)
                for (int s = 0; s < around; s++)
                {
                    int a = r * around + s, b = r * around + (s + 1) % around, c = b + around, d = a + around;
                    tris[n++] = a; tris[n++] = b; tris[n++] = c;
                    tris[n++] = a; tris[n++] = c; tris[n++] = d;
                }
            var m = new Mesh { name = "Shell", vertices = points, colors = colours, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Skin stretched over ribs, open at the top, with the meal growing in the corners. Only its inside is drawn, so
        /// the camera can sit behind it and still look in.
        /// </summary>
        public static Mesh Vault(Room room, bool heart)
        {
            const int around = 48, rows = 7;
            var points = new Vector3[around * (rows + 1)];
            var colours = new Color[points.Length];
            var tris = new int[around * rows * 6];
            Color main = Look.Of(room.Kind), skin = Color.Lerp(Look.Flesh, main, 0.25f), vein = heart ? Look.Honey : Color.Lerp(main, Look.Skin, 0.3f);
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                for (int s = 0; s < around; s++)
                {
                    float a = s * Mathf.PI * 2f / around;
                    // Zero in the middle of a side, one at a corner.
                    float corner = 0.5f - 0.5f * Mathf.Cos(a * 6f), rib = Mathf.Pow(corner, 7f);
                    float turn = Mathf.Repeat(a * Mathf.Rad2Deg + 30f, 60f) - 30f;
                    float hex = 0.8f / Mathf.Cos(turn * Mathf.Deg2Rad), round = Mathf.Lerp(hex, 0.84f, Mathf.Clamp01(t * 1.6f));
                    float wide = round * Mathf.Lerp(1f, 0.42f, t * t) - rib * 0.07f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t + 0.25f));
                    float high = 0.33f + Mathf.Sin(t * Mathf.PI * 0.5f) * 0.72f - (1f - corner) * 0.07f * Mathf.Sin(t * Mathf.PI);
                    int i = r * around + s;
                    points[i] = new Vector3(Mathf.Cos(a) * wide, high, Mathf.Sin(a) * wide);
                    float line = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 9f + t * 5f + room.Seed % 7)), 12f);
                    Color c = Color.Lerp(Color.Lerp(skin, vein, line * 0.7f), Look.Bone, rib);
                    colours[i] = Tone(c, line * (1f - rib) * 0.3f + (r == rows ? 0.3f : 0.02f), Mathf.Lerp(0.9f, 0.6f, t));
                }
            }
            for (int r = 0, n = 0; r < rows; r++)
                for (int s = 0; s < around; s++)
                {
                    int a = r * around + s, b = r * around + (s + 1) % around, c = b + around, d = a + around;
                    tris[n++] = a; tris[n++] = b; tris[n++] = c;
                    tris[n++] = a; tris[n++] = c; tris[n++] = d;
                }
            var vault = new Mesh { name = "Vault", vertices = points, colors = colours, triangles = tris };
            vault.RecalculateNormals();

            Mesh food = Shapes.Food(room.Kind, room.Seed);
            var parts = new CombineInstance[7];
            parts[0] = new CombineInstance { mesh = vault, transform = Matrix4x4.identity };
            var rng = new System.Random(room.Seed + 1);
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + i * 60f) * Mathf.Deg2Rad, size = 0.1f + (float)rng.NextDouble() * 0.05f;
                parts[i + 1] = new CombineInstance
                {
                    mesh = food,
                    transform = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.85f, 0.36f + size * 0.6f, Mathf.Sin(a) * 0.85f),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * size)
                };
            }
            var all = new Mesh { name = "Vault" };
            all.CombineMeshes(parts, true, true);
            Object.Destroy(vault);
            return all;
        }

        public static Mesh Food(FoodKind kind) => Meadow.Model(kind.ToString(), 0) ?? Shapes.Food(kind, 0);

        /// <summary>A moving part, sized so that scaling it by the part's Size fits its rule. Vines and stones are in world units.</summary>
        public static Mesh Part(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Cap: return Food(FoodKind.Puffcap);
                case PartKind.Bud: return Food(FoodKind.Thornbud);
                case PartKind.Grub: return Food(FoodKind.Glowgrub);
                case PartKind.Tooth:
                case PartKind.Fang: return Food(FoodKind.OldTooth);
                case PartKind.Drop:
                case PartKind.Bead: return Food(FoodKind.Dewbead);
                case PartKind.Maw: return Food(FoodKind.Ribcurl);
                case PartKind.Lamp: return Food(FoodKind.Glowgrub);
                case PartKind.Bell: return Food(FoodKind.Tidebell);
                case PartKind.Fizz: return Food(FoodKind.Sneezel);
                case PartKind.Moth: return Food(FoodKind.Hushmoth);
                case PartKind.Mote: return Once("DiveMote", k =>
                {
                    k.Blob(Tone(Look.Butter, 0.9f), Tone(Color.white, 1f), 0.1f, 1f, 6, 9);
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 d = Shapes.Scatter(i, 10, 2);
                        k.Move(d * 0.9f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                        k.Prism(4, 0.07f, 0f, 0.8f, Tone(Look.Butter, 0.8f), Tone(Look.Ash, 0.9f));
                    }
                });
                // A scab on the wall. Local z looks into the room.
                case PartKind.Crust: return Once("DiveCrust", k =>
                {
                    for (int i = 0; i < 11; i++)
                    {
                        Vector3 d = Shapes.Scatter(i, 11, 5);
                        k.Move(new Vector3(d.x * 0.95f, 1.1f + d.y * 0.95f, -0.35f - Mathf.Abs(d.z) * 0.15f), Quaternion.Euler(d.y * 40f, d.x * 50f, i * 47f), new Vector3(0.55f, 0.5f, 0.28f));
                        k.Blob(Tone(Color.Lerp(Look.Plum, Look.Night, 0.3f)), Tone(Color.Lerp(Look.Bone, Look.Honey, i % 3 * 0.3f), 0.08f), 0.35f, i, 5, 7);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 1.2566f + 0.3f;
                        k.Move(Vector3.zero);
                        k.Tube(t => new Vector3(Mathf.Cos(a) * t * 0.95f, 1.1f + Mathf.Sin(a) * t * 0.95f, -0.08f - t * t * 0.3f), t => 0.07f * (1f - t * 0.7f), t => Tone(Look.Mint, 1f), 5, 4);
                    }
                });
                case PartKind.Ember: return Once("DiveEmber", k =>
                {
                    k.Blob(Tone(Look.Honey, 0.8f), Tone(Look.Butter, 1f), 0.35f, 5f, 6, 9);
                    for (int i = 0; i < 7; i++)
                    {
                        k.Move(Shapes.Scatter(i, 7, 3) * 0.85f, Quaternion.Euler(i * 51f, i * 97f, 0f), Vector3.one * 0.7f);
                        k.Prism(4, 0.2f, 0f, 0.7f, Tone(Look.Plum, 0.3f), Tone(Look.Honey, 0.9f));
                    }
                });
                // Radius 1 on the floor, open towards z. Both ends curl up, so the gap is easy to find.
                case PartKind.Wave: return Once("DiveWave", k =>
                {
                    const float from = OldDropRule.HalfGap, span = 6.2832f - 2f * from;
                    k.Tube(t => { float a = from + t * span; return new Vector3(Mathf.Sin(a), 0.25f + Mathf.Pow(Mathf.Abs(t * 2f - 1f), 24f) * 0.9f, Mathf.Cos(a)); },
                        t => 0.07f + 0.02f * Mathf.Sin(t * 60f), t => Tone(Color.Lerp(Danger, Look.Water, 0.25f), 0.55f + Mathf.Pow(Mathf.Abs(t * 2f - 1f), 24f) * 0.4f), 72, 6);
                    k.Tube(t => { float a = from + t * span; return new Vector3(Mathf.Sin(a) * 0.93f, 0.12f, Mathf.Cos(a) * 0.93f); },
                        t => 0.06f, t => Tone(Look.Water, 0.3f, 0.9f), 72, 5);
                });
                // One rib from the middle to the wall, low enough to sweep you up.
                case PartKind.Arm: return Once("DiveArm", k =>
                {
                    k.Tube(t => new Vector3(Mathf.Sin(t * 7f) * 0.07f, 0.55f + Mathf.Sin(t * Mathf.PI) * 0.55f, 0.6f + t * (DivePlan.Border - 0.7f)),
                        t => Mathf.Lerp(0.36f, 0.14f, t), t => Tone(Color.Lerp(Look.Bone, Danger, 0.15f + t * 0.3f), 0.1f + t * 0.25f), 16, 7);
                    for (int i = 1; i < 7; i++)
                    {
                        k.Move(new Vector3(0f, 0.35f, 0.6f + i), Quaternion.Euler(0f, 0f, i % 2 == 0 ? 115f : -115f), Vector3.one);
                        k.Prism(4, 0.16f, 0f, 0.55f, Tone(Look.Bone, 0.1f), Tone(Danger, 0.5f));
                    }
                });
                case PartKind.Puff: return Once("DivePuff", k =>
                {
                    k.Blob(Tone(Look.Plum), Tone(Color.Lerp(Look.Plum, Look.Butter, 0.4f), 0.2f), 0.5f, 2f);
                    for (int i = 0; i < 8; i++)
                    {
                        k.Move(Shapes.Scatter(i, 8, 1) * 0.95f, 0.16f);
                        k.Blob(Tone(Look.Butter, 0.4f), Tone(Look.Butter, 0.4f), 0f, 0f, 4, 6);
                    }
                });
                case PartKind.Chip: return Once("DiveChip", k =>
                {
                    k.Move(Vector3.down * 0.7f, Quaternion.Euler(12f, 0f, 8f), new Vector3(1f, 1f, 0.7f));
                    k.Prism(5, 0.95f, 0.35f, 1.6f, Tone(Look.Bone, 0.15f), Tone(Look.Butter, 0.5f));
                });
                case PartKind.Twin: return Once("DiveTwin", k =>
                {
                    k.Blob(Tone(Look.Water, 0.15f, 0.8f), Tone(Look.Water, 0.5f), 0.1f, 0f, 9, 14);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        int side = i;
                        k.Move(Vector3.zero, Quaternion.identity, Vector3.one);
                        k.Tube(t => new Vector3(side * (0.5f + t * 1.1f), 0.6f + Mathf.Sin(t * 2.4f) * 0.8f, -t * 0.9f),
                            t => Mathf.Sin(Mathf.PI * (t * 0.9f + 0.05f)) * 0.32f, t => Tone(Look.Water, 0.3f + t * 0.3f), 8, 6);
                    }
                });
                case PartKind.Jaw: return Once("DiveJaw", k =>
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * Mathf.PI * 2f / 9f;
                        k.Tube(t => { float r = Mathf.Lerp(1f, 0.1f, t * t); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(t * 2f) * 1.1f, Mathf.Sin(a) * r); },
                            t => Mathf.Lerp(0.13f, 0.02f, t), t => Tone(Color.Lerp(Look.Bone, Look.Butter, t), t * 0.15f), 8, 5);
                    }
                });
                case PartKind.Vine: return Once("DiveVine", k =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float x = Mathf.Lerp(-1.85f, 1.85f, i / 5f), turn = i * 1.9f, drop = VineTop - 0.1f - i % 2 * 0.5f;
                        Vector3 Path(float t) => new Vector3(x + Mathf.Sin(t * 5f + turn) * 0.28f, -t * drop, Mathf.Cos(t * 4f + turn) * 0.16f);
                        k.Move(Vector3.zero);
                        k.Tube(Path, t => Mathf.Lerp(0.2f, 0.06f, t), t => Tone(Color.Lerp(Look.MossDeep, Look.Leaf, t), t * 0.25f), 9, 6);
                        for (int n = 1; n < 5; n++)
                        {
                            k.Move(Path(n * 0.21f), Quaternion.Euler(0f, n * 130f + i * 50f, 80f), Vector3.one);
                            k.Prism(4, 0.1f, 0f, 0.42f, Tone(Look.Plum, 0.2f), Tone(Look.Plum));
                        }
                    }
                });
                case PartKind.Stone: return Once("DiveStone", Stone);
                default: return Once("DivePool", k =>
                {
                    k.Move(Vector3.up * 0.03f);
                    k.Prism(24, 1f, 0.97f, 0.04f, Tone(Look.Water, 0.15f, 0.6f), Tone(Look.Water, 0.2f, 0.75f));
                    // The line your reflection is mirrored in.
                    k.Move(Vector3.up * 0.06f, Quaternion.identity, new Vector3(0.96f, 1f, 0.012f));
                    k.Prism(4, 1.35f, 1.35f, 0.03f, Tone(Color.white, 0.5f), Tone(Color.white, 0.5f), Mathf.PI / 4f);
                });
            }
        }

        const float Near = PebbletRule.ShutAt * 0.57735f, Far = DivePlan.Wall * 0.57735f;

        /// <summary>Fills one sixth of the room when shut. Cobbles set in gum. Local z runs from its face (0) to the wall (1).</summary>
        static void Stone(MeshKit k)
        {
            const float h = 2f;
            Color gum = Tone(Color.Lerp(Look.Flesh, Look.Plum, 0.55f), 0.12f, 0.7f);
            Vector3 a = new Vector3(-Near, 0f, 0.07f), b = new Vector3(Near, 0f, 0.07f), c = new Vector3(Far, 0f, 1f), d = new Vector3(-Far, 0f, 1f), up = Vector3.up * h;
            Face(a, a + up, b + up, b);
            Face(d, d + up, a + up, a);
            Face(b, b + up, c + up, c);
            Face(a + up, d + up, c + up, b + up);
            int n = 0;
            // The face you see: three rows of cobbles, every other row moved by half a stone.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                {
                    float x = ((i + 0.5f + row % 2 * 0.5f) / 5.5f - 0.5f) * 2f * Near;
                    Cobble(new Vector3(x, 0.36f + row * 0.66f, 0.11f), new Vector3(Near * 0.2f, 0.36f, 0.11f));
                }
            for (int i = 0; i < 12; i++)
            {
                float z = 0.2f + i / 4 * 0.31f, wide = Mathf.Lerp(Near, Far, z);
                Cobble(new Vector3((i % 4 - 1.5f + i / 4 % 2 * 0.3f) * 0.47f * wide, h, z), new Vector3(wide * 0.27f, 0.45f + i * 5 % 4 * 0.16f, 0.19f));
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                {
                    float z = 0.25f + i / 2 * 0.3f;
                    Cobble(new Vector3(side * Mathf.Lerp(Near, Far, z) * 0.97f, 0.5f + i % 2 * 0.95f, z), new Vector3(0.35f, 0.5f, 0.15f));
                }
            k.Move(Vector3.zero);

            void Cobble(Vector3 at, Vector3 size)
            {
                n++;
                float pale = 0.25f + n * 7 % 5 * 0.14f;
                Color low = Color.Lerp(Look.SlateDark, Look.Plum, 0.25f), high = Color.Lerp(Look.Slate, Look.Bone, pale * 0.55f);
                k.Move(at, Quaternion.Euler(0f, 0f, n * 37 % 23 - 11f), size);
                k.Blob(Tone(low, 0f, 1.1f), Tone(high, 0f, 1.15f), 0.12f, n, 5, 8);
            }
            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { k.Tri(p, q, r, gum, gum, gum); k.Tri(p, r, s, gum, gum, gum); }
        }

        /// <summary>The same mesh, lit up as a warning.</summary>
        public static Mesh Hot(PartKind kind)
        {
            string name = "Hot" + kind;
            if (Made.TryGetValue(name, out Mesh m) && m != null) return m;
            m = Object.Instantiate(Part(kind));
            m.name = name;
            Color[] c = m.colors;
            Color hot = Danger.linear;
            for (int i = 0; i < c.Length; i++) { c[i] = Color.Lerp(c[i], hot, 0.75f); c[i].a = 0.55f; }
            m.colors = c;
            return Made[name] = m;
        }

        /// <summary>Flat marks for the floor. All have radius or half width 1.</summary>
        public static Mesh Ring(bool danger) => Once(danger ? "DangerRing" : "FoodRing", k =>
        {
            Color c = danger ? Tone(Danger, 0.7f) : Tone(Look.Honey, 0.5f);
            k.Move(Vector3.zero, Quaternion.identity, new Vector3(1f, 0.25f, 1f));
            k.Tube(t => new Vector3(Mathf.Cos(t * 6.2832f), 0f, Mathf.Sin(t * 6.2832f)), t => 0.045f, t => c, 32, 4);
        });

        public static Mesh Disc() => Once("DangerDisc", k => k.Prism(24, 1f, 1f, 0.02f, Tone(Danger, 0.16f, 0.4f), Tone(Danger, 0.16f, 0.4f)));

        /// <summary>A lane from z 0 to 1, x -1 to 1.</summary>
        public static Mesh Lane() => Once("DangerLane", k => Flat(k, 1f, 1f, true));

        /// <summary>The sixth of the floor that a stone will cover.</summary>
        public static Mesh Wedge() => Once("DangerWedge", k => Flat(k, Near * 0.94f, Far * 0.97f, false));

        /// <summary>Rows of thorns that point where the danger goes, inside a thin edge. The floor shows in between.</summary>
        static void Flat(MeshKit k, float near, float far, bool outward)
        {
            Color tip = Tone(Color.Lerp(Danger, Look.Butter, 0.45f), 0.75f), root = Tone(Danger, 0.1f, 0.3f), edge = Tone(Danger, 0.5f, 0.8f);
            const int rows = 6, across = 7;
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < across; i++)
                {
                    float z0 = (r + 0.12f) / rows, z1 = (r + 0.92f) / rows;
                    if (!outward) (z0, z1) = (z1, z0);
                    float x = ((i + 0.5f) / across - 0.5f) * 1.86f + (r % 2 - 0.5f) * 0.1f, w = 0.085f;
                    float wide = Mathf.Lerp(near, far, z0), end = Mathf.Lerp(near, far, z1);
                    Up(new Vector3((x - w) * wide, 0f, z0), new Vector3((x + w) * wide, 0f, z0), new Vector3(x * end, 0f, z1), root, root, tip);
                }
            const float thin = 0.03f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new Vector3(side * near, 0f, 0f), b = new Vector3(side * far, 0f, 1f);
                Vector3 c = new Vector3(side * near * (1f - thin), 0f, 0f), d = new Vector3(side * far * (1f - thin), 0f, 1f);
                Up(a, b, c, edge, edge, edge);
                Up(c, b, d, edge, edge, edge);
            }

            // Whichever way the corners are given, the face looks up.
            void Up(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                if (Vector3.Cross(b - a, c - a).y > 0f) k.Tri(a, b, c, ca, cb, cc); else k.Tri(a, c, b, ca, cc, cb);
            }
        }

        public static Mesh Heart() => Once("DiveHeart", k =>
        {
            k.Move(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.15f, 0.9f));
            k.Blob(Tone(Look.Skin, 0.35f), Tone(Look.Honey, 0.8f), 0.55f, 4f, 9, 14);
            k.Move(Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + 0.4f;
                k.Tube(t => new Vector3(Mathf.Cos(a) * (0.35f + t * 0.3f), 0.8f + t * 1.1f, Mathf.Sin(a + t) * (0.35f + t * 0.3f)),
                    t => Mathf.Lerp(0.24f, 0.07f, t), t => Tone(Color.Lerp(Look.Skin, Look.Flesh, t), 0.25f), 7, 7);
            }
        });

        /// <summary>A vein on the floor and two lamps, by the doorway that leads on. Local z points out of the room.</summary>
        public static Mesh Lamps() => Once("DiveLamps", k =>
        {
            for (int i = -1; i <= 1; i += 2)
            {
                k.Move(new Vector3(i * 2.45f, 2.9f, DivePlan.Wall - 0.15f), 0.3f);
                k.Blob(Tone(Look.Honey, 0.9f), Tone(Look.Honey, 0.9f), 0.2f, i, 5, 8);
            }
            k.Move(Vector3.zero, Quaternion.identity, new Vector3(1f, 0.3f, 1f));
            k.Tube(t => new Vector3(Mathf.Sin(t * 9f) * 0.25f, 0f, Mathf.Lerp(3.6f, DivePlan.Border, t)), t => 0.12f * Mathf.Sin(Mathf.PI * (t * 0.8f + 0.1f)),
                t => Tone(Look.Honey, 0.7f), 14, 5);
        });
    }
}
