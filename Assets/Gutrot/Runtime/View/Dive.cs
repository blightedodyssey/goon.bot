using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>One whole dive, from the skin closing over the camera to being spat back out. The meadow waits while it runs.</summary>
    public sealed class Dive : MonoBehaviour
    {
        enum Stage { In, Drop, Inside, Rise, Out, Done }

        Stage _stage;
        float _clock, _played;
        Camera _cam;
        Orb _orb;
        DiveFall _fall;
        DiveLight _light;
        DiveWorld _world;
        DiveEye _eye;
        DivePilot _pilot;
        bool _won, _spat;
        int _hits;
        float _hurtAt;
        DiveRun _run;
        int _phase = -1;
        float _knows;

        public bool Done => _stage == Stage.Done;
        public bool Won => _won;
        public DiveRun Run => _run;

        /// <summary>Call from Game while nothing else moves the camera. Needs at least one room in the belly.</summary>
        public static Dive Begin(Camera cam, Orb orb, BellyView belly, float yaw, int seed, int harder, Room boss = null)
        {
            var d = new GameObject("Dive").AddComponent<Dive>();
            d._cam = cam;
            d._orb = orb;
            d._fall = new DiveFall(cam, orb, belly, yaw);
            d._world = new GameObject("Dive world").AddComponent<DiveWorld>();
            d._world.Build(orb.Map, orb.Powers, seed, harder, d._fall.Yaw, boss);
            d._run = d._world.Run;
            d._eye = new DiveEye(cam, d._world.Run.Plan, DiveWorld.Origin, d._world.Run.Plan.StartPoint, d._fall.Yaw);
            Sfx.Open(orb.Radius * 2f);
            return d;
        }

        public void Shake(float amount) => _eye.Shake(amount);

        /// <summary>The bot's buttons. Use it in place of Hands.Read while a pilot is playing.</summary>
        public Intent Think(float dt)
        {
            if (_stage != Stage.Inside) return new Intent();
            _pilot ??= new DivePilot(_world.Run);
            return _pilot.Think(_eye.Yaw, dt);
        }

        /// <summary>Real is this frame's time, dt is the same after freezes.</summary>
        public void Tick(float real, float dt, Intent want)
        {
            _clock += _stage == Stage.Inside ? dt : real;
            switch (_stage)
            {
                case Stage.In:
                    bool ready = _world.Grow(3);
                    _fall.Outside(Mathf.Clamp01(_clock / DiveFall.InTime));
                    if (_clock < DiveFall.InTime) break;
                    if (!ready) _world.Grow(int.MaxValue);
                    _light = new DiveLight();
                    Sfx.Gulp(_orb.Radius * 1.5f, 1f);
                    Go(Stage.Drop);
                    Drop(real, 0f);
                    break;

                case Stage.Drop:
                    float u = Mathf.Clamp01(_clock / DiveFall.DropTime);
                    Drop(real, u);
                    if (u >= 1f) Go(Stage.Inside);
                    break;

                case Stage.Inside:
                    _played += dt;
                    if (Boss != null)
                    {
                        if (_phase != Boss.Phase) { if (_phase >= 0) { Sfx.Snarl(); Game.Shake(0.6f); } _phase = Boss.Phase; _knows = 0f; }
                        _knows += dt;
                    }
                    _eye.Turn(want.Look);
                    _world.Tick(dt, want, _eye.Yaw);
                    _eye.Tick(real, _world.Run);
                    _world.Light(_light, dt, 1f);
                    if (!_world.Leave) break;
                    _won = _world.Won;
                    Sfx.Open(1.5f);
                    Go(Stage.Rise);
                    break;

                case Stage.Rise:
                    float up = Mathf.Clamp01(_clock / DiveFall.RiseTime);
                    _world.Rise(real, up);
                    _fall.Inside(1f - up, _eye, _world.Run.Plan);
                    _world.Light(_light, real, 1f - up);
                    if (up < 1f) break;
                    _light.Restore();
                    _light = null;
                    Destroy(_world.gameObject);
                    Go(Stage.Out);
                    _fall.Outside(1f);
                    break;

                case Stage.Out:
                    float back = Mathf.Clamp01(_clock / DiveFall.OutTime);
                    _fall.Outside(1f - back);
                    if (back < 1f) break;
                    Sfx.Spit(_orb.Radius);
                    Fx.Puff(_orb.Position + _orb.Face * _orb.Radius, _won ? Look.Honey : Look.Skin, _won ? 34 : 14, _orb.Radius * 0.16f, 5f);
                    Go(Stage.Done);
                    break;
            }
        }

        void Drop(float dt, float u)
        {
            _world.Fall(dt, u);
            _fall.Inside(u, _eye, _world.Run.Plan);
            _world.Light(_light, dt, u * u);
        }

        void Go(Stage next) { _stage = next; _clock = 0f; }

        /// <summary>The old one you are fighting, or null.</summary>
        public BossRule Boss => _stage == Stage.Inside && _run.Room.IsHeart ? _run.RuleOf(_run.Room) as BossRule : null;

        static readonly HashSet<System.Type> Known = new HashSet<System.Type>();

        /// <summary>One line in a kind of room you have not finished yet.</summary>
        static string Guest(RoomRule rule)
        {
            if (rule.Fuse > 0f) return "spit it out!";
            if (rule.Solved && (rule is TidebellRule || rule is SneezelRule || rule is HushmothRule)) Known.Add(rule.GetType());
            if (Known.Contains(rule.GetType())) return "";
            switch (rule)
            {
                case TidebellRule t: return t.Next < 0 ? "listen" : "now you  ·  touch them in the same order";
                case SneezelRule _: return "swallow one  ·  spit it at a crust before it goes off";
                case HushmothRule _: return "they only move while you move  ·  swallow the three lights";
                default: return "";
            }
        }

        /// <summary>As few words as the meadow uses.</summary>
        public string Hint
        {
            get
            {
                if (_stage != Stage.Inside) return "";
                if (_world.Won) return "";
                DiveRun run = _world.Run;
                _spat |= run.Shots.Count > 0;
                if (run.Petals == 0) return "no petals left to hold on with";
                if (run.Hits != _hits) { _hits = run.Hits; _hurtAt = _played; }
                if (_hits > 0 && _played - _hurtAt < 1.6f) return run.Petals == 1 ? "one petal left" : $"{run.Petals} petals left";
                if (run.Room.IsHeart && run.RuleOf(run.Room).Solved) return "swallow the heart";
                if (Boss != null) return _phase == Boss.Phase && _knows > 9f ? "" : Boss.Says;
                string guest = Guest(run.RuleOf(run.Room));
                if (guest != "") return guest;
                if (run.Held.Count > 0 && !_spat && _played > 6f) return (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit it back";
                if (_played < 6f) return run.Plan.Heart.Boss ? "it is awake in here  ·  follow the lit vein" : "follow the lit vein to the heart";
                return _played > 25f && _played < 32f && !run.Plan.Heart.Boss ? (Hands.Pad ? "hold LEFT BUMPER" : "hold TAB") + " to climb back out" : "";
            }
        }

        void OnDestroy()
        {
            _light?.Restore();
            _fall?.End();
            if (_world != null) Destroy(_world.gameObject);
        }
    }
}
