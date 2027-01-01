using UnityEngine;

namespace Gutrot
{
    /// <summary>The rib's tendon, the jaw's torn shot, and the spores sitting where they settled.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        PaintBill _line, _shot;
        PaintBill[] _spore;
        Texture2D _bone, _mint;
        int _puffed = -1;

        public void Build()
        {
            _bone = Resources.Load<Texture2D>("Paint/oldrib_0");
            if (_bone == null) _bone = Resources.Load<Texture2D>("Paint/pebblet_0");
            _mint = Resources.Load<Texture2D>("Paint/puffcap_0");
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
        }
    }
}
