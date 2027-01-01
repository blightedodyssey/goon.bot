using UnityEngine;

namespace Gutrot
{
    /// <summary>The rib's tendon, the jaw's torn shot, and the spores sitting where they settled.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        PaintBill _line, _shot, _toss;
        PaintBill[] _spore;
        Texture2D _bone, _mint, _stone, _jaw;
        Transform _arc;
        int _puffed = -1, _arcSwing = -1, _tossKind = -1;

        public void Build()
        {
            _bone = Resources.Load<Texture2D>("Paint/oldrib_0");
            if (_bone == null) _bone = Resources.Load<Texture2D>("Paint/pebblet_0");
            _mint = Resources.Load<Texture2D>("Paint/puffcap_0");
            _stone = Resources.Load<Texture2D>("Paint/pebblet_0");
            if (_stone == null) _stone = _bone;
            _jaw = Resources.Load<Texture2D>("Paint/ribcurl_0");
            if (_jaw == null) _jaw = _bone;
            _line = PaintBill.Make(transform, _bone, 0.08f);
            _line.Show(false);
            _shot = PaintBill.Make(transform, _bone, 0.22f);
            _shot.Show(false);
            _spore = new PaintBill[24];
            for (int i = 0; i < _spore.Length; i++)
            {
                _spore[i] = PaintBill.Make(transform, _mint, 0.16f);
                _spore[i].Show(false);
            }
            _toss = PaintBill.Make(transform, _stone != null ? _stone : _bone, 0.28f);
            _toss.Show(false);
            ArcMesh();
        }

        void ArcMesh()
        {
            Material mat = Look.TwoSided != null ? Look.TwoSided : Look.Solid;
            if (mat == null) return;
            var kit = new MeshKit();
            Color ink = MeshKit.Tone(Look.Honey, 0.55f, 1.15f);
            var n0 = new Vector3(-0.05f, 0.02f, 0.18f);
            var n1 = new Vector3(0.05f, 0.02f, 0.18f);
            var f0 = new Vector3(-0.14f, 0.02f, 1f);
            var f1 = new Vector3(0.14f, 0.02f, 1f);
            kit.Tri(n0, f0, n1, ink, ink, ink);
            kit.Tri(n1, f0, f1, ink, ink, ink);
            var go = new GameObject("Arc");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = kit.Bake("SwingArc");
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _arc = go.transform;
            go.SetActive(false);
        }

        public void Sync(Ring ring)
        {
            Camera cam = Camera.main;
            if (ring.Hero.Phase == HeroPhase.Active && _puffed != ring.Hero.SwingId)
            {
                _puffed = ring.Hero.SwingId;
                Color ink = ring.Hero.SwingKind == WeaponKind.Jaw ? Look.Bone : ring.Hero.SwingKind == WeaponKind.Bell ? Look.Plum : Look.Honey;
                Vector3 at = new Vector3(ring.Hero.P.x, ring.Hero.Feet + 0.4f, ring.Hero.P.y);
                Fx.Puff(at + new Vector3(ring.Hero.Face.x, 0.1f, ring.Hero.Face.y) * 0.8f, ink, 7, 0.07f, 2.2f);
            }
            bool line = ring.HookOn;
            _line.Show(line && _bone != null);
            if (line)
            {
                Vector2 a = ring.Hero.P, b = ring.HookP;
                Vector2 d = b - a;
                float len = Mathf.Max(0.05f, d.magnitude);
                _line.transform.position = new Vector3((a.x + b.x) * 0.5f, ring.Hero.Feet + 0.45f, (a.y + b.y) * 0.5f);
                if (d.sqrMagnitude > 1e-4f)
                    _line.transform.rotation = Quaternion.FromToRotation(Vector3.right, new Vector3(d.x, 0f, d.y));
                _line.transform.localScale = new Vector3(len, 0.06f, 1f);
            }
            _shot.Show(ring.ShotOn && _bone != null);
            if (ring.ShotOn)
                _shot.transform.position = new Vector3(ring.ShotP.x, 0.35f + Yard.Height(ring.ShotP.x, ring.ShotP.y), ring.ShotP.y);
            for (int i = 0; i < ring.Spores.Length; i++)
            {
                bool on = ring.Spores[i].On && _mint != null;
                _spore[i].Show(on);
                if (!on) continue;
                Vector2 p = ring.Spores[i].P;
                float bob = ring.Spores[i].Mine ? 0.08f : 0.03f;
                _spore[i].transform.position = new Vector3(p.x, Yard.Height(p.x, p.y) + 0.12f + bob, p.y);
                if (cam != null) _spore[i].Aim(cam, 1f, ring.Spores[i].Mine ? 1.3f : 1f, 1f, 0f, 0f);
            }
            if (cam != null && ring.ShotOn) _shot.Aim(cam, 1f, 1f, 1f, 0f, 0f);
            SwingArc(ring);
            Toss(ring, cam);
        }

        void SwingArc(Ring ring)
        {
            if (_arc == null) return;
            Hero h = ring.Hero;
            bool on = h.Phase == HeroPhase.Active && h.Move >= 0;
            Swing s = default;
            if (on)
            {
                s = WeaponBook.Get(h.SwingKind, h.Move);
                on = s.Reach > 0f && s.Live > 0.001f;
            }
            _arc.gameObject.SetActive(on);
            if (!on) return;
            if (_arcSwing != h.SwingId)
            {
                _arcSwing = h.SwingId;
                Sfx.Tick(0.22f);
            }
            float u = Mathf.Clamp01((h.At - h.Wind) / s.Live);
            float yaw = Mathf.Lerp(-s.Arc * 0.5f, s.Arc * 0.5f, u);
            Vector3 face = new Vector3(h.Face.x, 0f, h.Face.y);
            if (face.sqrMagnitude < 1e-6f) face = Vector3.forward;
            _arc.position = new Vector3(h.P.x, h.Feet + 0.35f, h.P.y);
            _arc.rotation = Quaternion.LookRotation(face) * Quaternion.Euler(0f, yaw, 0f);
            float thick = h.Move == WeaponBook.Heavy ? 1.45f : 1f;
            _arc.localScale = new Vector3(thick, 1f, s.Reach);
        }

        void Toss(Ring ring, Camera cam)
        {
            if (_toss == null) return;
            bool on = ring.TossOn && PictureFor(ring.TossKind) != null;
            _toss.Show(on);
            if (!on) return;
            int kind = (int)ring.TossKind;
            if (kind != _tossKind)
            {
                _tossKind = kind;
                Texture2D tex = PictureFor(ring.TossKind);
                _toss.Picture(tex, tex, ring.TossKind == Gullet.Spore ? 0.62f : 0.28f);
            }
            Vector2 p = ring.TossP;
            _toss.transform.position = new Vector3(p.x, Yard.Height(p.x, p.y) + 0.22f, p.y);
            if (cam == null) return;
            float s = ring.TossKind == Gullet.Spore ? 1.7f : ring.TossKind == Gullet.Stone ? 1.45f : 1f;
            _toss.Aim(cam, 1f, s, s, 0f, 0f);
        }

        Texture2D PictureFor(Gullet kind)
        {
            if (kind == Gullet.Spore) return _mint;
            if (kind == Gullet.Stone) return _stone;
            if (kind == Gullet.Jaw) return _jaw;
            return _bone;
        }
    }
}
