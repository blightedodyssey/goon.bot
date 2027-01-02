using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gutrot
{
    /// <summary>Builds the clearing, runs each part in order every frame, and owns time.</summary>
    public sealed class Game : MonoBehaviour
    {
        const int DiveRooms = 6, DiveMeals = 8, HuntRooms = 7;
        static Game _it;
        static int _nextSeed;
        /// <summary>What goes with you through a burst.</summary>
        sealed class Life { public float Radius; public Power[] Kept = new Power[0]; public int Won, Bursts, Evening; public float Clock; public int[] Litter = new int[4]; }
        static Life _carry;
        Life _life;
        float _burst = -1f, _born;
        Prelude _prelude;
        Sky _sky;
        Finish _finish;
        Litter _litter;
        int _mates;
        Evening _evening;
        Hunger _hunger;
        static bool _storyTold, _fadeIn;

        Meadow _meadow;
        Orb _orb;
        Eye _eye;
        Hud _hud;
        Pilot _pilot;
        Dive _dive;
        Camera _cam;
        int _dives, _won, _fedAt;
        const float SafeLook = 3f;
        float _looked;
        string _save;
        float _saveIn = 20f, _back;
        bool _sure, _ended;
        bool _tamed;
        int _thrown;
        float _told;
        Power _gained;
        float _freeze, _finale = -1f, _moved;
        float _knock;
        bool _paused, _peeked, _held, _fresh;
        int _seed, _slice;
        int _width;

        public static void Freeze(float seconds) => _it._freeze = Mathf.Max(_it._freeze, seconds);
        public static void Shake(float amount) { if (_it._dive != null) _it._dive.Shake(amount); else _it._eye.Shake(amount); }

        void Awake()
        {
            _it = this;
            if (Arg("-dungeon", 0f) > 0f || Text("-dungeon") == "grey" || Text("-dungeon") == "walk" || DungeonHands.Text("-show") == "moves")
            {
                enabled = false;
                DungeonPlay.Begin();
                return;
            }
            _slice = (int)Arg("-slice", 99f);
            // Anything that sets up a test starts clean and leaves your own life alone.
            bool test = Showcase.Requested || Array.Exists(new[] { "-seed", "-pilot", "-slice", "-evening", "-size", "-rot", "-belly" }, a => Text(a) != null);
            _save = Arg("-save", test ? 0f : 1f) > 0f && _slice > 9 ? Text("-savefile") ?? System.IO.Path.Combine(Application.persistentDataPath, "life.json") : null;
            SaveFile old = _save != null && _carry == null ? SaveFile.Read(_save) : null;
            if (old != null)
            {
                _nextSeed = old.Seed;
                if (old.Eaten.Length == 0) { _carry = new Life { Radius = old.Base, Kept = old.Powers, Won = old.Won, Bursts = old.Bursts, Evening = old.Evening, Clock = old.Clock, Litter = old.Litter }; old = null; }
                _back = 4f;
                _storyTold = true;
            }
            int seed = _nextSeed != 0 ? _nextSeed : (int)Arg("-seed", Environment.TickCount & 0xffff);
            _seed = seed;
            UnityEngine.Random.InitState(seed);
            QualitySettings.vSyncCount = 1;

            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            _cam = cam;
            bool fresh = _carry == null;
            _life = _carry ?? new Life { Radius = Growth.StartRadius, Evening = Mathf.Clamp((int)Arg("-evening", 1f) - 1, 0, Evening.All.Length - 1) };
            _carry = null;
            if (old != null)
            {
                fresh = false;
                _life = new Life { Radius = old.Base, Won = old.Won, Bursts = old.Bursts, Evening = old.Evening, Clock = old.Clock, Litter = old.Litter };
                _dives = old.Dives;
                _fedAt = -old.Since;
            }
            _evening = Evening.All[_life.Evening];
            _hunger = new Hunger(_life.Evening, old != null ? old.Hunger : Arg("-hunger", 1f));
            Ground.Shift = _evening.Shift;
            Ground.Steep = _evening.Steep;
            Ground.Water = -99f;
            Look.Haze = _evening.Haze;
            Look.High = _evening.High;
            Look.Build(cam, transform);
            Look.SetRot(Arg("-rot", _evening.Rot));
            Fx.Build(transform);
            Sfx.Build(transform);
            if (Showcase.Begin(cam, transform)) { enabled = false; return; }
            _meadow = new GameObject("Meadow").AddComponent<Meadow>();
            float pilot = Arg("-pilot", 0f);
            bool prelude = _slice > 4 && !_storyTold && _life.Evening == 0 && Arg("-prelude", pilot > 0f ? 0f : 1f) > 0f;
            _meadow.Build(seed, _evening, prelude);
            _orb = new GameObject("Orb").AddComponent<Orb>();
            _orb.Build(_meadow, seed);
            _won = _life.Won;
            // Jumping straight to a later evening gives you what you would roughly have by then.
            if (fresh && _life.Evening > 0)
                for (int i = 0; i < _life.Evening + 1; i++) _orb.Powers.Add(new Power((FoodKind)((seed + i * 2) % 6), i < 2 ? Tier.Ripe : Tier.Rotten));
            if (old != null) _orb.Wake(old);
            else if (!fresh || _life.Evening > 0) _orb.Grow(_life.Radius, _life.Evening > 0 ? 3 : 0, _life.Kept);
            if (!prelude) { _sky = new GameObject("Sky").AddComponent<Sky>(); _sky.Build(_evening, _orb, _meadow, seed); }
            if (Arg("-size", 0f) > 0f) _orb.Grow(Arg("-size", 0f), 30);
            if (Arg("-belly", -1f) >= 0f) _orb.Fill((FoodKind)(int)Arg("-belly", 0f), 11);
            _orb.Fragile = Arg("-fragile", 0f) > 0f;
            if (prelude) { _prelude = new GameObject("Prelude").AddComponent<Prelude>(); _prelude.Build(_orb, _meadow, seed, Arg("-years", 0f) > 0f); }
            _eye = cam.gameObject.AddComponent<Eye>();
            _eye.Build(cam, _orb.Position);
            if (prelude) _eye.Back = 3.4f;
            if (_evening.Kin) { _finish = new GameObject("Finish").AddComponent<Finish>(); _finish.Build(_orb, _meadow, _eye, _evening, seed); }
            if (_slice > 11 && !prelude)
            {
                _mates = (int)Arg("-mates", 1f);
                _litter = new GameObject("Litter").AddComponent<Litter>();
                _litter.Build(_orb, _meadow, _life.Evening, _life.Litter, seed);
                _litter.Decided = Decided;
            }
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.Build(seed, _evening.Goal);

            if (pilot > 0f)
            {
                QualitySettings.vSyncCount = 0;
                _pilot = new Pilot(cam, _hud, Text("-shots"), pilot, Arg("-every", 2f), (int)Arg("-dives", 0f));
            }
            else Cursor.lockState = CursorLockMode.Locked;
        }

        static string Text(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        static float Arg(string name, float otherwise) =>
            float.TryParse(Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : otherwise;

        void Update()
        {
            float real = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            Intent want = _pilot == null ? Hands.Read() : _dive != null ? _dive.Think(real) : _prelude != null ? _prelude.Think(_eye, real) : _finish != null && _finish.Ready ? _finish.Think(_eye, real) : _pilot.Think(_orb, _meadow, _eye, real);
            if (_pilot != null && _litter != null && _mates > 0 && _dive == null && _finale < 0f && (_finish == null || !_finish.Ready)) want = _litter.Think(want, _eye, real, _mates);
            if (_pilot != null && Arg("-starve", 0f) > 0f && _meadow != null && Time.timeSinceLevelLoad > Arg("-starve", 0f)) want.Swallow = false; // For tests: watch the hunger.

            bool resting = _paused;
            if (want.Pause) SetPaused(!_paused);
            if (want.Restart && _paused && _save != null && _prelude == null && !_ended && !_sure) { _sure = true; want.Restart = false; }
            if (want.Restart && (_paused || _finale > 3f && Last || _finish != null && _finish.Over))
            {
                if (_save != null && _prelude == null) SaveFile.End(_save);
                Restart();
                return;
            }
            if (_finish != null && _finish.Over && !_ended) { _ended = true; if (_save != null) SaveFile.End(_save); }
            if (!_paused && (_saveIn -= real) < 0f) Save();
            // Holding swallow is how you play, so only a fresh press wakes the game up.
            if (_paused && want.Swallow && !_held && !want.Pause && Application.isFocused) SetPaused(false);
            _fresh = want.Swallow && !_held && !resting;
            _held = want.Swallow;
            if (Screen.width != _width) { _width = Screen.width; Look.FitResolution(); }

            if (_orb.HasBurst && _dive == null && !_paused) { Bursting(real); return; }

            bool finale = _finale >= 0f;
            if (finale) _finale += _paused || _dive != null ? 0f : real;
            else if (_orb.AteTooth) { _finale = 0f; _litter?.Settle(); Sfx.Sting(); }
            if (finale && _dive == null && !_tamed && !_paused && !_orb.HasBurst && Wakes && _finale > 4.6f)
            {
                _dive = Dive.Begin(_cam, _orb, _orb.Belly, _eye.Yaw, _seed * 31 + ++_dives, _won / 2 + _life.Evening, _orb.GoalRoom);
                Sfx.Snarl();
            }
            if (finale && _dive == null && (_finale < 6f || !Last)) { want = new Intent { Look = want.Look, Peek = _finale > 0.5f }; }
            if (_finale > 11f && !Last) { Onward(); return; }

            if (_finish != null) { _finish.Kept = Count(Fate.Kept); _finish.Eaten = Count(Fate.Eaten); }
            if (_finish != null && _finish.Still) want = new Intent { Look = want.Look };
            if (!_paused) _life.Clock += real;

            // One place decides how fast time runs.
            _freeze -= real;
            float speed = _paused ? 0f : _freeze > 0f ? 0.04f : finale && _finale < 1.2f ? 0.3f : _dive != null ? 1f : Mathf.Lerp(1f, 0.35f, _eye.Peek);
            Time.timeScale = speed;
            float dt = real * speed;

            if (!_paused && _dive != null) TickDive(real, dt, want);
            else if (!_paused && CanDive && want.Peek && want.Swallow && _fresh)
            {
                _dive = Dive.Begin(_cam, _orb, _orb.Belly, _eye.Yaw, _seed * 31 + ++_dives, _won / 2 + _life.Evening);
            }
            else if (!_paused)
            {
                _eye.Turn(want.Look);
                if (_prelude != null) _prelude.Push(dt); else if (_finish == null || !_finish.Done) _sky.Tick(dt);
                _orb.Fullness = _hunger.Level;
                _orb.Gnawing = _hunger.Gnawing;
                _orb.Tick(dt, want, _eye.Yaw, _eye.Peek);
                Knock(dt);
                // Swallowing still counts while you look inside. The clock does not.
                FeedHunger(_prelude != null || _finale >= 0f || _eye.Peek > 0f || _finish != null && _finish.Done ? 0f : dt);
                if (_prelude != null) _prelude.Tick(dt, real, want);
                if (_finish != null) { _finish.Tick(dt, want, Score()); _eye.Back = Mathf.MoveTowards(_eye.Back, _finish.Done && _finish.Still ? 2.5f : 0f, real); }
                if (_litter != null)
                {
                    _litter.Lit(_sky == null || !_evening.Lamp || _sky.Bright);
                    _litter.Tick(dt, want, _orb.Map.Rooms.Count, !_evening.Lamp || _sky != null && _sky.Bright, _finale < 0f && _eye.Peek < 0.4f);
                }
                _meadow.Menace = _slice < 4 || _prelude != null || _finish != null && _finish.Done || _finale >= 0f || _orb.Map.Rooms.Count < HuntRooms && _dives == 0 ? 0 : _evening.Hunters + (_orb.Radius > 1.3f ? 1 : 0);
                // A look inside is safe for a moment, not a place to hide.
                _looked = Mathf.Clamp(_looked + (_eye.Peek > 0.4f ? real : -0.5f * real), 0f, SafeLook + 1f);
                _meadow.Hold = _eye.Peek > 0.4f && _looked < SafeLook;
                _meadow.Lit = _sky != null && _sky.Bright;
                _meadow.Jaw = _orb.Radius * _orb.Powers.Jaw;
                if (_sky != null) _sky.Giant = _finish != null && !_finish.Done ? _finish.At : (Vector3?)null;
                _meadow.Tick(dt, _orb.Position, _orb.Velocity, _orb.Radius, _orb.TopSpeed, _orb.Radius * Growth.Fits);
                _eye.Tick(real, _orb, want.Peek);
                _moved += want.Move.magnitude * real;
                _peeked |= _eye.Peek > 0.9f;
            }
            Sfx.Hum(_orb.Map, _dive != null ? 1f : _eye.Peek);
            DrawHud(real);
        }

        /// <summary>Passed 0 while you look inside, in the opening, during a finale, and after the ending begins.</summary>
        void FeedHunger(float dt)
        {
            if (_pilot != null && Arg("-starve", 0f) > 0f && Time.frameCount % 300 == 0) Debug.Log($"PILOT: hunger {_hunger.Level:0.00} at {Time.timeSinceLevelLoad:0.0}, bit {_orb.Bit:0.00}, peek {_eye.Peek:0.00}, dt {dt:0.000}, meals {_orb.Map.Meals}");
            switch (_hunger.Tick(dt, _orb.Bit, _orb.Radius, _orb.BitAgain, _orb.Map.Meals, _orb.PetalCount))
            {
                case HungerEvent.Warn: Sfx.Tick(1f); break;
                case HungerEvent.GnawMeal: if (_pilot != null) Debug.Log($"PILOT: gnawed at {Time.timeSinceLevelLoad:0}, {_orb.Map.Meals} meals, {_orb.PetalCount} petals"); _orb.Gnaw(); Sfx.Chomp(_orb.Radius); Shake(0.4f); break;
                case HungerEvent.GnawPetal: _orb.Wilt(); Sfx.Chomp(_orb.Radius); Shake(0.45f); break;
                case HungerEvent.Starved: _orb.Burst(); break;
            }
            _orb.Fullness = _hunger.Level;
            _orb.Gnawing = _hunger.Gnawing;
        }

        /// <summary>Nobody finds the way down by reading. Until you have been inside once, your belly knocks.</summary>
        bool Called => _slice > 1 && _dives == 0 && _prelude == null && _finale < 0f && _orb.Map.Rooms.Count >= DiveRooms;

        void Knock(float dt)
        {
            if (!Called || (_knock -= dt) > 0f) return;
            _knock = 2.4f;
            _orb.Stir();
        }

        string Way(Vector3 to)
        {
            Vector3 d = to - _orb.Position;
            float a = Mathf.DeltaAngle(_eye.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            return Mathf.Abs(a) < 35f ? "straight ahead" : Mathf.Abs(a) > 130f ? "behind you" : a < 0f ? "to your left" : "to your right";
        }

        /// <summary>A belly you have beaten is the same belly until you eat more.</summary>
        bool Digesting => _dives > 0 && _orb.Fresh < _fedAt + DiveMeals;
        bool CanDive => !Digesting && _slice > 1 && _prelude == null && (_finish == null || !_finish.Done) && _finale < 0f && _eye.Peek > 0.9f && _orb.Map.Rooms.Count >= DiveRooms;

        void TickDive(float real, float dt, Intent want)
        {
            _dive.Tick(real, dt, want);
            if (!_dive.Done) return;
            if (_finale >= 0f) { Boss(); return; }
            _orb.Spare(2.5f);
            _fedAt = _orb.Fresh;
            if (_dive.Won)
            {
                DiveRun run = _dive.Run;
                var luck = new System.Random(_seed * 17 + _dives);
                // Whoever has eaten hunters may come out with their hunger.
                FoodKind kind = _orb.AteHunters > 0 && luck.NextDouble() < 0.3 ? FoodKind.OldTooth : run.Plan.Heart.Kind;
                _gained = Power.Roll(luck, kind, run.Plan.Rooms.Length, run.Petals, _won++);
                if (_slice > 2) _gained = _orb.Digest(_gained); else _orb.Feed();
                _told = 4.5f;
                Sfx.Sting();
            }
            else if (_dive.Run.Petals == 0) _orb.Bruise();
            _pilot?.Dived(_dive, _orb);
            Destroy(_dive.gameObject);
            _dive = null;
            Save();
        }

        /// <summary>Where you are, if this is a moment you could come back to.</summary>
        void Save(bool force = false)
        {
            _saveIn = 20f;
            if (_save == null || _ended || _prelude != null || _dive != null || _burst >= 0f || _orb.HasBurst || _finish != null && _finish.Done) return;
            if (!force && (_finale >= 0f || _orb.Map.Meals == 0)) return;
            var s = new SaveFile { Evening = _life.Evening, Won = _won, Bursts = _life.Bursts, Dives = _dives, Clock = _life.Clock, Base = _life.Radius, Radius = _orb.Radius, Seed = _seed, Since = Mathf.Clamp(_orb.Fresh - _fedAt, 0, 1000), Hunger = _hunger.Level };
            s.Litter = _life.Litter;
            s.Powers = System.Linq.Enumerable.ToArray(_orb.Powers.Held);
            s.Eaten = _orb.Map.Eaten;
            s.Write(_save);
        }

        /// <summary>The next life starts in a world nobody has seen yet.</summary>
        void Save(Life l)
        {
            if (_save != null) new SaveFile { Evening = l.Evening, Won = l.Won, Bursts = l.Bursts, Clock = l.Clock, Base = l.Radius, Radius = l.Radius, Powers = l.Kept, Litter = l.Litter }.Write(_save);
        }

        /// <summary>Since slice 9 an old one is not beaten when it is swallowed.</summary>
        bool Wakes => _slice > 8 && !_evening.Kin && _orb.GoalRoom != null;

        /// <summary>It threw you out once: go back in. Twice, and you burst.</summary>
        void Boss()
        {
            _pilot?.Dived(_dive, _orb);
            if (_dive.Won)
            {
                _tamed = true;
                _finale = 2f;
                _won++;
                _gained = _orb.Digest(new Power(_evening.Kind, _dive.Run.Petals > 4 ? Tier.Hallowed : Tier.Rotten));
                _told = 4.5f;
                Sfx.Sting();
                // Beaten is beaten, even if you quit before the next evening comes.
                if (!Last) Save(Next());
            }
            else if (++_thrown > 1) _orb.Burst();
            else _finale = 1.5f;
            Destroy(_dive.gameObject);
            _dive = null;
        }

        /// <summary>Kept or eaten. Either way the world remembers it.</summary>
        void Decided(int which, Fate fate)
        {
            _life.Litter[which] = (int)fate;
            if (fate == Fate.Eaten)
            {
                _orb.Feed();
                _gained = _orb.Digest(new Power(_evening.Kind, Tier.Hallowed));
                _told = 4.5f;
            }
            Save(true);
        }

        int Count(Fate fate) { int n = 0; foreach (int f in _life.Litter) if (f == (int)fate) n++; return n; }

        bool Last => _life.Evening == Evening.All.Length - 1 || _slice < 6;

        Life Next() => new Life { Radius = Growth.StartRadius * 1.1f, Kept = System.Linq.Enumerable.ToArray(_orb.Powers.Held), Won = _won, Bursts = _life.Bursts, Clock = _life.Clock, Evening = _life.Evening + 1, Litter = _life.Litter };

        /// <summary>The old one is eaten. The world you ate becomes the ground of the next one, and you are small on it.</summary>
        void Onward()
        {
            _carry = Next();
            Save(_carry);
            _pilot?.NextLife();
            Restart();
        }

        string Score() => $"{Mathf.CeilToInt(_life.Clock / 60f)} min  ·  burst {_life.Bursts} times  ·  {_won} hearts{(_slice > 11 ? $"  ·  {Count(Fate.Kept)} of 4 came with you" : "")}";

        void DrawHud(float real)
        {
            string hint = "", big = "", small = "";
            _hud.Tint(Look.Butter);
            _hud.List(Held());
            _born += real;
            _hud.Cover(_prelude != null ? _prelude.Cover : _fadeIn ? 1f - Mathf.Clamp01(_born / 1.5f) : 0f);
            if (_finale > 5f && !Last) _hud.Cover(Mathf.Clamp01((_finale - 5f) / 1.5f));
            if (_finish != null && _finish.Cover > 0f) _hud.Cover(_finish.Cover);
            bool bigEnough = _meadow.Goal != null && _orb.Powers.CanSwallow(_orb.Radius, _meadow.Goal.Size);
            if (_paused) { big = "resting"; small = Hands.Pad ? "START: keep eating  ·  SELECT: new world" : "Esc or click: keep eating  ·  R: new world  ·  F10: quit"; if (_save != null && _prelude == null) small = (_sure ? (Hands.Pad ? "SELECT" : "R") + " again: lose all of this and start over" : "saved  ·  " + small.Replace("new world", "start over")); if (_prelude != null) small = Hands.Pad ? "START: go on  ·  SELECT: skip the opening" : "Esc or click: go on  ·  R: skip the opening  ·  F10: quit"; }
            else if (_prelude != null) { hint = _prelude.Hint; big = _prelude.Big; small = _prelude.Small; }
            else if (_dive != null) hint = _dive.Hint;
            else if (_finish != null && _finish.Done) { hint = _finish.Hint; big = _finish.Big; small = _finish.Small; }
            else if (_back > 0f) { _back -= real; big = _evening.Name; small = "you are still here  ·  and still hungry"; }
            else if (_litter != null && _litter.Big != "" && _finale < 0f) { big = _litter.Big; small = _litter.Small; }
            else if (_told > 0f) { _told -= real; Hail(out big, out small); }
            else if (_finale > 7f && !Last) { big = Evening.All[_life.Evening + 1].Name; small = _finale > 8f ? Evening.All[_life.Evening + 1].Line : ""; }
            else if (Wakes && !_tamed && _finale > (_thrown > 0 ? 1.6f : 3.2f)) { big = _thrown > 0 ? "Once more." : "It is awake in there."; small = _thrown > 0 ? "lose again and you burst" : ""; }
            else if (_finale > 2f && _finale < 6f) { big = "It fits."; small = $"{_orb.Map.Rooms.Count} rooms now live in you"; }
            else if (_finale >= 6f && Last) hint = Hands.Pad ? "SELECT: start again in a new world" : "R: start again in a new world";
            else if (_finish != null && _finish.Hint != "" && !_sky.Urgent) hint = _finish.Hint;
            else if (_litter != null && _litter.Hint != "" && !(_sky != null && _sky.Urgent)) hint = _litter.Hint;
            else if (_hunger.Empty && !(_sky != null && _sky.Urgent)) hint = "your belly is eating you  ·  swallow something";
            else if (_sky != null && _sky.Hint != "") hint = _sky.Hint;
            else if (_life.Evening == 0 && _moved < 1.2f) hint = Hands.Pad ? "LEFT STICK to drift  ·  RIGHT STICK to look" : "W A S D to drift  ·  mouse to look";
            else if (_life.Evening == 0 && _orb.Swallowed < 3) hint = Hands.Pad ? "hold RIGHT TRIGGER to turn inside out" : "hold LEFT MOUSE to turn inside out";
            else if (_meadow.Turned == 1 && _orb.Bites < 2 && Hunted()) hint = (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit at it  ·  then swallow it while it is limp";
            else if (Called && _eye.Peek < 0.5f) hint = Hands.Pad ? "something is moving inside you  ·  hold LEFT BUMPER" : "something is moving inside you  ·  hold TAB";
            else if (bigEnough && _eye.Peek < 0.5f) hint = $"{_evening.Goal} fits now  ·  {Way(_meadow.Goal.Position)}" + (_evening.Tough > 0 ? ", and it will fight" : "");
            else if (_orb.Map.Rooms.Count > 4 && !_peeked) hint = Hands.Pad ? "hold LEFT BUMPER to look inside yourself" : "hold TAB to look inside yourself";
            else if (_eye.Peek > 0.5f && Digesting) hint = "still digesting  ·  eat more before you go back down";
            else if (_eye.Peek > 0.5f && _slice > 1 && _orb.Map.Rooms.Count >= DiveRooms) hint = Hands.Pad ? "RIGHT TRIGGER to fall in and find it" : "LEFT MOUSE to fall in and find it";
            else if (_orb.Spat == 0 && _orb.Swallowed > 8 || _orb.PodsOpened == 0 && NearPod()) hint = (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit your last meal  ·  sealed pods burst";

            BossRule boss = _dive != null ? _dive.Boss : null;
            _hud.Bar(boss != null ? _evening.Goal : null);
            if (boss != null && !boss.Solved) { _hud.Tick(real, hint, boss.Left * 0.999f, big, small, _paused); return; }

            float from = Growth.StartRadius, to = _evening.GoalSize / Growth.Fits / _orb.Powers.Jaw;
            _hud.Tick(real, hint, _dive != null || _prelude != null || _finish != null && _finish.Done ? -1f : (_orb.Radius - from) / (to - from), big, small, _paused);
        }

        /// <summary>You come apart, slowly, and watch it. Then the world is another one.</summary>
        void Bursting(float real)
        {
            if (_burst < 0f)
            {
                _burst = 0f;
                _life.Bursts++;
                _life.Radius = Growth.LastStage(Mathf.Max(_orb.Peak, _life.Radius));
                Power? one = _orb.Powers.KeepOne(new System.Random(_seed * 13 + _life.Bursts));
                _life.Kept = one.HasValue ? new[] { one.Value } : new Power[0];
                _life.Won = _won;
                if (_prelude == null) Save(_life);
                Debug.Log($"PILOT: burst {_life.Bursts}, back to {_life.Radius:0.00}, kept {(_life.Kept.Length > 0 ? _life.Kept[0].Tier + " " + _life.Kept[0].Name : "nothing")}");
            }
            _burst += real;
            _freeze -= real;
            float speed = _freeze > 0f ? 0.02f : Mathf.Lerp(0.25f, 1f, _burst / 2f);
            Time.timeScale = speed;
            _orb.Tick(real * speed, new Intent(), _eye.Yaw, 0f);
            if (_prelude != null) _prelude.Lost(real * speed);
            _eye.Turn(new Vector2(real * 14f, 0f));
            _eye.Tick(real, _orb, false);
            _hud.Cover(Mathf.InverseLerp(2.4f, 3.4f, _burst));
            string big = _burst < 3.2f ? "" : _life.Kept.Length > 0 ? _life.Kept[0].Name : "Nothing stayed.";
            string small = _burst < 3.2f ? "" : _life.Kept.Length > 0 ? $"{_life.Kept[0].Tier.ToString().ToLowerInvariant()}  ·  this stays with you" : "but you are still hungry";
            if (_prelude != null)
            {
                big = _burst < 3.2f ? "" : _prelude.Held ? "Too much to hold." : "It held you to the end.";
                small = _burst < 5f ? "" : "one small piece of you rolled away into the grass";
                _life.Kept = new Power[0];
            }
            _hud.Tint(_life.Kept.Length > 0 ? Beads.Of(_life.Kept[0].Tier) : Look.Bone);
            _hud.Tick(real, "", -1f, big, small, false);
            if (_burst < (_prelude != null ? 8.5f : 6f)) return;
            if (_prelude == null) _carry = _life;
            _pilot?.NextLife();
            Restart();
        }

        void Hail(out string big, out string small)
        {
            big = "Digested.";
            small = "";
            if (_slice < 3) return;
            big = _gained.Name;
            small = $"{_gained.Tier.ToString().ToLowerInvariant()}  ·  {_gained.Says}";
            _hud.Tint(Beads.Of(_gained.Tier));
        }

        /// <summary>What you hold, listed while you look inside yourself.</summary>
        string Held()
        {
            if (_eye.Peek < 0.5f || _dive != null) return "";
            var lines = new System.Text.StringBuilder();
            foreach (Power p in _orb.Powers.Held) lines.Append($"{p.Tier.ToString().ToLowerInvariant()} {p.Name}: {p.Says}\n");
            return lines.ToString();
        }

        bool Hunted()
        {
            foreach (Meal m in _meadow.Meals) if (m.Hunt != null) return true;
            return false;
        }

        bool NearPod()
        {
            foreach (Meal m in _meadow.Meals)
                if (m.IsPod && (m.Position - _orb.Position).magnitude < _orb.Radius * 6f + 3f) return true;
            return false;
        }

        void LateUpdate()
        {
            if (_pilot != null && _pilot.After(_orb)) Application.Quit();
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f10Key.wasPressedThisFrame) Application.Quit();
        }

        void OnApplicationQuit() { if (_orb != null) Save(); }
        void OnApplicationFocus(bool focused) { if (!focused && _pilot == null && _orb != null) SetPaused(true); }

        void SetPaused(bool paused)
        {
            _paused = paused;
            _sure = false;
            if (paused) Save();
            AudioListener.pause = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        }

        void Restart()
        {
            _storyTold = true;
            _fadeIn = _prelude != null || _burst >= 0f || _carry != null;
            _nextSeed = UnityEngine.Random.Range(1, 65536);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
        }
    }
}
