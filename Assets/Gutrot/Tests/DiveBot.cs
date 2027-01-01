using System.Collections.Generic;
using UnityEngine;

namespace Gutrot.Tests
{
    /// <summary>A player with simple habits: one short rule of thumb per room, and only what the screen would show.</summary>
    public sealed class DiveBot
    {
        readonly DiveRun _run;
        readonly int[] _towards;
        /// <summary>Stay and finish rooms that can be finished.</summary>
        public bool Solve;
        bool _spitNext;
        float _dodge;

        public DiveBot(DiveRun run, DiveRoom target)
        {
            _run = run;
            // For every room, the doorway side that leads to the target.
            _towards = new int[run.Plan.Rooms.Length];
            for (int i = 0; i < _towards.Length; i++) _towards[i] = -1;
            var queue = new Queue<DiveRoom>();
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                DiveRoom r = queue.Dequeue();
                foreach (Doorway d in r.Doors)
                {
                    if (d.To == target.Index || _towards[d.To] >= 0) continue;
                    _towards[d.To] = (d.Side + 3) % 6;
                    queue.Enqueue(run.Plan.Rooms[d.To]);
                }
            }
        }

        public DiveControls Think()
        {
            DiveRoom room = _run.Room;
            RoomRule rule = _run.RuleOf(room);
            Vector3 me = _run.Position - room.Centre;
            int exit = _towards[room.Index];
            var c = new DiveControls();
            if (exit >= 0) c.Move = ToExit(me, exit);
            switch (rule)
            {
                case BossRule b when !b.Solved: BossBrain.Think(b, _run, me, ref c); break;
                case BossRule _: c.Move = Vector3.ClampMagnitude(-me, 1f); c.Swallow = ++_beat % 90 < 60; break;
                case TidebellRule _: case SneezelRule _: case HushmothRule _: GuestBrain.Think(rule, _run, me, Solve, ref c); break;
                case PuffcapRule _: Puffs(ref c, rule, me); break;
                case PebbletRule _: Stones(ref c, rule, me, exit); break;
                case DewbeadRule _: Pool(ref c, rule, me); break;
                case RibcurlRule _: Jaws(ref c, rule, me); break;
                case ThornbudRule _: Vines(ref c, rule, me, exit); break;
                case GlowgrubRule _: Grubs(ref c, rule, me); break;
                case OldToothRule t: Tooth(ref c, t, me); break;
            }
            return c;
        }

        static Vector3 ToExit(Vector3 me, int exit)
        {
            Vector3 n = DivePlan.Normal(exit);
            float along = Vector3.Dot(me, n);
            bool lined = along > 0f && (me - n * along).magnitude < 1f;
            return (n * (lined ? DivePlan.Border + 1f : 4f) - me).normalized;
        }

        static DivePart Closest(RoomRule rule, PartKind kind, Vector3 me)
        {
            DivePart best = null;
            foreach (DivePart p in rule.Parts)
                if (p.Kind == kind && !p.Gone && (best == null || (p.At - me).sqrMagnitude < (best.At - me).sqrMagnitude)) best = p;
            return best;
        }

        static void Puffs(ref DiveControls c, RoomRule rule, Vector3 me)
        {
            DivePart puff = Closest(rule, PartKind.Puff, me);
            if (puff == null || (puff.At - me).magnitude > 5f) return;
            c.Aim = puff.At - me;
            c.Swallow = true;
            if (c.Aim.magnitude < 2.2f) c.Move = -c.Aim.normalized * 0.5f;
        }

        void Stones(ref DiveControls c, RoomRule rule, Vector3 me, int exit)
        {
            float far = DivePlan.Outward(me, out int side);
            if (far > 6.9f && side != exit)
            {
                bool open = JustOpened(rule.Parts[side]);
                c.Move = open ? -me.normalized : Vector3.zero;
            }
            else if (side != exit && far > 0.5f) c.Move = -me.normalized;
            else if (far < 1.2f && !JustOpened(rule.Parts[exit])) c.Move = -me * 0.5f;
            else c.Move = DivePlan.Normal(exit);
        }

        readonly Dictionary<DivePart, float> _openSince = new Dictionary<DivePart, float>();
        float _now;
        int _beat;
        public void Watch(float dt)
        {
            _now += dt;
            foreach (DivePart p in _run.RuleOf(_run.Room).Parts)
                if (p.Kind == PartKind.Stone && p.Reach > 0f) _openSince[p] = _now;
        }
        bool JustOpened(DivePart stone) => stone.Reach <= 0f && _openSince.TryGetValue(stone, out float t) && _now - t < 0.3f;

        static void Pool(ref DiveControls c, RoomRule rule, Vector3 me)
        {
            DivePart twin = rule.Parts[1];
            if (!twin.Gone && (twin.At - me).magnitude < 3.5f) { c.Aim = twin.At - me; c.Swallow = true; }
            Vector3 across = rule.Parts[0].Facing, along = new Vector3(-across.z, 0f, across.x);
            float here = Vector3.Dot(me, across), want = Vector3.Dot(me + c.Move * 2f, across) - here;
            if (here * want >= 0f || Mathf.Abs(here) > 3.5f || DivePlan.Outward(me, out _) > 5f) return;
            // Slant across the line: keep running away from the reflection, or start towards the end with more room.
            float slide = Vector3.Dot(me, along) > 0f ? -1f : 1f, lead = Vector3.Dot(me - twin.At, along);
            if (Mathf.Abs(lead) > 0.3f) slide = Mathf.Sign(lead);
            c.Move = (across * Mathf.Sign(want) + along * slide).normalized;
        }

