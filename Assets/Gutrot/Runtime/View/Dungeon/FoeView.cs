using UnityEngine;

namespace Gutrot
{
    /// <summary>Puffcap, pebblet, ribcurl. A tell swells them. Lost parts crack the body. No numbers.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class FoeView : MonoBehaviour
    {
        const int Slots = 8, Cracks = 2;

        struct Slot
        {
            public PaintBill Body;
            public PaintBill[] Extra;
            public FoeKind Kind;
            public bool Made;
            public float Flash;
        }

        Slot[] _slot;
        Texture2D _white;
        Ring _ring;
        float _time;

        public void Build()
        {
            _slot = new Slot[Slots];
            _white = Resources.Load<Texture2D>("Paint/puffcap_0");
            for (int i = 0; i < Slots; i++)
            {
                _slot[i].Body = PaintBill.Make(transform, _white, 1f);
                _slot[i].Body.Show(false);
                _slot[i].Extra = new PaintBill[Cracks];
                for (int c = 0; c < Cracks; c++)
                {
                    _slot[i].Extra[c] = PaintBill.Make(transform, _white, 1f);
                    _slot[i].Extra[c].Show(false);
                }
            }
        }

        public void Flash(int who)
        {
            if (_slot == null || who < 0 || who >= Slots) return;
            _slot[who].Flash = 0.07f;
        }

        public void Sync(Ring ring, float real, float scaled)
        {
            _ring = ring;
            _time += scaled;
            if (_slot == null) return;
            for (int i = 0; i < Slots; i++)
            {
                if (_slot[i].Flash > 0f) _slot[i].Flash -= scaled;
                bool live = ring != null && i < ring.FoeN && ring.Foes[i].Live;
                if (!live)
                {
                    if (_slot[i].Made) Hide(i);
                    continue;
                }
                Foe f = ring.Foes[i];
                if (!_slot[i].Made || _slot[i].Kind != f.Kind) Dress(i, f.Kind);
                float tall = f.Kind == FoeKind.Nurse ? 1.28f : f.Kind == FoeKind.Roller ? 1.05f : 1.12f;
                float lift = f.Kind == FoeKind.Hinge && f.Mode == FoeMode.Fold ? 0.02f : 0f;
                _slot[i].Body.transform.position = new Vector3(f.P.x, Yard.Height(f.P.x, f.P.y) + lift, f.P.y);
            }
        }

        void Dress(int i, FoeKind kind)
        {
            string name = kind == FoeKind.Nurse ? "puffcap" : kind == FoeKind.Roller ? "pebblet" : "ribcurl";
            Texture2D a = Resources.Load<Texture2D>("Paint/" + name + "_0");
            Texture2D c = Resources.Load<Texture2D>("Paint/" + name + "_2");
            if (c == null) c = a;
            float h = kind == FoeKind.Nurse ? 1.28f : kind == FoeKind.Roller ? 1.05f : 1.12f;
            _slot[i].Body.Picture(a, c, h);
            for (int k = 0; k < Cracks; k++) _slot[i].Extra[k].Picture(a, c, h * 0.92f);
            _slot[i].Body.Show(a != null);
            _slot[i].Kind = kind;
            _slot[i].Made = true;
        }

        void Hide(int i)
        {
            _slot[i].Body.Show(false);
            for (int c = 0; c < Cracks; c++) _slot[i].Extra[c].Show(false);
            _slot[i].Made = false;
        }

        void LateUpdate()
        {
            if (_ring == null || _slot == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            for (int i = 0; i < _ring.FoeN && i < Slots; i++)
            {
                Foe f = _ring.Foes[i];
                if (!f.Live || !_slot[i].Made) continue;
                var body = _slot[i].Body;
                Vector3 pos = body.transform.position;
                float told = f.Mode == FoeMode.Tell && f.TellDur > 0.01f ? 1f - Mathf.Clamp01(f.ModeT / f.TellDur) : 0f;
                if (told > 0.68f)
                    pos += new Vector3(f.Face.x, 0f, f.Face.y) * ((told - 0.68f) / 0.32f * 0.46f);
                body.transform.position = pos;
                float sx = 1f, sy = 1f, pitch = 0f, lean = 0f;
                if (f.Kind == FoeKind.Hinge && (f.Mode == FoeMode.Fold || f.Mode == FoeMode.Tell))
                {
                    pitch = Mathf.Lerp(78f, 10f, told);
                    sy = Mathf.Lerp(0.26f, 1.18f, told);
                    sx = Mathf.Lerp(1.25f, 0.86f, told);
                    if (told > 0.62f)
                    {
                        float bite = (told - 0.62f) / 0.38f;
                        sy = Mathf.Lerp(sy, 0.62f, bite);
                        sx = Mathf.Lerp(sx, 1.4f, bite);
                    }
                }
                else if (f.Kind == FoeKind.Roller && f.Mode == FoeMode.Tell)
                {
                    sy = Mathf.Lerp(0.62f, 1.28f, told);
                    sx = Mathf.Lerp(1.34f, 0.78f, told);
                    pitch = Mathf.Lerp(16f, -8f, told);
                }
                else if (f.Mode == FoeMode.Tell)
                {
                    float wind = told < 0.72f ? told / 0.72f : 1f;
                    sy = 1.16f + wind * 0.16f;
                    sx = 0.84f;
                    pitch = -20f * wind;
                    if (told > 0.72f)
                    {
                        float lunge = (told - 0.72f) / 0.28f;
                        sy = Mathf.Lerp(1.28f, 0.74f, lunge);
                        sx = Mathf.Lerp(0.84f, 1.32f, lunge);
                        pitch = Mathf.Lerp(-20f, 18f, lunge);
                    }
                }
                else if (f.Mode == FoeMode.Roll)
                {
                    float spin = Mathf.Sin(_time * 28f);
                    sx = 1.15f; sy = 0.86f; lean = spin * 14f;
                }
                else if (f.Mode == FoeMode.Stagger) { sx = 1.18f; sy = 0.74f; lean = 8f; }
                else
                {
                    float b = 1f + Mathf.Sin(_time * 3f + i) * 0.02f;
                    sy = b; sx = 1f / b;
                }
                if (f.Open) sy *= 1.08f;
                if (f.Squash > 0.01f)
                {
                    sx *= 1f + 0.55f * f.Squash;
                    sy *= 1f - 0.42f * f.Squash;
                    lean += 14f * f.Squash;
                }
                if (f.Pinned) { sx *= 1.28f; sy *= 0.66f; pitch += 22f; }
                if (f.Slow < 0.85f) sy *= 0.92f;
                float lost = f.Max > 0 ? 1f - Mathf.Clamp01(f.Parts / (float)f.Max) : 0f;
                body.Turn(f.Open ? 0.75f : lost * 0.7f);
                body.Flash(_slot[i].Flash > 0f, _white);
                body.Aim(cam, 1f, sx, sy, pitch, lean);
                int cracks = lost <= 0.05f ? 0 : lost < 0.5f ? 1 : 2;
                for (int c = 0; c < Cracks; c++)
                {
                    bool on = c < cracks;
                    _slot[i].Extra[c].Show(on);
                    if (!on) continue;
                    _slot[i].Extra[c].transform.position = body.transform.position + body.transform.right * (0.1f + c * 0.12f) + Vector3.up * (c * 0.05f);
                    _slot[i].Extra[c].Turn(0.45f + lost);
                    _slot[i].Extra[c].Flash(_slot[i].Flash > 0f, _white);
                    _slot[i].Extra[c].Aim(cam, 1f, sx, sy, pitch, lean + (c + 1) * 4f);
                }
            }
        }
    }
}
