using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Plain boxes for the grey test room: floor marks, ledge, stair, pool, posts, gap, wall and box figures. No paintings.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class GreyRoomView : MonoBehaviour
    {
        Material _mat;
        Transform _actors, _heroRoot, _stick, _reach;
        MeshFilter _stickR;
        MeshRenderer _reachR;
        MeshFilter _reachF;
        Mesh _reachMesh;
        readonly Mesh[] _stickMesh = new Mesh[3];
        readonly float[] _stickLen = { 1.55f, 1.15f, 1.35f };
        int _stickKind = -1;
        readonly Mesh[] _foeMesh = new Mesh[6];
        readonly Transform[] _foeRoot = new Transform[8];
        readonly Transform[] _foeBody = new Transform[8];
        readonly MeshFilter[] _foeR = new MeshFilter[8];
        Transform _hook, _shot, _toss;
        MeshFilter _tossR;
        readonly Transform[] _spore = new Transform[24];
        readonly List<Vector3> _rv = new List<Vector3>(70);
        readonly List<Color> _rc = new List<Color>(70);
        readonly List<int> _rt = new List<int>(200);
        float _reachLeft;
        int _reachSwing = -1;
        Ring _ring;
        float _time;

        static readonly Color FloorCol = new Color(0.58f, 0.60f, 0.62f);
        static readonly Color FloorSide = new Color(0.34f, 0.36f, 0.39f);
        static readonly Color MinorMark = new Color(0.34f, 0.36f, 0.39f);
        static readonly Color MajorMark = new Color(0.93f, 0.90f, 0.80f);
        static readonly Color LedgeCol = new Color(0.72f, 0.74f, 0.76f);
        static readonly Color LedgeSide = new Color(0.38f, 0.40f, 0.43f);
        static readonly Color WallCol = new Color(0.82f, 0.80f, 0.76f);
        static readonly Color WallSide = new Color(0.46f, 0.44f, 0.42f);
        static readonly Color PostCol = new Color(0.50f, 0.53f, 0.58f);
        static readonly Color PoolCol = new Color(0.20f, 0.42f, 0.52f);
        static readonly Color PoolSide = new Color(0.28f, 0.34f, 0.40f);
        static readonly Color GapCol = new Color(0.07f, 0.07f, 0.09f);
        static readonly Color RimCol = new Color(0.66f, 0.64f, 0.60f);
        static readonly Color HeroBody = new Color(0.22f, 0.24f, 0.32f);
        static readonly Color HeroHead = new Color(0.78f, 0.70f, 0.62f);
        static readonly Color HeroNose = new Color(0.95f, 0.68f, 0.30f);

        public void Bind(Ring ring) { _ring = ring; }

        public void Build()
        {
            Shader shader = Resources.Load<Shader>("GutFlat");
            _mat = shader != null ? new Material(shader) { name = "Grey flat" } : Look.Solid;
            BuildRoom();
            BuildActors();
        }

        public void SetActors(bool on)
        {
            if (_actors != null) _actors.gameObject.SetActive(on);
        }

        static void AddBox(MeshKit kit, float x0, float y0, float z0, float x1, float y1, float z1, Color up, Color side)
        {
            Color u = MeshKit.Tone(up, 0f, 1f), s = MeshKit.Tone(side, 0f, 1f);
            var a = new Vector3(x0, y0, z0); var b = new Vector3(x1, y0, z0);
            var c = new Vector3(x1, y0, z1); var d = new Vector3(x0, y0, z1);
            var e = new Vector3(x0, y1, z0); var f = new Vector3(x1, y1, z0);
            var g = new Vector3(x1, y1, z1); var h = new Vector3(x0, y1, z1);
            kit.Tri(e, h, g, u, u, u); kit.Tri(e, g, f, u, u, u);
            kit.Tri(a, b, c, s, s, s); kit.Tri(a, c, d, s, s, s);
            kit.Tri(a, e, f, s, s, s); kit.Tri(a, f, b, s, s, s);
            kit.Tri(b, f, g, s, s, s); kit.Tri(b, g, c, s, s, s);
            kit.Tri(c, g, h, s, s, s); kit.Tri(c, h, d, s, s, s);
            kit.Tri(d, h, e, s, s, s); kit.Tri(d, e, a, s, s, s);
        }

        static void FlatQuad(MeshKit kit, float x0, float z0, float x1, float z1, float y, Color c)
        {
            Color l = MeshKit.Tone(c, 0f, 1f);
            var a = new Vector3(x0, y, z0); var d = new Vector3(x0, y, z1);
            var cc = new Vector3(x1, y, z1); var b = new Vector3(x1, y, z0);
            kit.Tri(a, d, cc, l, l, l);
            kit.Tri(a, cc, b, l, l, l);
        }

        static bool Covered(float x, float z) => Grey.OnLedge(x, z) || Grey.OnSteps(x, z);

        static void Marks(MeshKit kit, float x0, float x1, float z0, float z1, float y, bool skip)
        {
            int i0 = Mathf.CeilToInt(x0), i1 = Mathf.FloorToInt(x1);
            for (int i = i0; i <= i1; i++)
            {
                float w = i % 5 == 0 ? 0.085f : 0.028f;
                Color c = i % 5 == 0 ? MajorMark : MinorMark;
                for (float z = z0; z < z1 - 0.001f; z += 0.5f)
                {
                    float cz = z + 0.25f;
                    if (skip && (Grey.InPool(i, cz) || Grey.InGap(i, cz) || Covered(i, cz))) continue;
                    FlatQuad(kit, i - w * 0.5f, z, i + w * 0.5f, z + 0.5f, y, c);
                }
            }
            for (int i = i0; i <= i1; i++)
            {
                float w = i % 5 == 0 ? 0.085f : 0.028f;
                Color c = i % 5 == 0 ? MajorMark : MinorMark;
                for (float x = x0; x < x1 - 0.001f; x += 0.5f)
                {
                    float cx = x + 0.25f;
                    if (skip && (Grey.InPool(cx, i) || Grey.InGap(cx, i) || Covered(cx, i))) continue;
                    FlatQuad(kit, x, i - w * 0.5f, x + 0.5f, i + w * 0.5f, y, c);
                }
            }
        }

        void BuildRoom()
        {
            var kit = new MeshKit();
            for (int ix = 0; ix < 60; ix++)
                for (int iz = 0; iz < 60; iz++)
                {
                    float x0 = -15f + ix * 0.5f, z0 = -15f + iz * 0.5f;
                    float cx = x0 + 0.25f, cz = z0 + 0.25f;
                    if (Grey.InPool(cx, cz) || Grey.InGap(cx, cz)) continue;
                    FlatQuad(kit, x0, z0, x0 + 0.5f, z0 + 0.5f, 0f, FloorCol);
                }
            Marks(kit, -14f, 14f, -15f, 15f, 0.008f, true);
            Marks(kit, Grey.LedgeX0, Grey.LedgeX1, Grey.LedgeZ0, Grey.LedgeZ1, Grey.LedgeHigh + 0.008f, false);

            AddBox(kit, Grey.LedgeX0, 0f, Grey.LedgeZ0, Grey.LedgeX1, Grey.LedgeHigh, Grey.LedgeZ1, LedgeCol, LedgeSide);
            int seg = 12;
            for (int i = 0; i < seg; i++)
            {
                float xa = Mathf.Lerp(Grey.StairX0, Grey.StairX1, i / (float)seg);
                float xb = Mathf.Lerp(Grey.StairX0, Grey.StairX1, (i + 1) / (float)seg);
                float ya = Mathf.Lerp(0f, Grey.LedgeHigh, i / (float)seg);
                float yb = Mathf.Lerp(0f, Grey.LedgeHigh, (i + 1) / (float)seg);
                Color top = MeshKit.Tone(LedgeCol, 0f, 1f), side = MeshKit.Tone(LedgeSide, 0f, 1f);
                Vector3 a = new Vector3(xa, ya, Grey.StairZ0), d = new Vector3(xa, ya, Grey.StairZ1);
                Vector3 cc = new Vector3(xb, yb, Grey.StairZ1), b = new Vector3(xb, yb, Grey.StairZ0);
                kit.Tri(a, d, cc, top, top, top); kit.Tri(a, cc, b, top, top, top);
                Vector3 l0 = new Vector3(xa, 0f, Grey.StairZ0), l1 = new Vector3(xb, 0f, Grey.StairZ0);
                Vector3 r0 = new Vector3(xa, 0f, Grey.StairZ1), r1 = new Vector3(xb, 0f, Grey.StairZ1);
                kit.Tri(l0, a, b, side, side, side); kit.Tri(l0, b, l1, side, side, side);
                kit.Tri(r0, cc, d, side, side, side); kit.Tri(r0, r1, cc, side, side, side);
            }

            float py = Grey.PoolY;
            AddBox(kit, Grey.PoolX0, py - 0.2f, Grey.PoolZ0, Grey.PoolX1, py, Grey.PoolZ1, PoolCol, PoolSide);
            AddBox(kit, Grey.PoolX0, py, Grey.PoolZ0, Grey.PoolX0 + 0.08f, 0f, Grey.PoolZ1, PoolSide, PoolSide);
            AddBox(kit, Grey.PoolX1 - 0.08f, py, Grey.PoolZ0, Grey.PoolX1, 0f, Grey.PoolZ1, PoolSide, PoolSide);
            AddBox(kit, Grey.PoolX0, py, Grey.PoolZ0, Grey.PoolX1, 0f, Grey.PoolZ0 + 0.08f, PoolSide, PoolSide);
            AddBox(kit, Grey.PoolX0, py, Grey.PoolZ1 - 0.08f, Grey.PoolX1, 0f, Grey.PoolZ1, PoolSide, PoolSide);

            float gy = Grey.GapY;
            AddBox(kit, Grey.GapX0, gy - 0.2f, Grey.GapZ0, Grey.GapX1, gy, Grey.GapZ1, GapCol, GapCol);
            AddBox(kit, Grey.GapX0, gy, Grey.GapZ0, Grey.GapX0 + 0.08f, 0f, Grey.GapZ1, PoolSide, PoolSide);
            AddBox(kit, Grey.GapX1 - 0.08f, gy, Grey.GapZ0, Grey.GapX1, 0f, Grey.GapZ1, PoolSide, PoolSide);
            AddBox(kit, Grey.GapX0, gy, Grey.GapZ0, Grey.GapX1, 0f, Grey.GapZ0 + 0.08f, PoolSide, PoolSide);
            AddBox(kit, Grey.GapX0, gy, Grey.GapZ1 - 0.08f, Grey.GapX1, 0f, Grey.GapZ1, PoolSide, PoolSide);

            for (int i = 0; i < Grey.Posts.Length; i++)
            {
                Vector2 p = Grey.Posts[i];
                kit.Move(new Vector3(p.x, 0f, p.y));
                kit.Prism(8, Grey.PillarR, Grey.PillarR, 2.4f, MeshKit.Tone(PostCol, 0f, 1f), MeshKit.Tone(LedgeCol, 0f, 1f));
            }
            kit.Move(Vector3.zero);

            for (int i = 0; i < Grey.Walls.Length; i++)
            {
                Grey.WallBox w = Grey.Walls[i];
                AddBox(kit, w.X0, 0f, w.Z0, w.X1, 2.2f, w.Z1, WallCol, WallSide);
            }

            AddBox(kit, -15.5f, 0f, -15.5f, -15f, 0.6f, 15.5f, RimCol, FloorSide);
            AddBox(kit, 15f, 0f, -15.5f, 15.5f, 0.6f, 15.5f, RimCol, FloorSide);
            AddBox(kit, -15f, 0f, -15.5f, 15f, 0.6f, -15f, RimCol, FloorSide);
            AddBox(kit, -15f, 0f, 15f, 15f, 0.6f, 15.5f, RimCol, FloorSide);

            Put(kit.Bake("GreyRoom"), _mat);
        }

        static Mesh Cube(string name, Color c)
        {
            var kit = new MeshKit();
            AddBox(kit, -0.5f, -0.5f, -0.5f, 0.5f, 0.5f, 0.5f, c, c);
            return kit.Bake(name);
        }

        Transform Node(string name, Transform parent, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        void BuildActors()
        {
            _actors = new GameObject("Actors").transform;
            _actors.SetParent(transform, false);
            _heroRoot = new GameObject("HeroBox").transform;
            _heroRoot.SetParent(_actors, false);
            Transform body = Node("Body", _heroRoot, Cube("HeroBody", HeroBody));
            body.localPosition = new Vector3(0f, 0.69f, 0f);
            body.localScale = new Vector3(0.48f, 1.38f, 0.30f);
            Transform head = Node("Head", _heroRoot, Cube("HeroHead", HeroHead));
            head.localPosition = new Vector3(0f, 1.565f, 0f);
            head.localScale = new Vector3(0.37f, 0.37f, 0.37f);
            Transform nose = Node("Nose", _heroRoot, Cube("HeroNose", HeroNose));
            nose.localPosition = new Vector3(0f, 1.56f, 0.31f);
            nose.localScale = new Vector3(0.12f, 0.12f, 0.25f);
            _stickMesh[0] = Cube("StickRib", Look.Honey);
            _stickMesh[1] = Cube("StickJaw", Look.Bone);
            _stickMesh[2] = Cube("StickBell", Look.Plum);
            _stick = Node("Stick", _heroRoot, _stickMesh[0]);
            _stickR = _stick.GetComponent<MeshFilter>();

            Color[] foeCol = { Look.Plum, Look.Slate, Look.Bone, Look.Ash, Look.Flesh, Look.Mint };
            for (int k = 0; k < _foeMesh.Length; k++) _foeMesh[k] = Cube("Foe" + k, foeCol[k]);
            for (int i = 0; i < 8; i++)
            {
                _foeRoot[i] = new GameObject("FoeBox" + i).transform;
                _foeRoot[i].SetParent(_actors, false);
                _foeBody[i] = Node("Body", _foeRoot[i], _foeMesh[0]);
                _foeR[i] = _foeBody[i].GetComponent<MeshFilter>();
                _foeRoot[i].gameObject.SetActive(false);
            }

            Mesh bone = Cube("Hook", Look.Bone);
            _hook = Node("Hook", _actors, bone);
            _shot = Node("Shot", _actors, bone);
            _toss = Node("Toss", _actors, Cube("TossBone", Look.Bone));
            _tossR = _toss.GetComponent<MeshFilter>();
            Mesh spore = Cube("Spore", Look.Mint);
            for (int i = 0; i < _spore.Length; i++)
            {
                _spore[i] = Node("Spore" + i, _actors, spore);
                _spore[i].gameObject.SetActive(false);
            }
            _hook.gameObject.SetActive(false);
            _shot.gameObject.SetActive(false);
            _toss.gameObject.SetActive(false);

            _reach = new GameObject("Reach").transform;
            _reach.SetParent(transform, false);
            _reach.gameObject.AddComponent<MeshFilter>();
            _reachF = _reach.GetComponent<MeshFilter>();
            _reachR = _reach.gameObject.AddComponent<MeshRenderer>();
            _reachR.sharedMaterial = _mat;
            _reachR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _reachR.receiveShadows = false;
            _reachMesh = new Mesh { name = "GreyReach" };
            _reachF.sharedMesh = _reachMesh;
            _reach.gameObject.SetActive(false);
        }

        void Put(Mesh mesh, Material mat)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static void Show(Transform t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }

        public void Sync(Ring ring, float real, float scaled)
        {
            if (ring == null || _actors == null) return;
            _ring = ring;
            _time += scaled;
            Hero h = ring.Hero;
            Vector3 face = new Vector3(h.Face.x, 0f, h.Face.y);
            if (face.sqrMagnitude < 1e-6f) face = Vector3.forward;
            _heroRoot.position = new Vector3(h.P.x, h.Feet, h.P.y);
            _heroRoot.rotation = Quaternion.LookRotation(face);
            int kindNow = (int)h.Hand;
            if (kindNow != _stickKind)
            {
                _stickKind = kindNow;
                _stickR.sharedMesh = _stickMesh[kindNow];
            }
            float len = _stickLen[kindNow];
            float yaw = 0f;
            if (h.Move >= 0 && (h.Phase == HeroPhase.Windup || h.Phase == HeroPhase.Active || h.Phase == HeroPhase.Recover || h.Phase == HeroPhase.Charge))
            {
                Swing s = WeaponBook.Get(h.SwingKind, h.Move);
                float half = s.Arc * 0.5f;
                float u = h.Phase == HeroPhase.Charge ? Mathf.Clamp01(h.ChargeT / Mathf.Max(0.05f, WeaponBook.Hold(h.Hand)))
                    : Mathf.Clamp01((h.At - h.Wind) / Mathf.Max(0.001f, s.Live));
                yaw = Mathf.Lerp(-half, half, u);
            }
            Quaternion handRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 hand = new Vector3(0.34f, 0.95f, 0.12f);
            _stick.localRotation = handRot;
            _stick.localScale = new Vector3(0.07f, 0.07f, len);
            _stick.localPosition = hand + handRot * Vector3.forward * (len * 0.5f);

            for (int i = 0; i < _foeRoot.Length; i++)
            {
                bool live = i < ring.FoeN && ring.Foes[i].Live;
                Show(_foeRoot[i], live);
                if (!live) continue;
                Foe f = ring.Foes[i];
                float tall = Grey.Tall(f.Kind);
                float width = f.Radius * 2f;
                _foeR[i].sharedMesh = _foeMesh[(int)f.Kind];
                _foeRoot[i].position = new Vector3(f.P.x, Yard.Height(f.P.x, f.P.y), f.P.y);
                Vector3 ff = new Vector3(f.Face.x, 0f, f.Face.y);
                if (ff.sqrMagnitude > 1e-6f) _foeRoot[i].rotation = Quaternion.LookRotation(ff);
                float sx = 1f, sy = 1f;
                if (f.Mode == FoeMode.Tell && f.TellDur > 0.01f)
                {
                    float told = 1f - Mathf.Clamp01(f.ModeT / f.TellDur);
                    sx = 1f - 0.18f * told;
                    sy = 1f + 0.22f * told;
                }
                else if (f.Mode == FoeMode.Strike) { sx = 1.22f; sy = 0.74f; }
                else if (f.Mode == FoeMode.Stagger) { sx = 1.15f; sy = 0.80f; }
                else if (f.Squash > 0.01f) { sx = 1f + 0.45f * f.Squash; sy = 1f - 0.35f * f.Squash; }
                _foeRoot[i].localScale = new Vector3(sx, sy, sx);
                _foeBody[i].localScale = new Vector3(width, tall, width);
                _foeBody[i].localPosition = new Vector3(0f, tall * 0.5f, 0f);
            }

            Show(_hook, ring.HookOn);
            if (ring.HookOn)
            {
                Vector2 a = h.P, b = ring.HookP;
                Vector2 d = b - a;
                float lenH = Mathf.Max(0.05f, d.magnitude);
                _hook.position = new Vector3((a.x + b.x) * 0.5f, h.Feet + 0.45f, (a.y + b.y) * 0.5f);
                if (d.sqrMagnitude > 1e-4f) _hook.rotation = Quaternion.FromToRotation(Vector3.right, new Vector3(d.x, 0f, d.y));
                _hook.localScale = new Vector3(lenH, 0.06f, 0.06f);
            }
            Show(_shot, ring.ShotOn);
            if (ring.ShotOn) _shot.position = new Vector3(ring.ShotP.x, 0.35f + Yard.Height(ring.ShotP.x, ring.ShotP.y), ring.ShotP.y);
            if (ring.ShotOn) _shot.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            Show(_toss, ring.TossOn);
            if (ring.TossOn)
            {
                Color tc = ring.TossKind == Gullet.Spore ? Look.Mint : ring.TossKind == Gullet.Stone ? Look.Slate : ring.TossKind == Gullet.Jaw ? Look.Bone : Look.Honey;
                if (ring.TossKind != _tossKind)
                {
                    _tossKind = ring.TossKind;
                    _tossR.sharedMesh = Cube("Toss" + (int)ring.TossKind, tc);
                }
                _toss.position = new Vector3(ring.TossP.x, Yard.Height(ring.TossP.x, ring.TossP.y) + 0.22f, ring.TossP.y);
                float ts = ring.TossKind == Gullet.Spore ? 0.42f : 0.28f;
                _toss.localScale = new Vector3(ts, ts, ts);
            }
            for (int i = 0; i < _spore.Length; i++)
            {
                bool on = ring.Spores[i].On;
                Show(_spore[i], on);
                if (!on) continue;
                Vector2 p = ring.Spores[i].P;
                _spore[i].position = new Vector3(p.x, Yard.Height(p.x, p.y) + 0.12f, p.y);
                _spore[i].localScale = new Vector3(0.16f, 0.16f, 0.16f);
            }
            Reach(ring, h, real);
        }

        Gullet _tossKind = Gullet.Empty;

        void Reach(Ring ring, Hero h, float real)
        {
            if (h.Phase == HeroPhase.Active && h.Move >= 0 && !h.Plunging && h.SwingId != _reachSwing)
            {
                Swing s = WeaponBook.Get(h.SwingKind, h.Move);
                if (s.Reach > 0f && s.Live > 0.001f)
                {
                    _reachSwing = h.SwingId;
                    _reachLeft = Feel.ReachShow;
                    BuildReach(s.Reach, s.Arc);
                    _reach.position = new Vector3(h.P.x, Yard.Height(h.P.x, h.P.y) + 0.03f, h.P.y);
                    Vector3 face = new Vector3(h.Face.x, 0f, h.Face.y);
                    if (face.sqrMagnitude < 1e-6f) face = Vector3.forward;
                    _reach.rotation = Quaternion.LookRotation(face);
                    _reach.gameObject.SetActive(true);
                }
            }
            if (_reachLeft > 0f)
            {
                _reachLeft -= real;
                if (_reachLeft <= 0f) _reach.gameObject.SetActive(false);
            }
        }

        void BuildReach(float reach, float arc)
        {
            _rv.Clear(); _rc.Clear(); _rt.Clear();
            int seg = Mathf.Max(4, Mathf.CeilToInt(Mathf.Max(arc, 1f) / 8f));
            float half = arc * 0.5f * Mathf.Deg2Rad;
            _rv.Add(Vector3.zero);
            _rc.Add(new Color(1f, 0.82f, 0.35f, 1f));
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)seg);
                _rv.Add(new Vector3(Mathf.Sin(a) * reach, 0f, Mathf.Cos(a) * reach));
                _rc.Add(new Color(1f, 0.82f, 0.35f, 1f));
            }
            for (int i = 0; i < seg; i++)
            {
                _rt.Add(0); _rt.Add(i + 1); _rt.Add(i + 2);
            }
            _reachMesh.Clear();
            _reachMesh.SetVertices(_rv);
            _reachMesh.SetColors(_rc);
            _reachMesh.SetTriangles(_rt, 0);
            _reachMesh.RecalculateBounds();
        }
    }
}
