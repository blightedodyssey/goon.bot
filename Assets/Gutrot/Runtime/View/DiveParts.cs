using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>Draws the moving things of the room you are in and the rooms you can see into, and the warnings on the floor.</summary>
    public sealed class DiveParts
    {
        sealed class View
        {
            public DivePart Part;
            public Transform At, Mark, Halo;
            public MeshFilter Body;
            public Mesh Cold, Hot;
            public float Show, Reach, Age, Jolt;
            public OldToothRule.Mood Mood;
            public int Seen;
        }

        const float Hover = 0.85f;

        readonly Dictionary<DivePart, View> _views = new Dictionary<DivePart, View>();
        readonly List<View> _gone = new List<View>();
        readonly Transform _parent;
        int _stamp;

        public DiveParts(Transform parent) { _parent = parent; }

        public static Transform Make(string name, Transform parent, Mesh mesh, Material material, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Awake goes from 0 to 1 while you land: the meal wakes up.</summary>
        public void Tick(float dt, DiveRun run, float awake)
        {
            _stamp++;
            Room(dt, run, run.Room, awake, true);
            foreach (Doorway d in run.Room.Doors) Room(dt, run, run.Plan.Rooms[d.To], awake, false);

            _gone.Clear();
            foreach (View v in _views.Values) if (v.Seen != _stamp) _gone.Add(v);
            foreach (View v in _gone)
            {
                Object.Destroy(v.At.gameObject);
                if (v.Mark != null) Object.Destroy(v.Mark.gameObject);
                if (v.Halo != null) Object.Destroy(v.Halo.gameObject);
                _views.Remove(v.Part);
            }
        }

        void Room(float dt, DiveRun run, DiveRoom room, float awake, bool here)
        {
            RoomRule rule = run.RuleOf(room);
            foreach (DivePart p in rule.Parts)
            {
                if (!_views.TryGetValue(p, out View v)) _views.Add(p, v = Create(p));
                v.Seen = _stamp;
                v.Age += dt;
                v.Jolt = Mathf.Max(0f, v.Jolt - dt * 4f);
                Draw(dt, v, p, room, rule, awake * Mathf.Clamp01(v.Age * 5f), here);
                v.Reach = p.Reach;
            }
        }

        View Create(DivePart p)
        {
            var v = new View { Part = p, Cold = DiveShapes.Part(p.Kind), Hot = DiveShapes.Hot(p.Kind), Show = p.Reach, Reach = p.Reach };
            v.At = Make(p.Kind.ToString(), _parent, v.Cold, Look.Solid, p.Kind != PartKind.Pool);
            v.Body = v.At.GetComponent<MeshFilter>();
            Mesh mark = p.Kind == PartKind.Jaw ? DiveShapes.Disc() : p.Kind == PartKind.Stone ? DiveShapes.Wedge() : p.Kind == PartKind.Tooth ? DiveShapes.Lane() : null;
            if (mark != null) v.Mark = Make("Mark", _parent, mark, Look.Inside, false);
            if (p.Edible || p.Kind == PartKind.Jaw) v.Halo = Make("Halo", _parent, DiveShapes.Ring(!p.Edible), Look.Inside, false);
            return v;
        }

        void Draw(float dt, View v, DivePart p, DiveRoom room, RoomRule rule, float awake, bool here)
        {
            Vector3 floor = room.Centre + p.At, at = floor + Vector3.up * Hover;
            Quaternion turn = p.Facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(p.Facing) : Quaternion.identity;
            Vector3 size = Vector3.one * p.Size;
            float time = Time.time, warn = p.Warn;
            bool struck = here && p.Reach > v.Reach;
            bool visible = !p.Gone && awake > 0f;
            // Blinks faster and faster, then stays lit.
            bool hot = warn > 0f && (warn > 0.75f || Mathf.Repeat(warn * warn * 6f, 1f) < 0.5f);
            v.Show = Mathf.MoveTowards(v.Show, p.Reach, dt * (p.Reach > v.Show ? 14f : 5f));

            switch (p.Kind)
            {
                case PartKind.Cap:
                    float swell = 1f + warn * 0.4f + Mathf.Sin(time * 2f + p.At.x) * 0.03f;
                    size = new Vector3(swell, Mathf.Lerp(1.25f, 0.5f, v.Show), swell) * p.Size;
                    at = floor + Vector3.up * size.y;
                    break;
                case PartKind.Puff:
                    at.y += Mathf.Sin(time * 3f + v.Age) * 0.15f;
                    turn = Quaternion.Euler(0f, time * 80f, time * 50f);
                    size *= 1f + Mathf.Sin(time * 7f) * 0.06f;
                    hot = warn > 0.5f;
                    break;
                case PartKind.Stone:
                    Stone(v, p, room, warn, awake, here, ref at, ref size, ref visible);
                    break;
                case PartKind.Pool:
                    at = floor;
                    size = new Vector3(p.Size, 1f, p.Size);
                    break;
                case PartKind.Twin:
                    at.y += Mathf.Sin(time * 2.4f) * 0.06f;
                    hot = warn > 0.6f;
                    break;
                case PartKind.Jaw:
                    at = floor;
                    size = new Vector3(p.Size, p.Size * Mathf.Max(0.06f + warn * 0.22f, v.Show), p.Size);
                    hot = warn > 0f;
                    Place(v.Halo, true, floor + Vector3.up * 0.14f, Quaternion.identity, Vector3.one * (p.Size * awake));
                    Place(v.Mark, warn > 0f, floor + Vector3.up * 0.1f, Quaternion.identity, new Vector3(p.Size * warn, 1f, p.Size * warn));
                    if (struck) { Sfx.Chomp(1.8f); Game.Shake(0.2f); Fx.Puff(World(floor), Look.Bone, 8, 0.2f, 4f); }
                    break;
                case PartKind.Vine:
                    at = floor + Vector3.up * DiveShapes.VineTop;
                    float creep = Mathf.Max(v.Show, 0.12f + warn * 0.25f);
                    size = new Vector3(Mathf.Lerp(0.8f, 1f, creep), creep, 1f);
                    turn *= Quaternion.Euler(Mathf.Sin(time * 1.5f + p.At.x) * 4f, 0f, 0f);
                    break;
                case PartKind.Bud:
                    at.y = 0.5f + Mathf.Sin(time * 2f + p.At.x) * 0.08f;
                    turn = Quaternion.Euler(0f, time * 40f, 0f);
                    break;
                case PartKind.Grub:
                    at.y += Mathf.Sin(time * 4f + p.Size + v.Age) * 0.2f;
                    turn = Quaternion.Euler(0f, Mathf.Sin(time + p.At.z) * 60f, 0f);
                    size *= 1.3f;
                    break;
                case PartKind.Chip:
                    at.y = 0.6f + Mathf.Abs(Mathf.Sin(v.Age * 6f)) * Mathf.Exp(-v.Age * 2f) * 2f;
                    turn = Quaternion.Euler(0f, time * 70f, 0f);
                    size *= 1.25f;
                    break;
                case PartKind.Tooth:
                    Tooth(v, p, room, (OldToothRule)rule, warn, here, ref at, ref turn, ref size);
                    break;
            }
            if (v.Halo != null && p.Kind != PartKind.Jaw)
                Place(v.Halo, visible && here, floor + Vector3.up * 0.13f, Quaternion.identity, Vector3.one * (p.Size + 0.35f + Mathf.Sin(time * 4f) * 0.05f));
            Place(v.At, visible, at, turn, size * awake);
            Mesh want = hot ? v.Hot : v.Cold;
            if (v.Body.sharedMesh != want) v.Body.sharedMesh = want;
        }

        void Stone(View v, DivePart p, DiveRoom room, float warn, float awake, bool here, ref Vector3 at, ref Vector3 size, ref bool visible)
        {
            bool door = false;
            foreach (Doorway d in room.Doors) door |= Vector3.Dot(DivePlan.Normal(d.Side), p.Facing) > 0.9f;
            float deep = DivePlan.Wall - PebbletRule.Face(p), rattle = warn > 0f ? Mathf.Sin(Time.time * 70f) * 0.06f * warn : 0f;
            // Waiting stones peep out of the walls, except in a doorway, which has to look open.
            if (deep < 0.3f) { deep = 0.3f + warn * 0.25f; visible &= !door || warn > 0f; }
            at = room.Centre + p.Facing * (DivePlan.Wall - deep + rattle);
            size = new Vector3(1f, 1f, deep);
            Place(v.Mark, warn > 0f && awake > 0f, room.Centre + p.Facing * PebbletRule.ShutAt + Vector3.up * 0.06f,
                Quaternion.LookRotation(p.Facing), new Vector3(1f, 1f, DivePlan.Wall - PebbletRule.ShutAt));
            if (!here || p.Reach < 1f || v.Reach >= 1f) return;
            // Three shut together. One voice is enough.
            if (p.Facing == DivePlan.Normal(0) || p.Facing == DivePlan.Normal(1)) { Sfx.Bump(2.4f, 9f); Game.Shake(0.22f); }
            Fx.Puff(World(room.Centre + p.Facing * 2.6f), Look.Slate, 4, 0.16f, 2.5f);
        }

        void Tooth(View v, DivePart p, DiveRoom room, OldToothRule rule, float warn, bool here, ref Vector3 at, ref Quaternion turn, ref Vector3 size)
        {
            float lean = 0f, wobble = 0f;
            switch (rule.State)
            {
                case OldToothRule.Mood.Aiming: lean = -22f * warn; wobble = warn * Mathf.Sin(Time.time * 60f) * 3f; break;
                case OldToothRule.Mood.Charging: lean = 38f; break;
                case OldToothRule.Mood.Stuck: lean = 30f; wobble = Mathf.Sin(Time.time * 22f) * 5f; break;
            }
            // Every crack leaves it smaller and more crooked.
            turn *= Quaternion.Euler(lean, 0f, wobble + p.Reach * 14f);
            size *= 1f + v.Jolt * 0.25f;
            at = room.Centre + p.At + Vector3.up * (1.9f - p.Reach * 0.25f);

            float lane = 0f;
            if (warn > 0f) for (lane = 1f; lane < 14f && DivePlan.Outward(p.At + p.Facing * lane, out _) < DivePlan.Wall; ) lane += 0.25f;
            Place(v.Mark, warn > 0f && !p.Gone, room.Centre + p.At + Vector3.up * 0.1f, Quaternion.LookRotation(p.Facing),
                new Vector3((p.Size + DiveRun.Radius) * Mathf.Lerp(0.3f, 1f, warn), 1f, lane));

            if (here && p.Reach > v.Reach)
            {
                v.Jolt = 1f;
                Game.Freeze(p.Gone ? 0.12f : 0.07f);
                Game.Shake(p.Gone ? 0.7f : 0.4f);
                Fx.Puff(World(at), Look.Bone, p.Gone ? 40 : 14, 0.35f, 7f);
                if (p.Gone) Sfx.Pop(2f); else Sfx.Tonk(1.2f);
            }
            if (v.Mood == rule.State) return;
            v.Mood = rule.State;
            if (!here) return;
            if (rule.State == OldToothRule.Mood.Charging) Sfx.Open(2.4f);
            if (rule.State != OldToothRule.Mood.Stuck) return;
            Sfx.Tonk(2.4f);
            Game.Shake(0.4f);
            Fx.Puff(World(at + p.Facing * p.Size), Look.Bone, 12, 0.25f, 5f);
        }

        Vector3 World(Vector3 p) => _parent.TransformPoint(p);

        static void Place(Transform t, bool shown, Vector3 at, Quaternion turn, Vector3 size)
        {
            if (t.gameObject.activeSelf != shown) t.gameObject.SetActive(shown);
            if (!shown) return;
            t.localPosition = at;
            t.localRotation = turn;
            t.localScale = size;
        }
    }
}
