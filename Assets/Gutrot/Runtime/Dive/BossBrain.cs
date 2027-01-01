using UnityEngine;

namespace Gutrot
{
    /// <summary>How a bot fights an old one, with nothing but what the screen shows. Used by the tests and by the pilot.</summary>
    public static class BossBrain
    {
        public static void Think(BossRule boss, DiveRun run, Vector3 me, ref DiveControls c)
        {
            c.Move = Vector3.zero;
            switch (boss)
            {
                case OldTeethRule _: Teeth(boss, run, me, ref c); break;
                case OldDropRule _: Drop(boss, run, me, ref c); break;
                case OldRibRule rib: Rib(rib, run, me, ref c); break;
                case OldLampRule lamp: Lamp(lamp, run, me, ref c); break;
            }
        }

        static DivePart Closest(RoomRule rule, PartKind kind, Vector3 me, bool edible = false)
        {
            DivePart best = null;
            foreach (DivePart p in rule.Parts)
                if (p.Kind == kind && !p.Gone && (!edible || p.Edible) && (best == null || (p.At - me).sqrMagnitude < (best.At - me).sqrMagnitude)) best = p;
            return best;
        }

        static void Fetch(ref DiveControls c, DivePart food, Vector3 me)
        {
            c.Aim = food.At - me;
            c.Move = c.Aim.magnitude > 1.2f ? c.Aim.normalized : Vector3.zero;
            c.Swallow = c.Aim.magnitude < 3.5f;
        }

        static void Give(ref DiveControls c, DiveRun run, Vector3 to) { c.Aim = to; c.Spit = run.Shots.Count == 0; }

        static void Teeth(BossRule boss, DiveRun run, Vector3 me, ref DiveControls c)
        {
            // Out of every lane that is about to be used, by the shortest way that stays off the walls.
            DivePart stuck = null;
            float Danger(Vector3 at)
            {
                float worst = Mathf.Max(0f, DivePlan.Outward(at, out _) - 5.2f) * 0.7f;
                foreach (DivePart p in boss.Parts)
                {
                    if (p.Kind != PartKind.Fang || p.Gone || p.Mood == 2 || p.Warn <= 0f) continue;
                    Vector3 gap = at - p.At;
                    if (Vector3.Dot(gap, p.Facing) < -0.8f) continue;
                    worst = Mathf.Max(worst, p.Size + DiveRun.Radius + 0.5f - Mathf.Abs(gap.x * -p.Facing.z + gap.z * p.Facing.x));
                }
                return worst;
            }
            foreach (DivePart p in boss.Parts) if (p.Kind == PartKind.Fang && !p.Gone && p.Mood == 2) stuck = p;
            if (Danger(me) > 0f)
            {
                float best = float.MaxValue;
                for (int i = 0; i < 48; i++)
                {
                    float far = 1f + i / 16 * 1.1f;
                    Vector3 d = new Vector3(Mathf.Cos(i * 0.3927f), 0f, Mathf.Sin(i * 0.3927f));
                    float score = Danger(me + d * far) * 3f + far * 0.4f;
                    if (score < best) { best = score; c.Move = d; }
                }
                return;
            }
            DivePart milk = Closest(boss, PartKind.Fang, me, true), chip = Closest(boss, PartKind.Chip, me);
            if (milk != null) { Fetch(ref c, milk, me); return; }
            if (run.Held.Count > 0 && stuck != null && boss.Phase < 2)
            {
                Vector3 to = stuck.At - me;
                if (to.magnitude > 5f) c.Move = to.normalized;
                Give(ref c, run, to);
                return;
            }
            if (run.Held.Count == 0 && chip != null) { Fetch(ref c, chip, me); return; }
            c.Move = Vector3.ClampMagnitude(-me, 1f);
        }

        static void Drop(BossRule boss, DiveRun run, Vector3 me, ref DiveControls c)
        {
            DivePart body = boss.Parts[0], next = null;
            foreach (DivePart p in boss.Parts)
                if (p.Kind == PartKind.Wave && !p.Gone && p.Size < me.magnitude + 0.7f && (next == null || p.Size > next.Size)) next = p;
            Vector3 gap = next != null ? next.Facing : body.Warn > 0f ? body.Facing : Vector3.zero;
            if (run.Held.Count > 0) Give(ref c, run, -me);
            if (gap != Vector3.zero)
            {
                float off = Vector3.SignedAngle(me, gap, Vector3.up);
                if (Mathf.Abs(off) > 6f || next != null) { c.Move = Vector3.ClampMagnitude(OldDropRule.Spin(me.normalized, Mathf.Clamp(off, -40f, 40f) * Mathf.Deg2Rad) * 4f - me, 1f); return; }
            }
            DivePart bead = Closest(boss, PartKind.Bead, me);
            if (bead != null && run.Held.Count == 0) { Fetch(ref c, bead, me); return; }
            c.Move = Vector3.ClampMagnitude((me.sqrMagnitude > 0.1f ? me.normalized : Vector3.forward) * 4f - me, 1f);
        }

        static void Rib(OldRibRule boss, DiveRun run, Vector3 me, ref DiveControls c)
        {
            Vector3 out1 = me.sqrMagnitude > 0.1f ? me.normalized : Vector3.forward;
            if (boss.Open || boss.Parts[0].Warn > 0f)
            {
                c.Move = me.magnitude < 5f ? out1 : Vector3.zero;
                if (boss.Open && run.Held.Count > 0) Give(ref c, run, -me);
                return;
            }
            // Halfway between the rib behind and the rib ahead.
            float behind = 360f, ahead = 360f, way = Mathf.Sign(boss.Turning);
            foreach (DivePart a in boss.Parts)
            {
                if (a.Kind != PartKind.Arm) continue;
                float off = Mathf.Repeat(Vector3.SignedAngle(me, a.Facing, Vector3.up) * way, 360f);
                ahead = Mathf.Min(ahead, off);
                behind = Mathf.Min(behind, 360f - off);
            }
            float turn = way * ((ahead - behind) * 0.5f + 12f);
            c.Move = Vector3.ClampMagnitude(OldDropRule.Spin(out1, Mathf.Clamp(turn, -35f, 35f) * Mathf.Deg2Rad) * 3.8f - me, 1f);
            DivePart chip = Closest(boss, PartKind.Chip, me);
            if (chip == null || run.Held.Count >= 2 || (chip.At - me).magnitude > 4f) return;
            c.Aim = chip.At - me;
            c.Swallow = true;
        }

        static void Lamp(OldLampRule boss, DiveRun run, Vector3 me, ref DiveControls c)
        {
            DivePart lamp = boss.Parts[0], ember = Closest(boss, PartKind.Ember, me);
            Vector3 gap = me - lamp.At, side = gap.sqrMagnitude > 0.1f ? gap.normalized : Vector3.forward;
            c.Move = Vector3.ClampMagnitude(lamp.At + side * 2.5f - me, 1f);
            if (ember != null && (ember.At - me).magnitude < 3.6f) { c.Aim = ember.At - me; c.Swallow = true; if (c.Aim.magnitude < 1.6f) c.Move = -c.Aim.normalized * 0.6f; return; }
            if (run.Held.Count > 0 && boss.Light > 0f) Give(ref c, run, -gap);
        }
    }
}
