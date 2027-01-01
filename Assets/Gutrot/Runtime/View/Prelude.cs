using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// The opening. It feeds you and plays with you, years pass, it comes for you, and you cannot hold it.
    /// Every lesson is one of its later attacks done gently.
    /// </summary>
    public sealed class Prelude : MonoBehaviour
    {
        enum Part { Come, Eat, Give, Play, Peek, Years, Fight, Mercy, Gone }

        public string Hint { get; private set; } = "";
        public string Big { get; private set; } = "";
        public string Small { get; private set; } = "";
        public float Cover { get; private set; } = 1f;
        /// <summary>It was brought down, and was still too much for you.</summary>
        public bool Held { get; private set; }
        public Vector3 Facing => (_elder.At - _orb.Position).normalized;

        const int Meals = 5, Gifts = 3, Passes = 2;
        const float GrownRadius = 1.25f, HoldTime = 4f;

        Orb _orb;
        Meadow _meadow;
        Elder _elder;
        ElderBody _body;
        Part _part;
        float _clock, _all, _next, _hold, _struggle;
        int _count, _step;
        readonly Dictionary<Elder.Gob, Meal> _gobs = new Dictionary<Elder.Gob, Meal>();
        readonly List<Transform> _marks = new List<Transform>();
        Mesh _ring;

        public void Build(Orb orb, Meadow meadow, int seed, bool grown)
        {
            _orb = orb; _meadow = meadow;
            _elder = new Elder(seed);
            _body = new GameObject("Elder").AddComponent<ElderBody>();
            _body.Build(seed + 5);
            _body.Fill(44, seed);
            _body.Dress(0f);
            _body.Damage = 0f;
            _orb.Place(new Vector3(0f, 0f, -15f));
            _ring = Ring();
            if (grown) { _part = Part.Years; _clock = 5f; }
        }

        static Mesh Ring()
        {
            var k = new MeshKit();
            const int n = 40;
            Color c = MeshKit.Tone(new Color(1f, 0.42f, 0.12f), 1.3f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                k.Tri(p, p * 0.88f, q, c, c, c);
                k.Tri(q, p * 0.88f, q * 0.88f, c, c, c);
            }
            return k.Bake("Ring");
        }

        void Go(Part next) { _all += _clock; Debug.Log($"PILOT: story {_part} done at {_all:0} s, next {next}, petals {_orb.PetalCount}, bites {_orb.Bites}"); _part = next; _clock = 0f; _count = 0; _step = 0; _next = 1f; }

        /// <summary>Before the orb moves: what the giant does to it.</summary>
        public void Push(float dt)
        {
            _orb.Drag = _part == Part.Fight ? _elder.Pull(_orb.Position, _orb.TopSpeed) : Vector3.zero;
            _orb.Mark = _part == Part.Give || _part == Part.Fight ? _body.Centre : (Vector3?)null;
        }

        public void Tick(float dt, float real, Intent want)
        {
            _clock += dt;
            Hint = Big = Small = "";
            if (_part != Part.Years) Cover = Mathf.MoveTowards(Cover, 0f, real * 0.7f);
            Vector3 to = _orb.Position - _elder.At;
            to.y = 0f;
            bool pad = Hands.Pad;
            switch (_part)
            {
                case Part.Come:
                    Look(to, dt);
                    if (_clock > 1.5f && _clock < 5f) Small = "it is almost dark, and something huge is happy to see you";
                    Hint = pad ? "LEFT STICK to drift  ·  RIGHT STICK to look" : "W A S D to drift  ·  mouse to look";
                    if (to.magnitude < 11.5f) Go(Part.Eat);
                    break;

                case Part.Eat:
                    Look(to, dt);
                    Hint = pad ? "hold RIGHT TRIGGER to turn inside out" : "hold LEFT MOUSE to turn inside out";
                    _next -= dt;
                    if (_count < Meals + 20 && _next < 0f && Loose() < 2) { _next = 1.3f; _count++; Toss(to.normalized); }
                    if (_orb.Swallowed >= Meals) { Sfx.Sting(); Go(Part.Give); }
                    break;

                case Part.Give:
                    Look(to, dt);
                    _body.Openness = 1f;
                    Hint = (pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit your last meal  ·  give some back";
                    _next -= dt;
                    if (_orb.Map.Meals < 2 && _next < 0f && Loose() < 2) { _next = 1.5f; Toss(to.normalized); }
                    if (Caught(out FoodKind kind))
                    {
                        _body.Take(kind);
                        Sfx.Gulp(3f, 0.5f);
                        if (++_count >= Gifts) { _body.Openness = 0f; Sfx.Sting(); Go(Part.Play); }
                    }
                    break;

                case Part.Play: Play(dt, to); break;

                case Part.Peek:
                    Look(to, dt);
                    Hint = pad ? "hold LEFT BUMPER to look inside yourself" : "hold TAB to look inside yourself";
                    _hold += want.Peek ? real : 0f;
                    if (_hold > 1.6f || _clock > 25f) { _hold = 0f; Go(Part.Years); }
                    break;

                case Part.Years: Years(real); break;
                case Part.Fight: Fight(dt, to); break;
                case Part.Mercy: Mercy(dt, want, to); break;
            }
            if (_part == Part.Gone) { _body.Drift(dt); return; }
            // It is careful with you while you are small, and keeps its bulk out of your way.
            if (_part < Part.Play && to.magnitude < 9f) _elder.At = Ground.Contain(_elder.At - to.normalized * ((9f - to.magnitude) * 3f * dt), Elder.Size);
            _body.Tick(dt, _elder.At, _elder.Facing);
            Apart();
        }

        void Look(Vector3 to, float dt) { if (to.sqrMagnitude > 0.1f) _elder.Facing = Vector3.Slerp(_elder.Facing, to.normalized, 1f - Mathf.Exp(-3f * dt)).normalized; }

        int Loose()
        {
            int n = 0;
            foreach (Meal m in _meadow.Meals) if ((m.Position - _orb.Position).magnitude < 14f) n++;
            return n;
        }

        /// <summary>A gentle throw that lands between the two of you.</summary>
        void Toss(Vector3 toward)
        {
            Vector3 aim = _orb.Position + Vector3.Cross(Vector3.up, toward) * (Random.Range(1.6f, 2.8f) * (_count % 2 * 2 - 1)) + Random.insideUnitSphere * 0.5f;
            aim.y = 0f;
            Throw(_body.Give(), _orb.Radius * 0.55f, aim, 1.1f);
        }

        Meal Throw(FoodKind kind, float size, Vector3 aim, float time)
        {
            _body.Openness = 0.6f;
            _body.Jolt(0.05f);
            Vector3 from = _body.Centre + _elder.Facing * (Elder.Size * 0.9f);
            Meal m = _meadow.Spawn(new Morsel(kind, size), from);
            m.Position = from;
            float down = Ground.Height(aim) + m.RestHeight - from.y;
            m.Velocity = new Vector3((aim.x - from.x) / time, down / time + Meadow.Gravity * 0.5f * time, (aim.z - from.z) / time);
            m.Loose = true;
            m.Spin = 300f;
            Sfx.Spit(2.5f);
            return m;
        }

        /// <summary>Something you spat reached it.</summary>
        bool Caught(out FoodKind kind)
        {
            kind = FoodKind.Puffcap;
            for (int i = _meadow.Meals.Count - 1; i >= 0; i--)
            {
                Meal m = _meadow.Meals[i];
                if (m.SpatFor <= 0f || (m.Position - _body.Centre).magnitude > Elder.Size * 1.02f + m.Size) continue;
                kind = m.Food.Kind;
                Fx.Puff(m.Position, global::Gutrot.Look.Of(kind), 12, 0.25f, 5f);
                _meadow.Remove(m);
                return true;
            }
            return false;
        }

        /// <summary>It rolls past you for fun. Steps: 0 crouch, 1 roll, 2 rest.</summary>
        int _missed;

        void Play(float dt, Vector3 to)
        {
            Hint = "it wants to play  ·  step aside when it rolls";
            if (_step == 0)
            {
                _body.Squash = Mathf.Clamp01(_clock / 1.5f);
                if (_clock < 1.1f) Look(to, dt * 3f);
                if (_clock > 1.7f) { _step = 1; _clock = 0f; _hold = 0f; Sfx.Open(3f); }
            }
            else if (_step == 1)
            {
                _body.Squash = 0f;
                _body.Roll = 260f;
                _elder.At = Ground.Contain(_elder.At + _elder.Facing * (11f * dt), Elder.Size);
                if (to.magnitude < Elder.Touch(_orb.Radius)) _hold = 1f;
                if (_clock < 1.9f) return;
                _body.Roll = 0f;
                _step = 2; _clock = 0f;
                // It gives up on teaching you after a while, and likes you anyway.
                if (_hold > 0f && ++_missed % 3 != 0) return;
                Sfx.Sting();
                _body.Jolt(0.1f);
                _count++;
            }
            else
            {
                Look(to, dt * 2f);
                if (_clock < 1.2f) return;
                if (_count >= Passes) { _hold = 0f; Go(Part.Peek); }
                else { _step = 0; _clock = 0f; }
            }
        }

        void Years(float real)
        {
            _hold += real;
            Cover = _step == 0 ? Mathf.MoveTowards(Cover, 1f, real * 0.9f) : 1f;
            if (_step == 0 && Cover >= 1f)
            {
                _step = 1; _hold = 0f;
                for (int i = _meadow.Meals.Count - 1; i >= 0; i--) _meadow.Remove(_meadow.Meals[i]);
                _orb.Grow(GrownRadius, 16, new Power(FoodKind.Puffcap, Tier.Ripe), new Power(FoodKind.Dewbead, Tier.Raw));
                _orb.Place(new Vector3(0f, 0f, -17f));
                _elder.At = new Vector3(0f, 0f, 2f);
                _elder.Facing = Vector3.forward;
                _body.Openness = _body.Squash = _body.Roll = 0f;
                _body.Fill(20, 1);
                _body.Dress(1f);
                _body.Teeth = true;
                global::Gutrot.Look.SetRot(0.6f);
                for (int i = 0; i < 9; i++)
                {
                    Vector3 p = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * (14f + i % 3 * 4f);
                    _meadow.Spawn(new Morsel((FoodKind)(i % 6), GrownRadius * 0.5f), p);
                }
            }
            if (_step == 0) return;
            Big = "Years went by.";
            Small = _hold < 2.2f ? "" : _hold < 5f ? "there was less and less to eat" : "it always gave you the last of it";
            if (_hold < 8f) return;
            Big = Small = "";
            Cover = 0.99f;
            Go(Part.Fight);
            Sfx.Bump(4f, 12f);
        }

        void Fight(float dt, Vector3 to)
        {
            if (_clock < 3.2f)
            {
                // It turns round, slowly, and it does not know you.
                _elder.Facing = Vector3.Slerp(_elder.Facing, to.normalized, 1f - Mathf.Exp(-1.3f * dt)).normalized;
                _body.Openness = Mathf.Clamp01(_clock - 2f);
                if (_clock > 1.2f) Small = "it is starving";
                return;
            }
            int phase = _elder.Phase;
            Elder.Mood was = _elder.State;
            _elder.Tick(dt, _orb.Position, _orb.Velocity, _orb.Radius, _orb.TopSpeed);
            Elder.Mood now = _elder.State;
            if (was != now)
            {
                if (now == Elder.Mood.Aiming) Sfx.Tonk(3f);
                if (now == Elder.Mood.Rolling) { Sfx.Open(3f); Game.Shake(0.3f); }
                if (now == Elder.Mood.Breathing) Sfx.Open(4f);
                if (now == Elder.Mood.Tired && was == Elder.Mood.Rolling) { Game.Shake(0.5f); _body.Jolt(0.12f); }
            }
            _body.Damage = 1f - Mathf.Clamp01(_elder.Health / Elder.MaxHealth);
            _body.Squash = now == Elder.Mood.Aiming ? _elder.Warn : now == Elder.Mood.Tired ? 0.5f : 0f;
            _body.Roll = now == Elder.Mood.Rolling ? 620f : 0f;
            _body.Openness = now == Elder.Mood.Breathing ? _elder.Warn : Mathf.MoveTowards(_body.Openness, 0f, dt * 2.5f);

            if (_elder.Threw != null)
                _gobs[_elder.Threw] = Throw(_body.Give(), _orb.Radius * 0.48f, _elder.Threw.To, Elder.Flight);
            Marks();
            if (_elder.MouthOpen) Wind();

            if (_elder.Bite > 0) _orb.Hurt(_elder.BiteFrom, _elder.Bite);

            if (Caught(out _))
            {
                bool mouth = _elder.Hit(_orb.Position);
                Sfx.Pop(mouth ? 3f : 1.5f);
                Game.Freeze(mouth ? 0.08f : 0.03f);
                Game.Shake(mouth ? 0.5f : 0.2f);
                _body.Jolt(mouth ? 0.16f : 0.07f);
                while (_body.Petals > Mathf.CeilToInt(_elder.Health / Elder.MaxHealth * OrbSkin.Petals)) { _body.DropPetal(); Fx.Puff(_body.Centre, global::Gutrot.Look.Honey, 20, 0.5f, 9f); }
                if (_elder.Phase != phase) { Game.Freeze(0.14f); Game.Shake(0.9f); Sfx.Gulp(4f, 1f); }
                global::Gutrot.Look.SetRot(Mathf.Lerp(1f, 0.6f, _elder.Health / Elder.MaxHealth));
                if (_elder.State == Elder.Mood.Fallen) { Sfx.Bump(5f, 12f); Marks(); Go(Part.Mercy); _body.Openness = _body.Roll = 0f; return; }
            }
            if (_orb.PetalCount == 0) Hint = "no petals left  ·  swallow what it throws";
            else if (_elder.MouthOpen) Hint = "spit into its mouth, or get out of the wind";
            else if (_clock < 14f) Hint = "swallow what it throws, and spit it back";
        }

        /// <summary>A ring on the ground wherever something is about to land.</summary>
        void Marks()
        {
            while (_marks.Count < _elder.Gobs.Count) _marks.Add(DiveParts.Make("Mark", transform, _ring, global::Gutrot.Look.Inside, false));
            for (int i = 0; i < _marks.Count; i++)
            {
                bool on = i < _elder.Gobs.Count;
                _marks[i].gameObject.SetActive(on);
                if (!on) continue;
                Elder.Gob g = _elder.Gobs[i];
                // Swallowed in the air: it will not land any more.
                if (_gobs.TryGetValue(g, out Meal m) && !_meadow.Meals.Contains(m)) { _elder.Gobs.RemoveAt(i--); continue; }
                float size = (Elder.Splash + _orb.Radius * 0.5f) * Mathf.Lerp(1.5f, 1f, g.Clock / Elder.Flight);
                _marks[i].position = new Vector3(g.To.x, Ground.Height(g.To) + 0.12f, g.To.z);
                _marks[i].rotation = Quaternion.FromToRotation(Vector3.up, Ground.Normal(g.To));
                _marks[i].localScale = new Vector3(size, 1f, size);
            }
        }

        /// <summary>Everything loose streams into its mouth, so you can see where the wind is.</summary>
        void Wind()
        {
            Quaternion turn = Quaternion.LookRotation(_elder.Facing);
            for (int i = 0; i < 2; i++)
            {
                float far = Random.Range(6f, Elder.Range), side = Random.Range(-1f, 1f) * Elder.Half;
                Vector3 p = _elder.At + turn * Quaternion.Euler(0f, side, 0f) * Vector3.forward * far;
                p.y = Ground.Height(p) + Random.Range(0.2f, 3f);
                Fx.Stream(p, (_body.Centre - p) * 1.5f, global::Gutrot.Look.Butter, 0.12f);
            }
        }

        void Mercy(float dt, Intent want, Vector3 to)
        {
            _body.Slack = Mathf.MoveTowards(_body.Slack, 1f, dt * 0.7f);
            _body.Squash = 0f;
            bool near = to.magnitude < Elder.Touch(_orb.Radius) + 2.5f, hold = near && want.Swallow && _clock > 2f;
            if (_clock > 1.5f && _hold <= 0f) Hint = near ? (Hands.Pad ? "hold RIGHT TRIGGER to swallow it" : "hold LEFT MOUSE to swallow it") : "it is very still  ·  go to it";
            _hold = Mathf.Clamp(_hold + (hold ? dt : -dt * 1.5f), 0f, HoldTime);
            float t = _hold / HoldTime, ease = t * t * (3f - 2f * t);

            // It goes in, and in, and there is no end to it.
            _body.Shrink = Mathf.Lerp(1f, 0.42f, ease);
            _orb.Swell = Mathf.Lerp(1f, 2.1f, ease);
            if (hold)
            {
                _elder.At = Vector3.MoveTowards(_elder.At, new Vector3(_orb.Position.x, 0f, _orb.Position.z), dt * 1.6f * t * to.magnitude);
                _struggle += dt;
                if (_struggle > 0.35f) { _struggle = 0f; Game.Shake(0.2f + 0.5f * t); Sfx.Bump(1f + 3f * t, 6f); }
                if (t > 0.25f) Small = "it is too much";
            }
            if (_hold < HoldTime) return;
            Held = true;
            _part = Part.Gone;
            _body.Scatter();
            _orb.Burst();
        }

        /// <summary>You burst before it fell. It takes what is left.</summary>
        public void Lost(float dt)
        {
            if (_marks.Count > 0) { Debug.Log($"PILOT: story lost, its health {_elder.Health:0}"); foreach (Transform m in _marks) Destroy(m.gameObject); _marks.Clear(); }
            if (_part == Part.Gone) { _body.Drift(dt); return; }
            _body.Roll = 0f; _body.Squash = 0.3f; _body.Openness = 1f;
            _body.Tick(dt, _elder.At, _elder.Facing);
        }

        /// <summary>Two round things do not fit in one place.</summary>
        void Apart()
        {
            if (_part == Part.Mercy && _hold > 0f) return;
            Vector3 gap = _orb.Position - _elder.At;
            gap.y = 0f;
            float need = Elder.Touch(_orb.Radius) - 0.1f;
            if (gap.magnitude < need) _orb.Nudge(_elder.At + (gap.sqrMagnitude > 1e-3f ? gap.normalized : -_elder.Facing) * need);
        }

        void OnDestroy()
        {
            if (_body != null) Destroy(_body.gameObject);
            Destroy(_ring);
        }

        // ---- The bot ----

        float _now, _shotAt;

        public Intent Think(Eye eye, float dt)
        {
            _now += dt;
            var i = new Intent();
            Vector3 me = _orb.Position, to = _elder.At - me, go = Vector3.zero, look = to;
            to.y = look.y = 0f;
            Meal food = null;
            float best = float.MaxValue;
            foreach (Meal m in _meadow.Meals)
            {
                float d = (m.Position - me).magnitude;
                if (m.SpatFor <= 0f && d < best) { best = d; food = m; }
            }
            Vector3 meal = food != null ? food.Position - me : Vector3.zero;
            meal.y = 0f;
            bool hungry = _orb.PetalCount < 4 || _orb.Map.Meals < 3;
            Vector3 side = Vector3.Cross(Vector3.up, _elder.Facing);
            if (Vector3.Dot(side, -to) < 0f) side = -side;
            bool shoot = false;
            switch (_part)
            {
                case Part.Come: go = to; break;
                case Part.Eat: go = look = meal; i.Swallow = food != null && best < _orb.Reach * 0.9f; break;
                case Part.Give:
                    if (_orb.Map.Meals < 2) { go = look = meal; i.Swallow = food != null && best < _orb.Reach * 0.9f; }
                    else shoot = true;
                    break;
                case Part.Play: go = _step == 1 || _step == 0 && _clock > 1.3f ? side : to.magnitude < 9f ? -to : Vector3.zero; break;
                case Part.Peek: i.Peek = true; break;
                case Part.Fight:
                    if (_elder.State == Elder.Mood.Rolling || _elder.State == Elder.Mood.Aiming && _elder.Warn > 0.55f) go = side;
                    else if (_elder.State == Elder.Mood.Breathing && hungry) go = side - to.normalized * 0.4f;
                    else
                    {
                        foreach (Elder.Gob g in _elder.Gobs)
                        {
                            Vector3 gap = me - g.To;
                            gap.y = 0f;
                            if (gap.magnitude < Elder.Splash + _orb.Radius + 1f) go += gap.normalized / Mathf.Max(0.3f, gap.magnitude);
                        }
                        if (go == Vector3.zero)
                        {
                            shoot = !hungry;
                            if (hungry) { go = look = meal; i.Swallow = food != null && best < _orb.Reach * 0.9f; }
                            else if (to.magnitude < 9f) go = -to;
                        }
                        if (_elder.MouthOpen) go -= to.normalized;
                    }
                    break;
                case Part.Mercy: go = to.magnitude > Elder.Touch(_orb.Radius) + 1f ? to : Vector3.zero; i.Swallow = _clock > 2.5f; break;
            }
            if (look.sqrMagnitude > 0.01f)
            {
                float turn = Mathf.DeltaAngle(eye.Yaw, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                i.Look.x = Mathf.Clamp(turn, -240f * dt, 240f * dt);
                if (shoot && Mathf.Abs(turn) < 10f && to.magnitude < 15f && _now > _shotAt) { i.Spit = true; _shotAt = _now + 0.9f; }
                else if (shoot && to.magnitude >= 15f && go == Vector3.zero) go = to;
            }
            Vector3 local = Quaternion.Euler(0f, -eye.Yaw, 0f) * Vector3.ClampMagnitude(go.normalized, 1f);
            i.Move = new Vector2(local.x, local.z);
            return i;
        }

    }
}
