using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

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
        GreyRoomView _greyView;
        GreyReadout _readout;
        PetalBar _petals;
        DungeonPilot _bot;
        float _pilotFor, _real, _msSum;
        int _frames;
        RenderTexture _canvas;
        string _shots;
        float _every = 2f, _shotClock, _nextShot = 1f;
        int _shot;
        PixelText _help;
        GUIStyle _gui;
        bool _helpOn, _grey, _cardsOn;
        Transform _cardsRoot;
        float _age, _showClock;
        bool _showMoves;
        int _showSlot = -1;
        string _showLabel = "";
        AudioMood _audioMood;
        int _audioSwingId;
        float _audioStepClock;
        const string HelpLine = "Hold right mouse to swallow, again to spit. Swallow and dodge blasts down. Space dodges, twice blinks. Attack in the air plunges.";
        const string GreyLine = "F1 boxes/cards  F2 roller  F3 nurse  F4 hinge  F5 clear  F6 camera  R restart.  Right mouse swallows, Space dodges.";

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
            _grey = DungeonHands.Text("-dungeon") == "grey";
            _showMoves = DungeonHands.Text("-show") == "moves";
            Yard.Use(_grey ? YardLayout.Grey : YardLayout.Arena);
            var camGo = new GameObject("Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            gameObject.AddComponent<AudioManager>();
            AudioBus.ZoneEntered(_grey ? "grey_room" : "arena");
            _eye = camGo.AddComponent<DungeonEye>();
            _eye.Build(cam);
            Look.Build(cam, transform);
            Look.SetRot(DungeonHands.Arg("-rot", 0f));
            Shader.SetGlobalFloat("_GutWaterOn", 1f);
            Shader.SetGlobalFloat("_GutWaterY", Yard.PoolY + 0.14f * Mathf.Sin(DungeonEye.Pitch * Mathf.Deg2Rad));
            Fx.Build(transform);
            Fx.EnterDungeon();
            _ring = new Ring(seed, !_grey && !_showMoves);
            if (_grey)
            {
                Grey.Start(_ring);
                _greyView = gameObject.AddComponent<GreyRoomView>();
                _greyView.Build();
                _greyView.Bind(_ring);
                _eye.Bind(null);
            }
            else
            {
                _arena = gameObject.AddComponent<ArenaView>();
                _arena.Build();
                _arena.Bind(_ring);
                _eye.Bind(_arena.Room);
            }
            Transform cardParent = transform;
            if (_grey)
            {
                var cards = new GameObject("Cards");
                cards.transform.SetParent(transform, false);
                cards.SetActive(false);
                _cardsRoot = cards.transform;
                cardParent = _cardsRoot;
            }
            _hero = cardParent.gameObject.AddComponent<HeroView>();
            _hero.Build();
            _foes = cardParent.gameObject.AddComponent<FoeView>();
            _foes.Build();
            _arms = cardParent.gameObject.AddComponent<WeaponView>();
            _arms.Build();
            if (!_grey)
            {
                _petals = camGo.AddComponent<PetalBar>();
                _petals.Build();
            }
            else
            {
                var read = new GameObject("GreyReadout");
                read.transform.SetParent(transform, false);
                _readout = read.AddComponent<GreyReadout>();
                _readout.Bind(_ring, _eye);
            }
            HelpBuild();
            if (_pilotFor > 0f && !_showMoves)
            {
                QualitySettings.vSyncCount = 0;
                _bot = new DungeonPilot();
                _pilotFor = DungeonPilot.Span(_pilotFor);
            }
            else
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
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
            _age += _real;
            _msSum += _real * 1000f;
            _frames++;
            Keyboard key = Keyboard.current;
            if (_showMoves)
            {
                _ring.Tick(default(DungeonWant), _real);
                _hero.Sync(_ring, _real, _ring.Scaled);
                _foes.Sync(_ring, _real, _ring.Scaled);
                ShowTick();
                if (key != null && key.f10Key.wasPressedThisFrame) Application.Quit();
                return;
            }
            HelpTick();
            DungeonWant want = _bot != null ? _bot.Think(_ring, _real) : DungeonHands.Read(_eye.Cam, _ring.Hero.P, _ring.Hero.Feet);
            if (_grey && key != null) GreyKeys(key);
            _ring.Tick(want, _real);
            if (!_grey || _cardsOn)
            {
                _hero.Sync(_ring, _real, _ring.Scaled);
                _foes.Sync(_ring, _real, _ring.Scaled);
                _arms.Sync(_ring);
            }
            if (_petals != null) _petals.Sync(_ring.Hero.Petals);
            if (_grey) _greyView.Sync(_ring, _real, _ring.Scaled);
            Feel();
            if (_bot != null) _bot.Log(_ring, (float)(_msSum / Mathf.Max(1, _frames)), _pilotFor);
            if (key != null && key.f10Key.wasPressedThisFrame) Application.Quit();
        }

        void ShowTick()
        {
            _showClock += _real;
            int moves = HeroView.Moves.Length;
            int total = moves * 2;
            if (_showClock >= total * 0.8f)
            {
                Debug.Log("SHOW: done");
                Debug.Log("PILOT: done");
                Application.Quit();
                return;
            }
            int slot = (int)(_showClock / 0.8f);
            if (slot < 0) slot = 0;
            if (slot >= total) slot = total - 1;
            int moveIndex = slot / 2;
            int face = slot % 2;
            float within = _showClock - slot * 0.8f;
            if (within < 0f) within = 0f;
            if (within > 0.799f) within = 0.799f;
            int frame = Mathf.Min(HeroView.MoveFrames - 1, (int)(within / 0.8f * HeroView.MoveFrames));
            string move = HeroView.Moves[moveIndex];
            _showLabel = move;
            _hero.ShowMove(move, face, frame);
            if (slot != _showSlot)
            {
                _showSlot = slot;
                Debug.Log("SHOW: " + move + " " + (face == 0 ? "front" : "back"));
            }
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

        void GreyKeys(Keyboard key)
        {
            if (key.f1Key.wasPressedThisFrame)
            {
                _cardsOn = !_cardsOn;
                _cardsRoot.gameObject.SetActive(_cardsOn);
                _greyView.SetActors(!_cardsOn);
            }
            if (key.f2Key.wasPressedThisFrame) Grey.AddReal(_ring, FoeKind.Roller);
            if (key.f3Key.wasPressedThisFrame) Grey.AddReal(_ring, FoeKind.Nurse);
            if (key.f4Key.wasPressedThisFrame) Grey.AddReal(_ring, FoeKind.Hinge);
            if (key.f5Key.wasPressedThisFrame) Grey.Clear(_ring);
            if (key.f6Key.wasPressedThisFrame) _eye.CycleSize();
            if (key.rKey.wasPressedThisFrame)
            {
                Grey.Reset(_ring);
                _eye.Snap();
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

        void HelpBuild()
        {
            PanelSettings panel = Resources.Load<PanelSettings>("Panel");
            if (panel == null) return;
            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = Instantiate(panel);
            VisualElement root = doc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            _help = new PixelText
            {
                PixelSize = 2.2f,
                Color = Look.Butter,
                Align = TextAnchor.UpperCenter,
                Wraps = false,
                pickingMode = PickingMode.Ignore
            };
            _help.style.position = Position.Absolute;
            _help.style.top = 14;
            _help.style.left = 0;
            _help.style.right = 0;
            _help.style.height = 40;
            root.Add(_help);
        }

        void HelpTick()
        {
            if (_help == null) return;
            if (_age <= 20f)
            {
                if (_helpOn) return;
                _help.Text = _grey ? GreyLine : HelpLine;
                _helpOn = true;
            }
            else if (_helpOn)
            {
                _help.Text = "";
                _helpOn = false;
            }
        }

        void OnGUI()
        {
            if (_showMoves)
            {
                if (_gui == null)
                {
                    _gui = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 22 };
                    _gui.normal.textColor = Look.Butter;
                }
                GUI.Label(new Rect(0f, 12f, Screen.width, 40f), _showLabel, _gui);
                return;
            }
            if (_help != null || _age > 20f) return;
            if (_gui == null)
            {
                _gui = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 16 };
                _gui.normal.textColor = Look.Butter;
            }
            GUI.Label(new Rect(0f, 12f, Screen.width, 32f), _grey ? GreyLine : HelpLine, _gui);
        }

        void Feel()
        {
            AudioBus.EmitFromRing(_ring, false, ref _audioMood, ref _audioSwingId, ref _audioStepClock, Time.deltaTime);
            bool quiet = true;
            for (int f = 0; f < _ring.FoeN; f++) if (_ring.Foes[f].Live) quiet = false;
            bool bowed = false;
            for (int i = 0; i < _ring.NoteN; i++)
            {
                Note n = _ring.Notes[i];
                if (n.What == Note.Hit)
                {
                    _foes.Flash(n.Who);
                    _eye.Kick(n.Dir, n.Stop);
                    Fx.Puff(At(n), Ink(n.Who), 9, 0.09f, 2.4f);
                    Fx.Puff(At(n), Ink(n.Who), 4, 0.06f, 1.6f);
                }
                else if (n.What == Note.Hero)
                {
                    _hero.Flash();
                    _eye.Kick(n.Dir, 0.08f);
                    Fx.Puff(At(n), Look.Flesh, 8, 0.08f, 2f);
                }
                else if (n.What == Note.Tell) { }
                else if (n.What == Note.Fall) { }
                else if (n.What == Note.Die)
                {
                    if (quiet && !bowed)
                    {
                        bowed = true;
                        Fx.Puff(At(n), Ink(n.Who), 16, 0.14f, 3.6f);
                        Fx.Puff(At(n), Look.Honey, 8, 0.1f, 2.4f);
                        Vector2 dir = n.Dir.sqrMagnitude > 0.01f ? n.Dir : Vector2.up;
                        _eye.Kick(dir, 0.2f);
                    }
                }
                else if (n.What == Note.Swallow)
                {
                    Fx.Puff(At(n), Look.Honey, n.Who < 0 ? 4 : 9, 0.08f, n.Push >= 2f ? 2.4f : 1.5f);
                    if (n.Push >= 2f) _eye.Kick(n.Dir, 0.12f);
                }
                else if (n.What == Note.Spit)
                {
                    _eye.Kick(n.Dir, n.Who > 0 ? 0.16f : 0.08f);
                    Fx.Puff(At(n), Look.Honey, 7, 0.08f, 2.2f);
                }
                else if (n.What == Note.Spore) Fx.Puff(At(n), Look.Plum, 6, 0.07f, 1.8f);
                else if (n.What == Note.Heal) Fx.Puff(At(n), Look.Mint, 5, 0.06f, 1.2f);
                else if (n.What == Note.Win)
                {
                    Vector3 at = new Vector3(_ring.Hero.P.x, _ring.Hero.Feet + 0.9f, _ring.Hero.P.y);
                    Fx.Puff(at, Look.Honey, 20, 0.12f, 3.2f);
                    Fx.Puff(at, Color.white, 8, 0.08f, 2f);
                }
            }
        }

        Color Ink(int who)
        {
            if (who < 0 || who >= _ring.FoeN) return Look.Bone;
            FoeKind kind = _ring.Foes[who].Kind;
            if (kind == FoeKind.Nurse) return Look.Plum;
            if (kind == FoeKind.Roller) return Look.Slate;
            if (kind == FoeKind.DummyStill) return Look.Ash;
            if (kind == FoeKind.DummyStrike) return Look.Flesh;
            if (kind == FoeKind.DummyWalk) return Look.Mint;
            return Look.Bone;
        }

        static Vector3 At(Note n) => new Vector3(n.At.x, 0.4f, n.At.y);
    }
}
