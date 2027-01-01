using UnityEngine;

namespace Gutrot
{
    /// <summary>One stretch of the long dark. Each has one rule of its own, one old thing too big to eat, and less light than the last.</summary>
    public sealed class Evening
    {
        public string Name, Line, Goal;
        public FoodKind Kind;
        public float Rot, GoalSize = 2f, Steep = 1f;
        public Vector2 Shift;
        /// <summary>Hunters at once, how eager they are (0 to 1), and how many hits the old one takes before it goes limp.</summary>
        public int Hunters, Tough;
        public float Bold;
        public bool Tide, Breath, Lamp;
        /// <summary>Creatures that only live here and later.</summary>
        public FoodKind[] Guests = new FoodKind[0];
        /// <summary>The last one. What waits in the middle is not food.</summary>
        public bool Kin;
        public Color Haze, High, Soil;

        public static readonly Evening[] All =
        {
            new Evening { Name = "Dusk", Line = "small again", Goal = "the Old Tooth", Kind = FoodKind.OldTooth, Hunters = 1,
                Haze = Rgb(0xE08A8C), High = Rgb(0x4C4A8C), Soil = Color.white },
            new Evening { Name = "High Water", Line = "everything you ate became ground, and it is raining somewhere", Goal = "the Old Drop", Kind = FoodKind.Dewbead,
                Rot = 0.28f, Hunters = 2, Tough = 1, Bold = 0.2f, Tide = true, Guests = new[] { FoodKind.Tidebell }, Steep = 1.25f, Shift = new Vector2(31f, 12f),
                Haze = Rgb(0x7FA9B8), High = Rgb(0x2F4A7C), Soil = new Color(0.8f, 1.05f, 1.15f) },
            new Evening { Name = "The Breath", Line = "the ground is asleep, and it breathes", Goal = "the Old Rib", Kind = FoodKind.Ribcurl,
                Rot = 0.52f, Hunters = 2, Tough = 2, Bold = 0.45f, Breath = true, Guests = new[] { FoodKind.Sneezel, FoodKind.Sneezel, FoodKind.Tidebell }, Steep = 1.1f, Shift = new Vector2(-17f, 48f),
                Haze = Rgb(0xC08A5A), High = Rgb(0x5A3050), Soil = new Color(1.3f, 0.95f, 0.75f) },
            new Evening { Name = "Lamplight", Line = "they do not like the light", Goal = "the Old Lamp", Kind = FoodKind.Glowgrub,
                Rot = 0.8f, Hunters = 3, Tough = 2, Bold = 0.7f, Lamp = true, Guests = new[] { FoodKind.Hushmoth, FoodKind.Hushmoth, FoodKind.Sneezel }, Steep = 1.2f, Shift = new Vector2(64f, -29f),
                Haze = Rgb(0x6A4E8C), High = Rgb(0x1E1A44), Soil = new Color(0.85f, 0.8f, 1.2f) },
            new Evening { Name = "The Dark", Line = "it is still out there, where you left it", Goal = "the one who raised you", Kin = true, GoalSize = 2.05f,
                Rot = 1f, Hunters = 3, Tough = 3, Bold = 1f, Lamp = true, Breath = true, Guests = new[] { FoodKind.Hushmoth, FoodKind.Sneezel, FoodKind.Tidebell }, Steep = 1.3f, Shift = new Vector2(-52f, -71f),
                Haze = Rgb(0x35506A), High = Rgb(0x0C1420), Soil = new Color(0.75f, 0.85f, 1f) },
        };

        static Color Rgb(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
    }

    /// <summary>What the evening does to you: water that comes and goes, a ground that breathes, a light that runs down.</summary>
    public sealed class Weather
    {
        public const float TideTime = 64f, Low = -2.4f, High = 0.55f, LampTime = 45f, Dim = 0.35f;
        public const float Quiet = 17f, Rising = 2.6f, Blowing = 4.5f;

        readonly Evening _evening;
        readonly System.Random _rng;
        float _clock, _gust;

        public float Water { get; private set; } = -99f;
        public float Lamp { get; private set; } = 1f;
        /// <summary>0 to 1 while the breath is being drawn. Nothing moves yet.</summary>
        public float Warn { get; private set; }
        public bool Gusting { get; private set; }
        public Vector3 Wind { get; private set; } = Vector3.forward;
        /// <summary>Hunters stay back while your light is strong.</summary>
        public bool Bright => _evening.Lamp && Lamp > Dim;

        public Weather(Evening evening, int seed) { _evening = evening; _rng = new System.Random(seed); Turn(); }

        public void Tick(float dt)
        {
            _clock += dt;
            if (_evening.Tide)
            {
                float t = 0.5f - 0.5f * Mathf.Cos(_clock / TideTime * Mathf.PI * 2f);
                Water = Mathf.Lerp(Low, High, t * t * (3f - 2f * t));
            }
            if (_evening.Lamp) Lamp = Mathf.Max(0f, Lamp - dt / LampTime);
            if (!_evening.Breath) return;
            _gust += dt;
            Warn = Mathf.Clamp01((_gust - Quiet) / Rising);
            Gusting = _gust > Quiet + Rising;
            if (_gust > Quiet + Rising + Blowing) { _gust = 0f; Warn = 0f; Gusting = false; Turn(); }
        }

        void Turn() => Wind = Quaternion.Euler(0f, (float)_rng.NextDouble() * 360f, 0f) * Vector3.forward;

        public void Feed(float size) => Lamp = Mathf.Min(1f, Lamp + 0.16f);

        /// <summary>How the current pulls at a place where the ground is this high. It circles the meadow.</summary>
        public Vector3 Current(Vector3 at, float ground, float speed)
        {
            float deep = Mathf.Clamp01((Water - ground - 0.15f) / 0.9f);
            var round = new Vector3(-at.z, 0f, at.x);
            return deep <= 0f || round.sqrMagnitude < 1f ? Vector3.zero : round.normalized * (deep * 0.5f * speed);
        }
    }
}
