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
        WalkRoomView _walkView;
        MouthCurtain _mouth;
        WalkPilot _walkBot;
        RoomGround _walkGround;
        RoomGroundBuilder _nextBuilder;
        int _roomIdx, _entryDoor;
        bool _walk, _gridOn;
        enum DoorStep : byte { None, Closing, Opening, WalkIn }
        DoorStep _step;
        float _stepT;
        Vector2 _walkInDir;
        bool _stepFromDoor;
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
        const string WalkLine = "Walk to a door to cross.  F7 next room  F8 grid  F10 quit.";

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
            string dMode = DungeonHands.Text("-dungeon");
            _grey = dMode == "grey";
            _walk = dMode == "walk";
            _showMoves = DungeonHands.Text("-show") == "moves";
            Yard.Use(_grey ? YardLayout.Grey : YardLayout.Arena);
            Yard.UseGround(null);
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
            _ring = new Ring(seed, !_grey && !_walk && !_showMoves);
            if (_grey)
            {
                Grey.Start(_ring);
                _greyView = gameObject.AddComponent<GreyRoomView>();
                _greyView.Build();
                _greyView.Bind(_ring);
                _eye.Bind(null);
            }
            else if (_walk)
            {
                _mouth = camGo.AddComponent<MouthCurtain>();
                _mouth.Build(cam);
                EnterWalkRoom(0, false);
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
            if (!_grey && !_walk)
            {
                _petals = camGo.AddComponent<PetalBar>();
                _petals.Build();
            }
            else if (_grey)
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
                if (_walk)
                {
                    _walkBot = new WalkPilot(_pilotFor);
                    _walkBot.OnEnter(RoomBook.All[_roomIdx], _walkGround, _entryDoor, false);
                }
                else
                {
                    _bot = new DungeonPilot();
                    _pilotFor = DungeonPilot.Span(_pilotFor);
                }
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
            if (_walk)
            {
                WalkUpdate(key);
                if (key != null && key.f10Key.wasPressedThisFrame) Application.Quit();
                return;
            }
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

        void EnterWalkRoom(int index, bool fromDoor)
        {
            _roomIdx = ((index % RoomBook.All.Length) + RoomBook.All.Length) % RoomBook.All.Length;
            RoomInfo info = RoomBook.All[_roomIdx];
            if (_walkView != null)
            {
                Destroy(_walkView.gameObject);
                _walkView = null;
            }
            if (_nextBuilder != null && _nextBuilder.Ground.Name == info.Name)
            {
                _nextBuilder.Finish();
                _walkGround = _nextBuilder.Ground;
                _nextBuilder = null;
            }
            else
            {
                _walkGround = RoomBook.MakeGround(info);
            }
            _ring.Ground = _walkGround;
            Yard.UseGround(_walkGround);
            _walkView = WalkRoomView.Make(info, _walkGround, transform, _gridOn);
            _eye.BindBounds(_walkView.Centre, _walkView.Wide);

            _entryDoor = 0;
            Hero h = _ring.Hero;
            h.Calm();
            h.Dead = false;
            h.Falling = false;
            h.V = Vector2.zero;
            if (_walkGround.DoorCount > 0 && _walkGround.DoorOk(0))
            {
                RoomDoor d0 = _walkGround.DoorInfo(0);
                h.P = _walkGround.DoorAt(0);
                h.GroundY = _walkGround.DoorHeight(0);
                h.Face = d0.In.sqrMagnitude > 1e-4f ? d0.In.normalized : Vector2.up;
                h.Aim = h.Face;
                _walkInDir = h.Face;
            }
            else
            {
                h.P = info.Start;
                h.GroundY = _walkGround.Height(info.Start.x, info.Start.y, info.StartY);
                h.Face = Vector2.up;
                h.Aim = Vector2.up;
                _walkInDir = Vector2.up;
            }
            h.SafeSpot = h.P;
            h.FallFrom = h.P;
            _eye.Snap();

            int nextIdx = (_roomIdx + 1) % RoomBook.All.Length;
            RoomInfo nextInfo = RoomBook.All[nextIdx];
            _nextBuilder = new RoomGroundBuilder(nextInfo.Name, RoomBook.Bytes(nextInfo.Name), nextInfo.Doors);
            if (_walkBot != null) _walkBot.OnEnter(info, _walkGround, _entryDoor, fromDoor);
        }

        void StartDoorTransition(bool fromDoor)
        {
            if (_step != DoorStep.None) return;
            _step = DoorStep.Closing;
            _stepT = 0f;
            _stepFromDoor = fromDoor;
            _ring.Hero.V = Vector2.zero;
        }

        void WalkUpdate(Keyboard key)
        {
            if (_nextBuilder != null) _nextBuilder.Step();
            if (key != null)
            {
                if (key.f7Key.wasPressedThisFrame) StartDoorTransition(false);
                if (key.f8Key.wasPressedThisFrame)
                {
                    _gridOn = !_gridOn;
                    if (_walkView != null) _walkView.SetGrid(_gridOn);
                }
            }

            DungeonWant want = default;
            if (_step == DoorStep.Closing)
            {
                _stepT += _real;
                float u = Mathf.Clamp01(_stepT / 0.25f);
                if (_mouth != null) _mouth.SetClosed(u);
                if (_stepT >= 0.25f)
                {
                    EnterWalkRoom(_roomIdx + 1, _stepFromDoor);
                    _step = DoorStep.Opening;
                    _stepT = 0f;
                }
            }
            else if (_step == DoorStep.Opening)
            {
                _stepT += _real;
                float u = 1f - Mathf.Clamp01(_stepT / 0.35f);
                if (_mouth != null) _mouth.SetClosed(u);
                if (_stepT >= 0.35f)
                {
                    if (_mouth != null) _mouth.SetClosed(0f);
                    _step = DoorStep.WalkIn;
                    _stepT = 0f;
                }
            }
            else if (_step == DoorStep.WalkIn)
            {
                _stepT += _real;
                want.Move = Yard.ScreenMove(_walkInDir);
                want.Aim = _walkInDir;
                if (_stepT >= 0.5f) _step = DoorStep.None;
            }
            else
            {
                bool teleport = false;
                want = _walkBot != null
                    ? _walkBot.Think(_ring, _walkGround, _real, out teleport)
                    : DungeonHands.Read(_eye.Cam, _ring.Hero.P, _ring.Hero.Feet);
                if (teleport)
                {
                    _walkBot.OnTeleportSkipped();
                    if (!_walkBot.Done) EnterWalkRoom(_roomIdx + 1, false);
                    want = default;
                }
                else
                {
                    Vector2 wishWorld = Yard.FromScreen(Vector2.ClampMagnitude(want.Move, 1f));
                    if (wishWorld.sqrMagnitude > 0.09f && _walkGround != null)
                    {
                        Vector2 wishDir = wishWorld.normalized;
                        for (int i = 0; i < _walkGround.DoorCount; i++)
                        {
                            if (!_walkGround.DoorOk(i)) continue;
                            if ((_ring.Hero.P - _walkGround.DoorAt(i)).magnitude > 1.0f) continue;
                            RoomDoor d = _walkGround.DoorInfo(i);
                            if (Vector2.Dot(wishDir, -d.In) > 0.3f)
                            {
                                StartDoorTransition(true);
                                want = default;
                                break;
                            }
                        }
                    }
                }
            }

            _ring.Tick(want, _real);
            _hero.Sync(_ring, _real, _ring.Scaled);
            _arms.Sync(_ring);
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
                _help.Text = _walk ? WalkLine : _grey ? GreyLine : HelpLine;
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
            GUI.Label(new Rect(0f, 12f, Screen.width, 32f), _walk ? WalkLine : _grey ? GreyLine : HelpLine, _gui);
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
