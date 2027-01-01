using UnityEngine;

namespace Gutrot
{
    /// <summary>The 22 m pit: a painted room when Resources/Rooms/arena exists, otherwise the old blocks, water, cut-outs and lamps.</summary>
    public sealed class ArenaView : MonoBehaviour
    {
        struct Mote { public Transform T; public Vector2 Home; public float Phase, Rise, Size; }
        struct Hit { public Vector3 At; public float Left, Life; public Color Glow; }

        static readonly Vector3[] LampAt =
        {
            new Vector3(-6.2f, 1.5f, 6.2f), new Vector3(7.4f, 2.6f, 7.6f),
            new Vector3(0.1f, 1.1f, -4.2f), new Vector3(-7.2f, 1.4f, -7.2f),
        };
        const float LampFar = 7.5f, LampGlow = 0.16f;
        const int HitSlots = 4;

        Mote[] _motes;
        Light[] _lamps;
        readonly Hit[] _hits = new Hit[HitSlots];
        PaintedRoom _room;
        Ring _ring;

        public PaintedRoom Room => _room;

        public void Bind(Ring ring) { _ring = ring; }

        public void Build()
        {
            _room = PaintedRoom.Has("arena") ? PaintedRoom.Make("arena", transform) : null;
            if (_room == null) BuildOld();
            SetupMotes();
        }

        void BuildOld()
        {
            var kit = new MeshKit();
            Color top = MeshKit.Tone(Look.Slate, 0f, 1.05f);
            Color side = MeshKit.Tone(Look.SlateDark, 0f, 0.75f);
            Color moss = MeshKit.Tone(Look.MossDeep, 0f, 0.95f);
            Color bone = MeshKit.Tone(Look.Bone, 0.04f, 1.1f);
            Color shelf = MeshKit.Tone(Look.Ash, 0f, 1f);
            Slab(kit, -11f, 4f, 11f, 11f, 0f, 0.45f, moss, side);
            Slab(kit, -11f, -11f, 11f, -7.2f, 0f, 0.45f, top, side);
            Slab(kit, -11f, -7.2f, -4.2f, -1.2f, 0f, 0.45f, top, side);
            Slab(kit, 4.8f, -7.2f, 11f, -1.2f, 0f, 0.45f, top, side);
            Slab(kit, -11f, -1.2f, 11f, 4f, 0f, 0.45f, moss, side);
            Slab(kit, 1.2f, 4f, 11f, 11f, Yard.High, Yard.High, shelf, side);
            for (int i = 0; i < 5; i++)
            {
                float x0 = Mathf.Lerp(-1f, 1.2f, i / 5f);
                float x1 = Mathf.Lerp(-1f, 1.2f, (i + 1) / 5f);
                float y = Mathf.Lerp(0.22f, Yard.High, (i + 1) / 5f);
                Slab(kit, x0, 4f, x1, 8.2f, y, 0.32f, shelf, side);
            }
            for (int i = 0; i < 8; i++)
            {
                float u = i / 7f;
                float z = Mathf.Lerp(-8.05f, -0.55f, u);
                float arch = Mathf.Sin(u * Mathf.PI) * 0.28f;
                Slab(kit, -0.85f, z - 0.45f, 0.85f, z + 0.45f, 0.08f + arch, 0.22f, bone, side);
            }
            Slab(kit, -12.2f, -12.2f, 12.2f, -11f, 0.85f, 0.85f, side, side);
            Slab(kit, -12.2f, 11f, 12.2f, 12.2f, 0.85f, 0.85f, side, side);
            Slab(kit, -12.2f, -11f, -11f, 11f, 0.85f, 0.85f, side, side);
            Slab(kit, 11f, -11f, 12.2f, 11f, 0.85f, 0.85f, side, side);
            for (int i = 0; i < Yard.Pillar.Length; i++)
            {
                Vector2 p = Yard.Pillar[i];
                kit.Move(new Vector3(p.x, 0f, p.y));
                kit.Prism(6, Yard.PillarR, Yard.PillarR * 0.92f, 2.4f, side, top);
            }
            kit.Move(Vector3.zero);
            Mesh mesh = kit.Bake("Pit");
            var stone = Look.Belly != null ? new Material(Look.Belly) : Look.Solid;
            if (stone != null && Look.Belly != null) stone.SetColor("_RoomTint", new Color(0.78f, 0.74f, 0.68f));
            Put(mesh, stone);

            Shader water = Resources.Load<Shader>("GutWater");
            if (water != null)
            {
                var wet = new Mesh { name = "Pool" };
                wet.vertices = new[]
                {
                    new Vector3(-4.2f, -0.22f, -7.2f), new Vector3(4.8f, -0.22f, -7.2f),
                    new Vector3(4.8f, -0.22f, -1.2f), new Vector3(-4.2f, -0.22f, -1.2f),
                };
                wet.uv = new[] { new Vector2(Yard.PoolY, 0f), new Vector2(Yard.PoolY, 0f), new Vector2(Yard.PoolY, 1f), new Vector2(Yard.PoolY, 1f) };
                wet.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                wet.RecalculateNormals();
                Put(wet, new Material(water) { name = "Pool" });
            }

            Cut("puffcap", 3.5f, 8.2f, 8.4f, true);
            Cut("puffcap", 2.7f, -8.4f, 7.2f, true);
            Cut("oak", 4.2f, -8.6f, -8.2f, true);
            Cut("fern", 1.4f, -6.5f, 5.5f, true);
            Cut("fern", 1.1f, 5.5f, 5.2f, true);
            Cut("mushrooms", 0.9f, 4.2f, 6.4f, true);
            Cut("flowers", 0.8f, -3.5f, 6.8f, true);
            Cut("bush", 1.5f, 9.2f, 2.2f, true);
            Cut("column", 2.8f, -9.4f, 2.4f, false);
            Cut("lantern", 1.3f, 6.8f, 6.6f, false);
            Cut("lantern", 1.2f, -7.4f, -5.2f, false);
            Cut("oldrib", 2.2f, 1.6f, -0.4f, false);
            Cut("oldrib", 2.0f, -1.7f, -8.3f, false);
            Cut("petal", 0.7f, 2.4f, 5.5f, true);
            Cut("hushmoth", 1.1f, 9.4f, -2.4f, false);

            _lamps = new Light[4];
            for (int i = 0; i < _lamps.Length; i++) _lamps[i] = Lamp(LampAt[i]);
        }

