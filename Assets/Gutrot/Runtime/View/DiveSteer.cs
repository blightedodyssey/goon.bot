using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Turns what the player wants into what the small orb does, with the same kind aim as outside.</summary>
    public static class DiveSteer
    {
        const float SwallowReach = 4.8f, SpitReach = 9f, SpitCone = 24f;

        /// <summary>Turns a direction from camera space to the world.</summary>
        public static Vector3 Turn(float yaw, float x, float z)
        {
            float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
            return new Vector3(x * c + z * s, 0f, z * c - x * s);
        }

        public static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        public static DiveControls Read(DiveRun run, Intent want, float yaw)
        {
            Vector3 ahead = Turn(yaw, 0f, 1f);
            var c = new DiveControls { Move = Turn(yaw, want.Move.x, want.Move.y), Swallow = want.Swallow, Spit = want.Spit };
            c.Aim = want.Spit || run.SpitPending ? Target(run, ahead, false) ?? ahead : want.Swallow || run.Mouth.Inhaling ? Target(run, ahead, true) ?? ahead : c.Move;
            return c;
        }

        static Vector3? Target(DiveRun run, Vector3 ahead, bool food)
        {
            Vector3 me = run.Position - run.Room.Centre;
            Vector3? best = null;
            float close = float.MaxValue;
            foreach (DivePart p in run.RuleOf(run.Room).Parts)
            {
                if (p.Gone || !(food ? p.Edible : Strikeable(p))) continue;
                Vector3 to = p.At - me;
                float off = Vector3.Angle(ahead, to), d = to.magnitude;
                if (d < 1e-3f || d > (food ? SwallowReach : SpitReach) || !food && off > SpitCone) continue;
                float score = d * (1f + off / 60f);
                if (score < close) { close = score; best = to; }
            }
            return best;
        }

        static bool Strikeable(DivePart p) =>
            p.Kind == PartKind.Cap && p.Reach < 1f || p.Kind == PartKind.Vine && p.Reach >= 1f || p.Kind == PartKind.Tooth || p.Kind == PartKind.Jaw
            || p.Kind == PartKind.Fang && !p.Edible || p.Kind == PartKind.Drop || p.Kind == PartKind.Maw || p.Kind == PartKind.Lamp
            || p.Kind == PartKind.Bell && p.Reach < 1f || p.Kind == PartKind.Crust && p.Reach < 1f || p.Kind == PartKind.Moth && p.Reach < 1f;

        /// <summary>For every room, the doorway side that leads to the target. -1 in the target itself.</summary>
        public static int[] Towards(DivePlan plan, DiveRoom target)
        {
            var towards = new int[plan.Rooms.Length];
            for (int i = 0; i < towards.Length; i++) towards[i] = -1;
            var queue = new Queue<DiveRoom>();
            queue.Enqueue(target);
            while (queue.Count > 0)
                foreach (Doorway d in queue.Dequeue().Doors)
                {
                    if (d.To == target.Index || towards[d.To] >= 0) continue;
                    towards[d.To] = (d.Side + 3) % 6;
                    queue.Enqueue(plan.Rooms[d.To]);
                }
            return towards;
        }
    }
}
