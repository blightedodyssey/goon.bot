using UnityEngine;

namespace Gutrot
{
    /// <summary>The man the orb became: 1.75 m of painted frames with his feet on the floor. A puffcap when no frame exists.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class HeroView : MonoBehaviour
    {
        static readonly string[] Faces = { "front", "back" };
        static readonly string[] Acts = { "idle", "run", "hit", "roll", "hurt" };
        const int MaxFrames = 6;
        const float Tall = 1.75f, Stride = 0.55f, DeathFall = 0.38f, PoolSink = 0.46f;

        PaintBill _body, _crack, _hole;
        Light _mouth;
        Texture2D[,,] _frames;
        Texture2D _fallback, _white;
        int[,] _count;
        bool _painted, _holeOk, _hadFace;
        Ring _ring;
        float _time, _flash, _runDist, _speed, _dustIn;
        Vector2 _lastP, _face;
        bool _hadP;
        int _back;
        float _flip = 1f;
        int _shownFace = -1, _shownAct = -1, _shownFrame = -1;
        const float HoleTall = 0.42f;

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
            _fallback = Resources.Load<Texture2D>("Paint/hero_0");
            if (_fallback == null) _fallback = Resources.Load<Texture2D>("Paint/puffcap_0");
            _white = _fallback;
            Texture2D first = _painted && _count[0, 0] > 0 ? _frames[0, 0, 0] : _fallback;
            _body = PaintBill.Make(transform, first, Tall);
            _crack = PaintBill.Make(transform, first, Tall);
            _crack.Show(false);
            Texture2D hole = Resources.Load<Texture2D>("Paint/glowgrub_0");
            if (hole == null) hole = Resources.Load<Texture2D>("Paint/petal_0");
            if (hole == null) hole = Resources.Load<Texture2D>("Paint/puffcap_0");
            _holeOk = hole != null;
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

        public void Flash() { _flash = 0.07f; }

        static bool Running(Hero h) => h.V.sqrMagnitude > 0.35f && h.Phase != HeroPhase.Roll && !h.Falling && !h.Dead;

        public void Sync(Ring ring, float real, float scaled)
        {
            _ring = ring;
            _time += scaled;
            if (_flash > 0f) _flash -= scaled;
            Hero h = ring.Hero;
            bool run = Running(h);
            if (run && _hadP) _runDist += (h.P - _lastP).magnitude;
            else if (!run) _runDist = 0f;
            _lastP = h.P;
            _hadP = true;
            Dust(h, real);
            float sink = Yard.InPool(h.P.x, h.P.y) && !h.Falling ? PoolSink : 0f;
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
            Hero h = _ring.Hero;
            Mouth(h);
            Camera cam = Camera.main;
            if (cam == null) return;
            _body.transform.localPosition = Vector3.zero;
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            Vector3 right = cam.transform.right; right.y = 0f;
            int face = _back;
            float flip = _flip;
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
            bool run = Running(h);
            int act = h.Hurt > 0.05f || h.Dead ? 4 : h.Phase == HeroPhase.Roll ? 3 : h.Phase == HeroPhase.Windup || h.Phase == HeroPhase.Active || h.Phase == HeroPhase.Recover ? 2 : run ? 1 : 0;
            int f = face, use = act;
            if (_count[f, use] == 0) f = 1 - face;
            if (_count[f, use] == 0) { f = face; use = 0; }
            if (_count[f, use] == 0) f = 1 - face;
            int n = _count[f, use];
            int frame = 0;
            if (n > 1)
            {
                if (use == 1) frame = (int)(_runDist / Stride) % n;
                else if (use == 2)
                {
                    int step = h.Phase == HeroPhase.Windup ? 0 : h.Phase == HeroPhase.Active ? 1 : 2;
                    frame = Mathf.Min(step, n - 1);
                }
                else if (use == 3)
                {
                    float u = 1f - Mathf.Clamp01(h.RollLeft / Hero.RollTime);
                    frame = Mathf.Min(n - 1, (int)(u * n));
                }
                else frame = (int)(_time * 10f) % n;
            }
            if (f != _shownFace || use != _shownAct || frame != _shownFrame)
            {
                _shownFace = f; _shownAct = use; _shownFrame = frame;
                Texture2D a = n > 0 ? _frames[f, use, frame] : _fallback;
                Texture2D c = _count[f, 4] > 0 ? _frames[f, 4, 0] : _count[1 - f, 4] > 0 ? _frames[1 - f, 4, 0] : a;
                _body.Picture(a, c, Tall);
                _crack.Picture(a, c, Tall);
            }
            float sx = 1f, sy = 1f, pitch = 0f, lean = 0f;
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
                else if (run)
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
            float lost = (Hero.Full - Mathf.Clamp(h.Petals, 0, Hero.Full)) / (float)Hero.Full;
            _body.Turn(_painted ? 0f : lost * 0.8f);
            _body.Flash(_flash > 0f, _white);
            _body.Aim(cam, flip, sx, sy, pitch, lean);
            bool split = !_painted && lost > 0.15f && !h.Dead;
            _crack.Show(split);
            if (split)
            {
                _crack.Turn(0.4f + lost);
                _crack.Flash(_flash > 0f, _white);
                _crack.transform.position = transform.position + _body.transform.right * (0.07f + lost * 0.1f);
                _crack.Aim(cam, flip, sx, sy, pitch, lean);
            }
            Hole(cam, h);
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
            bool show = _holeOk && !h.Dead && !h.Falling;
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
