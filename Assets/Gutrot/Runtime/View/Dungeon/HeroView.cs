using UnityEngine;

namespace Gutrot
{
    /// <summary>The survivor. Painted frames when they exist, otherwise a puffcap that squashes, leans and bounces.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class HeroView : MonoBehaviour
    {
        static readonly string[] Faces = { "front", "back" };
        static readonly string[] Acts = { "idle", "run", "hit", "roll", "hurt" };
        const int MaxFrames = 6;

        PaintBill _body, _crack;
        Texture2D[,,] _frames;
        Texture2D _fallback, _white;
        int[,] _count;
        bool _painted;
        Ring _ring;
        float _time, _flash;
        int _shownFace = -1, _shownAct = -1, _shownFrame = -1;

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
            _body = PaintBill.Make(transform, first, 0.78f);
            _crack = PaintBill.Make(transform, first, 0.78f);
            _crack.Show(false);
        }

        public void Flash() { _flash = 0.07f; }

        public void Sync(Ring ring, float real, float scaled)
        {
            _ring = ring;
            _time += scaled;
            if (_flash > 0f) _flash -= real;
            Hero h = ring.Hero;
            float hop = 0f;
            bool run = h.V.sqrMagnitude > 0.35f && h.Phase != HeroPhase.Roll && !h.Falling && !h.Dead;
            if (!h.Falling) hop = Mathf.Abs(Mathf.Sin(_time * (run ? 14f : 3.2f))) * (_painted ? 0.03f : 0.065f) * (run ? 1f : 0.45f);
            transform.position = new Vector3(h.P.x, h.Feet + hop, h.P.y);
        }

        void LateUpdate()
        {
            if (_ring == null || _body == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            _body.transform.localPosition = Vector3.zero;
            Hero h = _ring.Hero;
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            Vector3 right = cam.transform.right; right.y = 0f;
            int face = 0;
            float flip = 1f;
            if (fwd.sqrMagnitude > 1e-4f)
                face = Vector2.Dot(h.Face, new Vector2(fwd.x, fwd.z)) > 0.15f ? 1 : 0;
            if (right.sqrMagnitude > 1e-4f)
                flip = h.Face.x * right.x + h.Face.y * right.z >= 0f ? 1f : -1f;
            bool run = h.V.sqrMagnitude > 0.35f && h.Phase != HeroPhase.Roll && !h.Falling;
            int act = h.Hurt > 0.05f || h.Dead ? 4 : h.Phase == HeroPhase.Roll ? 3 : h.Phase == HeroPhase.Windup || h.Phase == HeroPhase.Active || h.Phase == HeroPhase.Recover ? 2 : run ? 1 : 0;
            float amp = _painted ? 1f : 1.4f;
            float sx = 1f, sy = 1f, pitch = 0f, lean = 0f;
            if (h.Dead) { pitch = 72f; sy = 0.42f; sx = 1.2f; }
            else if (h.Phase == HeroPhase.Roll) { sx = 1.3f * amp; sy = 0.6f; lean = flip * 10f; }
            else if (h.Falling) { sx = 1.12f; sy = 0.72f; pitch = 30f; }
            else if (h.Phase == HeroPhase.Active) { sx = 0.88f; sy = 1.18f; }
            else if (run)
            {
                float step = Mathf.Sin(_time * 14f);
                sx = 1f + Mathf.Abs(step) * 0.09f * amp;
                sy = 1f - Mathf.Abs(step) * 0.09f * amp;
                lean = Mathf.Clamp(Vector2.Dot(new Vector2(-h.Face.y, h.Face.x), h.V) * -3.5f, -12f, 12f);
            }
            else
            {
                float breath = 1f + Mathf.Sin(_time * 3.2f) * (_painted ? 0.015f : 0.035f);
                sy = breath;
                sx = 1f / breath;
            }
            int use = _count[face, act] > 0 ? act : 0;
            int n = _count[face, use];
            int frame = n > 1 ? (int)(_time * (use == 1 ? 12f : 10f)) % n : 0;
            if (face != _shownFace || use != _shownAct || frame != _shownFrame)
            {
                _shownFace = face; _shownAct = use; _shownFrame = frame;
                Texture2D a = n > 0 ? _frames[face, use, frame] : _fallback;
                Texture2D c = _count[face, 4] > 0 ? _frames[face, 4, 0] : a;
                _body.Picture(a, c, 0.78f);
                _crack.Picture(a, c, 0.78f);
            }
            float lost = (Hero.Full - Mathf.Clamp(h.Petals, 0, Hero.Full)) / (float)Hero.Full;
            _body.Turn(lost * 0.8f);
            _body.Flash(_flash > 0f, _white);
            _body.Aim(cam, flip, sx, sy, pitch, lean);
            bool split = lost > 0.15f && !h.Dead;
            _crack.Show(split);
            if (!split) return;
            _crack.Turn(0.4f + lost);
            _crack.Flash(_flash > 0f, _white);
            _crack.transform.position = transform.position + _body.transform.right * (0.07f + lost * 0.1f);
            _crack.Aim(cam, flip, sx, sy, pitch, lean);
        }
    }
}
