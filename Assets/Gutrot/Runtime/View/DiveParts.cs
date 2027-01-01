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
            public MeshRenderer Skin, MarkRend;
            public Mesh Cold, Hot;
            public Card Picture, Fangs;
            public float Show, Reach, Age, Jolt;
            public OldToothRule.Mood Mood;
            public int Seen, Hits, Pose;
            public Vector3 PrevAt, PrevPic, PrevFang;
            public bool ReadyAt, ReadyPic, ReadyFang;
        }

        const float Hover = 0.85f;
        static readonly Color Mist = Color.Lerp(Look.Mint, Color.white, 0.55f);
        static readonly string[] Old0 = { "oldtooth_0", "olddrop_0", "oldrib_0", "oldlamp_0" };
        static readonly string[] Old1 = { "oldtooth_1", "olddrop_1", "oldrib_1", "oldlamp_1" };
        static readonly string[] Old2 = { "oldtooth_2", "olddrop_2", "oldrib_2", "oldlamp_2" };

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
                Forget(v);
                Object.Destroy(v.At.gameObject);
                if (v.Mark != null) Object.Destroy(v.Mark.gameObject);
                if (v.Halo != null) Object.Destroy(v.Halo.gameObject);
                if (v.Picture != null) Object.Destroy(v.Picture.gameObject);
                if (v.Fangs != null) Object.Destroy(v.Fangs.gameObject);
                _views.Remove(v.Part);
            }
        }

        /// <summary>Drops every trail. Safe to call again.</summary>
        public void EndTrails()
        {
            foreach (View v in _views.Values) Forget(v);
        }

        static void Forget(View v)
        {
            Smear.Untrack(v.At);
            if (v.Picture != null) Smear.Untrack(v.Picture.transform);
            if (v.Fangs != null) Smear.Untrack(v.Fangs.transform);
            v.ReadyAt = v.ReadyPic = v.ReadyFang = false;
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
            Material body = Look.Actor != null ? Look.Actor : Look.Solid;
            Material alarm = Look.Alarm != null ? Look.Alarm : Look.Inside;
            var v = new View { Part = p, Cold = DiveShapes.Part(p.Kind), Hot = DiveShapes.Hot(p.Kind), Show = p.Reach, Reach = p.Reach, Pose = -1 };
            v.At = Make(p.Kind.ToString(), _parent, v.Cold, body, p.Kind != PartKind.Pool);
            v.Body = v.At.GetComponent<MeshFilter>();
            v.Skin = v.At.GetComponent<MeshRenderer>();
            Mesh mark = p.Kind == PartKind.Jaw || p.Kind == PartKind.Bell || p.Kind == PartKind.Fizz ? DiveShapes.Disc() : p.Kind == PartKind.Stone ? DiveShapes.Wedge() : p.Kind == PartKind.Tooth || p.Kind == PartKind.Fang || p.Kind == PartKind.Arm ? DiveShapes.Lane() : p.Kind == PartKind.Drop ? DiveShapes.Part(PartKind.Wave) : null;
            if (mark != null)
            {
                v.Mark = Make("Mark", _parent, mark, alarm, false);
                v.MarkRend = v.Mark.GetComponent<MeshRenderer>();
            }
            if (p.Edible || p.Kind == PartKind.Jaw || p.Kind == PartKind.Fang || p.Kind == PartKind.Lamp)
                v.Halo = Make("Halo", _parent, DiveShapes.Ring(p.Kind == PartKind.Jaw), p.Kind == PartKind.Jaw ? alarm : Look.Inside, false);
            bool arm = p.Kind == PartKind.Arm;
            v.Picture = TryCard(BodyCard(p.Kind), arm ? 1.5f : 2.2f, !arm);
            if (v.Picture != null) v.Skin.enabled = false;
            if (p.Kind == PartKind.Tooth || p.Kind == PartKind.Fang || p.Kind == PartKind.Arm)
            {
                v.Fangs = TryCard("fangs", 1f, false);
                if (v.Fangs != null) v.Fangs.gameObject.SetActive(false);
            }
            return v;
        }

        static string BodyCard(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Arm: return "grabber";
                case PartKind.Tooth:
                case PartKind.Fang: return "oldtooth";
                case PartKind.Drop: return "olddrop";
                case PartKind.Maw: return "oldrib";
                case PartKind.Lamp: return "oldlamp";
                default: return null;
            }
        }

        static int OldIndex(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Drop: return 1;
                case PartKind.Maw: return 2;
                case PartKind.Lamp: return 3;
                default: return 0;
            }
        }

        Card TryCard(string name, float height, bool billboard)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Resources.Load<Texture2D>("Paint/" + name + "_0") == null && Resources.Load<Texture2D>("Paint/" + name + "_2") == null) return null;
            Card c = Card.Make(name, height, Vector3.zero, false);
            var rend = c.GetComponent<MeshRenderer>();
            if (rend == null || !rend.enabled) { Object.Destroy(c.gameObject); return null; }
            c.transform.SetParent(_parent, false);
            if (!billboard) c.enabled = false;
            return c;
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
                case PartKind.Fang: case PartKind.Drop: case PartKind.Wave: case PartKind.Bead: case PartKind.Maw: case PartKind.Arm: case PartKind.Lamp: case PartKind.Ember:
                    Old(v, p, room, rule as BossRule, warn, here && visible, ref at, ref turn, ref size, ref hot);
                    break;
                case PartKind.Bell: case PartKind.Fizz: case PartKind.Crust: case PartKind.Moth: case PartKind.Mote:
                    Guest(v, p, room, rule, warn, here, ref at, ref turn, ref size, ref hot, ref visible);
                    break;
                case PartKind.Tooth:
                    Tooth(v, p, room, (OldToothRule)rule, warn, here, ref at, ref turn, ref size);
                    break;
            }
            if (v.Halo != null && p.Kind != PartKind.Jaw && p.Kind != PartKind.Lamp)
                Place(v.Halo, visible && here && p.Edible, floor + Vector3.up * 0.13f, Quaternion.identity, Vector3.one * (p.Size + 0.35f + Mathf.Sin(time * 4f) * 0.05f));
            Place(v.At, visible, at, turn, size * awake);
            Mesh want = hot ? v.Hot : v.Cold;
            if (v.Body.sharedMesh != want) v.Body.sharedMesh = want;
            ShowPicture(v, p, at, size, visible, rule);
            Color tint = Look.Of(room.Kind);
            float bulk = Mathf.Max(0.35f, p.Size);
            if (v.Picture != null && !v.Skin.enabled)
                Trail(v.Picture.transform, visible, dt, bulk, tint, Look.Butter, ref v.PrevPic, ref v.ReadyPic);
            else
                Trail(v.At, visible, dt, bulk, tint, Look.Butter, ref v.PrevAt, ref v.ReadyAt);
            if (v.Fangs != null)
                Trail(v.Fangs.transform, v.Fangs.gameObject.activeInHierarchy, dt, 0.6f, DiveShapes.Danger, Look.Butter, ref v.PrevFang, ref v.ReadyFang);
        }

        void ShowPicture(View v, DivePart p, Vector3 at, Vector3 size, bool visible, RoomRule rule)
        {
            if (v.Picture == null) return;
            if (p.Kind == PartKind.Arm) { ShowArm(v, p, at, visible); return; }
            int pose = PicturePose(v, p, rule);
            if (v.Pose != pose)
            {
                v.Pose = pose;
                int i = OldIndex(p.Kind);
                v.Picture.Pose(pose == 2 ? Old2[i] : pose == 1 ? Old1[i] : Old0[i], Old2[i]);
            }
            v.Picture.gameObject.SetActive(visible);
            if (!visible) return;
            float aspect = v.Picture.Width / Mathf.Max(0.05f, v.Picture.Height);
            float h = 2.2f * Mathf.Max(size.y, 0.12f);
            float wide = size.y > 0.05f ? size.x / size.y : 1f;
            float flip = v.Picture.Flipped ? -1f : 1f;
            v.Picture.transform.localScale = new Vector3(h * aspect * wide * flip, h, 1f);
            v.Picture.transform.localPosition = at - Vector3.up * (h * 0.5f);
        }

        static int PicturePose(View v, DivePart p, RoomRule rule)
        {
            var boss = rule as BossRule;
            if (boss != null && boss.Phase >= 2) return 2;
            if (boss != null && boss.Phase == 1) return 1;
            if (v.Jolt > 0.05f) return 1;
            if (p.Kind == PartKind.Maw && p.Reach > 0.5f) return 1;
            if (p.Kind == PartKind.Fang && p.Warn > 0.5f) return 1;
            if (p.Kind == PartKind.Tooth && rule is OldToothRule tooth)
            {
                if (tooth.State == OldToothRule.Mood.Charging) return 1;
                if (p.Reach > 0.01f) return 1;
            }
            return 0;
        }

        /// <summary>The rib stays the length of the mesh. The picture's long side is that length, and it swaps when the arm snaps out.</summary>
        void ShowArm(View v, DivePart p, Vector3 at, bool visible)
        {
            int pose = p.Reach > 0.5f ? 1 : 0;
            if (v.Pose != pose)
            {
                v.Pose = pose;
                v.Picture.Pose(pose == 1 ? "grabber_1" : "grabber_0", "grabber_2");
            }
            v.Picture.gameObject.SetActive(visible);
            if (!visible) return;
            float show = Mathf.Max(0.12f, v.Show);
            float z0 = 0.6f * show, z1 = (DivePlan.Border - 0.1f) * show, len = Mathf.Max(0.05f, z1 - z0);
            float aspect = v.Picture.Width / Mathf.Max(0.05f, v.Picture.Height);
            float thick = Mathf.Min(aspect >= 1f ? len / aspect : len * aspect, 1.5f);
            Vector3 facing = p.Facing.sqrMagnitude > 0.01f ? p.Facing : Vector3.forward;
            v.Picture.transform.localPosition = new Vector3(at.x, 0.02f, at.z) + facing * ((z0 + z1) * 0.5f);
            v.Picture.transform.localRotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, -90f, 0f);
            v.Picture.transform.localScale = new Vector3(len, thick, 1f);
        }

        void Trail(Transform t, bool live, float dt, float size, Color a, Color b, ref Vector3 prev, ref bool ready)
        {
            if (t == null) return;
            if (!live) { if (ready) Smear.Untrack(t); ready = false; return; }
            Vector3 now = t.position;
            if (ready && dt > 1e-5f)
            {
                Vector3 step = now - prev;
                if (step.sqrMagnitude <= 16f)
                {
                    if (step.sqrMagnitude > 4f * dt * dt) Smear.Track(t, size, a, b);
                    else Smear.Untrack(t);
                }
            }
            prev = now;
            ready = true;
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
            PlaceLane(v, warn > 0f && !p.Gone, room.Centre + p.At + Vector3.up * 0.1f, Quaternion.LookRotation(p.Facing),
                new Vector3((p.Size + DiveRun.Radius) * 1f, 1f, lane));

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

        /// <summary>What lives in the rooms of the later evenings.</summary>
        void Guest(View v, DivePart p, DiveRoom room, RoomRule rule, float warn, bool here, ref Vector3 at, ref Quaternion turn, ref Vector3 size, ref bool hot, ref bool visible)
        {
            Vector3 floor = room.Centre + p.At;
            float time = Time.time;
            bool rang = p.Mood > v.Hits;
            v.Hits = p.Mood;
            switch (p.Kind)
            {
                case PartKind.Bell:
                    var bells = (TidebellRule)rule;
                    int which = rule.Parts.IndexOf(p);
                    if (rang) v.Jolt = 1f;
                    // It draws breath, then swings. While it is quiet they all lean in and listen.
                    bool listening = bells.Next >= 0;
                    turn *= Quaternion.Euler(Mathf.Sin(v.Jolt * 14f) * v.Jolt * 26f + (listening ? 14f + Mathf.Sin(time * 3f) * 4f : 0f), 0f, 0f);
                    size = new Vector3(1f + warn * 0.25f - v.Jolt * 0.1f, 1f + warn * 0.35f + v.Jolt * 0.2f, 1f + warn * 0.25f - v.Jolt * 0.1f) * (p.Size * 1.15f);
                    at = floor + Vector3.up * (size.y * 0.95f + 0.25f + Mathf.Sin(time * 1.7f + which) * 0.1f);
                    hot = warn > 0f;
                    Place(v.Mark, here && warn > 0f, floor + Vector3.up * 0.1f, Quaternion.identity, new Vector3(1f, 1f, 1f) * (TidebellRule.Boom * Mathf.Max(0.15f, warn)));
                    if (!rang || !here) break;
                    Sfx.Bell(which);
                    Fx.Puff(World(at), Look.Bell, listening || p.Reach >= 1f ? 26 : 14, 0.16f, listening || p.Reach >= 1f ? 4f : 8f);
                    if (!listening && p.Reach < 1f) Game.Shake(0.15f);
                    break;
                case PartKind.Fizz:
                    at.y = p.Size * 1.1f + Mathf.Abs(Mathf.Sin(time * 7f + p.Size)) * (warn > 0f ? 0f : 0.22f);
                    turn *= Quaternion.Euler(warn * -18f, 0f, warn > 0f ? Mathf.Sin(time * 50f) * 4f * warn : Mathf.Sin(time * 7f) * 9f);
                    size *= 1.25f + warn * 0.9f;
                    Place(v.Mark, here && warn > 0f && !p.Gone, floor + Vector3.up * 0.1f, Quaternion.identity, Vector3.one * SneezelRule.Blast);
                    if (!rang || !here) break;
                    Fx.Puff(World(at), Mist, 34, 0.22f, 9f);
                    Sfx.Pop(1f);
                    Game.Shake(0.35f);
                    break;
                case PartKind.Crust:
                    at = floor;
                    visible &= p.Reach < 1f;
                    size *= 1.1f + Mathf.Sin(time * 2f + p.At.x) * 0.02f;
                    if (!here || p.Reach <= v.Reach) break;
                    Fx.Puff(World(floor + Vector3.up), Mist, 40, 0.3f, 8f);
                    Sfx.Tonk(1.6f);
                    Game.Freeze(0.08f);
                    Game.Shake(0.5f);
                    break;
                case PartKind.Moth:
                    var moths = (HushmothRule)rule;
                    bool flies = moths.Awake && p.Reach < 1f, home = (p.At - moths.PerchOf(p)).sqrMagnitude < 0.1f;
                    float flap = flies ? 24f : home ? 2f : 9f;
                    size = new Vector3(0.75f + Mathf.Abs(Mathf.Sin(time * flap + p.At.x)) * 0.5f, 1f, 1f) * (p.Size * 1.8f);
                    at = floor + Vector3.up * (p.Reach >= 1f && !rule.Solved ? 0.5f : 1.1f + Mathf.Sin(time * 3f + p.At.z) * 0.15f);
                    if (p.Reach >= 1f) turn *= Quaternion.Euler(0f, 0f, rule.Solved ? 0f : Mathf.Sin(time * 5f) * 25f);
                    hot = flies && warn > 0.25f;
                    break;
                case PartKind.Mote:
                    at.y = 0.8f + Mathf.Sin(time * 2f + p.At.x) * 0.15f;
                    turn = Quaternion.Euler(time * 30f, time * 50f, 0f);
                    size *= 1.15f;
                    hot = false;
                    break;
            }
        }

        /// <summary>An old one and everything it throws.</summary>
        void Old(View v, DivePart p, DiveRoom room, BossRule boss, float warn, bool shown, ref Vector3 at, ref Quaternion turn, ref Vector3 size, ref bool hot)
        {
            Vector3 floor = room.Centre + p.At;
            float time = Time.time, beat = Mathf.Sin(time * 2.2f);
            size *= 1f + v.Jolt * 0.3f;
            bool struck = p.Kind == PartKind.Fang ? p.Reach > v.Reach : p.Mood > v.Hits;
            switch (p.Kind)
            {
                case PartKind.Fang:
                    bool stuck = p.Mood == 2;
                    at = floor + Vector3.up * (p.Size * 1.25f);
                    turn *= Quaternion.Euler(warn > 0f ? warn * (warn >= 1f ? 38f : -22f) : stuck ? 30f : 0f, 0f, (stuck ? Mathf.Sin(time * 22f) * 5f : warn * Mathf.Sin(time * 60f) * 3f) + p.Reach * 12f);
                    float lane = 0f;
                    if (warn > 0f) for (lane = 1f; lane < 14f && DivePlan.Outward(p.At + p.Facing * lane, out _) < DivePlan.Wall; ) lane += 0.25f;
                    PlaceLane(v, shown && warn > 0f, floor + Vector3.up * 0.1f, Quaternion.LookRotation(p.Facing), new Vector3(p.Size + DiveRun.Radius, 1f, lane));
                    hot = warn > 0f;
                    if (shown && stuck && (int)v.Mood != 2) { Sfx.Tonk(p.Size * 1.6f); Game.Shake(0.25f * p.Size); Fx.Puff(World(at + p.Facing * p.Size), Look.Bone, 8, 0.2f, 5f); }
                    v.Mood = (OldToothRule.Mood)p.Mood;
                    break;
                case PartKind.Drop:
                    size = new Vector3(1f + warn * 0.22f, 1f - warn * 0.3f + beat * 0.03f, 1f + warn * 0.22f) * (p.Size * (1f + v.Jolt * 0.3f));
                    at = floor + Vector3.up * (size.y * 0.95f);
                    // It leans towards the gap before it lets go.
                    turn = Quaternion.LookRotation(p.Facing) * Quaternion.Euler(warn * 24f, 0f, 0f);
                    Place(v.Mark, shown && warn > 0f, floor + Vector3.up * 0.12f, Quaternion.LookRotation(p.Facing), new Vector3(1f, 0.6f, 1f) * (p.Size * (0.9f + warn * 0.35f)));
                    hot = false;
                    if (shown && v.Age > 0.2f && warn <= 0f && v.Show > 0.5f) { Sfx.Open(3f); Game.Shake(0.12f); }
                    v.Show = warn;
                    break;
                case PartKind.Wave:
                    at = floor + Vector3.up * 0.12f;
                    size = new Vector3(p.Size, 1f + Mathf.Sin(time * 9f) * 0.15f, p.Size);
                    hot = false;
                    break;
                case PartKind.Maw:
                    float open = Mathf.Max(warn * 0.5f, p.Reach);
                    size = new Vector3(1f + open * 0.35f, 1f - open * 0.15f + beat * 0.03f, 1f + open * 0.35f) * (p.Size * (1f + v.Jolt * 0.3f));
                    at = floor + Vector3.up * size.y;
                    turn = Quaternion.Euler(0f, time * (p.Reach > 0f ? 260f : 30f), 0f);
                    hot = p.Reach > 0f || warn > 0f && Mathf.Repeat(time * 8f, 1f) < 0.5f;
                    if (shown && p.Reach > 0f)
                    {
                        if (v.Reach < 1f) Sfx.Open(5f);
                        float a = Random.Range(0f, 6.28f);
                        Vector3 from = new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * Random.Range(3f, 6f);
                        Fx.Stream(World(floor + from), -from * 1.6f + Vector3.up, Look.Butter, 0.09f);
                    }
                    break;
                case PartKind.Arm:
                    at = floor + Vector3.up * 0.1f;
                    size = new Vector3(1f, 1f, Mathf.Max(0.12f, v.Show));
                    hot = false;
                    PlaceLane(v, shown && warn > 0f, floor + Vector3.up * 0.1f, Quaternion.LookRotation(p.Facing), new Vector3(p.Size + DiveRun.Radius, 1f, DivePlan.Wall));
                    if (shown && p.Reach > v.Reach) Sfx.Chomp(1.4f);
                    break;
                case PartKind.Lamp:
                    float reach = boss != null && boss is OldLampRule l ? l.Light : 0f;
                    size *= p.Reach > 0f ? 0.9f : 1.25f + beat * 0.04f + warn * 0.15f;
                    at = floor + Vector3.up * (size.y + 0.5f + beat * 0.15f);
                    hot = warn > 0.3f;
                    v.Show = Mathf.Lerp(v.Show, reach, 0.12f);
                    Place(v.Halo, shown && v.Show > 0.3f, floor + Vector3.up * 0.12f, Quaternion.identity, new Vector3(v.Show, 1f, v.Show));
                    break;
                case PartKind.Ember:
                    at.y += Mathf.Sin(time * 5f + v.Age) * 0.12f;
                    turn = Quaternion.Euler(time * 90f, time * 120f, 0f);
                    hot = warn > 0.5f;
                    break;
                case PartKind.Bead:
                    at.y = 0.55f + Mathf.Abs(Mathf.Sin(v.Age * 5f)) * Mathf.Exp(-v.Age * 1.5f) * 1.5f;
                    hot = false;
                    break;
            }
            v.Hits = p.Mood;
            if (!struck || !shown) return;
            v.Jolt = 1f;
            Game.Freeze(0.08f);
            Game.Shake(0.45f);
            Sfx.Tonk(1.2f);
            Fx.Puff(World(at), Look.Of(room.Kind), 18, 0.3f, 7f);
        }

        Vector3 World(Vector3 p) => _parent.TransformPoint(p);

        static void Place(Transform t, bool shown, Vector3 at, Quaternion turn, Vector3 size)
        {
            if (t == null) return;
            if (t.gameObject.activeSelf != shown) t.gameObject.SetActive(shown);
            if (!shown) return;
            t.localPosition = at;
            t.localRotation = turn;
            t.localScale = size;
        }

        /// <summary>A row of spikes. The fangs card replaces it only when its long side can be the lane and it stays inside the lane's width.</summary>
        void PlaceLane(View v, bool shown, Vector3 at, Quaternion turn, Vector3 size)
        {
            Place(v.Mark, shown, at, turn, size);
            if (v.Fangs == null) return;
            float reach = size.z, across = size.x * 1.86f;
            float aspect = v.Fangs.Width / Mathf.Max(0.05f, v.Fangs.Height);
            float tall = aspect > 0.01f ? reach / aspect : 99f;
            bool fit = shown && aspect >= 1f && reach > 0.25f && tall <= across * 1.15f && tall <= 2.2f;
            if (v.MarkRend != null) v.MarkRend.enabled = !fit;
            v.Fangs.gameObject.SetActive(fit);
            if (!fit) return;
            v.Fangs.transform.localPosition = at + turn * Vector3.forward * (reach * 0.5f) + Vector3.up * 0.02f;
            v.Fangs.transform.localRotation = turn * Quaternion.Euler(0f, -90f, 0f);
            v.Fangs.transform.localScale = new Vector3(reach, tall, 1f);
        }
    }
}
