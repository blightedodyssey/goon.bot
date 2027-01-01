using UnityEngine;

namespace Gutrot
{
    /// <summary>The giant you can see: the same skin and the same belly as yours, only huge. What it gives away leaves its belly.</summary>
    public sealed class ElderBody : MonoBehaviour
    {
        public BellyMap Map { get; private set; }
        public float Openness, Squash, Roll, Slack, Shrink = 1f;
        public Vector3 Centre { get; private set; }

        BellyView _belly;
        OrbSkin _skin;
        Transform _body;
        Material[] _coat;
        Vector3 _was;
        Transform _teeth;
        float _open, _squash, _jelly, _turn, _bare;
        /// <summary>Hunger grew it teeth.</summary>
        public bool Teeth;

        public void Build(int seed)
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _skin = _body.gameObject.AddComponent<OrbSkin>();
            _skin.Build();
            _coat = new[] { new Material(Look.InnerWall), new Material(Look.OuterSkin), new Material(Look.Collar) };
            MeshRenderer[] r = _skin.GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < 3; i++) r[i].sharedMaterial = _coat[i];
            _teeth = DiveParts.Make("Teeth", _body, Fangs(), Look.Inside, false);
            Map = new BellyMap(seed);
            _belly = new GameObject("Belly").AddComponent<BellyView>();
            _belly.transform.SetParent(transform, false);
            _belly.Build(Map);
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

        /// <summary>Age 0 is warm and golden. Age 1 is dull and sore.</summary>
        public void Dress(float age)
        {
            Color skin = Color.Lerp(new Color(0.98f, 0.66f, 0.42f), new Color(0.62f, 0.24f, 0.3f), age);
            Color flesh = Color.Lerp(new Color(0.75f, 0.26f, 0.24f), new Color(0.32f, 0.03f, 0.08f), age);
            foreach (Material m in _coat) { m.SetColor("_Skin", skin); m.SetColor("_Flesh", flesh); }
            for (int i = 0; i < OrbSkin.Petals; i++) _skin.Regrow(Color.Lerp(i % 2 == 0 ? Look.Honey : Look.Butter, new Color(0.35f, 0.16f, 0.24f), age));
        }

        public void Paint(Color skin, Color flesh, Color petal)
        {
            foreach (Material m in _coat) { m.SetColor("_Skin", skin); m.SetColor("_Flesh", flesh); }
            for (int i = 0; i < OrbSkin.Petals; i++) _skin.Regrow(petal);
        }

        public void Fill(int meals, int seed)
        {
            var rng = new System.Random(seed);
            while (Map.Meals < meals) _belly.Show(Map.Add(new Morsel((FoodKind)rng.Next(6), 0.5f), out Room near), 0.4f);
            while (Map.Meals > meals) Give();
        }

        /// <summary>Takes the last meal out of its belly. When the belly is empty it gives a crumb anyway.</summary>
        public FoodKind Give()
        {
            if (Map.Meals < 2) return FoodKind.Puffcap;
            Map.TryTakeLast(out Morsel food, out Room room, out bool gone, out Room near);
            if (gone) _belly.Remove(room); else _belly.Show(room, 0f);
            _belly.Redraw(near);
            return food.Kind;
        }

        public void Take(FoodKind kind)
        {
            _belly.Show(Map.Add(new Morsel(kind, 0.5f), out Room near), 0.2f);
            _belly.Redraw(near);
            Jolt(0.07f);
        }

        public void Jolt(float much) => _jelly = Mathf.Max(_jelly, much);
        public void DropPetal() => _skin.Shed();
        public int Petals => _skin.PetalCount;
        public void Scatter() { _belly.Scatter(Elder.Size); _body.gameObject.SetActive(false); }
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
            _bare = Mathf.MoveTowards(_bare, Teeth ? 1f - Slack : 0f, dt);
            float lip = OrbShape.Lip(_open), ring = Mathf.Max(0.16f, Mathf.Sin(lip)) * 1.01f;
            _teeth.gameObject.SetActive(_bare > 0.01f);
            _teeth.localPosition = Vector3.forward * (Mathf.Cos(lip) * 1.01f);
            _teeth.localScale = new Vector3(ring, ring, Mathf.Lerp(0.45f, 1f, _open)) * Mathf.Max(0.01f, _bare);
            _belly.Tick(dt, dt > 0f ? (at - _was) / dt * 0.6f : Vector3.zero, 0f);
            _was = at;
        }

        void OnDestroy() { foreach (Material m in _coat) Destroy(m); }
    }
}
