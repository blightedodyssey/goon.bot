using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gutrot
{
    /// <summary>Builds the clearing, runs each part in order every frame, and owns time.</summary>
    public sealed class Game : MonoBehaviour
    {
        static Game _it;
        static int _nextSeed;

        Meadow _meadow;
        Orb _orb;
        Eye _eye;
        Hud _hud;
        Pilot _pilot;
        float _freeze, _finale = -1f, _moved;
        bool _paused, _peeked;

        public static void Freeze(float seconds) => _it._freeze = Mathf.Max(_it._freeze, seconds);
        public static void Shake(float amount) => _it._eye.Shake(amount);

        void Awake()
        {
            _it = this;
            int seed = _nextSeed != 0 ? _nextSeed : (int)Arg("-seed", Environment.TickCount & 0xffff);
            UnityEngine.Random.InitState(seed);
            QualitySettings.vSyncCount = 1;

            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            Look.Build(cam, transform);
            Look.SetRot(Arg("-rot", 0f));
            Look.FitResolution();
            Fx.Build(transform);
            Sfx.Build(transform);
            _meadow = new GameObject("Meadow").AddComponent<Meadow>();
            _meadow.Build(seed);
            _orb = new GameObject("Orb").AddComponent<Orb>();
            _orb.Build(_meadow, seed);
            _eye = cam.gameObject.AddComponent<Eye>();
            _eye.Build(cam, _orb.Position);
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.Build(seed);

            float pilot = Arg("-pilot", 0f);
            if (pilot > 0f)
            {
                QualitySettings.vSyncCount = 0;
                _pilot = new Pilot(cam, _hud, Text("-shots"), pilot, Arg("-every", 2f));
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
            Intent want = _pilot != null ? _pilot.Think(_orb, _meadow, _eye, real) : Hands.Read();

            if (want.Pause) SetPaused(!_paused);
            if (want.Restart && (_paused || _finale > 3f)) { Restart(); return; }
            if (_paused && want.Swallow && Application.isFocused) SetPaused(false);

            bool finale = _finale >= 0f;
            if (finale) _finale += real;
            else if (_orb.AteTooth) { _finale = 0f; Sfx.Sting(); }
            if (finale && _finale < 6f) { want = new Intent { Look = want.Look, Peek = _finale > 0.5f }; }

            // One place decides how fast time runs.
            _freeze -= real;
            float speed = _paused ? 0f : _freeze > 0f ? 0.04f : finale && _finale < 1.2f ? 0.3f : Mathf.Lerp(1f, 0.35f, _eye.Peek);
            Time.timeScale = speed;
            float dt = real * speed;

            if (!_paused)
            {
                _eye.Turn(want.Look);
                _orb.Tick(dt, want, _eye.Yaw, _eye.Peek);
                _meadow.Tick(dt, _orb.Position, _orb.Radius);
                _eye.Tick(real, _orb, want.Peek);
                _moved += want.Move.magnitude * real;
                _peeked |= _eye.Peek > 0.9f;
            }
            Sfx.Hum(_orb.Map, _eye.Peek);
            DrawHud(real);
        }

        void DrawHud(float real)
        {
            string hint = "", big = "", small = "";
            bool bigEnough = Growth.CanSwallow(_orb.Radius, Meadow.ToothSize);
            if (_paused) { big = "resting"; small = "Esc or click: keep eating     R: new world     F10: quit"; }
            else if (_finale > 2f && _finale < 6f) { big = "It fits."; small = $"{_orb.Map.Rooms.Count} rooms now live in you"; }
            else if (_finale >= 6f) hint = "R: start again in a new world";
            else if (_moved < 1.2f) hint = "W A S D to drift     mouse to look";
            else if (_orb.Swallowed < 3) hint = "hold LEFT MOUSE to turn inside out";
            else if (_orb.Map.Rooms.Count > 4 && !_peeked) hint = "hold TAB to look inside yourself";
            else if (_orb.Spat == 0 && _orb.Swallowed > 8 || _orb.PodsOpened == 0 && NearPod()) hint = "RIGHT MOUSE to spit your last meal     sealed pods burst";
            else if (bigEnough) hint = "the Old Tooth fits now";

            float from = Growth.StartRadius, to = Meadow.ToothSize / Growth.Fits;
            _hud.Tick(real, hint, (_orb.Radius - from) / (to - from), big, small, _paused);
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
            _nextSeed = UnityEngine.Random.Range(1, 65536);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
        }
    }
}
