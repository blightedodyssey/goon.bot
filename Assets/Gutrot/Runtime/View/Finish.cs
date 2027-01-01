using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// The last evening. It lies where you left it. This time you can hold it. Then nothing is left outside,
    /// then morning comes from inside you, and then something small is hungry.
    /// </summary>
    public sealed class Finish : MonoBehaviour
    {
        enum Part { Wait, Dark, Dawn, Small, Fed, End }

        public string Hint { get; private set; } = "";
        public string Big { get; private set; } = "";
        public string Small { get; private set; } = "";
        public float Cover { get; private set; }
        /// <summary>It is inside you. The weather, the hunters and the dives are over.</summary>
        public bool Done => _part != Part.Wait;
        public bool Still => _part == Part.Dark || _part == Part.Dawn || _part == Part.End;
        public bool Over => _part == Part.End && _clock > 4f;
        /// <summary>Once you were big enough you stay big enough, whatever you spit or lose on the way.</summary>
        public bool Ready => _ready |= Done || _orb.Powers.CanSwallow(_orb.Radius, _evening.GoalSize);
        public Vector3 At => _at;

        public static readonly Vector3 Spot = new Vector3(0f, 0f, 14f);
        /// <summary>What became of the others.</summary>
        public int Kept, Eaten;

        const float HoldTime = 5.5f, ChildSize = 0.26f;

        Orb _orb;
        Meadow _meadow;
        Eye _eye;
        Evening _evening;
        ElderBody _body, _child;
        Part _part;
        Vector3 _at = Spot, _childAt, _childFace;
        float _clock, _hold, _struggle, _hop, _now, _shotAt;
        int _bites;
        bool _ready;

        public void Build(Orb orb, Meadow meadow, Eye eye, Evening evening, int seed)
        {
            _orb = orb; _meadow = meadow; _eye = eye; _evening = evening;
            _body = new GameObject("Elder").AddComponent<ElderBody>();
            _body.Build(seed);
            _body.Fill(2, seed);
            _body.Dress(1f);
            _body.Bone();
            _body.Damage = 1f;
            for (int i = 0; i < 4; i++) _body.DropPetal();
            _body.Slack = 1f;
        }

        void Go(Part next) { Debug.Log($"PILOT: finish {_part} done, next {next}"); _part = next; _clock = 0f; }

        public void Tick(float dt, Intent want, string score)
        {
            _clock += dt;
            Hint = Big = Small = "";
            switch (_part)
            {
                case Part.Wait: Wait(dt, want); break;
                case Part.Dark:
                    // The loss. Even your own light goes.
                    _orb.Lamp = Mathf.Lerp(_orb.Lamp, 0.05f, 1f - Mathf.Exp(-1.6f * dt));
                    _orb.Swell = Mathf.Lerp(_orb.Swell, 1.15f, 1f - Mathf.Exp(-1.2f * dt));
                    if (_clock > 1.5f) Big = "It fits.";
                    if (_clock > 4f) Small = Kept > 1 ? $"{Kept} small ones are still outside  ·  they do not understand" : Kept > 0 ? "one small one is still outside  ·  it does not understand" : Eaten > 0 ? "there is no one left outside  ·  you ate them too" : "there is no one left outside";
                    if (_clock > 8.5f) { Go(Part.Dawn); Sfx.Sting(); for (int i = 0; i < OrbSkin.Petals; i++) _orb.Bloom(); }
                    break;
                case Part.Dawn:
                    // The morning starts in you and goes outward.
                    float t = Mathf.Clamp01(_clock / 11f), ease = t * t * (3f - 2f * t);
                    Look.Haze = Color.Lerp(_evening.Haze, Evening.All[0].Haze, ease);
                    Look.High = Color.Lerp(_evening.High, Evening.All[0].High, ease);
                    Look.SetRot(1f - ease);
                    _orb.Lamp = Mathf.Lerp(0.05f, 2.2f, Mathf.Clamp01(_clock / 3f)) * Mathf.Lerp(1f, 0.5f, ease);
                    if (_clock > 4f && _clock < 10f) Big = "Nobody is gone.";
                    if (_clock > 6f && _clock < 10f) Small = Eaten > 0 ? "everyone you ever ate is awake in there  ·  even the ones who trusted you" : "everyone you ever ate is awake in there";
                    if (_clock > 12f) Arrive();
                    break;
                case Part.Small: Child(dt); break;
                case Part.Fed:
                    Child(dt);
                    if (_clock > 1f) Small = Kept > 0 ? "it will be hungry again tomorrow  ·  but it will not grow up alone" : "it will be hungry again tomorrow";
                    if (_clock > 6f) Go(Part.End);
                    break;
                case Part.End:
                    Child(dt);
                    Cover = Mathf.Clamp01(_clock / 3f);
                    if (_clock > 2f) { Big = "Gutrot"; Small = score; }
                    if (_clock > 4f) Hint = Hands.Pad ? "SELECT: a new world" : "R: a new world  ·  F10: quit";
                    break;
            }
            if (_part == Part.Wait) _body.Tick(dt, _at, (_orb.Position - _at).sqrMagnitude > 1f ? Flat(_orb.Position - _at).normalized : Vector3.back);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Wait(float dt, Intent want)
        {
            Vector3 to = Flat(_orb.Position - _at);
            bool near = to.magnitude < Elder.Touch(_orb.Radius) + 2.5f;
            // Being bitten makes you let go of half of it.
            if (_orb.Bites != _bites) { _bites = _orb.Bites; _hold *= 0.5f; }
            bool hold = near && Ready && want.Swallow;
            if (near && !Ready) Hint = want.Swallow ? "not yet  ·  you would burst again" : "it is still breathing";
            else if (near && _hold > 0f) Hint = hold ? "hold on" : "do not let go";
            else if (near) Hint = Hands.Pad ? "hold RIGHT TRIGGER  ·  this time you can" : "hold LEFT MOUSE  ·  this time you can";
            else if (Ready && !near) Hint = "you are big enough now  ·  go back to it";

            _hold = Mathf.Clamp(_hold + (hold ? dt : -dt * 0.8f), 0f, HoldTime);
            float t = _hold / HoldTime, ease = t * t * (3f - 2f * t);
            _body.Shrink = Mathf.Lerp(1f, 0.3f, ease);
            _orb.Swell = Mathf.Lerp(1f, 1.7f, ease);
            if (hold)
            {
                _at = Vector3.MoveTowards(_at, Flat(_orb.Position), dt * 1.3f * t * to.magnitude);
                _struggle += dt;
                if (_struggle > 0.5f) { _struggle = 0f; Game.Shake(0.15f + 0.3f * t); Sfx.Bump(1f + 3f * t, 5f); }
            }
            else if (_hold <= 0f && to.magnitude < Elder.Touch(_orb.Radius) - 0.1f)
                _orb.Nudge(_at + (to.sqrMagnitude > 1e-3f ? to.normalized : Vector3.back) * (Elder.Touch(_orb.Radius) - 0.1f));
            if (_hold < HoldTime) return;

            _body.gameObject.SetActive(false);
            _meadow.Soothe();
            _meadow.Carry = null;
            _orb.Drag = Vector3.zero;
            _orb.Feed();
            Game.Shake(0.8f);
            Sfx.Gulp(4f, 1f);
            Go(Part.Dark);
        }

        /// <summary>Something small rolls out of the grass, the way you once did.</summary>
        void Arrive()
        {
            _child = new GameObject("Small one").AddComponent<ElderBody>();
            _child.Build(7);
            _child.Fill(1, 7);
            _child.Dress(0f);
            _child.Shrink = ChildSize;
            Vector3 ahead = Quaternion.Euler(0f, _eye.Yaw + 16f, 0f) * Vector3.forward;
            _childAt = Ground.Contain(Flat(_orb.Position) + ahead * 20f, 3f);
            _childFace = -ahead;
            Go(Part.Small);
        }

        void Child(float dt)
        {
            // It likes to stand where you can see it past yourself.
            Vector3 spot = Flat(Ground.Contain(Flat(_orb.Position) + Quaternion.Euler(0f, _eye.Yaw + 72f, 0f) * Vector3.forward * (_orb.Radius + 3.6f), 3f));
            Vector3 to = spot - _childAt;
            const float want = 0.6f;
            bool moving = to.magnitude > want;
            _childFace = Vector3.Slerp(_childFace, (moving ? to : Flat(_orb.Position) - _childAt).normalized, 1f - Mathf.Exp(-4f * dt)).normalized;
            if (moving) _childAt += to.normalized * (Mathf.Min(5.5f, (to.magnitude - want) * 2f + 0.4f) * dt);
            _child.Roll = to.magnitude > want + 1f ? 480f : 0f;
            _hop -= dt;
            if (_hop < 0f) { _hop = Random.Range(0.8f, 1.8f); _child.Jolt(0.09f); if (!moving) Sfx.Open(0.35f); }
            _child.Openness = _part == Part.Small && !moving ? 0.5f + 0.5f * Mathf.Sin(_clock * 3f) : 0f;
            _child.Tick(dt, _childAt, _childFace);
            if (_part != Part.Small) return;

            _orb.Mark = _child.Centre;
            _orb.MarkWidth = 90f;
            Small = _clock < 5f ? "something small is looking at you" : "";
            if (!moving || _clock > 8f) Hint = (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + "  ·  it is hungry";
            foreach (Meal m in _meadow.Meals)
            {
                if (m.SpatFor <= 0f || (m.Position - _child.Centre).magnitude > m.Size + 1.6f) continue;
                Fx.Puff(m.Position, Look.Of(m.Food.Kind), 16, 0.16f, 3f);
                _child.Take(m.Food.Kind);
                _meadow.Remove(m);
                Sfx.Gulp(0.5f, 0.4f);
                Sfx.Sting();
                _orb.Mark = null;
                Go(Part.Fed);
                return;
            }
        }

        void OnDestroy()
        {
            if (_body != null) Destroy(_body.gameObject);
            if (_child != null) Destroy(_child.gameObject);
        }

        /// <summary>The bot, once it is big enough.</summary>
        public Intent Think(Eye eye, float dt)
        {
            _now += dt;
            var i = new Intent();
            Vector3 goal = _part == Part.Wait ? _at : _child != null ? _childAt : _orb.Position, to = Flat(goal - _orb.Position);
            if (to.sqrMagnitude < 0.01f) return i;
            float turn = Mathf.DeltaAngle(eye.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            if (_part == Part.Wait) i.Look.x = Mathf.Clamp(turn, -200f * dt, 200f * dt);
            if (_part == Part.Wait)
            {
                bool near = to.magnitude < Elder.Touch(_orb.Radius) + 1.5f;
                i.Swallow = near;
                if (!near) i.Move = new Vector2(0f, 1f);
            }
            else if (_part == Part.Small && _clock > 9f && _now > _shotAt) { i.Spit = true; _shotAt = _now + 1.5f; }
            return i;
        }
    }
}
