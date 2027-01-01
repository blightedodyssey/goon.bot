using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>One thing lying in the clearing.</summary>
    public sealed class Meal
    {
        /// <summary>It has been in you already.</summary>
        public bool Again;
        public Morsel Food;
        public Transform At;
        /// <summary>The painted meal card, a child of At. Null when its picture is missing and the mesh stands in.</summary>
        public Card Card;
        public Vector3 Position, Velocity;
        public float Spin, Strain, SpatFor, NextHop, Stunned, Appear = 1f;
        public bool IsPod, Loose, Inhaled, IsGoal;
        /// <summary>Hits it shrugs off before it goes limp.</summary>
        public int Tough;
        /// <summary>Knocked out of you, not aimed at anything.</summary>
        public bool Dropped;
        public int Seed;
        /// <summary>Set once it has turned and hunts you.</summary>
        public Hunter Hunt;
        /// <summary>Spat at, or tired from a missed jump.</summary>
        public bool Limp => Hunt != null && (Stunned > 0f || Hunt.State == Hunter.Mood.Tired);
        public float Size => Food.Size;
        public float RestHeight => Food.Size * (IsPod ? 0.95f : 0.8f);
        internal bool TrailOn;
    }

    /// <summary>The clearing: ground, grass, horizon and everything edible in it.</summary>
    public sealed class Meadow : MonoBehaviour
    {
        public const float Gravity = 17f;
        public static readonly Vector3 Start = new Vector3(0f, 0f, -40f);
        static readonly Vector3 ToothSpot = new Vector3(0f, 0f, 14f);
        static readonly int RotId = Shader.PropertyToID("_GutRot");
        static readonly Color HuntRed = new Color(0.78f, 0.10f, 0.08f), HuntBlack = new Color(0.03f, 0.015f, 0.018f);

        /// <summary>How many hunters there may be at once.</summary>
        public int Menace;
        /// <summary>While you look inside yourself nothing starts a jump.</summary>
        public bool Hold;
        /// <summary>Your light keeps the small ones off. The old one does not care.</summary>
        public bool Lit;
        /// <summary>The biggest thing you can swallow, with whatever jaw you have.</summary>
        public float Jaw;
        public int Turned { get; private set; }
        public System.Action<Meal> Bite;
        float _nextTurn = 4f;
        Vector3 _prey;
        float _quick;
        Mesh _maw;
        Transform _orbAt;
        float _orbWide = 0.5f;

        /// <summary>How fast hunters make up their minds about you.</summary>
        public float Hush = 1f;

        /// <summary>Nothing runs from you.</summary>
        public bool Calm;

        public readonly List<Meal> Meals = new List<Meal>();
        System.Random _rng;
        bool _bare;
        public Evening Evening { get; private set; }
        /// <summary>The thing that is too big, until it is not.</summary>
        public Meal Goal { get; private set; }
        /// <summary>How anything loose is carried at a place, by wind or water.</summary>
        public System.Func<Vector3, Vector3> Carry;
        Mesh _pod;

        /// <summary>Bare is the prelude: no food, a wide clearing in the middle, and no dead giant on the horizon yet.</summary>
        public void Build(int seed, Evening evening, bool bare = false)
        {
            Evening = evening;
            _bare = bare;
            _rng = new System.Random(seed);
            _pod = Model("Pod", 0) ?? Shapes.Pod();
            Solid("Ground", GroundMesh(evening.Soil), Look.Solid, false);
            KeepFoodStream(out List<Vector3> thickets, out List<float> thicketScales);
            if (bare)
            {
                MakeScenery(seed, true, thickets, thicketScales);
                return;
            }
            if (!evening.Kin)
            {
                Goal = SpawnAt(new Morsel(evening.Kind, evening.GoalSize), ToothSpot, GoalPicture(evening));
                Goal.IsGoal = true;
                Goal.Tough = evening.Tough;
                Goal.At.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            for (int i = 0; i < 9; i++)
            {
                float a = F(0f, 6.28f), d = Mathf.Sqrt(F(0.02f, 1f)) * 42f;
                Vector3 p = i == 0 ? Start + new Vector3(5f, 0f, 11f) : new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                if (Crowded(p, 3.5f) || evening.Kin && Vector3.Distance(p, ToothSpot) < 9f) continue;
                SpawnPod(p, i == 0 ? 0.7f : Mathf.Lerp(0.7f, 1.6f, Far(p)));
            }

            for (int tries = 0, made = 0; made < 210 && tries < 2500; tries++)
            {
                float a = F(0f, 6.28f), d = Mathf.Sqrt(F(0f, 1f)) * (Ground.Edge - 5f);
                var p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                float size = Mathf.Lerp(0.2f, 1.55f, Far(p)) * F(0.6f, 1.3f);
                if (made % 4 == 0) size = F(0.18f, 0.5f);
                if (evening.Kin && Vector3.Distance(p, ToothSpot) < 7f) continue;
                if (Crowded(p, size + 0.5f) || Vector3.Distance(p, Start) < 1.6f) continue;
                Spawn(new Morsel(Pick(), size), p);
                made++;
            }
            // Something to eat in front of you from the first second.
            for (int i = 0; i < 7; i++)
                Spawn(new Morsel((FoodKind)(i % 6), 0.2f + i * 0.02f), Start + new Vector3(F(-1.2f, 1.2f), 0f, 2.2f + i * 0.9f));

            MakeScenery(seed, false, thickets, thicketScales);
        }

        /// <summary>Same _rng draws as the old grass, tall grass and rib arches, so food lands exactly where it did.</summary>
        void KeepFoodStream(out List<Vector3> thickets, out List<float> thicketScales)
        {
            thickets = new List<Vector3>();
            thicketScales = new List<float>();
            for (int i = 0; i < 30000; i++)
            {
                float a = F(0f, 6.28f), d = Mathf.Sqrt(F(0f, 1f)) * (Ground.Edge + 2f);
                var at = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                float thick = Mathf.PerlinNoise(at.x * 0.12f + 70f, at.z * 0.12f + 70f);
                if (thick < F(0.12f, 0.55f)) continue;
                for (int b = 0; b < 3; b++)
                {
                    F(0.16f, 0.5f); F(0f, 6.28f); F(0.02f, 0.16f);
                    F(-0.1f, 0.1f); F(-0.1f, 0.1f); F(0.1f, 0.6f);
                }
            }
            for (int i = 0; i < 2200; i++)
            {
                float a = F(0f, 6.28f), d = Mathf.Sqrt(F(0f, 1f)) * (Ground.Edge + 6f);
                var at = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                float patch = Mathf.PerlinNoise(at.x * 0.06f + 20f, at.z * 0.06f + 50f) + Mathf.Clamp01((d - Ground.Edge + 8f) / 8f) * 0.5f;
                if (patch < 0.6f || _bare && d < 32f || Vector3.Distance(at, Start) < 7f || Vector3.Distance(at, ToothSpot) < 9f) continue;
                Mesh m = Model("GrassTall", _rng.Next(4));
                if (m == null) break;
                thickets.Add(at);
                F(-6f, 6f); F(0f, 360f); F(-6f, 6f);
                thicketScales.Add(F(0.6f, 1.15f));
            }
            for (int i = 0; i < 11; i++)
            {
                F(-0.15f, 0.15f); F(60f, 70f); F(-25f, 25f); F(-8f, 8f); F(14f, 24f);
            }
        }

        void MakeScenery(int seed, bool bare, List<Vector3> thickets, List<float> thicketScales)
        {
            var sc = new GameObject("Scenery").AddComponent<Scenery>();
            sc.transform.SetParent(transform, false);
            sc.Build(seed, bare, ToothSpot, Meals, thickets, thicketScales);
        }

        /// <summary>The orb's transform, tracked from Meadow.Tick so the showcase keeps its own tracking.</summary>
        public void SetOrb(Transform orb) { _orbAt = orb; }

        static float Far(Vector3 p) => Mathf.Clamp01(Mathf.Pow(Vector3.Distance(p, Start) / 82f, 1.15f));
        float F(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        static string PictureOf(FoodKind kind)
        {
            switch (kind)
            {
                case FoodKind.Puffcap: return "puffcap";
                case FoodKind.Pebblet: return "pebblet";
                case FoodKind.Dewbead: return "dewbead";
                case FoodKind.Ribcurl: return "ribcurl";
                case FoodKind.Thornbud: return "thornbud";
                case FoodKind.Glowgrub: return "glowgrub";
                case FoodKind.OldTooth: return "oldtooth";
                case FoodKind.Tidebell: return "tidebell";
                case FoodKind.Sneezel: return "sneezel";
                case FoodKind.Hushmoth: return "hushmoth";
                default: return "puffcap";
            }
        }

        static string GoalPicture(Evening e)
        {
            if (e.Kin) return PictureOf(e.Kind);
            switch (e.Kind)
            {
                case FoodKind.OldTooth: return "oldtooth";
                case FoodKind.Dewbead: return "olddrop";
                case FoodKind.Ribcurl: return "oldrib";
                case FoodKind.Glowgrub: return "oldlamp";
                default: return PictureOf(e.Kind);
            }
        }

        FoodKind Pick()
        {
            // About one in four is a newcomer, so you meet them early in their own evening.
            if (Evening.Guests.Length > 0 && _rng.Next(100) < 26) return Evening.Guests[_rng.Next(Evening.Guests.Length)];
            int r = _rng.Next(100);
            if (Evening.Lamp && r < 22) return FoodKind.Glowgrub;
            return r < 24 ? FoodKind.Puffcap : r < 44 ? FoodKind.Pebblet : r < 60 ? FoodKind.Dewbead
                 : r < 74 ? FoodKind.Thornbud : r < 87 ? FoodKind.Ribcurl : FoodKind.Glowgrub;
        }

        bool Crowded(Vector3 p, float gap)
        {
            foreach (Meal m in Meals)
            {
                float dx = m.Position.x - p.x, dz = m.Position.z - p.z, need = gap + m.Size;
                if (dx * dx + dz * dz < need * need) return true;
            }
            return false;
        }

        static readonly Dictionary<string, Mesh> Models = new Dictionary<string, Mesh>();
        /// <summary>A Blender model if there is one, otherwise null so the code-made shape is used.</summary>
        public static Mesh Model(string name, int variant)
        {
            string key = name + "_" + variant;
            if (Models.TryGetValue(key, out Mesh known) && known != null) return known;
            foreach (Mesh m in Resources.LoadAll<Mesh>("Models/" + name)) Models[m.name] = m;
            return Models.TryGetValue(key, out known) ? known : null;
        }

        static readonly Dictionary<int, Mesh> Cache = new Dictionary<int, Mesh>();
        static Mesh MeshFor(FoodKind kind, int seed)
        {
            int variant = kind == FoodKind.OldTooth ? 0 : (seed & 0xffff) % 3, key = (int)kind * 8 + variant;
            if (!Cache.TryGetValue(key, out Mesh m) || m == null)
                Cache[key] = m = Model(kind.ToString(), variant) ?? Shapes.Food(kind, variant);
            return m;
        }

        public Meal Spawn(Morsel food, Vector3 where) => SpawnAt(food, where, null);

        Meal SpawnAt(Morsel food, Vector3 where, string picture)
        {
            var meal = new Meal { Food = food, Seed = _rng.Next(), NextHop = F(0.5f, 3f) };
            meal.At = Solid(food.Kind.ToString(), MeshFor(food.Kind, meal.Seed), Look.Solid, true);
            where.y = Ground.Height(where) + meal.RestHeight;
            meal.Position = where;
            meal.At.position = where;
            meal.At.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, Ground.Normal(where), 0.7f)) * Quaternion.Euler(0f, FacingStart(where) + F(-65f, 65f), 0f);
            meal.At.localScale = Vector3.one * food.Size;
            meal.Card = Card.MakeMeal(meal.At, picture ?? PictureOf(food.Kind), 2f, false);
            if (meal.Card != null) meal.At.GetComponent<MeshRenderer>().enabled = false;
            Meals.Add(meal);
            meal.Card?.MealTick(0f, meal, Vector3.zero);
            return meal;
        }

        /// <summary>Most food has a face, so it is set down looking roughly at where the player comes from.</summary>
        static float FacingStart(Vector3 p) => Mathf.Atan2(Start.x - p.x, Start.z - 8f - p.z) * Mathf.Rad2Deg;

        /// <summary>A pod that was not there before. It grows out of the ground.</summary>
        public Meal PlacePod(Vector3 where, float size)
        {
            SpawnPod(where, size);
            Meal pod = Meals[Meals.Count - 1];
            pod.Appear = 0.1f;
            return pod;
        }

        void SpawnPod(Vector3 where, float size)
        {
            Meal pod = SpawnAt(new Morsel(FoodKind.Thornbud, size), where, "pod");
            pod.IsPod = true;
            pod.At.name = "Pod";
            pod.At.GetComponent<MeshFilter>().sharedMesh = _pod;
            pod.Position.y = Ground.Height(where) + pod.RestHeight;
            pod.At.position = pod.Position;
        }

        public void Remove(Meal meal)
        {
            Meals.Remove(meal);
            if (meal.At != null) Smear.Untrack(meal.At);
            meal.TrailOn = false;
            Destroy(meal.At.gameObject);
        }

        /// <summary>Opens a pod into food that fits whoever opened it.</summary>
        public void Resize(Meal m, float size)
        {
            m.Food = new Morsel(m.Food.Kind, size);
            m.Velocity = Vector3.up * 4f;
            m.Loose = true;
        }

        public void Burst(Meal pod, float eaterRadius)
        {
            Vector3 p = pod.Position;
            Remove(pod);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f + F(0f, 1f);
                Meal m = Spawn(new Morsel(Pick(), eaterRadius * F(0.55f, 0.85f)), p);
                m.Position = p + Vector3.up * 0.3f;
                m.Velocity = new Vector3(Mathf.Cos(a) * 3f, F(4f, 6.5f), Mathf.Sin(a) * 3f);
                m.Loose = true;
                m.Spin = F(-300f, 300f);
                m.Appear = 0.1f;
            }
        }

        /// <summary>Picks something near that is a little too big for you, and wakes it up.</summary>
        void Haunt(float dt, Vector3 orb, float fits)
        {
            int awake = 0;
            foreach (Meal m in Meals) if (m.Hunt != null) awake++;
            if (Menace == 0) { _nextTurn = 2.5f; return; }
            if (awake >= Menace) { _nextTurn = Mathf.Max(_nextTurn, 8f); return; }
            _nextTurn -= dt;
            if (_nextTurn > 0f) return;
            _nextTurn = F(10f, 18f);
            Meal pick = null;
            float best = float.MaxValue;
            foreach (Meal m in Meals)
            {
                float d = (m.Position - orb).magnitude;
                if (m.IsPod || m.Hunt != null || m.Loose || m.IsGoal || d < 7f + fits * 2f || d > 34f) continue;
                float score = Mathf.Abs(m.Size / fits - 1.25f) * 30f + d;
                if (score < best) { best = score; pick = m; }
            }
            if (pick == null) return;
            if (pick.Size < fits * 1.05f || pick.Size > fits * 1.45f) pick.Food = new Morsel(pick.Food.Kind, Mathf.Clamp(pick.Size, fits * 1.05f, fits * 1.45f));
            Wake(pick);
        }

        void Wake(Meal pick)
        {
            pick.Hunt = new Hunter(new Vector3(pick.Position.x, 0f, pick.Position.z), pick.Seed & 0xffff, Evening.Bold);
            pick.At.GetComponent<MeshRenderer>().sharedMaterial = Look.Turned;
            _maw ??= Shapes.Maw();
            DiveParts.Make("Maw", pick.At, _maw, Look.Inside, false);
            Turned++;
            Sfx.Bump(3f, 12f);
            Sfx.Open(2.5f);
            Fx.Puff(pick.Position, Look.Night, 14, pick.Size * 0.14f, 4f);
        }

        /// <summary>Every hunter becomes what it was before.</summary>
        public void Soothe() { foreach (Meal m in Meals) if (m.Hunt != null) Calmed(m); }

        /// <summary>It lost you, so it goes back to being food.</summary>
        static void Calmed(Meal m)
        {
            m.Hunt = null;
            m.At.GetComponent<MeshRenderer>().sharedMaterial = Look.Solid;
            Transform maw = m.At.Find("Maw");
            if (maw != null) Destroy(maw.gameObject);
        }

        /// <summary>One at a time, so stepping out of one jump never puts you in the next.</summary>
        bool Busy(Meal but)
        {
            foreach (Meal m in Meals)
                if (m != but && m.Hunt != null && (m.Hunt.State == Hunter.Mood.Crouching || m.Hunt.State == Hunter.Mood.Lunging)) return true;
            return false;
        }

        void Prowl(Meal m, float dt, Vector3 orb, float orbRadius, float orbSpeed)
        {
            Hunter h = m.Hunt;
            h.Nerve = Hush;
            Hunter.Mood was = h.State;
            h.At = new Vector3(m.Position.x, 0f, m.Position.z);
            bool bit = h.Tick(dt, m.Size, orb, _prey, orbRadius, orbSpeed, !Hold && (!Lit || m.IsGoal) && !Busy(m));
            Vector3 p = Ground.Contain(h.At, m.Size + 1f);
            float crouch = h.Warn, hop = h.State == Hunter.Mood.Stalking ? Mathf.Abs(Mathf.Sin(h.Clock * 7f)) * 0.22f : h.State == Hunter.Mood.Lunging ? 0.35f : 0f;
            p.y = Ground.Surface(p) + m.RestHeight * (1f - crouch * 0.3f) + hop * m.Size;
            m.Position = p;
            m.Strain = Mathf.Max(m.Strain, crouch * 1.4f);
            m.At.rotation = Quaternion.LookRotation(h.Facing) * Quaternion.Euler(crouch * -14f + (h.State == Hunter.Mood.Lunging ? 22f : 0f), 0f,
                h.State == Hunter.Mood.Stunned ? 70f : h.State == Hunter.Mood.Tired ? Mathf.Sin(h.Clock * 9f) * 9f : 0f);
            if (was != h.State && h.State == Hunter.Mood.Crouching) Sfx.Snarl();
            if (was != h.State && h.State == Hunter.Mood.Lunging) Sfx.Open(1.6f);
            if (bit) Bite?.Invoke(m);
            if (h.LostInterest) { Calmed(m); m.Tough = Evening.Tough; }
        }

        public void Tick(float dt, Vector3 orb, Vector3 orbVelocity, float orbRadius, float orbSpeed, float fits)
        {
            _prey = orbVelocity;
            _quick = orbSpeed;
            _orbWide = orbRadius;
            TrackOrb();
            Haunt(dt, orb, fits);
            // From the second evening on, the old ones do not lie still once you could eat them.
            if (Goal != null && Goal.Hunt == null && Evening.Tough > 0 && Menace > 0 && Goal.Size <= Jaw && (Goal.Position - orb).magnitude < 16f) Wake(Goal);
            for (int i = Meals.Count - 1; i >= 0; i--)
            {
                Meal m = Meals[i];
                m.SpatFor -= dt;
                m.Stunned -= dt;
                if (m.Hunt != null) { if (!m.Loose && !m.Inhaled) Prowl(m, dt, orb, orbRadius, orbSpeed); }
                else if (Lively(m) && !m.IsPod) Hop(m, dt, orb, orbRadius);
                if (m.Appear < 1f) m.Appear = Mathf.Min(1f, m.Appear + dt * 5f);

                if (m.Loose && !m.Inhaled)
                {
                    m.Velocity += Vector3.down * (Gravity * dt);
                    m.Position = Ground.Contain(m.Position + m.Velocity * dt, 1f);
                    float floor = Ground.Surface(m.Position) + m.RestHeight;
                    if (m.Position.y < floor)
                    {
                        m.Position.y = floor;
                        Vector3 n = Ground.Normal(m.Position);
                        float into = Vector3.Dot(m.Velocity, n);
                        if (into < 0f) m.Velocity -= n * (into * 1.4f);
                        m.Velocity *= Mathf.Exp(-5f * dt) * (into < -1f ? 0.7f : 1f);
                        m.Spin *= Mathf.Exp(-5f * dt);
                        if (m.Velocity.sqrMagnitude < 0.25f) { m.Loose = false; m.Velocity = Vector3.zero; m.Spin = 0f; }
                    }
                    if (m.Spin != 0f) m.At.Rotate(0.4f * m.Spin * dt, m.Spin * dt, 0f, Space.World);
                }

                if (Carry != null && !m.Inhaled && !m.IsPod && !m.IsGoal && m.Hunt == null)
                {
                    m.Position = Ground.Contain(m.Position + Carry(m.Position) * (dt * 0.8f), 1f);
                    if (!m.Loose) m.Position.y = Mathf.Lerp(m.Position.y, Ground.Surface(m.Position) + m.RestHeight, 1f - Mathf.Exp(-6f * dt));
                }

                float near = Mathf.Exp(-(m.Position - orb).sqrMagnitude / (orbRadius * orbRadius * 30f));
                float breathe = 1f + Mathf.Sin(Time.time * 2.1f + m.Seed % 7) * 0.015f + near * 0.02f * Mathf.Sin(Time.time * 7f + m.Seed % 5);
                Vector3 shiver = m.Strain > 0f ? new Vector3(Mathf.Sin(Time.time * 61f), 0f, Mathf.Cos(Time.time * 53f)) * (m.Strain * 0.035f * m.Size) : Vector3.zero;
                m.Strain = Mathf.Max(0f, m.Strain - dt * 5f);
                m.At.position = m.Position + shiver;
                float s = m.Size * m.Appear;
                m.At.localScale = new Vector3(s / Mathf.Sqrt(breathe), s * breathe, s / Mathf.Sqrt(breathe));
                if (m.Card != null) m.Card.MealTick(dt, m, orb);
                TrackMeal(m);
                m.Inhaled = false;
            }
        }

        void TrackOrb()
        {
            if (_orbAt == null) return;
            float rot = Mathf.Clamp01(Shader.GetGlobalFloat(RotId));
            Color a, b; float size;
            if (rot < 0.25f) { a = new Color(0.72f, 0.52f, 1f); b = new Color(0.96f, 0.84f, 1f); size = 1.05f; }
            else if (rot < 0.65f) { a = new Color(0.62f, 0.38f, 0.78f); b = new Color(0.88f, 0.55f, 0.62f); size = 0.85f; }
            else if (rot < 0.9f) { a = new Color(0.68f, 0.08f, 0.05f); b = Look.Bone; size = 1.0f; }
            else { a = new Color(0.72f, 0.05f, 0.04f); b = Look.Bone; size = 1.3f; }
            Smear.Track(_orbAt, size * _orbWide * 0.67f, a, b);
        }

        void TrackMeal(Meal m)
        {
            bool on = false;
            Color a = default, b = default;
            float size = 0f;
            if (m.Hunt != null)
            {
                Hunter.Mood mood = m.Hunt.State;
                if (mood == Hunter.Mood.Stalking || mood == Hunter.Mood.Lunging)
                {
                    on = true; a = HuntRed; b = HuntBlack;
                    size = Mathf.Clamp(m.Size * 0.85f, 0.3f, 1.4f);
                }
            }
            else if (!m.Inhaled && (m.SpatFor > 0f || m.Loose))
            {
                on = true; a = Look.Of(m.Food.Kind); b = a;
                size = Mathf.Clamp(m.Size * 0.85f, 0.16f, 1.2f);
            }
            if (on)
            {
                Smear.Track(m.At, size, a, b);
                m.TrailOn = true;
            }
            else if (m.TrailOn)
            {
                Smear.Untrack(m.At);
                m.TrailOn = false;
            }
        }

        /// <summary>It moves by itself, and something spat stuns it.</summary>
        public static bool Lively(Meal m) => m.Food.Kind == FoodKind.Glowgrub || m.Food.Kind == FoodKind.Sneezel || m.Food.Kind == FoodKind.Hushmoth;

        void Hop(Meal m, float dt, Vector3 orb, float orbRadius)
        {
            if (m.Loose || m.Inhaled || m.Stunned > 0f) return;
            m.NextHop -= dt;
            Vector3 away = m.Position - orb;
            away.y = 0f;
            bool scared = away.magnitude < orbRadius * 4.5f + m.Size && !Calm && Growth.CanSwallow(orbRadius, m.Size);
            // A moth does not notice you if you creep.
            bool moth = m.Food.Kind == FoodKind.Hushmoth, sneeze = m.Food.Kind == FoodKind.Sneezel;
            if (moth && _prey.sqrMagnitude < 0.09f * _quick * _quick) scared = false;
            if (moth && !scared) return;
            if (m.NextHop > (scared ? 0.9f : 0f)) return;
            m.NextHop = scared ? F(1.1f, 1.5f) : F(1.4f, 4f);
            float a = F(0f, 6.28f);
            Vector3 dir = scared ? away.normalized : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float scale = Mathf.Sqrt(m.Size / 0.3f);
            if (sneeze && scared) { Fx.Puff(m.Position, Look.Mint, 10, m.Size * 0.14f, 4f); Sfx.Spit(m.Size); scale *= 1.45f; }
            m.Velocity = dir * ((scared ? 3.6f : 1.6f) * scale) + Vector3.up * (3.2f * scale);
            m.Loose = true;
            m.At.rotation = Quaternion.LookRotation(dir);
        }

        Transform Solid(string name, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void OnDestroy()
        {
            if (_orbAt != null) Smear.Untrack(_orbAt);
            for (int i = 0; i < Meals.Count; i++) if (Meals[i].At != null) Smear.Untrack(Meals[i].At);
        }

        static Mesh GroundMesh(Color soil)
        {
            const int n = 150;
            const float span = 150f;
            var k = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int z = 0; z <= n; z++)
                for (int x = 0; x <= n; x++)
                {
                    float px = (x / (float)n - 0.5f) * span, pz = (z / (float)n - 0.5f) * span;
                    k.Add(new Vector3(px, Ground.Height(px, pz), pz));
                    float a = Mathf.PerlinNoise(px * 0.07f + 40f, pz * 0.07f + 40f), b = Mathf.PerlinNoise(px * 0.31f + 9f, pz * 0.31f + 9f);
                    Color col = Color.Lerp(Look.MossDeep, Look.Moss, a * 1.4f);
                    c.Add(MeshKit.Tone(Color.Lerp(col, Look.MossPale, Mathf.Clamp01(b * 1.6f - 0.75f)) * soil));
                }
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * (n + 1) + x;
                    t.Add(i); t.Add(i + n + 1); t.Add(i + 1);
                    t.Add(i + 1); t.Add(i + n + 1); t.Add(i + n + 2);
                }
            var m = new Mesh { name = "Ground" };
            m.SetVertices(k); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
