using UnityEngine;

namespace Gutrot
{
    /// <summary>The man the orb became: 1.75 m of painted frames with his feet on the floor. A puffcap when no frame exists.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class HeroView : MonoBehaviour
    {
        static readonly string[] Faces = { "front", "back" };
        static readonly string[] Acts = { "idle", "run", "hit", "roll", "hurt" };
        public static readonly string[] Moves =
        {
            "idle", "runa", "runb", "dodge", "blink", "swallow", "spit", "hurt", "death", "finish",
            "jaw1", "jaw2", "jaw3", "jawheavy", "jawrun", "jawplunge",
            "rib1", "rib2", "rib3", "ribheavy", "ribrun",
            "bell1", "bell2", "bell3", "bellheavy", "bellrun",
        };
        public const int MoveIdle = 0, MoveRunA = 1, MoveRunB = 2, MoveDodge = 3, MoveBlink = 4, MoveSwallow = 5,
            MoveSpit = 6, MoveHurt = 7, MoveDeath = 8, MoveFinish = 9,
            MoveJaw1 = 10, MoveJaw2 = 11, MoveJaw3 = 12, MoveJawHeavy = 13, MoveJawRun = 14, MoveJawPlunge = 15,
            MoveRib1 = 16, MoveRib2 = 17, MoveRib3 = 18, MoveRibHeavy = 19, MoveRibRun = 20,
            MoveBell1 = 21, MoveBell2 = 22, MoveBell3 = 23, MoveBellHeavy = 24, MoveBellRun = 25;
        public const int MoveFrames = 5;
        const int MaxFrames = 6, Ghosts = 3, Petals = 8;
        const float Tall = 1.75f, Stride = 0.55f, DeathFall = 0.38f, PoolSink = 0.46f, HoleTall = 0.42f;
        const float ManTall = Tall * 384f / 230f, ManDrop = Tall * 54f / 230f;
        const float RunStep = 0.42f, IdleRound = 1.6f, GhostLife = 0.32f, HideMark = 99f, PetalTall = 0.18f;

        PaintBill _body, _hole;
        PaintBill[] _ghost, _petal;
        Light _mouth;
        Texture2D[,,] _frames, _man;
        Texture2D _fallback, _white, _petalTex;
        int[,] _count;
        bool _painted, _hasMan, _holeOk, _hadFace, _usingMan;
        Ring _ring;
        float _time, _step, _flash, _runDist, _speed, _dustIn;
        Vector2 _lastP, _prevP, _face;
        bool _hadP;
        int _back;
        float _flip = 1f;
        int _shownFace = -1, _shownAct = -1, _shownFrame = -1;
        bool _shownMan;
        bool _wasBlink;
        float _ghostAge = HideMark, _ghostTall, _ghostDrop;
        Vector2 _ghostFrom, _ghostTo;
        Texture2D _ghostA, _ghostC;
        float[] _petalLife, _petalMax;
        Vector3[] _petalPos, _petalVel;
        int _petalNext, _petalSeed;
        float _petalIn;
        bool _showOn;
        string _showMove = "idle";
        int _showFace, _showFrame;

        public void Build()
        {
            _frames = new Texture2D[2, 5, MaxFrames];
            _count = new int[2, 5];
            for (int f = 0; f < 2; f++)
                for (int a = 0; a < 5; a++)
                    for (int n = 0; n < MaxFrames; n++)
                    {
                        Texture2D tex = Resources.Load<Texture2D>("Paint/hero_" + Faces[f] + "_" + Acts[a] + n);
                        if (tex == null) break;
                        _frames[f, a, n] = tex;
                        _count[f, a] = n + 1;
                        _painted = true;
                    }
            _man = new Texture2D[2, Moves.Length, MoveFrames];
            for (int f = 0; f < 2; f++)
                for (int m = 0; m < Moves.Length; m++)
                    for (int n = 0; n < MoveFrames; n++)
                    {
                        Texture2D tex = LoadMan(f, m, n);
                        if (tex == null) continue;
                        _man[f, m, n] = tex;
                        _hasMan = true;
                    }
            _fallback = Resources.Load<Texture2D>("Paint/hero_0");
            if (_fallback == null) _fallback = Resources.Load<Texture2D>("Paint/puffcap_0");
            Texture2D first = FirstMan();
            if (first == null && _painted && _count[0, 0] > 0) first = _frames[0, 0, 0];
            if (_fallback == null) _fallback = first;
            if (first == null) first = _fallback;
            _white = _fallback;
            _body = PaintBill.Make(transform, first, _hasMan ? ManTall : Tall);
            _ghost = new PaintBill[Ghosts];
            for (int i = 0; i < _ghost.Length; i++)
            {
                _ghost[i] = PaintBill.Make(transform, first, Tall);
                _ghost[i].Show(false);
            }
            _petalTex = Resources.Load<Texture2D>("Paint/petal_0");
            _petal = new PaintBill[Petals];
            _petalLife = new float[Petals];
            _petalMax = new float[Petals];
            _petalPos = new Vector3[Petals];
            _petalVel = new Vector3[Petals];
            if (_petalTex != null)
                for (int i = 0; i < _petal.Length; i++)
                {
                    _petal[i] = PaintBill.Make(transform, _petalTex, PetalTall);
                    _petal[i].Show(false);
                }
            Texture2D hole = Resources.Load<Texture2D>("Paint/glowgrub_0");
            if (hole == null) hole = Resources.Load<Texture2D>("Paint/petal_0");
            if (hole == null) hole = Resources.Load<Texture2D>("Paint/puffcap_0");
            _holeOk = hole != null && !_hasMan;
            _hole = PaintBill.Make(transform, _holeOk ? hole : first, HoleTall);
            _hole.Show(_holeOk);
            var lamp = new GameObject("MouthLight");
            lamp.transform.SetParent(transform, false);
            _mouth = lamp.AddComponent<Light>();
            _mouth.type = LightType.Point;
            _mouth.color = Look.Honey;
            _mouth.shadows = LightShadows.None;
            _mouth.range = 1.8f;
            _mouth.intensity = 0.18f;
        }

        Texture2D FirstMan()
        {
            for (int f = 0; f < 2; f++)
                for (int m = 0; m < Moves.Length; m++)
                    for (int n = 0; n < MoveFrames; n++)
                        if (_man[f, m, n] != null) return _man[f, m, n];
            return null;
        }

        static int FirstOfWeapon(int move) => move >= MoveBell1 ? MoveBell1 : move >= MoveRib1 ? MoveRib1 : MoveJaw1;

        static Texture2D LoadMan(int face, int move, int frame)
        {
            string f = Faces[face];
            string m = Moves[move];
            string n = (frame + 1).ToString();
            Texture2D tex = Resources.Load<Texture2D>("Paint/man_" + f + "_" + m + n);
            if (tex != null) return tex;
            if (face == 1)
            {
                tex = Resources.Load<Texture2D>("Paint/man_front_" + m + n);
                if (tex != null) return tex;
            }
            if (move < MoveJaw1) return null;
            string first = Moves[FirstOfWeapon(move)];
            tex = Resources.Load<Texture2D>("Paint/man_" + f + "_" + first + n);
            if (tex != null) return tex;
            if (face == 1)
            {
                tex = Resources.Load<Texture2D>("Paint/man_front_" + first + n);
                if (tex != null) return tex;
            }
            tex = Resources.Load<Texture2D>("Paint/man_" + f + "_" + first + "1");
            if (tex != null) return tex;
            if (face == 1) tex = Resources.Load<Texture2D>("Paint/man_front_" + first + "1");
            return tex;
        }

        public void Flash() { _flash = 0.07f; }

        public void ShowMove(string move, int face, int frame)
        {
            _showOn = true;
            _showMove = move;
            _showFace = face;
            _showFrame = frame;
        }

        public static int IndexOfMove(string move)
        {
            if (move == null) return 0;
            for (int i = 0; i < Moves.Length; i++) if (Moves[i] == move) return i;
            return 0;
        }

        static bool Running(Hero h) => h.V.sqrMagnitude > 0.35f && h.Phase != HeroPhase.Roll && !h.Falling && !h.Dead;

        static int Spread(float t) => Mathf.Clamp((int)(Mathf.Clamp01(t) * MoveFrames), 0, MoveFrames - 1);

        static int WeaponMoveIndex(WeaponKind kind, int move, bool plunge)
        {
            if (plunge) return MoveJawPlunge;
            int b = kind == WeaponKind.Jaw ? MoveJaw1 : kind == WeaponKind.Rib ? MoveRib1 : MoveBell1;
            if (move == WeaponBook.Second) return b;
            if (move == WeaponBook.Run) return b + 4;
            if (move == WeaponBook.Heavy) return b + 3;
            if (move >= 0 && move <= 2) return b + move;
            return b;
        }

        public static void ChooseFrame(Hero h, float runDist, float time, out int move, out int frame, out bool weaponMove)
        {
            move = MoveIdle;
            frame = 0;
            weaponMove = false;
            switch (h.Act)
            {
                case HeroAct.Run:
                case HeroAct.Sprint:
                    int step = Mathf.FloorToInt(runDist / RunStep) % 8;
                    if (step < 0) step += 8;
                    if (step < 4) { move = MoveRunA; frame = step; }
                    else { move = MoveRunB; frame = step - 4; }
                    return;
                case HeroAct.Skid:
                    move = h.ActT < 0.5f ? MoveRunA : MoveRunB;
                    frame = 4;
                    return;
                case HeroAct.Dodge: move = MoveDodge; frame = Spread(h.ActT); return;
                case HeroAct.Blink: move = MoveBlink; frame = Spread(h.ActT); return;
                case HeroAct.Swallow: move = MoveSwallow; frame = Spread(h.ActT); return;
                case HeroAct.Spit: move = MoveSpit; frame = Spread(h.ActT); return;
                case HeroAct.Finish: move = MoveFinish; frame = Spread(h.ActT); return;
                case HeroAct.Death: move = MoveDeath; frame = Spread(h.ActT); return;
                case HeroAct.Flinch:
                    move = MoveHurt;
                    frame = h.ActT < 0.5f ? 0 : 1;
                    return;
                case HeroAct.Down:
                    move = MoveHurt;
                    frame = h.Stun > Hero.DownTime - 0.1f ? 2 : 3;
                    return;
                case HeroAct.Rise: move = MoveHurt; frame = 4; return;
                case HeroAct.Attack:
                    weaponMove = true;
                    move = WeaponMoveIndex(h.Phase == HeroPhase.Charge ? h.Hand : h.SwingKind, h.Move, false);
                    if (h.Phase == HeroPhase.Charge || h.Phase == HeroPhase.Windup)
                    {
                        float u = h.Phase == HeroPhase.Charge
                            ? h.ChargeT / Mathf.Max(0.05f, WeaponBook.Hold(h.Hand))
                            : (h.Wind > 0.001f ? h.At / h.Wind : 0f);
                        frame = u < 0.5f ? 0 : 1;
                    }
                    else if (h.Phase == HeroPhase.Active) frame = 2;
                    else if (h.Phase == HeroPhase.Recover)
                    {
                        float u = h.Back > 0.001f ? (h.At - h.Wind - h.Live) / h.Back : 1f;
                        frame = u < 0.5f ? 3 : 4;
                    }
                    else frame = Spread(h.ActT);
                    return;
                case HeroAct.Plunge:
                    weaponMove = true;
                    move = MoveJawPlunge;
                    frame = Spread(h.ActT);
                    return;
                default:
                    frame = Mathf.Clamp((int)(Mathf.Repeat(time, IdleRound) / IdleRound * MoveFrames), 0, MoveFrames - 1);
                    return;
            }
        }

        static int OldActForMove(int move)
        {
            if (move == MoveRunA || move == MoveRunB) return 1;
            if (move >= MoveJaw1) return 2;
            if (move == MoveDodge || move == MoveBlink) return 3;
            if (move == MoveHurt || move == MoveDeath) return 4;
            if (move == MoveSpit) return 2;
            return 0;
        }

        int OldFrame(Hero h, int face, int oldAct)
        {
            int f = face;
            int n = _count[f, oldAct];
            if (n <= 0) { f = 1 - face; n = _count[f, oldAct]; }
            if (n <= 0) { f = face; n = _count[f, 0]; }
            if (n <= 0) { f = 1 - face; n = _count[f, 0]; }
            if (n <= 1) return 0;
            if (oldAct == 1) return (int)(_runDist / Stride) % n;
            if (oldAct == 2)
            {
                int step = h.Phase == HeroPhase.Windup || h.Phase == HeroPhase.Charge ? 0 : h.Phase == HeroPhase.Active ? 1 : 2;
                return Mathf.Min(step, n - 1);
            }
            if (oldAct == 3)
            {
                float u = 1f - Mathf.Clamp01(h.RollLeft / Hero.RollTime);
                return Mathf.Min(n - 1, (int)(u * n));
            }
            return 0;
        }

        Texture2D OldPicture(int face, int act, int frame)
        {
            int f = face, use = act;
            if (_count[f, use] == 0) f = 1 - face;
            if (_count[f, use] == 0) { f = face; use = 0; }
            if (_count[f, use] == 0) f = 1 - face;
            int n = _count[f, use];
            if (n <= 0) return _fallback;
            int i = Mathf.Clamp(frame, 0, n - 1);
            Texture2D tex = _frames[f, use, i];
            return tex != null ? tex : _fallback;
        }

        public void Sync(Ring ring, float real, float scaled)
        {
            _ring = ring;
            _time += scaled;
            _step = scaled;
            if (_flash > 0f) _flash -= scaled;
            Hero h = ring.Hero;
            bool run = Running(h);
            if (run && _hadP) _runDist += (h.P - _lastP).magnitude;
            else if (!run) _runDist = 0f;
            if (_hadP) _prevP = _lastP;
            _lastP = h.P;
            _hadP = true;
            Dust(h, real);
            float sink = ring.Ground.InPool(h.P.x, h.P.y) && !h.Falling ? PoolSink : 0f;
            transform.position = new Vector3(h.P.x, h.Feet - sink, h.P.y);
        }

        void Dust(Hero h, float real)
        {
            float speed = h.V.magnitude;
            _dustIn -= real;
            bool quiet = h.Dead || h.Falling;
            bool start = _speed < 1.1f && speed > 2.4f;
            bool stop = _speed > 2.2f && speed < 0.9f;
            bool turn = speed > 2f && _speed > 2f && _hadFace && Vector2.Dot(_face, h.Face) < 0.35f;
            if (!quiet && _dustIn <= 0f && (start || stop || turn))
            {
                Fx.Puff(new Vector3(h.P.x, h.Feet + 0.05f, h.P.y), Look.Ash, 4, 0.05f, 1.1f);
                _dustIn = 0.13f;
            }
            _speed = speed;
            _face = h.Face;
            _hadFace = true;
        }

        void LateUpdate()
        {
            if (_ring == null || _body == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (_showOn) { ShowLate(cam); return; }
            Hero h = _ring.Hero;
            Mouth(h);
            int face = _back;
            float flip = _flip;
            bool locked = h.Act == HeroAct.Attack || h.Act == HeroAct.Plunge;
            if (!locked)
            {
                Vector3 fwd = cam.transform.forward; fwd.y = 0f;
                Vector3 right = cam.transform.right; right.y = 0f;
                if (fwd.sqrMagnitude > 1e-4f)
                {
                    float away = Vector2.Dot(h.Face, new Vector2(fwd.x, fwd.z).normalized);
                    if (away > 0.3f) face = 1; else if (away < 0.05f) face = 0;
                }
                if (right.sqrMagnitude > 1e-4f)
                {
                    float side = (h.Face.x * right.x + h.Face.y * right.z) / right.magnitude;
                    if (side > 0.12f) flip = 1f; else if (side < -0.12f) flip = -1f;
                }
                _back = face;
                _flip = flip;
            }
            int move, frame;
            bool weaponMove;
            if (h.Falling && !h.Dead) { move = MoveHurt; frame = 2; weaponMove = false; }
            else ChooseFrame(h, _runDist, _time, out move, out frame, out weaponMove);
            Texture2D tex = _man[face, move, frame];
            bool usingMan = tex != null;
            if (!usingMan)
            {
                int oldAct = OldActForMove(move);
                tex = OldPicture(face, oldAct, OldFrame(h, face, oldAct));
            }
            _usingMan = usingMan;
            float tall = usingMan ? ManTall : Tall;
            float drop = usingMan ? ManDrop : 0f;
            _body.transform.localPosition = new Vector3(0f, -drop, 0f);
            if (usingMan != _shownMan || face != _shownFace || move != _shownAct || frame != _shownFrame)
            {
                _shownMan = usingMan; _shownFace = face; _shownAct = move; _shownFrame = frame;
                _body.Picture(tex, tex, tall);
            }
            float sx = 1f, sy = 1f, pitch = 0f, lean = 0f;
            if (!usingMan)
            {
                if (h.Dead)
                {
                    float u = Mathf.Clamp01(h.Down / DeathFall);
                    pitch = (_painted ? 78f : 72f) * u;
                    if (!_painted) { sx = Mathf.Lerp(1f, 1.2f, u); sy = Mathf.Lerp(1f, 0.42f, u); }
                }
                else if (h.Falling) { sx = 1.12f; sy = 0.72f; pitch = 30f; }
                else if (!_painted)
                {
                    if (h.Phase == HeroPhase.Roll) { sx = 1.3f * 1.4f; sy = 0.6f; lean = flip * 10f; }
                    else if (h.Phase == HeroPhase.Active) { sx = 0.88f; sy = 1.18f; }
                    else if (Running(h))
                    {
                        float step = Mathf.Sin(_time * 14f);
                        sx = 1f + Mathf.Abs(step) * 0.09f * 1.4f;
                        sy = 1f - Mathf.Abs(step) * 0.09f * 1.4f;
                        lean = Mathf.Clamp(Vector2.Dot(new Vector2(-h.Face.y, h.Face.x), h.V) * -3.5f, -12f, 12f);
                    }
                    else
                    {
                        float breath = 1f + Mathf.Sin(_time * 3.2f) * 0.035f;
                        sy = breath;
                        sx = 1f / breath;
                    }
                }
                if (h.Open && !h.Dead && !h.Falling) { sy *= 1.06f; sx *= 0.94f; pitch += 6f; }
            }
            _body.Flash(_flash > 0f, _white);
            _body.Fade(1f);
            _body.Aim(cam, flip, sx, sy, pitch, lean);
            bool blinking = h.Act == HeroAct.Blink && !h.Dead && !h.Falling;
            if (blinking && !_wasBlink)
            {
                _ghostFrom = _prevP;
                _ghostTo = h.P;
                _ghostAge = 0f;
                _ghostA = tex;
                _ghostC = tex;
                _ghostTall = tall;
                _ghostDrop = drop;
            }
            _wasBlink = blinking;
            UpdateGhosts(cam, h, flip);
            UpdatePetals(cam, h);
            Hole(cam, h);
        }

        void ShowLate(Camera cam)
        {
            int move = IndexOfMove(_showMove);
            int face = Mathf.Clamp(_showFace, 0, 1);
            int frame = Mathf.Clamp(_showFrame, 0, MoveFrames - 1);
            Texture2D tex = _man[face, move, frame];
            bool usingMan = tex != null;
            if (!usingMan)
            {
                int oldAct = OldActForMove(move);
                tex = OldPicture(face, oldAct, 0);
            }
            _usingMan = usingMan;
            float tall = usingMan ? ManTall : Tall;
            float drop = usingMan ? ManDrop : 0f;
            _body.transform.localPosition = new Vector3(0f, -drop, 0f);
            _body.Picture(tex, tex, tall);
            _body.Flash(false, _white);
            _body.Fade(1f);
            _body.Aim(cam, 1f, 1f, 1f, 0f, 0f);
            _shownMan = usingMan; _shownFace = face; _shownAct = move; _shownFrame = frame;
            _ghostAge = HideMark;
            _wasBlink = false;
            for (int i = 0; i < _ghost.Length; i++) _ghost[i].Show(false);
            HidePetals();
            _hole.Show(false);
            if (_mouth != null) { _mouth.intensity = 0.18f; _mouth.range = 1.8f; }
        }

        void UpdateGhosts(Camera cam, Hero h, float flip)
        {
            if (_ghost == null) return;
            if (_ghostAge < GhostLife && _ghostA != null)
            {
                _ghostAge += _step;
                float u = Mathf.Clamp01(_ghostAge / GhostLife);
                float y = h.Feet - _ghostDrop;
                for (int i = 0; i < _ghost.Length; i++)
                {
                    float back = (i + 1) / 4f;
                    Vector2 p = Vector2.Lerp(_ghostTo, _ghostFrom, back);
                    _ghost[i].Show(true);
                    _ghost[i].Picture(_ghostA, _ghostC, _ghostTall);
                    _ghost[i].transform.position = new Vector3(p.x, y, p.y);
                    _ghost[i].Fade(Mathf.Clamp01((1f - u) * (0.7f - i * 0.18f)));
                    _ghost[i].Aim(cam, flip, 1f, 1f, 0f, 0f);
                }
            }
            else if (_ghostAge < HideMark)
            {
                _ghostAge = HideMark;
                for (int i = 0; i < _ghost.Length; i++) _ghost[i].Show(false);
            }
        }

        void UpdatePetals(Camera cam, Hero h)
        {
            if (_petal == null || _petal[0] == null) return;
            for (int i = 0; i < _petal.Length; i++)
            {
                if (_petalLife[i] <= 0f) continue;
                _petalLife[i] -= _step;
                if (_petalLife[i] <= 0f) { _petal[i].Show(false); continue; }
                _petalPos[i] += _petalVel[i] * _step;
                float k = _petalLife[i] / _petalMax[i];
                _petal[i].transform.position = _petalPos[i];
                _petal[i].Fade(k);
                _petal[i].Aim(cam, 1f, 1f, 1f, 0f, 0f);
            }
            bool sprint = h.Act == HeroAct.Sprint && !h.Dead && !h.Falling;
            if (!sprint) { _petalIn = 0f; return; }
            _petalIn -= _step;
            while (_petalIn <= 0f)
            {
                _petalIn += 0.06f;
                int i = _petalNext;
                _petalNext = (_petalNext + 1) % _petal.Length;
                _petalSeed++;
                float a = Mathf.Sin(_petalSeed * 12.9898f);
                float b = Mathf.Sin(_petalSeed * 4.1414f + 1.3f);
                Vector3 pos = new Vector3(h.P.x + a * 0.16f, h.Feet + 0.25f + (b * 0.5f + 0.5f) * 0.85f, h.P.y + b * 0.16f);
                Vector3 vel = new Vector3(-h.V.x * 0.10f + a * 0.3f, 0.22f + b * 0.12f, -h.V.y * 0.10f + b * 0.3f);
                _petalPos[i] = pos;
                _petalVel[i] = vel;
                _petalMax[i] = 0.45f;
                _petalLife[i] = 0.45f;
                _petal[i].Picture(_petalTex, _petalTex, PetalTall);
                _petal[i].Fade(1f);
                _petal[i].Show(true);
                _petal[i].transform.position = pos;
                _petal[i].Aim(cam, 1f, 1f, 1f, 0f, 0f);
            }
        }

        void HidePetals()
        {
            if (_petal == null) return;
            for (int i = 0; i < _petal.Length; i++)
            {
                _petalLife[i] = 0f;
                if (_petal[i] != null) _petal[i].Show(false);
            }
        }

        void Mouth(Hero h)
        {
            if (_mouth == null) return;
            _mouth.transform.position = transform.position + Vector3.up * 0.82f;
            bool dim = h.Dead || h.Falling;
            float pulse = h.Open ? 1.35f + Mathf.Sin(_time * 26f) * 0.28f : h.Gullet != Gullet.Empty ? 0.55f : 0.18f;
            _mouth.intensity = dim ? 0.05f : pulse;
            _mouth.range = h.Open ? 4.4f : 1.8f;
        }

        void Hole(Camera cam, Hero h)
        {
            if (_hole == null) return;
            bool show = _holeOk && !_usingMan && !h.Dead && !h.Falling;
            _hole.Show(show);
            if (!show) return;
            float sy = h.Open ? 1.28f + Mathf.Sin(_time * 26f) * 0.08f : h.Gullet != Gullet.Empty ? 0.82f : 0.30f;
            float sx = h.Open ? 1.18f : h.Gullet != Gullet.Empty ? 0.9f : 0.58f;
            float tall = HoleTall * sy;
            _hole.transform.position = transform.position + Vector3.up * (0.82f - tall * 0.5f);
            _hole.Aim(cam, 1f, sx, sy, 0f, 0f);
            _hole.transform.position -= cam.transform.forward * 0.08f;
        }
    }
}
