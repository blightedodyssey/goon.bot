using UnityEngine;

namespace Gutrot
{
    /// <summary>Every puff, splash and spark: square blocks on Smear's screen grid, drawn with Smear's shader.</summary>
    public static class Fx
    {
        static FxHost _host;
        static bool _dungeon;
        static readonly int DungeonId = Shader.PropertyToID("_GutDungeon");

        public static void Build(Transform parent)
        {
            var go = new GameObject("Puffs");
            go.transform.SetParent(parent, false);
            _host = go.AddComponent<FxHost>();
            _host.Init();
        }

        public static void EnterDungeon()
        {
            _dungeon = true;
            Shader.SetGlobalFloat(DungeonId, 1f);
        }

        /// <summary>One block going one way, for wind.</summary>
        public static void Stream(Vector3 at, Vector3 velocity, Color colour, float size)
        {
            if (_host == null) return;
            Color a = colour.linear; a.a = 1f;
            Color b = Color.Lerp(colour, Look.Butter, 0.35f).linear; b.a = 1f;
            _host.Spawn(at, velocity, size, 0.6f, a, b);
        }

        public static void Puff(Vector3 at, Color colour, int count, float size, float speed)
        {
            if (_host == null) return;
            float small = _dungeon ? 0.25f : 1f;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 1.2f;
                Color c = _dungeon ? colour : Color.Lerp(colour, Look.Butter, Random.Range(0.25f, 0.6f));
                Color a = c.linear; a.a = 1f;
                Color target = _dungeon ? colour : Color.Lerp(c, Look.Butter, 0.45f);
                Color b = target.linear; b.a = 1f;
                float sz = size * small;
                float life = _dungeon ? 0.15f : Random.Range(0.3f, 0.65f);
                _host.Spawn(at + d * sz, d * (speed * Random.Range(0.5f, 1.2f)),
                    sz * Random.Range(0.6f, 1.5f), life, a, b);
            }
        }

        /// <summary>A gnawed room: red blocks scattered over it, sucked to one point and gone.</summary>
        public static void Tear(Vector3 from, Vector3 to, Color colour, int count, float size, float spread, float time)
        {
            if (_host == null) return;
            Color hot = new Color(1f, 0.42f, 0.12f);
            Color ash = new Color(0.32f, 0.035f, 0.02f);
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                Color c = Color.Lerp(colour, hot, Random.Range(0f, 0.3f));
                Color a = c.linear; a.a = 1f;
                Color b = Color.Lerp(c, ash, 0.55f).linear; b.a = 1f;
                _host.SpawnSuck(from + d * spread, to, size * Random.Range(0.65f, 1.45f),
                    time * Random.Range(0.78f, 1.15f), a, b);
            }
        }

        /// <summary>Grey blocks of a wilted petal tearing away and falling.</summary>
        public static void Fall(Vector3 at, Color colour, int count, float size, float speed, float spread)
        {
            if (_host == null) return;
            Color pale = new Color(0.74f, 0.74f, 0.72f);
            Color deep = new Color(0.30f, 0.30f, 0.32f);
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                Vector3 p = at + Random.insideUnitSphere * spread;
                Color c = Color.Lerp(colour, pale, Random.Range(0f, 0.35f));
                Color a = c.linear; a.a = 1f;
                Color b = Color.Lerp(c, deep, 0.5f).linear; b.a = 1f;
                Vector3 v = d * (speed * Random.Range(0.35f, 1.1f)) + Vector3.up * Random.Range(0f, 0.6f);
                _host.Spawn(p, v, size * Random.Range(0.6f, 1.5f), Random.Range(0.35f, 0.7f), a, b);
            }
        }
    }
}