        void SetupMotes()
        {
            _motes = new Mote[16];
            Shader shader = Resources.Load<Shader>("GutMote");
            if (shader == null) return;
            var mat = new Material(shader) { name = "Motes" };
            mat.SetColor("_Color", Look.Honey);
            Mesh quad = MoteQuad();
            for (int i = 0; i < _motes.Length; i++)
            {
                var go = new GameObject("Mote");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                float a = i * 0.9f;
                _motes[i].Home = new Vector2(Mathf.Cos(a) * 6.5f, Mathf.Sin(a) * 5.5f);
                _motes[i].Phase = i * 0.7f;
                _motes[i].Rise = 0.6f + (i % 5) * 0.18f;
                _motes[i].Size = 0.05f + (i * 0.618034f % 1f) * 0.04f;
                _motes[i].T = go.transform;
                go.transform.position = new Vector3(_motes[i].Home.x, _motes[i].Rise, _motes[i].Home.y);
                go.transform.localScale = new Vector3(_motes[i].Size, _motes[i].Size, 1f);
            }
        }

        static Mesh MoteQuad()
        {
            var mesh = new Mesh { name = "MoteQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        void Update()
        {
            float t = Time.time;
            if (_lamps != null)
                for (int i = 0; i < _lamps.Length; i++)
                    if (_lamps[i] != null) _lamps[i].intensity = 3.2f + Mathf.Sin(t * 1.7f + i) * 0.35f;
            Camera cam = Camera.main;
            if (_motes != null)
                for (int i = 0; i < _motes.Length; i++)
                {
                    if (_motes[i].T == null) continue;
                    float w = t + _motes[i].Phase;
                    Vector2 p = _motes[i].Home + new Vector2(Mathf.Sin(w * 0.22f), Mathf.Cos(w * 0.18f)) * 0.9f;
                    _motes[i].T.position = new Vector3(p.x, _motes[i].Rise + Mathf.Sin(w * 0.9f) * 0.1f, p.y);
                    if (cam != null) _motes[i].T.rotation = cam.transform.rotation;
                    _motes[i].T.localScale = new Vector3(_motes[i].Size, _motes[i].Size, 1f);
                }
            if (_room != null) PaintRoom(t);
        }

        void PaintRoom(float t)
        {
            for (int i = 0; i < LampAt.Length; i++)
            {
                float k = (3.2f + Mathf.Sin(t * 1.7f + i) * 0.35f) * LampGlow;
                Color g = Look.Honey.linear;
                _room.Lamp(LampAt[i], LampFar, new Color(g.r * k, g.g * k, g.b * k, 1f));
            }
            if (_ring != null)
            {
                Hero mouth = _ring.Hero;
                float glow = mouth.Open ? 0.62f + 0.14f * Mathf.Sin(t * 26f) : mouth.Gullet != Gullet.Empty ? 0.28f : 0.09f;
                Color gold = Look.Honey.linear;
                _room.Lamp(new Vector3(mouth.P.x, mouth.Feet + 0.82f, mouth.P.y), mouth.Open ? 4.4f : 1.8f,
                    new Color(gold.r * glow, gold.g * glow, gold.b * glow, 1f));
                if (_ring.Won)
                {
                    Hero h = _ring.Hero;
                    float k = 0.28f + 0.1f * Mathf.Sin(t * 7f);
                    Color g = Look.Honey.linear;
                    _room.Lamp(new Vector3(h.P.x, h.Feet + 0.9f, h.P.y), 9f, new Color(g.r * k, g.g * k, g.b * k, 1f));
                }
                for (int i = 0; i < _ring.NoteN; i++)
                {
                    Note n = _ring.Notes[i];
                    if (n.What != Note.Hit && n.What != Note.Hero) continue;
                    Vector3 at = new Vector3(n.At.x, Yard.Height(n.At.x, n.At.y) + 0.5f, n.At.y);
                    Color c = n.What == Note.Hit ? Color.white : Look.Honey;
                    AddHit(at, c.linear, n.What == Note.Hit ? 0.65f : 0.35f, 0.14f);
                }
            }
            float dt = Time.deltaTime;
            for (int i = 0; i < _hits.Length; i++)
            {
                if (_hits[i].Left <= 0f) continue;
                _hits[i].Left -= dt;
                if (_hits[i].Left <= 0f) continue;
                float k = _hits[i].Left / _hits[i].Life;
                Color g = _hits[i].Glow;
                _room.Lamp(_hits[i].At, 2.8f, new Color(g.r * k, g.g * k, g.b * k, 1f));
            }
            if (_ring != null)
            {
                Hero h = _ring.Hero;
                _room.Feet(new Vector3(h.P.x, h.Feet, h.P.y), Hero.Radius);
                if (Yard.InPool(h.P.x, h.P.y)) _room.Wet(new Vector3(h.P.x, Yard.PoolY, h.P.y), Hero.Radius);
                for (int i = 0; i < _ring.FoeN; i++)
                {
                    if (!_ring.Foes[i].Live) continue;
                    Foe f = _ring.Foes[i];
                    _room.Feet(new Vector3(f.P.x, Yard.Height(f.P.x, f.P.y), f.P.y), f.Radius);
                    if (Yard.InPool(f.P.x, f.P.y)) _room.Wet(new Vector3(f.P.x, Yard.PoolY, f.P.y), f.Radius);
                }
            }
            _room.Flush();
        }

        void AddHit(Vector3 at, Color glow, float power, float life)
        {
            int pick = 0;
            float oldest = float.MaxValue;
            for (int i = 0; i < _hits.Length; i++)
            {
                if (_hits[i].Left <= 0f) { pick = i; break; }
                if (_hits[i].Left < oldest) { oldest = _hits[i].Left; pick = i; }
            }
            _hits[pick] = new Hit { At = at, Left = life, Life = life, Glow = glow * power };
        }

        static void Cut(string name, float height, float x, float z, bool sway)
        {
            Card card = Card.Make(name, height, new Vector3(x, 0f, z), sway);
            if (card == null) return;
            card.transform.position = new Vector3(x, Yard.Height(x, z), z);
            card.StandAside();
        }

        static Light Lamp(Vector3 at)
        {
            var go = new GameObject("Lamp");
            go.transform.position = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Look.Honey;
            light.range = 7.5f;
            light.intensity = 3.2f;
            light.shadows = LightShadows.None;
            return light;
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

        static void Slab(MeshKit kit, float x0, float z0, float x1, float z1, float top, float thick, Color up, Color side)
        {
            float y0 = top - thick, y1 = top;
            var a = new Vector3(x0, y0, z0); var b = new Vector3(x1, y0, z0);
            var c = new Vector3(x1, y0, z1); var d = new Vector3(x0, y0, z1);
            var e = new Vector3(x0, y1, z0); var f = new Vector3(x1, y1, z0);
            var g = new Vector3(x1, y1, z1); var h = new Vector3(x0, y1, z1);
            kit.Tri(e, h, g, up, up, up); kit.Tri(e, g, f, up, up, up);
            kit.Tri(a, b, c, side, side, side); kit.Tri(a, c, d, side, side, side);
            kit.Tri(a, e, f, side, side, side); kit.Tri(a, f, b, side, side, side);
            kit.Tri(b, f, g, side, side, side); kit.Tri(b, g, c, side, side, side);
            kit.Tri(c, g, h, side, side, side); kit.Tri(c, h, d, side, side, side);
            kit.Tri(d, h, e, side, side, side); kit.Tri(d, e, a, side, side, side);
        }
    }
}