        static void Jaws(ref DiveControls c, RoomRule rule, Vector3 me)
        {
            // Nearly out: the doorway is closer than any other safe spot.
            if (Vector3.Dot(me, c.Move) > 4.5f) return;
            bool inside = false, ahead = false;
            Vector3 away = Vector3.zero;
            foreach (DivePart jaw in rule.Parts)
            {
                if (jaw.Warn <= 0f) continue;
                float clear = jaw.Size + DiveRun.Radius + 0.3f;
                Vector3 gap = me - jaw.At;
                if (gap.magnitude < clear) { inside = true; away += gap.normalized * (clear - gap.magnitude + 0.1f); }
                else if ((me + c.Move * 0.5f - jaw.At).magnitude < clear) ahead = true;
            }
            if (inside)
            {
                // Out of the ring, and not into the wall.
                Vector3 best = Vector3.zero;
                float score = float.MinValue;
                for (int i = 0; i < 16; i++)
                {
                    Vector3 d = new Vector3(Mathf.Cos(i * 0.3927f), 0f, Mathf.Sin(i * 0.3927f));
                    Vector3 end = me + d * 2.6f;
                    float near = 9f;
                    foreach (DivePart jaw in rule.Parts) near = Mathf.Min(near, (end - jaw.At).magnitude);
                    if (DivePlan.Outward(end, out _) > 5.9f) near -= 9f;
                    near = Mathf.Min(near, 2.8f) + Vector3.Dot(d, away.normalized) * 0.5f;
                    if (near > score) { score = near; best = d; }
                }
                c.Move = best;
            }
            else if (ahead) c.Move = Vector3.zero;
        }

        void Fetch(ref DiveControls c, DivePart food, Vector3 me)
        {
            if (food == null) { c.Move = Vector3.zero; return; }
            c.Aim = food.At - me;
            c.Move = c.Aim.magnitude > 1.2f ? c.Aim.normalized : Vector3.zero;
            c.Swallow = c.Aim.magnitude < 3f;
        }

        void Spit(ref DiveControls c, Vector3 to)
        {
            c.Aim = to;
            c.Spit = _spitNext = !_spitNext;
        }

        void Vines(ref DiveControls c, RoomRule rule, Vector3 me, int exit)
        {
            DivePart vine = null;
            foreach (DivePart p in rule.Parts)
                if (p.Kind == PartKind.Vine && Vector3.Dot(p.Facing, DivePlan.Normal(exit)) > 0.9f) vine = p;
            if (DivePlan.Outward(me, out int side) > 4.8f && side != exit) return;
            if (vine.Reach <= 0f && vine.Warn <= 0f) return;
            if (_run.Held.Count == 0) { Fetch(ref c, Closest(rule, PartKind.Bud, me), me); return; }
            Vector3 front = vine.Facing * 3.5f - me;
            c.Move = front.magnitude > 0.5f ? front.normalized : Vector3.zero;
            if (front.magnitude < 1f && vine.Reach >= 1f && _run.Shots.Count == 0) Spit(ref c, vine.At - me);
        }

        static void Grubs(ref DiveControls c, RoomRule rule, Vector3 me)
        {
            // Never outrun the light: wait for it, and stop when it is about to be left behind.
            DivePart grub = Closest(rule, PartKind.Grub, me);
            if (grub == null) return;
            if ((me + c.Move * 0.5f - grub.At).magnitude > GlowgrubRule.Light - 0.4f && DivePlan.Outward(me + c.Move, out _) < 6.9f) c.Move = Vector3.zero;
        }

        void Tooth(ref DiveControls c, OldToothRule rule, Vector3 me)
        {
            if (rule.Solved) { if (c.Move == Vector3.zero) c.Move = Vector3.ClampMagnitude(-me, 1f); c.Swallow = ++_beat % 90 < 60; return; }
            DivePart tooth = rule.Parts[0], chip = Closest(rule, PartKind.Chip, me);
            Vector3 gap = me - tooth.At;
            if (tooth.Warn <= 0f) _dodge = 0f;
            if (tooth.Warn > 0f)
            {
                Vector3 side = new Vector3(-tooth.Facing.z, 0f, tooth.Facing.x);
                if (_dodge == 0f) _dodge = Vector3.Dot(me, side) > 0f ? -1f : 1f;
                c.Move = Vector3.Dot(gap, side) * _dodge > 2.8f ? Vector3.zero : side * _dodge;
            }
            else if (_run.Held.Count > 0 && rule.State == OldToothRule.Mood.Stuck)
            {
                c.Move = gap.magnitude > 5f ? -gap.normalized : Vector3.zero;
                if (_run.Shots.Count == 0) Spit(ref c, -gap);
            }
            else if (_run.Held.Count == 0 && chip != null) Fetch(ref c, chip, me);
            else
            {
                // Somewhere with room to dodge, a few steps from the tooth.
                Vector3 spot = tooth.At.magnitude > 1f ? -tooth.At.normalized * 1.5f : gap.normalized * 4f;
                c.Move = Vector3.ClampMagnitude(spot - me, 1f);
            }
        }
    }
}
