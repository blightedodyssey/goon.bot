using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gutrot
{
    /// <summary>The dungeon test. Started from Game when the command line says -dungeon 1. The old dive is not built.</summary>
    public sealed class DungeonPlay : MonoBehaviour
    {
        Ring _ring;
        DungeonEye _eye;
        HeroView _hero;
        FoeView _foes;
        WeaponView _arms;
        ArenaView _arena;
        PetalBar _petals;
        DungeonPilot _bot;
        float _pilotFor, _real, _msSum;
        int _frames;
        RenderTexture _canvas;
        string _shots;
        float _every = 2f, _shotClock, _nextShot = 1f;
        int _shot;

        public static void Begin()
        {
            var go = new GameObject("Dungeon");
            go.AddComponent<DungeonPlay>();
        }

        void Awake()
        {
            int seed = (int)DungeonHands.Arg("-seed", (EnvironmentTick() & 0xffff));
            if (seed == 0) seed = 1;
            _pilotFor = DungeonHands.Arg("-pilot", 0f);
            var camGo = new GameObject("Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            _eye = camGo.AddComponent<DungeonEye>();
            _eye.Build(cam);
            Look.Build(cam, transform);
            Look.SetRot(DungeonHands.Arg("-rot", 0f));
            Fx.Build(transform);
            Sfx.Build(transform);
            _ring = new Ring(seed);
            _arena = gameObject.AddComponent<ArenaView>();
            _arena.Build();
            _arena.Bind(_ring);
            _eye.Bind(_arena.Room);
            _hero = gameObject.AddComponent<HeroView>();
            _hero.Build();
            _foes = gameObject.AddComponent<FoeView>();
            _foes.Build();
            _arms = gameObject.AddComponent<WeaponView>();
            _arms.Build();
            _petals = camGo.AddComponent<PetalBar>();
            _petals.Build();
            if (_pilotFor > 0f)
            {
                QualitySettings.vSyncCount = 0;
                _bot = new DungeonPilot();
                _pilotFor = DungeonPilot.Span(_pilotFor);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            _shots = DungeonHands.Text("-shots");
            if (!string.IsNullOrEmpty(_shots))
            {
                _every = DungeonHands.Arg("-every", 2f);
                if (_every <= 0f) _every = 2f;
                Directory.CreateDirectory(_shots);
                _canvas = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = _canvas;
            }
        }

        static int EnvironmentTick() => System.Environment.TickCount;

        void Update()
        {
            _real = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _msSum += _real * 1000f;
            _frames++;
            DungeonWant want = _bot != null ? _bot.Think(_ring, _real) : DungeonHands.Read(_eye.Cam, _ring.Hero.P, _ring.Hero.Feet);
            _ring.Tick(want, _real);
            _hero.Sync(_ring, _real, _ring.Scaled);
            _foes.Sync(_ring, _real, _ring.Scaled);
            _arms.Sync(_ring);
            _petals.Sync(_ring.Hero.Petals);
            Feel();
            if (_bot != null) _bot.Log(_ring, (float)(_msSum / Mathf.Max(1, _frames)), _pilotFor);
            var key = Keyboard.current;
            if (key != null && key.f10Key.wasPressedThisFrame) Application.Quit();
        }

        void LateUpdate()
        {
            if (_eye != null) _eye.Tick(_real, _ring.Scaled, _ring);
            if (_canvas != null)
            {
                _shotClock += _real;
                if (_shotClock >= _nextShot)
                {
                    _nextShot = _shotClock + _every;
                    SaveShot();
                }
            }
        }

        void SaveShot()
        {
            RenderTexture.active = _canvas;
            var t = new Texture2D(_canvas.width, _canvas.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_shots, $"{++_shot:0000}.png"), t.EncodeToPNG());
            Object.Destroy(t);
        }

        void Feel()
        {
            for (int i = 0; i < _ring.NoteN; i++)
            {
                Note n = _ring.Notes[i];
                if (n.What == Note.Hit)
                {
                    _foes.Flash(n.Who);
                    _eye.Kick(n.Dir, n.Stop);
                    Fx.Puff(At(n), Ink(n.Who), 9, 0.09f, 2.4f);
                    Fx.Puff(At(n), Color.white, 4, 0.06f, 1.6f);
                    Sfx.Chomp(0.45f);
                }
                else if (n.What == Note.Hero)
                {
                    _hero.Flash();
                    _eye.Kick(n.Dir, 0.08f);
                    Fx.Puff(At(n), Look.Flesh, 8, 0.08f, 2f);
                    Sfx.Bump(0.5f, 6f);
                }
                else if (n.What == Note.Tell) TellSound(n.Who);
                else if (n.What == Note.Fall) Sfx.Spit(0.4f);
                else if (n.What == Note.Die) Sfx.Snarl();
                else if (n.What == Note.Bounce) Sfx.Bump(0.35f, 4f);
                else if (n.What == Note.Hook) Sfx.Tonk(0.4f);
                else if (n.What == Note.Spore) { Sfx.Pop(0.25f); Fx.Puff(At(n), Look.Plum, 6, 0.07f, 1.8f); }
                else if (n.What == Note.Heal) { Sfx.Bell(1); Fx.Puff(At(n), Look.Mint, 5, 0.06f, 1.2f); }
                else if (n.What == Note.Roll) Sfx.Pop(0.18f);
            }
        }

        void TellSound(int who)
        {
            if (who < 0 || who >= _ring.FoeN) { Sfx.Tick(0.4f); return; }
            FoeKind kind = _ring.Foes[who].Kind;
            if (kind == FoeKind.Nurse) Sfx.Pop(0.3f);
            else if (kind == FoeKind.Roller) Sfx.Tonk(0.55f);
            else Sfx.Tick(0.8f);
        }

        Color Ink(int who)
        {
            if (who < 0 || who >= _ring.FoeN) return Look.Bone;
            FoeKind kind = _ring.Foes[who].Kind;
            if (kind == FoeKind.Nurse) return Look.Plum;
            if (kind == FoeKind.Roller) return Look.Slate;
            return Look.Bone;
        }

        static Vector3 At(Note n) => new Vector3(n.At.x, 0.4f, n.At.y);
    }
}
