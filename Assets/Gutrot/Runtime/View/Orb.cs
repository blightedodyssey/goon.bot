using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>The player: glides, turns inside out, swallows and spits.</summary>
    public sealed class Orb : MonoBehaviour
    {
        sealed class Falling { public Transform At; public Meal Meal; public Vector3 From; public Room Room; public float Clock, Size; public FoodKind Kind; public bool Landed; }

        const float FallTime = 0.42f;
        static readonly int HungerId = Shader.PropertyToID("_GutHunger"), EmptyId = Shader.PropertyToID("_GutEmpty"),
                            ReliefId = Shader.PropertyToID("_GutRelief"), MouthId = Shader.PropertyToID("_GutMouth");

        public BellyView Belly => _belly;
        public BellyMap Map { get; private set; }
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Face { get; private set; } = Vector3.forward;
        public float Radius { get; private set; } = Growth.StartRadius;
        public float Openness => _skin.Openness;
        public bool Inhaling => _mouth.Inhaling;
        public int PetalCount => _skin.PetalCount;
        public int Swallowed { get; private set; }
        public int Spat { get; private set; }
        public int PodsOpened { get; private set; }
        public PowerSet Powers { get; } = new PowerSet();
        Beads _beads;
        /// <summary>The thing that was too big is inside you now.</summary>
        public bool AteTooth { get; private set; }
        /// <summary>Where the old one landed in you.</summary>
        public Room GoalRoom { get; private set; }
        public System.Action<float> AteGrub;
        /// <summary>How strong your light is, 0 to 1 and a little more.</summary>
        public float Lamp = 1f;
        /// <summary>How full the belly is, 1 down to 0. The town inside dims with it.</summary>
        public float Fullness = 1f;
        public bool Gnawing;
        /// <summary>What this frame's swallow was worth. Again is set when every bite was one you had spat.</summary>
        public float Bit { get; private set; }
        public bool BitAgain { get; private set; }
        public float Reach => (Radius * 4.6f + 1.1f) * Powers.Breath;

        readonly Swallow _mouth = new Swallow();
        readonly List<Falling> _falling = new List<Falling>();
        readonly List<Meal> _caught = new List<Meal>();
        OrbSkin _skin;
        BellyView _belly;
        Transform _body, _shadow, _rider;
        Vector3 _riderLag;
        Meadow _meadow;
        float _bulk = Growth.StartBulk, _hover, _hoverSpeed, _stretch = 1f, _stretchSpeed, _bulge = 2f, _spitPulse, _spitWait, _spitWish, _glow, _strain, _jelly;
        Vector3 _lastVelocity;
        Meal _rammed;
        // Hunger seen through the glass: smoothed empty darkness, and the warm meal relief wave.
        float _lastFull = 1f, _emptyVis, _reliefClock = -1f;
        Vector3 _reliefDir = Vector3.forward;

        public float TopSpeed => 5.6f * Mathf.Sqrt(Radius / Growth.StartRadius) * Powers.Speed;
        /// <summary>Meals that were not in you before. Spitting one out and eating it again is not a meal.</summary>
        public int Fresh { get; private set; }
        public bool HasBurst { get; private set; }
        public int Bites { get; private set; }
        /// <summary>For tests: the next bite is the last.</summary>
        public bool Fragile;
        float _safe;
        bool _bitAny, _bitReal;

        /// <summary>A hunter bites back, so it only goes down while it is limp or worn out. Then it folds up small.</summary>
        bool FitsIn(Meal m) => m.Hunt == null ? Powers.CanSwallow(Radius, m.Size) : m.Limp && (m.IsGoal || Powers.CanSwallow(Radius, m.Size * 0.62f));

        /// <summary>A hunter got you. It costs two petals and your last meal. With no petals left, you burst.</summary>
        void Bitten(Meal by) => Hurt(by.Position, 2);

        public void Hurt(Vector3 from, int petals)
        {
            if (_safe > 0f || HasBurst || AteTooth) return;
            Bites++;
            _safe = 1.5f;
            Vector3 away = Position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : -Face;
            if (PetalCount == 0 || Fragile) { Burst(); return; }
            for (int i = 0; i < petals; i++) _skin.Shed();
            if (_falling.Count == 0 && Map.Meals > 1)
            {
                Morsel lost = TakeBack();
                Meal m = _meadow.Spawn(lost, Position);
                m.Position = Position;
                m.Velocity = new Vector3(-away.z, 0f, away.x) * 4f + Vector3.up * 6f;
                m.Loose = true;
                m.SpatFor = 0.5f;
                m.Dropped = true;
            }
            Velocity = away * (TopSpeed * 1.9f);
            _jelly = 0.18f;
            _stretchSpeed -= 11f;
            Sfx.Chomp(2f);
            Sfx.Tonk(Radius);
            Game.Freeze(0.1f);
            Game.Shake(0.7f);
            Fx.Puff(Position, Look.Skin, 24, Radius * 0.14f, 6f);
        }

        public void Burst()
        {
            HasBurst = true;
            Velocity = Vector3.zero;
            ClearMood();
            Smear.Untrack(transform);
            _belly.Scatter(Radius);
            _skin.gameObject.SetActive(false);
            _shadow.gameObject.SetActive(false);
            if (_rider != null) _rider.gameObject.SetActive(false);
            foreach (Falling f in _falling) Destroy(f.At.gameObject);
            _falling.Clear();
            Sfx.Breath(0f, 0f, Radius);
            _beads?.Clear();
            Sfx.Pop(3f);
            Sfx.Gulp(3f, 1f);
            Game.Freeze(0.16f);
            Game.Shake(1f);
            Fx.Puff(Position, Look.Skin, 70, Radius * 0.22f, 9f);
            Fx.Puff(Position, Look.Honey, 40, Radius * 0.1f, 12f);
        }

        /// <summary>The belly threw you out.</summary>
        public void Bruise() { for (int i = 0; i < 3; i++) _skin.Shed(); _jelly = 0.15f; }

        /// <summary>A moment in which nothing can bite you.</summary>
        public void Spare(float seconds) => _safe = Mathf.Max(_safe, seconds);
        /// <summary>The biggest you have been in this life.</summary>
        public float Peak { get; private set; }
        public int AteHunters { get; private set; }

        /// <summary>Set from outside: wind that drags you, a thing your spit aims for, and a skin stretched too far.</summary>
        public Vector3 Drag;
        public Vector3? Mark;
        /// <summary>How far off your aim the mark may be, in degrees.</summary>
        public float MarkWidth = 28f;
        public float Swell = 1f;

        public void Place(Vector3 at)
        {
            _hover = at.y = Ground.Height(at) + Radius * 1.3f;
            Position = at;
            Velocity = Vector3.zero;
        }

        public void Bloom() => _skin.Regrow(Look.Honey);
        public void Nudge(Vector3 at) => Position = new Vector3(at.x, Position.y, at.z);

        /// <summary>Back where you were: everything you had eaten, and what it made of you.</summary>
        public void Wake(SaveFile save)
        {
            foreach (Morsel m in save.Eaten)
            {
                _belly.Show(Map.Add(m, out Room near), 0f);
                _belly.Redraw(near);
            }
            Grow(save.Radius, 0, save.Powers);
        }

        /// <summary>For tests: a belly made mostly of one thing.</summary>
        public void Fill(FoodKind kind, int meals)
        {
            for (int i = 0; i < meals; i++)
            {
                _belly.Show(Map.Add(new Morsel(i % 4 == 3 ? (FoodKind)(i % 6) : kind, Radius * 0.5f), out Room near), 0f);
                _belly.Redraw(near);
            }
        }

        /// <summary>Years in one moment: a size, a belly with that many meals, and powers.</summary>
        public void Grow(float radius, int meals, params Power[] powers)
        {
            _bulk = radius * radius * radius;
            Radius = radius;
            var rng = new System.Random(meals);
            while (Map.Meals < meals)
            {
                _belly.Show(Map.Add(new Morsel((FoodKind)rng.Next(6), radius * 0.5f), out Room near), 0f);
                _belly.Redraw(near);
            }
            while (PetalCount < OrbSkin.Petals) _skin.Regrow(Look.Honey);
            foreach (Power p in powers) Powers.Add(p);
            _meadow.Calm = Powers.Calm;
            _meadow.Hush = Powers.Hush;
            Place(Position);
        }

        /// <summary>Something in there wants you. A thud, a flush of light, and the glass shivers.</summary>
        public void Stir()
        {
            if (HasBurst) return;
            _jelly = Mathf.Max(_jelly, 0.13f);
            _glow = 1f;
            _skin.Cave(-0.7f);
            Sfx.Gulp(Radius * 2.2f, 0.7f);
        }

        /// <summary>The belly takes its last meal, the way a spit does, and you shrink by the bulk that size is worth.</summary>
        public void Gnaw()
        {
            if (HasBurst || Map.Meals == 0) return;
            TakeBack(true);
            _jelly = 0.16f;
            _stretchSpeed -= 8f;
            _skin.Cave(1f);
        }

        /// <summary>The belly takes a petal when three meals are all it will leave you.</summary>
        public void Wilt()
        {
            if (HasBurst) return;
            _skin.Wilt();
            _jelly = 0.12f;
        }

        Morsel TakeBack(bool gnaw = false)
        {
            Map.TryTakeLast(out Morsel food, out Room room, out bool gone, out Room neighbour);
            if (gnaw)
            {
                if (!gone) _belly.Show(room, 0f);
                _belly.Gnaw(room, gone);
            }
            else if (gone) _belly.Remove(room);
            else _belly.Show(room, 0f);
            _belly.Redraw(neighbour);
            _bulk = Mathf.Max(Growth.StartBulk, _bulk - Growth.BulkFrom(food.Size));
            return food;
        }

        public void Build(Meadow meadow, int seed)
        {
            meadow.Bite = Bitten;
            _meadow = meadow;
            meadow.SetOrb(transform);
            Map = new BellyMap(seed);
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _skin = _body.gameObject.AddComponent<OrbSkin>();
            _skin.Build();
            _belly = new GameObject("Belly").AddComponent<BellyView>();
            _belly.transform.SetParent(transform, false);
            _belly.Player = true;
            _belly.Build(Map);

            // The seedling from the concept pictures: one small survivor holding on to your outside.
            Mesh seedling = Meadow.Model("Seedling", 0);
            if (seedling != null)
            {
                _rider = new GameObject("Seedling").transform;
                _rider.SetParent(transform, false);
                _rider.gameObject.AddComponent<MeshFilter>().sharedMesh = seedling;
                _rider.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Look.Solid;
            }

            // The see-through skin casts no shadow, so a hidden ball does it.
            _shadow = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            Destroy(_shadow.GetComponent<Collider>());
            _shadow.SetParent(transform, false);
            var r = _shadow.GetComponent<MeshRenderer>();
            r.sharedMaterial = Look.Solid;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

            Position = Meadow.Start + Vector3.up * (Ground.Height(Meadow.Start) + Radius * 1.3f);
            _hover = Position.y;
        }

        /// <summary>A heart swallowed in the belly feeds the whole orb.</summary>
        public Power Digest(Power power)
        {
            Feed();
            power = Powers.Add(power);
            _meadow.Calm = Powers.Calm;
            _meadow.Hush = Powers.Hush;
            return power;
        }

        public void Feed()
        {
            _bulk *= 1.15f;
            _glow = 1f;
            _jelly = 0.12f;
            _stretchSpeed += 9f;
        }

        public void Tick(float dt, Intent want, float cameraYaw, float peek)
        {
            _safe -= dt;
            if (HasBurst) { _belly.Drift(dt); return; }
            Bit = 0f;
            BitAgain = false;
            _bitAny = _bitReal = false;
            float pace = Mathf.Sqrt(Radius / Growth.StartRadius);
            Meal target = Aim();
            Move(dt, want, cameraYaw, pace, target);

            // A spit asked for in the middle of a gulp closes the mouth and goes off as soon as it can.
            _spitWish = want.Spit ? 0.9f : _spitWish - dt;
            MouthEvent e = _mouth.Tick(dt, want.Swallow && _spitWish <= 0f, Inhale(dt, pace));
            switch (e)
            {
                case MouthEvent.Opened: _stretchSpeed -= 3.5f; Sfx.Open(Radius); break;
                case MouthEvent.Bit: Bite(); break;
                case MouthEvent.ClosedFull: Gulp(); break;
                case MouthEvent.ClosedEmpty:
                    _stretchSpeed += 3f;
                    Sfx.Chomp(Radius);
                    if (_strain > 0.3f) { Velocity -= Face * (5f * pace); _jelly = 0.12f; Sfx.Tonk(Radius); Game.Shake(0.25f); }
                    break;
            }
            _strain = Mathf.Max(0f, _strain - dt * 3f);

            _spitWait -= dt;
            if (_spitWish > 0f && _spitWait <= 0f && !_mouth.Inhaling && _falling.Count == 0) { _spitWish = 0f; Spit(cameraYaw, pace); }
            SpatHits();
            Fall(dt);
            Draw(dt, peek);
        }

        void Move(float dt, Intent want, float cameraYaw, float pace, Meal target)
        {
            Vector3 wish = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(want.Move.x, 0f, want.Move.y);
            float top = 5.6f * pace * Powers.Speed * (_mouth.Inhaling ? 0.62f : 1f);
            Vector3 flat = new Vector3(Velocity.x, 0f, Velocity.z);
            flat = Vector3.Lerp(flat, wish * top, 1f - Mathf.Exp(-(wish.sqrMagnitude > 0.01f ? 7.5f : 4.5f) * dt));
            Velocity = flat;

            Vector3 p = Ground.Contain(Position + (flat + Drag) * dt, Radius + 2f);
            foreach (Meal m in _meadow.Meals)
            {
                Vector3 gap = p - m.Position;
                gap.y = 0f;
                float need = Radius * 0.95f + m.Size * 0.78f, d = gap.magnitude;
                if (d >= need || d < 1e-4f) continue;
                bool solid = m.IsPod || !FitsIn(m);
                if (solid)
                {
                    Vector3 n = gap / d;
                    p += n * (need - d);
                    float into = Vector3.Dot(Velocity, n);
                    if (m.IsPod && Powers.Shields > 0 && into < -2.5f) _rammed = m;
                    if (into < 0f) { if (into < -3f) { _jelly = Mathf.Max(_jelly, 0.07f); Sfx.Bump(Radius, -into); } Velocity -= n * (into * 1.35f); }
                }
                else if (!m.Inhaled && !_mouth.Inhaling && m.SpatFor <= 0f)
                {
                    m.Velocity = -gap / d * (Mathf.Max(1.5f, flat.magnitude) * 0.9f) + Vector3.up * 1.2f;
                    m.Spin = 200f;
                    m.Loose = true;
                }
            }

            if (_rammed != null) { OpenPod(_rammed); _rammed = null; }

            float floor = Mathf.Max(Ground.Height(p), Ground.Water - Radius * 0.75f);
            float goal = floor + Radius * 1.28f + Mathf.Sin(Time.time * 2.4f) * 0.06f * Radius;
            _hoverSpeed += ((goal - _hover) * 70f - _hoverSpeed * 11f) * dt;
            _hover = Mathf.Max(_hover + _hoverSpeed * dt, floor + Radius * 1.02f);
            p.y = _hover;
            Position = p;

            Vector3 facing = Face;
            if (_mouth.Inhaling)
                facing = target != null ? (target.Position - Position).normalized : Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
            else if (wish.sqrMagnitude > 0.02f) facing = wish.normalized;
            else facing = new Vector3(Face.x, 0f, Face.z).normalized;
            facing.y = Mathf.Clamp(facing.y, -0.6f, 0.5f);
            Face = Vector3.Slerp(Face, facing.normalized, 1f - Mathf.Exp(-(_mouth.Inhaling ? 18f : 10f) * dt)).normalized;
        }

        /// <summary>The food the mouth turns toward: near, and roughly where the orb is already looking.</summary>
        Meal Aim()
        {
            Meal best = null;
            float bestScore = float.MaxValue;
            foreach (Meal m in _meadow.Meals)
            {
                Vector3 to = m.Position - Position;
                float d = to.magnitude - m.Size * 0.5f;
                if (m.SpatFor > 0f || d > Reach) continue;
                float off = Vector3.Angle(new Vector3(Face.x, 0f, Face.z), new Vector3(to.x, 0f, to.z));
                if (off > 100f && d > Radius * 2f) continue;
                float score = d * (1f + off / 50f) + (m.IsPod || !FitsIn(m) ? Reach * 2f : 0f);
                if (score < bestScore) { bestScore = score; best = m; }
            }
            return best;
        }

        bool Inhale(float dt, float pace)
        {
            _caught.Clear();
            if (!_mouth.Inhaling) return false;
            float pull = Mathf.Clamp01(_mouth.Openness);
            Vector3 throat = Position + Face * (Radius * 0.3f);
            foreach (Meal m in _meadow.Meals)
            {
                if (m.SpatFor > 0f) continue;
                Vector3 to = throat - m.Position;
                float d = to.magnitude;
                float ahead = Vector3.Dot(-to / Mathf.Max(d, 1e-3f), Face);
                if (d > Reach + m.Size || ahead < 0.35f && d > Radius * 1.7f) continue;

                if (m.IsPod || !FitsIn(m))
                {
                    if (d > Radius * 2.6f + m.Size) continue;
                    m.Strain = 1f;
                    _strain = Mathf.Min(1f, _strain + dt * 5f);
                    Velocity += -to / d * (9f * pace * dt);
                    continue;
                }

                float near = 1f - Mathf.Clamp01(d / (Reach + m.Size));
                Vector3 swirl = Vector3.Cross(Face, to / Mathf.Max(d, 1e-3f)) * (2.5f * (1f - near));
                Vector3 flow = (to / Mathf.Max(d, 1e-3f) * Mathf.Lerp(3f, 19f, near * near) + swirl) * (pace * pull) + Velocity * 0.6f;
                m.Velocity = Vector3.Lerp(m.Velocity, flow, 1f - Mathf.Exp(-Mathf.Lerp(3f, 16f, near) * dt));
                m.Position += m.Velocity * dt;
                m.Position.y = Mathf.Max(m.Position.y, Ground.Height(m.Position) + m.Size * 0.55f);
                m.Inhaled = m.Loose = true;
                m.Spin = 260f * near;
                m.At.Rotate(m.Spin * dt, m.Spin * 0.7f * dt, 0f, Space.World);
                if (d < Radius * 0.85f + m.Size * 0.25f) _caught.Add(m);
            }
            return _caught.Count > 0;
        }

        void Bite()
        {
            foreach (Meal m in _caught)
            {
                Room room = Map.Add(m.Food, out Room neighbour, m.IsGoal);
                float delay = FallTime * 0.92f + _falling.Count * 0.05f;
                _belly.Show(room, delay);
                _belly.Redraw(neighbour);
                _falling.Add(new Falling { At = m.At, Meal = m, From = (m.Position - Position) / Radius, Room = room, Size = m.Size, Kind = m.Food.Kind });
                _meadow.Meals.Remove(m);
                Smear.Untrack(m.At);
                m.TrailOn = false;
                m.At.SetParent(transform, true);
                var r = m.At.GetComponent<MeshRenderer>();
                r.sharedMaterial = m.Hunt != null ? Look.Turned : Look.Inside;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _bulk += Growth.BulkFrom(m.Size) * (m.Again ? 1f : Powers.Hunger * (m.Hunt != null ? 2f : 1f));
                if (!m.Again) Fresh++;
                _skin.Regrow(Look.Of(m.Food.Kind));
                Swallowed++;
                if (m.Hunt != null) AteHunters++;
                if (m.IsGoal) { AteTooth = true; GoalRoom = room; }
                if (m.Food.Kind == FoodKind.Glowgrub && !m.Again) AteGrub?.Invoke(m.Size);
                _bitAny = true;
                if (!m.Again) { Bit += m.Size; _bitReal = true; }
            }
            BitAgain = _bitAny && !_bitReal;
        }

        void Gulp()
        {
            float weight = 0f;
            foreach (Falling f in _falling) if (f.Clock < 0.2f) weight = Mathf.Max(weight, Mathf.Clamp01(f.Size / Radius));
            _bulge = 0f;
            _skin.BulgeSize = Mathf.Lerp(0.16f, 0.42f, weight);
            _stretchSpeed += Mathf.Lerp(6f, 12f, weight);
            _jelly = Mathf.Lerp(0.05f, 0.11f, weight);
            _glow = 1f;
            Velocity += Face * (2.2f * Mathf.Sqrt(Radius / Growth.StartRadius));
            Game.Freeze(Mathf.Lerp(0.03f, 0.075f, weight));
            Game.Shake(Mathf.Lerp(0.08f, 0.32f, weight));
            Sfx.Gulp(Radius, weight);
            Fx.Puff(Position + Face * Radius, Look.Skin, 6, Radius * 0.08f, 2.5f);
        }

        void Spit(float cameraYaw, float pace)
        {
            if (Map.Meals == 0 || PetalCount == 0) { _spitWait = 0.3f; _jelly = 0.05f; Sfx.Chomp(Radius); return; }
            if (AteTooth) return;
            Morsel food = TakeBack();
            _skin.Shed();

            Vector3 aim = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
            Meal pod = NearestPod(aim);
            Vector3? mark = pod?.Position;
            if (mark == null && Mark.HasValue && Vector3.Angle(aim, new Vector3(Mark.Value.x - Position.x, 0f, Mark.Value.z - Position.z)) < MarkWidth) mark = Mark;
            if (mark.HasValue) aim = (mark.Value - Position).normalized;
            // Just enough lift to fall onto the pod, however far it is.
            float lift = mark.HasValue ? Meadow.Gravity * 0.5f * (mark.Value - Position).magnitude / (15f * pace) : 3f;
            Face = aim;
            Meal shot = _meadow.Spawn(food, Position);
            shot.Position = Position + aim * (Radius + food.Size);
            shot.Velocity = aim * (15f * pace) + Vector3.up * lift + Velocity * (mark.HasValue ? 0f : 0.5f);
            shot.Loose = true;
            shot.SpatFor = 0.7f;
            shot.Again = true;
            shot.Spin = 700f;
            shot.Appear = 0.35f;
            Velocity -= aim * (4.5f * pace);
            _stretchSpeed -= 9f;
            _spitPulse = 1f;
            _spitWait = 0.2f;
            _jelly = 0.07f;
            Spat++;
            Game.Shake(0.15f);
            Sfx.Spit(Radius);
            Fx.Puff(shot.Position, Look.Of(food.Kind), 9, Radius * 0.13f, 4f);
        }

        Meal NearestPod(Vector3 aim)
        {
            Meal best = null;
            float bestD = Radius * 9f + 6f;
            foreach (Meal m in _meadow.Meals)
            {
                if (!m.IsPod && (m.Hunt == null || m.Stunned > 0f)) continue;
                Vector3 to = m.Position - Position;
                if (to.magnitude < bestD && Vector3.Angle(aim, to) < 24f) { best = m; bestD = to.magnitude; }
            }
            return best;
        }

        void OpenPod(Meal pod)
        {
            PodsOpened++;
            Fx.Puff(pod.Position, Look.Skin, 26, pod.Size * 0.14f, 7f);
            Sfx.Pop(pod.Size);
            Game.Shake(0.35f);
            Game.Freeze(0.05f);
            _meadow.Burst(pod, Radius);
        }

        /// <summary>Stone Gut: a thing that was too big splits into a smaller one and two bits.</summary>
        void Crack(Meal big)
        {
            float size = big.Size * Powers.Crack;
            Fx.Puff(big.Position, Look.Of(big.Food.Kind), 18, big.Size * 0.12f, 5f);
            Sfx.Pop(big.Size);
            Game.Shake(0.4f);
            Game.Freeze(0.06f);
            _meadow.Resize(big, size);
            for (int i = -1; i <= 1; i += 2)
            {
                Meal bit = _meadow.Spawn(new Morsel(big.Food.Kind, size * 0.5f), big.Position);
                bit.Velocity = new Vector3(i * 3f, 5f, i * 1.5f);
                bit.Loose = true;
            }
        }

        void Floor(Meal hunter)
        {
            hunter.Stunned = Hunter.StunTime * Powers.Limp;
            hunter.Hunt.Stun(hunter.Stunned);
        }

        /// <summary>Big Sneeze: a hit knocks down everything near it.</summary>
        void Sneeze(Meal hit)
        {
            float reach = Powers.Blast * Radius;
            Fx.Puff(hit.Position, Look.Mint, 30, Radius * 0.2f, reach * 2f);
            Sfx.Pop(Radius);
            foreach (Meal m in _meadow.Meals)
            {
                if (m == hit || m.IsGoal || (m.Position - hit.Position).magnitude > reach + m.Size) continue;
                m.Strain = 1f;
                if (m.Hunt != null) Floor(m); else if (Meadow.Lively(m)) m.Stunned = 3f;
            }
        }

        void SpatHits()
        {
            for (int i = _meadow.Meals.Count - 1; i >= 0; i--)
            {
                Meal shot = _meadow.Meals[i];
                if (shot.SpatFor <= 0f || shot.Dropped || shot.Velocity.sqrMagnitude < 9f) continue;
                for (int j = _meadow.Meals.Count - 1; j >= 0; j--)
                {
                    Meal hit = _meadow.Meals[j];
                    if (hit == shot || hit.SpatFor > 0f) continue;
                    float need = hit.Size * 1.05f + shot.Size;
                    if ((hit.Position - shot.Position).sqrMagnitude > need * need) continue;
                    if (hit.Hunt != null && hit.Tough > 0)
                    {
                        hit.Tough--;
                        hit.Strain = 2f;
                        Sfx.Tonk(hit.Size);
                        Game.Freeze(0.05f);
                        Game.Shake(0.4f);
                        Fx.Puff(hit.Position, Look.Honey, 10, hit.Size * 0.08f, 6f);
                    }
                    else if (hit.Hunt != null)
                    {
                        hit.Tough = hit.IsGoal ? 1 : 0;
                        Floor(hit);
                        hit.Strain = 1f;
                        Sfx.Pop(hit.Size);
                        Game.Freeze(0.06f);
                        Game.Shake(0.35f);
                        Fx.Puff(hit.Position, Look.Honey, 16, hit.Size * 0.12f, 6f);
                    }
                    else if (hit.IsPod)
                    {
                        OpenPod(hit);
                    }
                    else if (Meadow.Lively(hit)) { hit.Stunned = 3f; hit.Strain = 1f; Sfx.Bump(hit.Size, 5f); }
                    else if (Powers.Crack < 1f && !FitsIn(hit) && !hit.IsGoal) Crack(hit);
                    else if (hit.Size > shot.Size) { hit.Strain = 1f; Sfx.Tonk(hit.Size); }
                    else continue;
                    if (Powers.Blast > 0f) Sneeze(hit);
                    shot.Velocity = Vector3.Reflect(shot.Velocity, (shot.Position - hit.Position).normalized) * 0.35f + Vector3.up * 2f;
                    shot.SpatFor = 0f;
                    return;
                }
            }
        }

        /// <summary>A swallowed meal keeps falling, shrinks, and lands where its room will stand.</summary>
        void Fall(float dt)
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                Falling f = _falling[i];
                f.Clock += dt;
                float t = Mathf.Clamp01(f.Clock / FallTime), ease = t * t * (3f - 2f * t);
                Vector3 land = (_belly.Place(f.Room) - Position) / Radius;
                Vector3 mid = Vector3.up * 0.35f;
                Vector3 at = Vector3.Lerp(Vector3.Lerp(f.From, mid, ease), Vector3.Lerp(mid, land, ease), ease);
                f.At.position = Position + at * Radius;
                f.At.localScale = Vector3.one * Mathf.Lerp(Mathf.Min(f.Size, Radius * 0.75f), _belly.RoomSize * 0.5f, ease);
                f.At.Rotate(0f, 500f * dt, 0f);
                if (f.Meal != null && f.Meal.Card != null) f.Meal.Card.SwallowedTick(dt, f.Meal);
                if (t < 1f) continue;
                Sfx.Land(f.Kind, Map.Rooms.Count);
                Destroy(f.At.gameObject);
                _falling.RemoveAt(i);
            }
        }

        void Mood(float dt)
        {
            float hungry = Mathf.Clamp01(1f - Fullness / Hunger.WarnAt);
            if (Fullness <= 0f) _emptyVis = Mathf.MoveTowards(_emptyVis, 1f, dt / 2.2f);
            else _emptyVis = Mathf.MoveTowards(_emptyVis, 0f, dt / 0.3f);
            if (Fullness > _lastFull + 1e-4f && _lastFull < Hunger.WarnAt)
            {
                _reliefClock = 0f;
                Vector3 f = new Vector3(Face.x, 0f, Face.z);
                _reliefDir = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            }
            _lastFull = Fullness;
            float front = 0f, glow = 0f;
            if (_reliefClock >= 0f)
            {
                _reliefClock += dt;
                front = Mathf.Clamp01(_reliefClock / 0.5f);
                glow = _reliefClock < 0.5f ? Mathf.SmoothStep(0f, 1f, front)
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_reliefClock - 0.5f) / 0.7f));
                if (_reliefClock >= 1.2f) { _reliefClock = -1f; front = 0f; glow = 0f; }
            }
            Vector3 mouth = Position + _reliefDir * Radius;
            Shader.SetGlobalFloat(HungerId, hungry);
            Shader.SetGlobalFloat(EmptyId, _emptyVis);
            Shader.SetGlobalVector(ReliefId, new Vector4(front, glow, 0f, 0f));
            Shader.SetGlobalVector(MouthId, new Vector4(mouth.x, mouth.y, mouth.z, 0f));
            _skin.Hollow = _emptyVis;
            _belly.Hunger = hungry;
            _belly.ReliefFront = front;
            _belly.ReliefGlow = glow;
            _belly.ReliefMouth = mouth;
        }

        void ClearMood()
        {
            _emptyVis = 0f;
            _reliefClock = -1f;
            _lastFull = 1f;
            Shader.SetGlobalFloat(HungerId, 0f);
            Shader.SetGlobalFloat(EmptyId, 0f);
            Shader.SetGlobalVector(ReliefId, Vector4.zero);
            Shader.SetGlobalVector(MouthId, new Vector4(Position.x, Position.y, Position.z, 0f));
            _skin.Hollow = 0f;
            _belly.Hunger = 0f;
            _belly.ReliefFront = 0f;
            _belly.ReliefGlow = 0f;
            _belly.ReliefMouth = Position;
        }

        void Draw(float dt, float peek)
        {
            Radius = Mathf.Lerp(Radius, Growth.Radius(_bulk), 1f - Mathf.Exp(-6f * dt));
            Peak = Mathf.Max(Peak, Radius);
            _stretchSpeed += ((1f - _stretch) * 260f - _stretchSpeed * 15f) * dt;
            _stretch = Mathf.Clamp(_stretch + _stretchSpeed * dt, 0.62f, 1.5f);
            _jelly *= Mathf.Exp(-4.5f * dt);
            _bulge += dt / 0.4f;
            _spitPulse = Mathf.Max(0f, _spitPulse - dt * 6f);
            _glow = Mathf.Max(0f, _glow - dt * 1.6f);
            Mood(dt);

            _beads ??= new Beads(transform);
            _beads.Tick(Powers, Radius, 1f - peek * 0.4f);

            float speed = Velocity.magnitude / (5.6f * Mathf.Sqrt(Radius / Growth.StartRadius));
            float along = _stretch * (1f + speed * 0.05f), across = 1f / Mathf.Sqrt(along);
            transform.position = Position;
            _body.rotation = Quaternion.LookRotation(Face) * Quaternion.Euler(speed * 7f, 0f, 0f);
            _body.localScale = new Vector3(across, across, along) * (Radius * Swell);
            _shadow.localScale = Vector3.one * (Radius * 1.9f);

            _skin.Openness = Mathf.Max(_mouth.Openness, _spitPulse * 0.5f);
            _skin.BulgeAt = _bulge;
            _skin.Jelly = _jelly + _strain * 0.03f + (Swell - 1f) * 0.09f;
            _skin.Lift = Mathf.Clamp01(speed);
            _skin.Tuck = peek;
            _skin.Refresh(dt);

            if (_rider != null)
            {
                // It holds on behind and to the right, and gets dragged when you move off quickly.
                _riderLag = Vector3.Lerp(_riderLag, Velocity, 1f - Mathf.Exp(-4f * dt));
                var flat = Quaternion.LookRotation(new Vector3(Face.x, 0f, Face.z));
                Vector3 side = (flat * new Vector3(0.8f, -0.25f, -0.55f) - (Velocity - _riderLag) * (0.05f / Radius)).normalized;
                float hold = 1.02f + 0.26f + _jelly * 0.5f;
                _rider.position = Position + side * (Radius * hold);
                _rider.rotation = Quaternion.LookRotation(-side) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.7f) * 6f);
                _rider.localScale = Vector3.one * (Radius * 0.24f * (1f - peek));
            }

            Vector3 push = dt > 0f ? (Velocity - _lastVelocity) / dt : Vector3.zero;
            _lastVelocity = Velocity;
            _belly.transform.localScale = Vector3.one * Radius;
            _belly.Tick(dt, push, peek);

            float lamps = Mathf.Min(1f, Map.Count(FoodKind.Glowgrub) * 0.12f);
            float gut = (0.45f + lamps + (Powers.Calm ? 0.35f : 0f)) * Lamp * Mathf.Lerp(0.28f, 1f, Mathf.Clamp01(Fullness));
            if (Gnawing) gut *= 0.8f + 0.2f * Mathf.Sin(Time.time * 28f);
            Look.Frame(Position, Radius, gut + _glow * 0.9f, peek);
            Sfx.Breath(_mouth.Inhaling ? Mathf.Clamp01(_mouth.Openness) : 0f, _strain, Radius);
        }

        void OnDestroy() { Smear.Untrack(transform); }
    }
}
