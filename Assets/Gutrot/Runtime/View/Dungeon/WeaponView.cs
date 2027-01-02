using UnityEngine;

namespace Gutrot
{
    /// <summary>The rib's tendon, the jaw's torn shot, and the spores sitting where they settled.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        PaintBill _line, _shot, _toss, _chain, _grip;
        PaintBill[] _spore;
        Texture2D _bone, _mint, _stone, _jaw;
        Texture2D[] _arm;
        Transform _arc, _shock, _pulse, _beat;
        Transform[] _mark;
        int _puffed = -1, _tossKind = -1, _goldSwing = -2, _gripKind = -1;
        float _gripFlip = 1f;
        static readonly float[] GripTall = { 0.42f, 0.46f, 0.40f };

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
            _chain = PaintBill.Make(transform, _bone, 0.05f);
            _chain.Show(false);
            _arm = new Texture2D[3];
            _arm[(int)WeaponKind.Rib] = Resources.Load<Texture2D>("Paint/arm_rib");
            _arm[(int)WeaponKind.Jaw] = Resources.Load<Texture2D>("Paint/arm_jaw");
            _arm[(int)WeaponKind.Bell] = Resources.Load<Texture2D>("Paint/arm_bell");
            Texture2D grip = _arm[0] ?? _arm[1] ?? _arm[2];
            if (grip != null)
            {
                _grip = PaintBill.Make(transform, grip, GripTall[0]);
                _grip.Show(false);
            }
            ArcMesh();
            _shock = RingMesh("Shock", Look.Bone);
            _pulse = RingMesh("Pulse", Look.Honey);
            _beat = RingMesh("Beat", Look.Butter);
            _mark = new Transform[8];
            for (int i = 0; i < _mark.Length; i++) _mark[i] = RingMesh("Mark", Look.Honey);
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

