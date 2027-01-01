using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gutrot
{
    /// <summary>Builds the clearing, runs each part in order every frame, and owns time.</summary>
    public sealed class Game : MonoBehaviour
    {
        const int DiveRooms = 6, HuntRooms = 7;
        static Game _it;
        static int _nextSeed;
        /// <summary>What goes with you through a burst.</summary>
        sealed class Life { public float Radius; public Power? Kept; public int Won, Bursts; }
        static Life _carry;
        Life _life;
        float _burst = -1f, _born;
        Prelude _prelude;
        static bool _storyTold, _fadeIn;

        Meadow _meadow;
        Orb _orb;
        Eye _eye;
        Hud _hud;
        Pilot _pilot;
        Dive _dive;
        Camera _cam;
        int _dives, _won;
        float _told;
        Power _gained;
        float _freeze, _finale = -1f, _moved;
        bool _paused, _peeked, _held, _fresh;
        int _seed, _slice;
        int _width;

        public static void Freeze(float seconds) => _it._freeze = Mathf.Max(_it._freeze, seconds);
        public static void Shake(float amount) { if (_it._dive != null) _it._dive.Shake(amount); else _it._eye.Shake(amount); }

        void Awake()
        {
            _it = this;
            int seed = _nextSeed != 0 ? _nextSeed : (int)Arg("-seed", Environment.TickCount & 0xffff);
            _seed = seed;
            _slice = (int)Arg("-slice", 99f);
            UnityEngine.Random.InitState(seed);
            QualitySettings.vSyncCount = 1;

            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            _cam = cam;
            Look.Build(cam, transform);
            Look.SetRot(Arg("-rot", 0f));
            Fx.Build(transform);
            Sfx.Build(transform);
            _meadow = new GameObject("Meadow").AddComponent<Meadow>();
            float pilot = Arg("-pilot", 0f);
            bool prelude = _slice > 4 && !_storyTold && Arg("-prelude", pilot > 0f ? 0f : 1f) > 0f;
            _meadow.Build(seed, prelude);
            _orb = new GameObject("Orb").AddComponent<Orb>();
            _orb.Build(_meadow, seed);
            _life = _carry ?? new Life { Radius = Growth.StartRadius };
            _carry = null;
            _won = _life.Won;
            if (_life.Bursts > 0) _orb.Reborn(_life.Radius, _life.Kept);
            _orb.Fragile = Arg("-fragile", 0f) > 0f;
            if (prelude) { _prelude = new GameObject("Prelude").AddComponent<Prelude>(); _prelude.Build(_orb, _meadow, seed, Arg("-years", 0f) > 0f); }
            _eye = cam.gameObject.AddComponent<Eye>();
            _eye.Build(cam, _orb.Position);
            if (prelude) _eye.Back = 3.4f;
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.Build(seed);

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
            Intent want = _pilot == null ? Hands.Read() : _dive != null ? _dive.Think(real) : _prelude != null ? _prelude.Think(_eye, real) : _pilot.Think(_orb, _meadow, _eye, real);

            bool resting = _paused;
            if (want.Pause) SetPaused(!_paused);
            if (want.Restart && (_paused || _finale > 3f)) { Restart(); return; }
            // Holding swallow is how you play, so only a fresh press wakes the game up.
            if (_paused && want.Swallow && !_held && !want.Pause && Application.isFocused) SetPaused(false);
            _fresh = want.Swallow && !_held && !resting;
            _held = want.Swallow;
            if (Screen.width != _width) { _width = Screen.width; Look.FitResolution(); }

            if (_orb.HasBurst && _dive == null && !_paused) { Bursting(real); return; }

            bool finale = _finale >= 0f;
            if (finale) _finale += _paused ? 0f : real;
            else if (_orb.AteTooth) { _finale = 0f; Sfx.Sting(); }
            if (finale && _finale < 6f) { want = new Intent { Look = want.Look, Peek = _finale > 0.5f }; }

            // One place decides how fast time runs.
            _freeze -= real;
            float speed = _paused ? 0f : _freeze > 0f ? 0.04f : finale && _finale < 1.2f ? 0.3f : _dive != null ? 1f : Mathf.Lerp(1f, 0.35f, _eye.Peek);
            Time.timeScale = speed;
            float dt = real * speed;

            if (!_paused && _dive != null) TickDive(real, dt, want);
            else if (!_paused && CanDive && want.Swallow && _fresh)
            {
                _dive = Dive.Begin(_cam, _orb, _orb.Belly, _eye.Yaw, _seed * 31 + ++_dives, _won / 2);
            }
            else if (!_paused)
            {
                _eye.Turn(want.Look);
                if (_prelude != null) _prelude.Push(dt);
                _orb.Tick(dt, want, _eye.Yaw, _eye.Peek);
                if (_prelude != null) _prelude.Tick(dt, real, want);
                _meadow.Menace = _slice < 4 || _prelude != null || _finale >= 0f || _orb.Map.Rooms.Count < HuntRooms && _dives == 0 ? 0 : 1 + (_orb.Radius > 1f ? 1 : 0) + (_orb.Radius > 1.6f ? 1 : 0);
                _meadow.Hold = _eye.Peek > 0.4f;
                _meadow.Tick(dt, _orb.Position, _orb.Velocity, _orb.Radius, _orb.TopSpeed, _orb.Radius * Growth.Fits);
                _eye.Tick(real, _orb, want.Peek);
                _moved += want.Move.magnitude * real;
                _peeked |= _eye.Peek > 0.9f;
            }
            Sfx.Hum(_orb.Map, _dive != null ? 1f : _eye.Peek);
            DrawHud(real);
        }

        /// <summary>"-slice 1" plays the first slice as it was, without the dive.</summary>
        bool CanDive => _slice > 1 && _prelude == null && _finale < 0f && _eye.Peek > 0.9f && _orb.Map.Rooms.Count >= DiveRooms;

        void TickDive(float real, float dt, Intent want)
        {
            _dive.Tick(real, dt, want);
            if (!_dive.Done) return;
            _orb.Spare(2.5f);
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
        }

        void DrawHud(float real)
        {
            string hint = "", big = "", small = "";
            _hud.Tint(Look.Butter);
            _hud.List(Held());
            _born += real;
            _hud.Cover(_prelude != null ? _prelude.Cover : _fadeIn ? 1f - Mathf.Clamp01(_born / 1.5f) : 0f);
            bool bigEnough = _orb.Powers.CanSwallow(_orb.Radius, Meadow.ToothSize);
            if (_paused) { big = "resting"; small = Hands.Pad ? "START: keep eating  ·  SELECT: new world" : "Esc or click: keep eating  ·  R: new world  ·  F10: quit"; if (_prelude != null) small = Hands.Pad ? "START: go on  ·  SELECT: skip the opening" : "Esc or click: go on  ·  R: skip the opening  ·  F10: quit"; }
            else if (_prelude != null) { hint = _prelude.Hint; big = _prelude.Big; small = _prelude.Small; }
            else if (_dive != null) hint = _dive.Hint;
            else if (_told > 0f) { _told -= real; Hail(out big, out small); }
            else if (_finale > 2f && _finale < 6f) { big = "It fits."; small = $"{_orb.Map.Rooms.Count} rooms now live in you"; }
            else if (_finale >= 6f) hint = Hands.Pad ? "SELECT: start again in a new world" : "R: start again in a new world";
            else if (_moved < 1.2f) hint = Hands.Pad ? "LEFT STICK to drift  ·  RIGHT STICK to look" : "W A S D to drift  ·  mouse to look";
            else if (_orb.Swallowed < 3) hint = Hands.Pad ? "hold RIGHT TRIGGER to turn inside out" : "hold LEFT MOUSE to turn inside out";
            else if (_meadow.Turned == 1 && _orb.Bites < 2 && Hunted()) hint = (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit at it  ·  then swallow it while it is limp";
            else if (_orb.Map.Rooms.Count > 4 && !_peeked) hint = Hands.Pad ? "hold LEFT BUMPER to look inside yourself" : "hold TAB to look inside yourself";
            else if (_eye.Peek > 0.5f && _slice > 1 && _orb.Map.Rooms.Count >= DiveRooms) hint = Hands.Pad ? "RIGHT TRIGGER to fall in" : "LEFT MOUSE to fall in";
            else if (_slice > 1 && _dives == 0 && _orb.Map.Rooms.Count > 11) hint = "there is a way down into yourself";
            else if (_orb.Spat == 0 && _orb.Swallowed > 8 || _orb.PodsOpened == 0 && NearPod()) hint = (Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE") + " to spit your last meal  ·  sealed pods burst";
            else if (bigEnough) hint = "the Old Tooth fits now";

            float from = Growth.StartRadius, to = Meadow.ToothSize / _orb.Powers.Jaw;
            _hud.Tick(real, hint, _dive != null || _prelude != null ? -1f : (_orb.Radius - from) / (to - from), big, small, _paused);
        }

        /// <summary>You come apart, slowly, and watch it. Then the world is another one.</summary>
        void Bursting(float real)
        {
            if (_burst < 0f)
            {
                _burst = 0f;
                _life.Bursts++;
                _life.Radius = Growth.LastStage(Mathf.Max(_orb.Peak, _life.Radius));
                _life.Kept = _orb.Powers.KeepOne(new System.Random(_seed * 13 + _life.Bursts));
                _life.Won = _won;
                Debug.Log($"PILOT: burst {_life.Bursts}, back to {_life.Radius:0.00}, kept {(_life.Kept.HasValue ? _life.Kept.Value.Tier + " " + _life.Kept.Value.Name : "nothing")}");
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
            string big = _burst < 3.2f ? "" : _life.Kept.HasValue ? _life.Kept.Value.Name : "Nothing stayed.";
            string small = _burst < 3.2f ? "" : _life.Kept.HasValue ? $"{_life.Kept.Value.Tier.ToString().ToLowerInvariant()}  ·  this stays with you" : "but you are still hungry";
            if (_prelude != null)
            {
                big = _burst < 3.2f ? "" : _prelude.Held ? "Too much to hold." : "It held you to the end.";
                small = _burst < 5f ? "" : "one small piece of you rolled away into the grass";
                _life.Kept = null;
            }
            _hud.Tint(_life.Kept.HasValue ? Beads.Of(_life.Kept.Value.Tier) : Look.Bone);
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

        void OnApplicationFocus(bool focused) { if (!focused && _pilot == null && _orb != null) SetPaused(true); }

        void SetPaused(bool paused)
        {
            _paused = paused;
            AudioListener.pause = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        }

        void Restart()
        {
            _storyTold = true;
            _fadeIn = _prelude != null || _burst >= 0f;
            _nextSeed = UnityEngine.Random.Range(1, 65536);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
        }
    }
}
