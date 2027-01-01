using UnityEngine;
using static Gutrot.MeshKit;

namespace Gutrot
{
    /// <summary>What each food looks like outside, and the room it turns into inside. Food meshes have radius about 1.</summary>
    public static class Shapes
    {
        const int Variants = 4;
        static readonly Mesh[,] Foods = new Mesh[System.Enum.GetValues(typeof(FoodKind)).Length, Variants];

        public static Mesh Food(FoodKind kind, int seed)
        {
            int v = (seed & 0x7fffffff) % Variants;
            ref Mesh m = ref Foods[(int)kind, v];
            if (m == null) m = BuildFood(kind, v);
            return m;
        }

        static Mesh BuildFood(FoodKind kind, int v)
        {
            var k = new MeshKit();
            float j = v * 0.37f;
            Color main = Look.Of(kind);
            switch (kind)
            {
                case FoodKind.Puffcap:
                    k.Lathe(8, i => Tone(Look.Butter, 0f, 0.9f), new Vector2(0.34f, -1f), new Vector2(0.24f, -0.5f), new Vector2(0.26f, 0.15f));
                    k.Lathe(12, i => i < 2 ? Tone(Look.Butter, 0.15f) : Tone(main, 0f, 1f + i * 0.12f),
                        new Vector2(0.2f, 0.12f), new Vector2(0.8f, -0.06f), new Vector2(0.98f, 0.08f),
                        new Vector2(0.86f, 0.5f + j * 0.2f), new Vector2(0.45f, 0.86f), new Vector2(0f, 0.95f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 1.257f + v;
                        k.Move(new Vector3(Mathf.Cos(a) * 0.6f, 0.68f, Mathf.Sin(a) * 0.6f), 0.13f);
                        k.Blob(Tone(Look.Butter), Tone(Look.Butter, 0.2f), 0f, 0f, 4, 6);
                    }
                    break;
                case FoodKind.Pebblet:
                    k.Move(Vector3.zero, Quaternion.Euler(0f, v * 70f, 0f), new Vector3(1f, 0.8f, 0.9f));
                    k.Blob(Tone(Look.SlateDark), Tone(main, 0f, 1.15f), 0.75f, 3f + v * 5.1f, 6, 8);
                    break;
                case FoodKind.Dewbead:
                    k.Lathe(12, i => Tone(main, 0.1f + i * 0.07f), new Vector2(0f, -0.8f), new Vector2(0.62f, -0.68f), new Vector2(0.86f, -0.2f),
                        new Vector2(0.72f, 0.25f), new Vector2(0.3f, 0.62f), new Vector2(0.06f, 1f));
                    break;
                case FoodKind.Ribcurl:
                    for (int i = 0; i < 3; i++)
                    {
                        float z = (i - 1) * 0.5f, big = i == 1 ? 1f : 0.75f;
                        k.Tube(t => new Vector3(Mathf.Cos(t * 3.9f - 0.3f) * big, Mathf.Sin(t * 3.9f - 0.3f) * big - 0.25f, z),
                            t => Mathf.Lerp(0.17f, 0.05f, t), t => Tone(Color.Lerp(main, Look.Butter, t)));
                    }
                    k.Tube(t => new Vector3(0.93f, -0.3f, Mathf.Lerp(-0.75f, 0.75f, t)), t => 0.15f, t => Tone(main, 0f, 0.85f), 4);
                    break;
                case FoodKind.Thornbud:
                    k.Blob(Tone(Look.MossDeep), Tone(main), 0.25f, v * 2f, 7, 9);
                    for (int i = 0; i < 9; i++)
                    {
                        Vector3 d = Scatter(i, 9, v);
                        k.Move(d * 0.8f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                        k.Prism(5, 0.13f, 0f, 0.5f, Tone(Look.Plum, 0.1f), Tone(Look.Plum));
                    }
                    break;
                case FoodKind.Glowgrub:
                    for (int i = 0; i < 4; i++)
                    {
                        k.Move(new Vector3(0f, -0.1f - i * 0.05f, 0.55f - i * 0.42f), Quaternion.identity, Vector3.one * (0.55f - i * 0.07f));
                        k.Blob(Tone(Look.Butter, 0.1f), Tone(i % 2 == 0 ? main : Look.Butter, 0.55f), 0f, 0f, 6, 9);
                    }
                    for (int i = -1; i <= 1; i += 2)
                    {
                        int side = i;
                        k.Move(Vector3.zero);
                        k.Tube(t => new Vector3(side * (0.15f + t * 0.3f), 0.3f + t * 0.5f, 0.75f + t * 0.2f), t => 0.05f, t => Tone(Look.Plum), 3, 4);
                        k.Move(new Vector3(side * 0.45f, 0.82f, 0.95f), 0.12f);
                        k.Blob(Tone(main, 1f), Tone(main, 1f), 0f, 0f, 4, 6);
                    }
                    break;
                case FoodKind.Tidebell:
                case FoodKind.Sneezel:
                case FoodKind.Hushmoth:
                    k.Blob(Tone(main, 0f, 0.8f), Tone(main, 0.2f), 0.15f, j * 9f, 8, 12);
                    break;
                default:
                    k.Lathe(14, i => Tone(Color.Lerp(Look.Bone, Look.Butter, i / 7f), i == 6 ? 0.25f : 0f, 1f - (i == 0 ? 0.3f : 0f)),
                        new Vector2(0.62f, -1.1f), new Vector2(0.74f, -0.6f), new Vector2(0.7f, -0.1f), new Vector2(0.55f, 0.4f),
                        new Vector2(0.4f, 0.75f), new Vector2(0.2f, 1.02f), new Vector2(0f, 1.12f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f;
                        k.Tube(t => new Vector3(Mathf.Cos(a) * (0.35f + t * 0.45f), -0.75f - t * 0.6f, Mathf.Sin(a) * (0.35f + t * 0.45f)),
                            t => Mathf.Lerp(0.36f, 0.08f, t), t => Tone(Look.Bone, 0f, 0.75f), 5, 7);
                    }
                    break;
            }
            return k.Bake(kind.ToString());
        }

        public static Vector3 Scatter(int i, int n, int seed)
        {
            float y = 1f - (i + 0.5f) * 2f / n, a = i * 2.39996f + seed, r = Mathf.Sqrt(1f - y * y);
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        /// <summary>A sealed pod: skin stretched over food. Only something spat at it opens it.</summary>
        public static Mesh Pod()
        {
            var k = new MeshKit();
            k.Lathe(12, i => Tone(Color.Lerp(Look.Plum, Look.Skin, i / 7f), i >= 3 && i <= 5 ? 0.18f : 0f),
                new Vector2(0.5f, -1f), new Vector2(0.35f, -0.85f), new Vector2(0.8f, -0.5f), new Vector2(1f, 0f), new Vector2(0.9f, 0.45f),
                new Vector2(0.55f, 0.85f), new Vector2(0.2f, 1f), new Vector2(0f, 1.25f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f;
                k.Tube(t => { float h = Mathf.Lerp(-0.8f, 0.95f, t), r = Mathf.Sqrt(Mathf.Max(0f, 1f - h * h)) + 0.03f; return new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r); },
                    t => 0.05f, t => Tone(Look.Plum, 0f, 0.7f), 8, 4);
            }
            return k.Bake("Pod");
        }

        /// <summary>A giant rib on the horizon.</summary>
        public static Mesh Rib()
        {
            var k = new MeshKit();
            k.Tube(t => new Vector3(0f, Mathf.Sin(t * 2.2f) * 1f, 1f - Mathf.Cos(t * 2.2f)), t => Mathf.Lerp(0.09f, 0.015f, t), t => Tone(Look.Bone, 0f, 0.9f), 14, 8);
            return k.Bake("Rib");
        }

        /// <summary>Eyes and teeth for something that has turned. Local z points at you.</summary>
        public static Mesh Maw()
        {
            var k = new MeshKit();
            for (int i = -1; i <= 1; i += 2)
            {
                k.Move(new Vector3(i * 0.38f, 0.5f, 0.82f), Quaternion.Euler(0f, 0f, i * 24f), new Vector3(0.2f, 0.1f, 0.12f));
                k.Blob(Tone(new Color(1f, 0.5f, 0.2f), 1.4f), Tone(new Color(1f, 0.75f, 0.35f), 1.8f), 0f, 0f, 5, 8);
            }
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f;
                var root = new Vector3(Mathf.Cos(a) * 0.5f, -0.1f + Mathf.Sin(a) * 0.34f, 0.82f);
                k.Move(root, Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Cos(a) * 0.6f, -Mathf.Sin(a) * 0.6f, 0.55f)), new Vector3(0.1f, 0.36f, 0.1f));
                k.Prism(4, 1f, 0f, 1f, Tone(Look.Bone, 0.1f), Tone(Look.Bone));
            }
            return k.Bake("Maw");
        }

        /// <summary>One belly room: floor, walls with doorways, and whatever the meal turned into. Corner radius is 1.</summary>
        public static Mesh Room(Room room)
        {
            var k = new MeshKit();
            var rng = new System.Random(room.Seed);
            float R() => (float)rng.NextDouble();
            Color main = Look.Of(room.Kind);
            Color floor = Tone(Color.Lerp(main, Look.Flesh, 0.35f), 0f, 0.75f), under = Tone(Look.Flesh, 0f, 0.45f);
            Color wall = Tone(Color.Lerp(main, Look.Night, 0.25f)), cap = Tone(Color.Lerp(main, Look.Butter, 0.45f), 0.06f);

            k.Move(Vector3.down * 0.3f);
            k.Prism(6, 0.55f, 0.97f, 0.3f, under, floor, Mathf.PI / 6f);

            for (int s = 0; s < 6; s++)
            {
                // Side s faces the neighbour Hex.Around[s]; sides sit 60 degrees apart starting at +x.
                Quaternion turn = Quaternion.Euler(0f, -SideAngle(s), 0f);
                bool door = (room.Doors & 1 << s) != 0;
                for (int half = -1; half <= 1; half += 2)
                {
                    float w = door ? 0.13f : 0.25f, at = door ? 0.37f : 0.24f;
                    k.At = Matrix4x4.TRS(turn * new Vector3(0.8f, 0f, half * at), turn, new Vector3(0.07f, 1f, w));
                    k.Prism(4, 1.35f, 1.2f, 0.34f + R() * 0.1f, wall, cap, Mathf.PI / 4f);
                }
                if (!door) continue;
                k.At = Matrix4x4.TRS(turn * new Vector3(0.84f, -0.12f, 0f), turn, new Vector3(0.16f, 1f, 0.2f));
                k.Prism(4, 1.3f, 1.3f, 0.14f, under, cap, Mathf.PI / 4f);
            }

            int level = Mathf.Min(room.Level, 5);
            int n = 2 + level;
            switch (room.Kind)
            {
                case FoodKind.Puffcap:
                    for (int i = 0; i < n; i++)
                    {
                        float h = 0.4f + R() * 0.55f + level * 0.08f;
                        k.Move(Spot(i, n, R()), 1f);
                        k.Lathe(6, q => Tone(Look.Butter), new Vector2(0.07f, 0f), new Vector2(0.05f, h));
                        k.Lathe(8, q => q == 0 ? Tone(Look.Butter, 0.5f) : Tone(main, 0.1f, 1.3f), new Vector2(0.05f, h - 0.02f),
                            new Vector2(0.27f, h), new Vector2(0.2f, h + 0.14f), new Vector2(0f, h + 0.2f));
                    }
                    break;
                case FoodKind.Pebblet:
                    for (int i = 0; i < n; i++)
                    {
                        k.Move(Spot(i, n, R()), Quaternion.Euler(R() * 8f, R() * 90f, R() * 8f), Vector3.one);
                        k.Prism(5, 0.17f, 0.13f, 0.35f + R() * 0.7f + level * 0.06f, Tone(Look.SlateDark, 0f, 1.2f), Tone(main, 0f, 1.5f));
                    }
                    break;
                case FoodKind.Dewbead:
                    k.Move(Vector3.up * 0.03f);
                    k.Prism(10, 0.62f, 0.58f, 0.03f, Tone(main, 0.3f), Tone(main, 0.45f));
                    for (int i = 0; i < level + 1; i++)
                    {
                        k.Move(Spot(i, level + 1, R()) * 0.7f + Vector3.up * (0.25f + R() * 0.45f), 0.08f + R() * 0.06f);
                        k.Blob(Tone(main, 0.4f), Tone(Color.white, 0.3f), 0f, 0f, 5, 7);
                    }
                    break;
                case FoodKind.Ribcurl:
                    for (int i = 0; i < n - 1; i++)
                    {
                        float z = Mathf.Lerp(-0.5f, 0.5f, n == 2 ? 0.5f : i / (n - 2f)), tall = 0.75f + R() * 0.25f;
                        k.Move(Vector3.zero, Quaternion.Euler(0f, room.Seed % 6 * 60f, 0f), Vector3.one);
                        k.Tube(t => new Vector3(Mathf.Cos(t * Mathf.PI) * 0.5f, Mathf.Sin(t * Mathf.PI) * tall, z), t => 0.06f, t => Tone(main, 0.04f), 9, 5);
                    }
                    break;
                case FoodKind.Thornbud:
                    for (int i = 0; i < n + 1; i++)
                    {
                        Vector3 p = Spot(i, n + 1, R());
                        float h = 0.45f + R() * 0.5f, lean = R() * 0.4f - 0.2f;
                        k.Move(p);
                        k.Tube(t => new Vector3(Mathf.Sin(t * 5f) * 0.09f + lean * t, t * h, Mathf.Cos(t * 4f) * 0.07f), t => Mathf.Lerp(0.08f, 0.015f, t),
                            t => Tone(Color.Lerp(Look.MossDeep, main, t), t * 0.2f), 7, 5);
                    }
                    break;
                case FoodKind.Glowgrub:
                    for (int i = 0; i < n; i++)
                    {
                        float h = 0.3f + R() * 0.6f;
                        k.Move(Spot(i, n, R()));
                        k.Lathe(5, q => Tone(Look.Plum), new Vector2(0.03f, 0f), new Vector2(0.02f, h));
                        k.Move(Spot(i, n, 0.5f) + Vector3.up * h, 0.11f + level * 0.01f);
                        k.Blob(Tone(main, 1f), Tone(main, 1f), 0f, 0f, 5, 7);
                    }
                    break;
                case FoodKind.Tidebell:
                    for (int i = 0; i < n - 1; i++)
                    {
                        float h = 0.45f + R() * 0.45f;
                        Vector3 p = Spot(i, n - 1, R());
                        k.Move(p);
                        k.Tube(t => new Vector3(Mathf.Sin(t * 2.6f) * 0.16f, t * h, 0f), t => 0.025f, t => Tone(Look.Plum), 6, 4);
                        k.Move(p + new Vector3(Mathf.Sin(2.6f) * 0.16f, h - 0.16f, 0f));
                        k.Lathe(8, q => Tone(main, 0.1f + q * 0.12f), new Vector2(0.17f, 0f), new Vector2(0.12f, 0.06f), new Vector2(0.09f, 0.16f), new Vector2(0f, 0.2f));
                    }
                    break;
                case FoodKind.Sneezel:
                    for (int i = 0; i < n; i++)
                    {
                        float fat = 0.13f + R() * 0.09f + level * 0.008f;
                        k.Move(Spot(i, n, R()) + Vector3.up * fat * 0.8f, fat);
                        k.Blob(Tone(main, 0f, 0.7f), Tone(main, 0.25f), 0.2f, i * 3f, 6, 8);
                        k.Move((Vector3)k.At.GetColumn(3), Quaternion.Euler(R() * 30f, 0f, R() * 30f), Vector3.one);
                        k.Lathe(6, q => Tone(Look.Honey, 0.5f), new Vector2(0.05f, fat * 0.8f), new Vector2(0.03f, fat * 1.3f), new Vector2(0.06f, fat * 1.5f), new Vector2(0f, fat * 1.45f));
                    }
                    break;
                case FoodKind.Hushmoth:
                    for (int i = 0; i < n; i++)
                    {
                        float h = 0.4f + R() * 0.5f;
                        Vector3 p = Spot(i, n, R());
                        k.Move(p);
                        k.Tube(t => new Vector3(0f, t * h, 0f), t => 0.02f, t => Tone(Look.Plum), 3, 4);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            k.Move(p + Vector3.up * h, Quaternion.Euler(20f, 0f, side * 35f), new Vector3(0.17f, 0.02f, 0.13f));
                            k.Blob(Tone(main), Tone(Look.Butter, 0.4f), 0.1f, i, 4, 8);
                        }
                    }
                    break;
                default:
                    k.Move(Vector3.zero);
                    k.Lathe(8, q => Tone(Look.Bone, q == 4 ? 1f : 0.1f), new Vector2(0.48f, 0f), new Vector2(0.38f, 0.8f), new Vector2(0.46f, 0.9f),
                        new Vector2(0.3f, 1.5f), new Vector2(0.34f, 1.6f), new Vector2(0f, 2.3f));
                    break;
            }
            return k.Bake("Room");

            static Vector3 Spot(int i, int n, float r)
            {
                float a = i * 2.39996f + 0.6f, d = 0.5f * Mathf.Sqrt((i + 0.35f + r * 0.3f) / n);
                return new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
            }
        }

        public static float SideAngle(int side)
        {
            Vector3 d = Hex.Around[side].Centre;
            return Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
        }
    }
}