        Transform RingMesh(string name, Color ink)
        {
            Material mat = Look.TwoSided != null ? Look.TwoSided : Look.Solid;
            if (mat == null) return null;
            var kit = new MeshKit();
            Color tone = MeshKit.Tone(ink, 0.45f, 1.2f);
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n;
                float a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * 0.82f, 0.02f, Mathf.Sin(a0) * 0.82f);
                Vector3 i1 = new Vector3(Mathf.Cos(a1) * 0.82f, 0.02f, Mathf.Sin(a1) * 0.82f);
                Vector3 o0 = new Vector3(Mathf.Cos(a0), 0.02f, Mathf.Sin(a0));
                Vector3 o1 = new Vector3(Mathf.Cos(a1), 0.02f, Mathf.Sin(a1));
                kit.Tri(i0, o0, i1, tone, tone, tone);
                kit.Tri(i1, o0, o1, tone, tone, tone);
            }
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = kit.Bake(name);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        public void Sync(Ring ring)
        {
            Camera cam = Camera.main;
            if (ring.Hero.Phase == HeroPhase.Active && _puffed != ring.Hero.SwingId)
            {
                _puffed = ring.Hero.SwingId;
                bool gold = ring.GoldSwing == ring.Hero.SwingId;
                Color ink = gold ? Look.Honey : ring.Hero.SwingKind == WeaponKind.Jaw ? Look.Bone : ring.Hero.SwingKind == WeaponKind.Bell ? Look.Plum : Look.Honey;
                Vector3 at = new Vector3(ring.Hero.P.x, ring.Hero.Feet + 0.4f, ring.Hero.P.y);
                Vector3 tip = at + new Vector3(ring.Hero.Face.x, 0.1f, ring.Hero.Face.y) * 0.8f;
                Fx.Puff(tip, ink, gold ? 12 : 7, 0.07f, gold ? 3.2f : 2.2f);
                if (gold && _goldSwing != ring.GoldSwing)
                {
                    _goldSwing = ring.GoldSwing;
                    Fx.Puff(tip, Look.Honey, 8, 0.1f, 1.4f);
                }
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
                _shot.transform.position = new Vector3(ring.ShotP.x, 0.35f + ring.Ground.Height(ring.ShotP.x, ring.ShotP.y, ring.Hero.GroundY), ring.ShotP.y);
            for (int i = 0; i < ring.Spores.Length; i++)
            {
                bool on = ring.Spores[i].On && _mint != null;
                _spore[i].Show(on);
                if (!on) continue;
                Vector2 p = ring.Spores[i].P;
                float bob = ring.Spores[i].Mine ? 0.08f : 0.03f;
                _spore[i].transform.position = new Vector3(p.x, ring.Ground.Height(p.x, p.y, ring.Hero.GroundY) + 0.12f + bob, p.y);
                if (cam != null) _spore[i].Aim(cam, 1f, ring.Spores[i].Mine ? 1.3f : 1f, 1f, 0f, 0f);
            }
            if (cam != null && ring.ShotOn) _shot.Aim(cam, 1f, 1f, 1f, 0f, 0f);
            SwingArc(ring);
            Toss(ring, cam);
            Chain(ring);
            Rings(ring);
            Grip(ring, cam);
        }

        void Grip(Ring ring, Camera cam)
        {
            if (_grip == null) return;
            Hero h = ring.Hero;
            bool weaponMove = h.Act == HeroAct.Attack || h.Act == HeroAct.Plunge;
            int kind = (int)h.Hand;
            bool on = cam != null && !weaponMove && !h.Dead && !h.Falling && _arm[kind] != null;
            _grip.Show(on);
            if (!on) return;
            Texture2D tex = _arm[kind];
            if (kind != _gripKind)
            {
                _gripKind = kind;
                _grip.Picture(tex, tex, GripTall[kind]);
            }
            Vector2 face = h.Face.sqrMagnitude > 1e-4f ? h.Face.normalized : Vector2.up;
            Vector3 right = cam.transform.right; right.y = 0f;
            if (right.sqrMagnitude > 1e-4f)
            {
                float side = (face.x * right.x + face.y * right.z) / right.magnitude;
                if (side > 0.12f) _gripFlip = 1f; else if (side < -0.12f) _gripFlip = -1f;
            }
            float tall = GripTall[kind];
            float width = tall * tex.width / (float)Mathf.Max(1, tex.height);
            Vector3 hand = new Vector3(h.P.x, h.Feet + 0.92f, h.P.y) + new Vector3(face.x, 0f, face.y) * 0.08f;
            _grip.transform.position = hand;
            _grip.Fade(1f);
            _grip.Aim(cam, _gripFlip, 1f, 1f, 0f, 0f);
            if (right.sqrMagnitude > 1e-4f)
            {
                right.Normalize();
                _grip.transform.position += right * (_gripFlip * width * 0.5f) - cam.transform.forward * 0.03f;
            }
        }

        void Chain(Ring ring)
        {
            if (_chain == null) return;
            Hero h = ring.Hero;
            bool on = h.SwingKind == WeaponKind.Bell && (ring.BellOn || h.Phase == HeroPhase.Windup || h.Phase == HeroPhase.Active);
            _chain.Show(on && _bone != null);
            if (!on) return;
            Vector2 b = ring.BellOn ? ring.BellP : h.P + (h.Face.sqrMagnitude > 1e-4f ? h.Face.normalized : Vector2.up) * 1.1f;
            Vector2 a = h.P;
            Vector2 d = b - a;
            float len = Mathf.Max(0.05f, d.magnitude);
            _chain.transform.position = new Vector3((a.x + b.x) * 0.5f, h.Feet + 0.7f, (a.y + b.y) * 0.5f);
            if (d.sqrMagnitude > 1e-4f)
                _chain.transform.rotation = Quaternion.FromToRotation(Vector3.right, new Vector3(d.x, 0.15f, d.y));
            _chain.transform.localScale = new Vector3(len, 0.04f, 1f);
        }

        void Rings(Ring ring)
        {
            PlaceRing(ring, _shock, ring.ShockOn, ring.ShockP, Mathf.Lerp(0.25f, Feel.ShockRadius, Mathf.Clamp01(ring.ShockAge / 0.4f)), 0.04f);
            PlaceRing(ring, _pulse, ring.RingPulse > 0.02f, ring.Hero.P, Mathf.Lerp(0.2f, Feel.HaltRadius, 1f - ring.RingPulse), ring.Hero.Feet + 0.03f);
            bool bell = ring.Hero.Hand == WeaponKind.Bell && !ring.Hero.Dead;
            float u = Feel.BeatTime > 0f ? Mathf.Clamp01(ring.Beat / Feel.BeatTime) : 0f;
            PlaceRing(ring, _beat, bell, ring.Hero.P, Mathf.Lerp(1.15f, 0.16f, u), ring.Hero.Feet + 0.03f);
            int shown = 0;
            if (_mark != null)
            {
                for (int i = 0; i < ring.FoeN && shown < _mark.Length; i++)
                {
                    if (!Foe.Ripe(ring.Foes[i])) continue;
                    PlaceRing(ring, _mark[shown], true, ring.Foes[i].P, 0.42f, 0.04f);
                    shown++;
                }
                for (int i = shown; i < _mark.Length; i++) PlaceRing(ring, _mark[i], false, Vector2.zero, 1f, 0f);
            }
        }

        static void PlaceRing(Ring r, Transform ring, bool on, Vector2 at, float radius, float y)
        {
            if (ring == null) return;
            ring.gameObject.SetActive(on);
            if (!on) return;
            float ground = y > 0.2f ? y : r.Ground.Height(at.x, at.y, r.Hero.GroundY) + y;
            ring.position = new Vector3(at.x, ground, at.y);
            ring.localScale = new Vector3(Mathf.Max(0.05f, radius), 1f, Mathf.Max(0.05f, radius));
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
            _toss.transform.position = new Vector3(p.x, ring.Ground.Height(p.x, p.y, ring.Hero.GroundY) + 0.22f, p.y);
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
