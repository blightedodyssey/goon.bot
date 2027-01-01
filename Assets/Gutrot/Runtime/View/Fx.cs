using UnityEngine;

namespace Gutrot
{
    /// <summary>Every puff, splash and spark: square blocks on Smear's screen grid, drawn with Smear's shader.</summary>
    public static class Fx
    {
        static FxHost _host;

        public static void Build(Transform parent)
        {
            var go = new GameObject("Puffs");
            go.transform.SetParent(parent, false);
            _host = go.AddComponent<FxHost>();
            _host.Init();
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
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 1.2f;
                Color c = Color.Lerp(colour, Look.Butter, Random.Range(0.25f, 0.6f));
                Color a = c.linear; a.a = 1f;
                Color b = Color.Lerp(c, Look.Butter, 0.45f).linear; b.a = 1f;
                _host.Spawn(at + d * size, d * (speed * Random.Range(0.5f, 1.2f)),
                    size * Random.Range(0.6f, 1.5f), Random.Range(0.3f, 0.65f), a, b);
            }
        }
    }
}
