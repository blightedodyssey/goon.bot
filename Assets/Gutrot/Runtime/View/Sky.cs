using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Shows the weather and lets it act on you: the tide, the breath of the ground, and your own light.</summary>
    public sealed class Sky : MonoBehaviour
    {
        /// <summary>One line, and only while it matters.</summary>
        public string Hint { get; private set; } = "";
        public bool Bright => _weather.Bright;
        /// <summary>The ground is breathing. Nothing else you could be told matters more.</summary>
        public bool Urgent => _weather.Warn > 0f;
        /// <summary>The one who raised you, while it lies there. Close to it you are safe from any wind.</summary>
        public Vector3? Giant;

        Weather _weather;
        Evening _evening;
        Orb _orb;
        Meadow _meadow;
        Transform _water;
        Mesh _sheet;
        float _dust, _told;
        bool _sheltered, _wasGusting;

        public void Build(Evening evening, Orb orb, Meadow meadow, int seed)
        {
            _evening = evening; _orb = orb; _meadow = meadow;
            _weather = new Weather(evening, seed);
            orb.AteGrub = _weather.Feed;
            if (evening.Tide || evening.Breath) meadow.Carry = Carry;
            if (!evening.Tide) return;
            _sheet = Sheet();
            _water = DiveParts.Make("Water", transform, _sheet, new Material(Resources.Load<Shader>("GutWater")), false);
        }

        static Mesh Sheet()
        {
            const int n = 110;
            const float span = 2f * (Ground.Edge + 6f);
            var p = new Vector3[(n + 1) * (n + 1)];
            var uv = new Vector2[p.Length];
            var t = new List<int>();
            for (int i = 0; i < p.Length; i++)
            {
                float x = (i % (n + 1) / (float)n - 0.5f) * span, z = (i / (n + 1) / (float)n - 0.5f) * span;
                p[i] = new Vector3(x, 0f, z);
                uv[i] = new Vector2(Ground.Height(x, z), 0f);
                if (i % (n + 1) == n || i / (n + 1) == n) continue;
                t.Add(i); t.Add(i + n + 1); t.Add(i + 1);
                t.Add(i + 1); t.Add(i + n + 1); t.Add(i + n + 2);
            }
            var m = new Mesh { name = "Water", vertices = p, uv = uv, triangles = t.ToArray() };
            m.bounds = new Bounds(Vector3.zero, new Vector3(span, 20f, span));
            return m;
        }

        Vector3 Carry(Vector3 at) =>
            _weather.Current(at, Ground.Height(at), 5f) + (_weather.Gusting ? _weather.Wind * 5f : Vector3.zero);

        /// <summary>Anything big enough, right next to you on the side the wind comes from.</summary>
        bool Sheltered()
        {
            if (Giant.HasValue && Vector2.Distance(new Vector2(Giant.Value.x, Giant.Value.z), new Vector2(_orb.Position.x, _orb.Position.z)) < Elder.Touch(_orb.Radius) + 3f) return true;
            foreach (Meal m in _meadow.Meals)
            {
                if (m.Size < _orb.Radius * 0.75f || m.Hunt != null || m.Inhaled) continue;
                Vector3 to = m.Position - _orb.Position;
                to.y = 0f;
                if (to.magnitude < _orb.Radius + m.Size + 2.2f && Vector3.Dot(to.normalized, -_weather.Wind) > 0.6f) return true;
            }
            return false;
        }

        public void Tick(float dt)
        {
            _weather.Tick(dt);
            _told = Mathf.Max(0f, _told - dt);
            Hint = "";
            Vector3 drag = Vector3.zero;
            if (_evening.Tide)
            {
                Ground.Water = _weather.Water;
                _water.position = Vector3.up * _weather.Water;
                drag += _weather.Current(_orb.Position, Ground.Height(_orb.Position), _orb.TopSpeed);
                if (drag.sqrMagnitude > 1f && _told <= 0f) _told = 40f;
                if (_told > 35f) Hint = "the water carries you  ·  high ground does not move";
            }
            if (_evening.Breath)
            {
                _sheltered = _weather.Warn > 0f && Sheltered();
                if (_weather.Gusting && !_sheltered) drag += _weather.Wind * (_orb.TopSpeed * 0.95f);
                if (_weather.Warn > 0f)
                {
                    Hint = _sheltered ? "safe behind it" : _weather.Gusting ? "the breath takes you" : "it breathes in  ·  get behind something big";
                    Dust(dt, _weather.Gusting ? 1f : _weather.Warn * 0.35f);
                }
                if (_weather.Gusting && !_wasGusting) { Sfx.Open(6f); Game.Shake(0.5f); }
                _wasGusting = _weather.Gusting;
            }
            if (_evening.Lamp)
            {
                _orb.Lamp = Mathf.Lerp(0.3f, 1.7f, _weather.Lamp);
                if (!_weather.Bright) Hint = "your light is dying  ·  eat glowgrubs";
            }
            _orb.Drag = drag;
        }

        void Dust(float dt, float strength)
        {
            for (_dust += dt * 120f * strength; _dust > 1f; _dust--)
            {
                Vector3 p = _orb.Position + new Vector3(Random.Range(-16f, 16f), 0f, Random.Range(-16f, 16f)) - _weather.Wind * 6f;
                p.y = Ground.Height(p) + Random.Range(0.1f, 4f);
                Fx.Stream(p, _weather.Wind * (22f * strength) + Vector3.up * 2f, Look.Butter, 0.1f);
            }
        }

        void OnDestroy() { if (_sheet != null) Destroy(_sheet); }
    }
}
