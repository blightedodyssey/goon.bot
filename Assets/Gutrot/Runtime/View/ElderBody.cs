using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The giant you can see: the same skin and the same belly as yours, only huge. What it gives away leaves its belly.</summary>
    public sealed class ElderBody : MonoBehaviour
    {
        public BellyMap Map { get; private set; }
        public float Openness, Squash, Roll, Slack, Shrink = 1f;
        public Vector3 Centre { get; private set; }
        /// <summary>0 to 1 as it is hurt, for the cracks in its glass. Below zero follows _GutRot like the orb.</summary>
        public float Damage = -1f;

        const int CrownCount = 9, CrownRows = 13, CrownCols = 7;
        static readonly int CrackId = Shader.PropertyToID("_Crack");
        static readonly int RotId = Shader.PropertyToID("_GutRot");
        static Material _petalMat, _townMat;
        static bool _petalTried, _townTried;

        BellyView _belly;
        OrbSkin _skin;
        Transform _body;
        Material[] _coat;
        Vector3 _was;
        Transform _teeth;
        float _open, _squash, _jelly, _turn, _bare, _crackSet = -2f;
        /// <summary>Hunger grew it teeth.</summary>
        public bool Teeth;

        // The ragged crown of nine petals, one missing.
        Mesh _crown;
        MeshRenderer _crownR;
        Vector3[] _crownP;
        Color[] _crownC;
        readonly Color[] _crownPaint = new Color[CrownCount], _crownPlain = new Color[CrownCount];
        readonly float[] _crownSize = new float[CrownCount], _crownGoal = new float[CrownCount], _crownSpeed = new float[CrownCount];
        readonly float[] _crownAround = new float[CrownCount], _crownLen = new float[CrownCount], _crownWid = new float[CrownCount], _crownCurl = new float[CrownCount];
        int _missing, _crownPetals;
        bool _painted;

        // Sharper gold town inside.
        Transform _tray;

        // Trail while rolling.
        bool _trailOn, _ownTrail;
        Color _trailA, _trailB;

        public void Build(int seed)
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _skin = _body.gameObject.AddComponent<OrbSkin>();
            _skin.Build();
            _coat = new[] { new Material(Look.InnerWall), new Material(Look.OuterSkin), new Material(Look.Collar) };
            MeshRenderer[] r = _skin.GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < 3; i++) r[i].sharedMaterial = _coat[i];
            Transform oldPetals = _body.Find("Petals");
            if (oldPetals != null)
            {
                var mr = oldPetals.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
            _teeth = DiveParts.Make("Teeth", _body, Fangs(), Look.Inside, false);
            Map = new BellyMap(seed);
            _belly = new GameObject("Belly").AddComponent<BellyView>();
            _belly.transform.SetParent(transform, false);
            _belly.Build(Map);
            _tray = _belly.transform.Find("Tray");
            TownMaterial();
            BuildCrown(seed);
        }

        static Mesh Fangs()
        {
            var k = new MeshKit();
            const int n = 19;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, tall = i % 2 == 0 ? 0.42f : 0.26f;
                var root = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                k.Move(root, Quaternion.FromToRotation(Vector3.up, -root * 0.75f + Vector3.forward * 0.55f), new Vector3(0.075f, tall, 0.075f));
                k.Prism(5, 1f, 0f, 1f, MeshKit.Tone(new Color(0.9f, 0.5f, 0.3f), 0.3f), MeshKit.Tone(Look.Bone, 0.25f));
            }
            return k.Bake("Fangs");
        }

        static Material PetalMaterial()
        {
            if (_petalMat != null) return _petalMat;
            if (_petalTried) return null;
            _petalTried = true;
            Shader sh = Resources.Load<Shader>("GutPetal");
            Texture2D a = Resources.Load<Texture2D>("Paint/petal_0");
            if (sh == null || a == null) return null;
            Texture2D b = Resources.Load<Texture2D>("Paint/petal_1");
            Texture2D c = Resources.Load<Texture2D>("Paint/petal_2");
            _petalMat = new Material(sh) { name = "Elder Petals" };
            _petalMat.SetTexture("_A", a);
            _petalMat.SetTexture("_B", b != null ? b : a);
            _petalMat.SetTexture("_C", c != null ? c : a);
            _petalMat.SetFloat("_HasB", b != null ? 1f : 0f);
            _petalMat.SetFloat("_HasC", c != null ? 1f : 0f);
            _petalMat.SetFloat("_Aspect", a.width / (float)a.height);
            _petalMat.SetFloat("_Sway", 0f);
            _petalMat.SetVector("_Tear", Vector4.zero);
            _petalMat.SetVector("_Pull", Vector4.zero);
            _petalMat.SetFloat("_Turn", 0f);
            _petalMat.SetFloat("_Light", 0f);
            return _petalMat;
        }

        void BuildCrown(int seed)
        {
            Material pm = PetalMaterial();
            _painted = pm != null;
            var rng = new System.Random(unchecked(seed * 977 + 13));
            _missing = (seed & 0x7fffffff) % CrownCount;
            _crownPetals = CrownCount - 1;
            for (int p = 0; p < CrownCount; p++)
            {
                _crownAround[p] = (p + ((float)rng.NextDouble() - 0.5f) * 0.45f) * Mathf.PI * 2f / CrownCount;
                _crownLen[p] = 0.85f + 0.65f * (float)rng.NextDouble();
                _crownWid[p] = 0.30f + 0.16f * (float)rng.NextDouble();
                _crownCurl[p] = ((float)rng.NextDouble() - 0.5f) * 0.25f;
                bool on = p != _missing;
                _crownGoal[p] = on ? 1f : 0f;
                _crownSize[p] = on ? 1f : 0f;
                _crownPlain[p] = p % 2 == 0 ? Look.Honey : Look.Butter;
                _crownPaint[p] = new Color(1f, 1f, 1f, 0f);
            }

            int count = CrownCount * CrownRows * CrownCols;
            _crownP = new Vector3[count];
            _crownC = new Color[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
                uv[i] = new Vector2(i % CrownCols / (CrownCols - 1f), i / CrownCols % CrownRows / (CrownRows - 1f));
            var tris = new int[CrownCount * (CrownRows - 1) * (CrownCols - 1) * 6];
            int t = 0;
            for (int k = 0; k < CrownCount; k++)
                for (int row = 0; row < CrownRows - 1; row++)
                    for (int col = 0; col < CrownCols - 1; col++)
                    {
                        int a = k * CrownRows * CrownCols + row * CrownCols + col, b = a + 1, d = a + CrownCols, e = d + 1;
                        tris[t++] = a; tris[t++] = d; tris[t++] = b;
                        tris[t++] = b; tris[t++] = e; tris[t++] = d;
                    }
            _crown = new Mesh { name = "Crown" };
            _crown.MarkDynamic();
            _crown.SetVertices(_crownP);
            _crown.SetColors(_crownC);
            _crown.SetUVs(0, uv);
            _crown.SetTriangles(tris, 0);
            _crown.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);

            var go = new GameObject("Crown");
            go.transform.SetParent(_body, false);
            go.AddComponent<MeshFilter>().sharedMesh = _crown;
            _crownR = go.AddComponent<MeshRenderer>();
            _crownR.sharedMaterial = _painted ? pm : Look.TwoSided;
            _crownR.shadowCastingMode = ShadowCastingMode.On;
            RefreshCrown(0f);
        }

        void RefreshCrown(float dt)
        {
            if (_crown == null) return;
            float lip = OrbShape.Lip(_open);
            OrbShape.Collar(lip, 1f, out float baseAngle, out float baseRadius);
            float sn = Mathf.Sin(baseAngle), cs = Mathf.Cos(baseAngle);
            float time = Time.time, lift = _skin.Lift, openness = _open, tuck = _skin.Tuck;
            for (int p = 0; p < CrownCount; p++)
            {
                _crownSpeed[p] += ((_crownGoal[p] - _crownSize[p]) * 160f - _crownSpeed[p] * 13f) * dt;
                _crownSize[p] = Mathf.Max(0f, _crownSize[p] + _crownSpeed[p] * dt);
                float size = _crownSize[p] * (1f - 0.6f * tuck);
                float around = _crownAround[p];
                var outward = new Vector3(Mathf.Cos(around), Mathf.Sin(around), 0f);
                var sideways = new Vector3(-outward.y, outward.x, 0f);
                Vector3 normal = outward * sn + Vector3.forward * cs;
                Vector3 back = outward * cs - Vector3.forward * sn;
                float length = _crownLen[p], breadth = _crownWid[p];
                float beat = Mathf.Sin(time * 2.1f + p * 1.7f) * 0.07f + Mathf.Sin(time * 11f + p * 2.1f) * 0.05f * lift;
                float curl0 = Mathf.LerpUnclamped(0.72f, 1.02f, openness) + _crownCurl[p] + beat - lift * 0.18f;
                Vector3 pos = normal * (baseRadius + 0.01f);
                float step = length * size / (CrownRows - 1f);
                Color col = _painted ? _crownPaint[p] : _crownPlain[p];
                for (int r = 0; r < CrownRows; r++)
                {
                    float t = r / (CrownRows - 1f);
                    float curl = curl0 - t * t * 0.8f * (1f - openness * 0.7f);
                    Vector3 dir = back * Mathf.Cos(curl) + normal * Mathf.Sin(curl);
                    Vector3 up = normal * Mathf.Cos(curl) - back * Mathf.Sin(curl);
                    float width = (0.08f + breadth * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.15f) * 0.95f)) * size;
                    if (_painted) width = 0.5f * length * size * Look.PetalShape;
                    for (int q = 0; q < CrownCols; q++)
                    {
                        float side = q / (CrownCols - 1f) * 2f - 1f, rim = Mathf.Max(Mathf.Abs(side), t * t);
                        float ruffle = Mathf.Sin(t * 11f + side * 3.5f + p * 2f + time * 1.6f) * 0.05f * rim * rim * length * size;
                        float round = _painted ? 1f : 1f - 0.45f * side * side * t;
                        int i = (p * CrownRows + r) * CrownCols + q;
                        _crownP[i] = pos + sideways * (side * width) + up * (side * side * width * 0.3f + ruffle) - dir * ((1f - round) * length * size * 0.6f);
                        if (_painted)
                        {
                            Color lin = col.linear;
                            _crownC[i] = lin;
                        }
                        else
                        {
                            float vein = Mathf.Pow(Mathf.Abs(Mathf.Cos(side * 7f)), 6f) * (1f - t);
                            Color shade = Color.Lerp(Color.Lerp(Look.Honey, Look.Skin, Mathf.Clamp01(t * 3.2f)), col, Mathf.Clamp01(t * 2.2f - 0.25f));
                            _crownC[i] = MeshKit.Tone(Color.Lerp(shade, Look.Butter, vein * 0.45f), Mathf.Lerp(0.5f, 0.06f, Mathf.Clamp01(t * 2f)) + vein * 0.12f);
                        }
                    }
                    pos += dir * step;
                }
            }
            _crown.SetVertices(_crownP);
            _crown.SetColors(_crownC);
            _crown.RecalculateNormals();
        }

        /// <summary>Age 0 is warm and golden. Age 1 is dull and sore.</summary>
        public void Dress(float age)
        {
            Color skin = Color.Lerp(new Color(0.98f, 0.66f, 0.42f), new Color(0.62f, 0.24f, 0.3f), age);
            Color flesh = Color.Lerp(new Color(0.75f, 0.26f, 0.24f), new Color(0.32f, 0.03f, 0.08f), age);
            foreach (Material m in _coat) { m.SetColor("_Skin", skin); m.SetColor("_Flesh", flesh); }
            Color dark = new Color(0.35f, 0.16f, 0.24f);
            for (int p = 0; p < CrownCount; p++)
            {
                _crownPlain[p] = Color.Lerp(p % 2 == 0 ? Look.Honey : Look.Butter, dark, age);
                _crownPaint[p] = new Color(Mathf.Lerp(1f, 0.82f, age), Mathf.Lerp(1f, 0.70f, age), Mathf.Lerp(1f, 0.72f, age), age * 0.5f);
                if (p == _missing) continue;
                bool was = _crownGoal[p] > 0f;
                _crownGoal[p] = 1f;
                if (was) _crownSize[p] = 0.25f;
            }
            _crownPetals = CrownCount - 1;
        }

        public void Paint(Color skin, Color flesh, Color petal)
        {
            foreach (Material m in _coat) { m.SetColor("_Skin", skin); m.SetColor("_Flesh", flesh); }
            for (int p = 0; p < CrownCount; p++)
            {
                _crownPlain[p] = petal;
                _crownPaint[p] = new Color(petal.r, petal.g, petal.b, 1f);
                if (p == _missing) continue;
                bool was = _crownGoal[p] > 0f;
                _crownGoal[p] = 1f;
                if (was) _crownSize[p] = 0.25f;
            }
            _crownPetals = CrownCount - 1;
        }

        /// <summary>The last evening: the petals have gone to bone.</summary>
        public void Bone()
        {
            for (int p = 0; p < CrownCount; p++)
            {
                _crownPlain[p] = Color.Lerp(Look.Bone, p % 2 == 0 ? Color.white : Look.Butter, 0.25f);
                _crownPaint[p] = new Color(Look.Bone.r, Look.Bone.g, Look.Bone.b, 1f);
            }
        }

        public void Trail(Color a, Color b) { _ownTrail = true; _trailA = a; _trailB = b; }

        static void TrailColors(out Color a, out Color b)
        {
            float rot = Mathf.Clamp01(Shader.GetGlobalFloat(RotId));
            if (rot < 0.25f) { a = new Color(0.72f, 0.52f, 1f); b = new Color(0.96f, 0.84f, 1f); }
            else if (rot < 0.65f) { a = new Color(0.62f, 0.38f, 0.78f); b = new Color(0.88f, 0.55f, 0.62f); }
            else if (rot < 0.9f) { a = new Color(0.68f, 0.08f, 0.05f); b = Look.Bone; }
            else { a = new Color(0.72f, 0.05f, 0.04f); b = Look.Bone; }
        }

        public void Fill(int meals, int seed)
        {
            var rng = new System.Random(seed);
            while (Map.Meals < meals) _belly.Show(Map.Add(new Morsel((FoodKind)rng.Next(6), 0.5f), out Room near), 0.4f);
            while (Map.Meals > meals) Give();
            DressTown();
        }

        /// <summary>Takes the last meal out of its belly. When the belly is empty it gives a crumb anyway.</summary>
        public FoodKind Give()
        {
            if (Map.Meals < 2) return FoodKind.Puffcap;
            Map.TryTakeLast(out Morsel food, out Room room, out bool gone, out Room near);
            if (gone) _belly.Remove(room); else _belly.Show(room, 0f);
            _belly.Redraw(near);
            DressTown();
            return food.Kind;
        }

        public void Take(FoodKind kind)
        {
            _belly.Show(Map.Add(new Morsel(kind, 0.5f), out Room near), 0.2f);
            _belly.Redraw(near);
            DressTown();
            Jolt(0.07f);
        }

        static Material TownMaterial()
        {
            if (_townMat != null) return _townMat;
            if (_townTried) return null;
            _townTried = true;
            Shader sh = Resources.Load<Shader>("GutTown");
            if (sh != null) _townMat = new Material(sh) { name = "Town" };
            return _townMat;
        }

        void DressTown()
        {
            Material town = TownMaterial();
            if (town == null || _tray == null) return;
            for (int i = 0; i < _tray.childCount; i++)
            {
                Transform c = _tray.GetChild(i);
                var r = c.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterial != town) r.sharedMaterial = town;
            }
        }

        public void Jolt(float much) => _jelly = Mathf.Max(_jelly, much);
        public bool DropPetal()
        {
            for (int k = 0; k < CrownCount; k++)
            {
                int p = (_missing + 1 + k * 4) % CrownCount;
                if (_crownGoal[p] > 0f) { _crownGoal[p] = 0f; _crownPetals--; return true; }
            }
            return false;
        }
        public int Petals => _crownPetals;
        public void Scatter()
        {
            if (_trailOn) { Smear.Untrack(transform); _trailOn = false; }
            _belly.Scatter(Elder.Size);
            _body.gameObject.SetActive(false);
        }
        public void Drift(float dt) => _belly.Drift(dt);

        public void Tick(float dt, Vector3 at, Vector3 facing)
        {
            float k = 1f - Mathf.Exp(-9f * dt), size = Elder.Size * Shrink;
            _open = Mathf.Lerp(_open, Openness, k);
            _squash = Mathf.Lerp(_squash, Squash, k);
            _jelly *= Mathf.Exp(-4f * dt);
            _turn = Roll > 0f ? _turn + Roll * dt : Mathf.MoveTowardsAngle(_turn, 0f, 420f * dt);

            float tall = 1f - _squash * 0.22f - Slack * 0.24f + Mathf.Sin(Time.time * 1.3f) * 0.012f, wide = 1f / Mathf.Sqrt(tall);
            at.y = Ground.Surface(at) + size * (tall * 0.98f + Mathf.Sin(Time.time * 1.1f) * 0.02f * (1f - Slack));
            Centre = at;
            transform.position = at;
            transform.localScale = Vector3.one * size;
            _body.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(_turn + Slack * 18f, 0f, 0f);
            _body.localScale = Roll > 0f ? Vector3.one : new Vector3(wide, tall, wide);
            _skin.Openness = _open;
            _skin.Jelly = _jelly;
            _skin.Lift = Roll > 0f ? 1f : 0.1f;
            _skin.Refresh(dt);
            RefreshCrown(dt);

            float crack = Damage < 0f ? -1f : Mathf.Clamp01(Damage);
            if (Mathf.Abs(crack - _crackSet) > 0.0005f)
            {
                _crackSet = crack;
                for (int i = 0; i < _coat.Length; i++) _coat[i].SetFloat(CrackId, crack);
            }

            _bare = Mathf.MoveTowards(_bare, Teeth ? 1f - Slack : 0f, dt);
            float lip = OrbShape.Lip(_open), ring = Mathf.Max(0.16f, Mathf.Sin(lip)) * 1.01f;
            _teeth.gameObject.SetActive(_bare > 0.01f);
            _teeth.localPosition = Vector3.forward * (Mathf.Cos(lip) * 1.01f);
            _teeth.localScale = new Vector3(ring, ring, Mathf.Lerp(0.45f, 1f, _open)) * Mathf.Max(0.01f, _bare);
            _belly.Tick(dt, dt > 0f ? (at - _was) / dt * 0.6f : Vector3.zero, 0f);
            _was = at;

            if (Roll > 0f && Shrink > 0.02f)
            {
                Color a, b;
                if (_ownTrail) { a = _trailA; b = _trailB; }
                else TrailColors(out a, out b);
                Smear.Track(transform, size * 0.67f, a, b);
                _trailOn = true;
            }
            else if (_trailOn)
            {
                Smear.Untrack(transform);
                _trailOn = false;
            }
        }

        void OnDisable()
        {
            if (_trailOn) { Smear.Untrack(transform); _trailOn = false; }
        }

        void OnDestroy()
        {
            Smear.Untrack(transform);
            foreach (Material m in _coat) Destroy(m);
            if (_crown != null)
            {
                if (_crownR != null)
                {
                    var mf = _crownR.GetComponent<MeshFilter>();
                    if (mf != null) mf.sharedMesh = null;
                }
                Destroy(_crown);
            }
        }
    }
}
