using UnityEngine;

namespace Gutrot
{
    public enum WeaponKind : byte { Rib, Jaw, Bell }

    public struct Swing
    {
        public float Wind, Live, Back, Reach, Arc, Push, Freeze;
        public int Hurt;
    }

    public struct Spore
    {
        public bool On, Mine;
        public Vector2 P;
        public int Who, Order;
        public float Age;
    }

    /// <summary>The three weapons, as numbers. Rib is quick, jaw is slow, the bell barely hits until it rings twice.</summary>
    public static class WeaponBook
    {
        public const int Heavy = 3, Second = 4;

        static readonly Swing[] Ribs =
        {
            S(0.05f, 0.09f, 0.12f, 1.85f, 120f, 3.2f, 0.05f, 1),
            S(0.04f, 0.09f, 0.11f, 1.95f, 140f, 3.6f, 0.05f, 1),
            S(0.07f, 0.12f, 0.16f, 2.15f, 170f, 5.0f, 0.05f, 1),
            S(0.16f, 0.12f, 0.20f, 2.30f, 90f, 7.5f, 0.09f, 1),
            S(0.10f, 0.08f, 0.14f, 0f, 0f, 0f, 0.05f, 0),
        };
        static readonly Swing[] Jaws =
        {
            S(0.20f, 0.12f, 0.26f, 1.55f, 70f, 6.5f, 0.05f, 1),
            S(0.18f, 0.12f, 0.24f, 1.60f, 80f, 7.0f, 0.05f, 1),
            S(0.24f, 0.14f, 0.30f, 1.70f, 90f, 8.5f, 0.05f, 2),
            S(0.32f, 0.16f, 0.36f, 1.85f, 60f, 10f, 0.09f, 2),
            S(0.18f, 0.16f, 0.28f, 1.45f, 50f, 2f, 0.05f, 0),
        };
        static readonly Swing[] Bells =
        {
            S(0.08f, 0.10f, 0.16f, 1.30f, 50f, 1.6f, 0.05f, 1),
            S(0.07f, 0.10f, 0.15f, 1.35f, 55f, 1.7f, 0.05f, 1),
            S(0.10f, 0.12f, 0.18f, 1.45f, 60f, 2.0f, 0.05f, 1),
            S(0.20f, 0.14f, 0.22f, 1.80f, 80f, 2.4f, 0.09f, 1),
            S(0.06f, 0.08f, 0.12f, 0f, 0f, 0f, 0.05f, 0),
        };

        static Swing S(float wind, float live, float back, float reach, float arc, float push, float freeze, int hurt) =>
            new Swing { Wind = wind, Live = live, Back = back, Reach = reach, Arc = arc, Push = push, Freeze = freeze, Hurt = hurt };

        public static Swing Get(WeaponKind kind, int move)
        {
            Swing[] table = kind == WeaponKind.Jaw ? Jaws : kind == WeaponKind.Bell ? Bells : Ribs;
            if (move < 0) move = 0;
            if (move > Second) move = Second;
            return table[move];
        }

        public static float Hold(WeaponKind kind) => kind == WeaponKind.Jaw ? 0.22f : kind == WeaponKind.Bell ? 0.18f : 0.16f;

        public static bool Arc(Vector2 from, Vector2 face, Vector2 to, float reach, float arc)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude > reach * reach || d.sqrMagnitude < 1e-6f) return false;
            if (arc >= 359f) return true;
            return Vector2.Angle(face, d) <= arc * 0.5f;
        }
    }

    /// <summary>Throws the rib. It bites a wall, a ring or a body, then pulls the heavier one.</summary>
    public static class RibHook
    {
        public static void Throw(Ring ring)
        {
            Vector2 face = ring.Hero.Face.sqrMagnitude > 1e-4f ? ring.Hero.Face.normalized : Vector2.up;
            ring.HookOn = true;
            ring.HookPull = false;
            ring.HookSmall = false;
            ring.HookWho = -1;
            ring.HookP = ring.Hero.P + face * 0.4f;
            ring.HookV = face * 18f;
            ring.HookAge = 0f;
            ring.Say(Note.Hook, -1, ring.HookP, face, 0f, 0.05f);
        }

        public static void Tick(Ring ring, float dt)
        {
            if (!ring.HookOn) return;
            ring.HookAge += dt;
            if (!ring.HookPull)
            {
                ring.HookP += ring.HookV * dt;
                if (Bite(ring) || ring.HookAge > 0.45f && !ring.HookPull) { if (!ring.HookPull) ring.HookOn = false; }
                return;
            }
            if (ring.HookSmall && ring.HookWho >= 0 && ring.HookWho < ring.FoeN && ring.Foes[ring.HookWho].Live)
            {
                Foe f = ring.Foes[ring.HookWho];
                Vector2 to = ring.Hero.P - f.P;
                float m = to.magnitude;
                if (m < 0.75f) { ring.HookOn = false; return; }
                f.P += to / m * 15f * dt;
                f.Stun = 0.12f;
                f.P = Yard.Push(f.P, f.Radius, out _, out _);
                ring.Foes[ring.HookWho] = f;
            }
            else
            {
                Vector2 to = ring.HookP - ring.Hero.P;
                float m = to.magnitude;
                if (m < 0.7f) { ring.HookOn = false; return; }
                ring.Hero.P += to / m * 15f * dt;
                ring.Hero.V = to / m * 10f;
            }
            if (ring.HookAge > 1.3f) ring.HookOn = false;
        }

        static bool Bite(Ring ring)
        {
            for (int i = 0; i < Yard.Ring.Length; i++)
            {
                if ((ring.HookP - Yard.Ring[i]).sqrMagnitude > 0.45f * 0.45f) continue;
                ring.HookP = Yard.Ring[i];
                Stick(ring, false, -1);
                return true;
            }
            float best = 0.7f;
            int who = -1;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                float d = (ring.Foes[i].P - ring.HookP).magnitude - ring.Foes[i].Radius;
                if (d < best) { best = d; who = i; }
            }
            if (who >= 0)
            {
                bool small = ring.Foes[who].Kind == FoeKind.Nurse;
                Stick(ring, small, who);
                return true;
            }
            Vector2 clamped = Yard.Push(ring.HookP, 0.05f, out bool hit, out _);
            if (hit || !Yard.Inside(ring.HookP.x, ring.HookP.y))
            {
                ring.HookP = clamped;
                Stick(ring, false, -1);
                return true;
            }
            return false;
        }

        static void Stick(Ring ring, bool small, int who)
        {
            ring.HookPull = true;
            ring.HookSmall = small;
            ring.HookWho = who;
            ring.HookAge = 0f;
            ring.Say(Note.Hook, who, ring.HookP, ring.Hero.Face, 0f, 0.06f);
        }
    }

    /// <summary>Closes on a body, tears one part off, and that part is the one shot.</summary>
    public static class Jawbone
    {
        public static void Tick(Ring ring, float dt)
        {
            if (ring.JawWho >= 0)
            {
                ring.JawT -= dt;
                int who = ring.JawWho;
                if (who < ring.FoeN && ring.Foes[who].Live)
                {
                    Foe f = ring.Foes[who];
                    f.Stun = 0.15f;
                    f.Mode = FoeMode.Stagger;
                    Vector2 pull = ring.Hero.P - f.P;
                    if (pull.sqrMagnitude > 0.04f) f.P += pull.normalized * 1.2f * dt;
                    ring.Foes[who] = f;
                    if (pull.sqrMagnitude > 0.04f) ring.Hero.Face = -pull.normalized;
                }
                if (ring.JawT <= 0f)
                {
                    if (who < ring.FoeN && ring.Foes[who].Live)
                    {
                        ring.HurtFoe(who, ring.Hero.Face, 4.5f, 1, 0.09f, true);
                        Vector2 aim = ring.Hero.Face.sqrMagnitude > 1e-4f ? ring.Hero.Face.normalized : Vector2.up;
                        ring.ShotOn = true;
                        ring.ShotFrom = who;
                        ring.ShotP = ring.Foes[who].P;
                        ring.ShotV = aim * 16f;
                        ring.ShotAge = 0f;
                    }
                    ring.JawWho = -1;
                }
            }
            if (!ring.ShotOn) return;
            ring.ShotAge += dt;
            ring.ShotP += ring.ShotV * dt;
            if (ring.Hero.Open && !ring.Hero.Dead)
            {
                float reach = Hero.Radius + 0.28f;
                if ((ring.Hero.P - ring.ShotP).sqrMagnitude <= reach * reach && ring.InFront(ring.ShotP))
                {
                    ring.TryHitHero(ring.ShotP, 4.2f, Gullet.Bolt);
                    ring.ShotOn = false;
                    return;
                }
            }
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (i == ring.ShotFrom || !ring.Foes[i].Live) continue;
                Vector2 d = ring.Foes[i].P - ring.ShotP;
                if (d.sqrMagnitude > (ring.Foes[i].Radius + 0.25f) * (ring.Foes[i].Radius + 0.25f)) continue;
                Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : ring.ShotV.normalized;
                ring.HurtFoe(i, dir, 5.5f, 1, 0.08f, true);
                ring.ShotOn = false;
                return;
            }
            if (ring.ShotAge > 0.7f || !Yard.Inside(ring.ShotP.x, ring.ShotP.y)) ring.ShotOn = false;
        }

        public static void Grab(Ring ring, int who)
        {
            if (ring.JawWho >= 0 || who < 0) return;
            ring.JawWho = who;
            ring.JawT = 0.36f;
            ring.Hero.V *= 0.2f;
        }
    }

    /// <summary>A cone of spores. Ring again and they go off in the order they settled. Left alone, each one is a mine.</summary>
    public static class SporeBell
    {
        public static void Drop(Ring ring, bool heavy)
        {
            int n = heavy ? 7 : 4;
            Vector2 face = ring.Hero.Face.sqrMagnitude > 1e-4f ? ring.Hero.Face.normalized : Vector2.up;
            Vector2 side = new Vector2(-face.y, face.x);
            float spread = heavy ? 0.55f : 0.32f;
            for (int i = 0; i < n; i++)
            {
                float along = 0.7f + i * (heavy ? 0.45f : 0.55f);
                float lateral = (i - (n - 1) * 0.5f) * spread;
                Vector2 at = ring.Hero.P + face * along + side * lateral;
                int who = -1;
                for (int f = 0; f < ring.FoeN; f++)
                {
                    if (!ring.Foes[f].Live) continue;
                    if ((ring.Foes[f].P - at).sqrMagnitude <= (ring.Foes[f].Radius + 0.35f) * (ring.Foes[f].Radius + 0.35f)) who = f;
                }
                int slot = -1;
                for (int s = 0; s < ring.Spores.Length; s++) if (!ring.Spores[s].On) { slot = s; break; }
                if (slot < 0) slot = ring.SporeNext++ % ring.Spores.Length;
                ring.Spores[slot] = new Spore { On = true, P = at, Who = who, Order = ++ring.SporeOrder, Age = 0f, Mine = false };
            }
            ring.Say(Note.Spore, -1, ring.Hero.P, face, 0f, 0.05f);
        }

        public static void Detonate(Ring ring)
        {
            ring.Popping = true;
            ring.PopIn = 0.02f;
        }

        public static void Tick(Ring ring, float dt)
        {
            for (int i = 0; i < ring.Spores.Length; i++)
            {
                if (!ring.Spores[i].On) continue;
                Spore s = ring.Spores[i];
                s.Age += dt;
                if (s.Who >= 0 && s.Who < ring.FoeN && ring.Foes[s.Who].Live) s.P = ring.Foes[s.Who].P;
                else if (s.Who >= 0) { s.Who = -1; s.Age = 0.5f; }
                if (!ring.Popping && s.Who < 0 && s.Age > 0.45f) s.Mine = true;
                ring.Spores[i] = s;
                if (s.Mine && !ring.Popping) Mine(ring, i);
            }
            if (!ring.Popping) return;
            ring.PopIn -= dt;
            if (ring.PopIn > 0f) return;
            int best = -1, order = int.MaxValue;
            for (int i = 0; i < ring.Spores.Length; i++)
            {
                if (!ring.Spores[i].On) continue;
                if (ring.Spores[i].Order < order) { order = ring.Spores[i].Order; best = i; }
            }
            if (best < 0) { ring.Popping = false; return; }
            Pop(ring, best);
            ring.PopIn = 0.07f;
        }

        static void Mine(Ring ring, int i)
        {
            Vector2 p = ring.Spores[i].P;
            for (int f = 0; f < ring.FoeN; f++)
            {
                if (!ring.Foes[f].Live) continue;
                if ((ring.Foes[f].P - p).sqrMagnitude < 0.55f * 0.55f) { Pop(ring, i); return; }
            }
            if ((ring.Hero.P - p).sqrMagnitude < 0.45f * 0.45f && ring.Hero.SafeLeft <= 0f)
            {
                if (ring.Hero.Open && ring.InFront(p) && ring.TryHitHero(p, 3.2f, Gullet.Spore))
                {
                    Spore eaten = ring.Spores[i];
                    eaten.On = false;
                    ring.Spores[i] = eaten;
                    return;
                }
                Pop(ring, i);
                ring.TryHitHero(p, 3.2f, Gullet.Spore);
            }
        }

        static void Pop(Ring ring, int i)
        {
            Vector2 p = ring.Spores[i].P;
            Spore s = ring.Spores[i];
            s.On = false;
            ring.Spores[i] = s;
            ring.Say(Note.Spore, s.Who, p, Vector2.up, 3.4f, 0.06f);
            ring.Stop = Mathf.Max(ring.Stop, 0.06f);
            for (int f = 0; f < ring.FoeN; f++)
            {
                if (!ring.Foes[f].Live) continue;
                Vector2 d = ring.Foes[f].P - p;
                if (d.sqrMagnitude > 0.85f * 0.85f) continue;
                Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : ring.Hero.Face;
                ring.HurtFoe(f, dir, 3.4f, 1, 0.06f, true);
            }
        }
    }

    /// <summary>What the hole gives back. A cloud that slows, a stone that bowls a line, a jaw that holds.</summary>
    public static class Gulp
    {
        public static void Launch(Ring ring, Gullet kind, Vector2 from, Vector2 dir, float power)
        {
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.up;
            else dir.Normalize();
            float speed = kind == Gullet.Stone ? 9.5f + power * 0.25f
                : kind == Gullet.Jaw ? 15f
                : kind == Gullet.Spore ? 6.2f
                : 12f + power * 0.15f;
            ring.TossOn = true;
            ring.TossLatched = false;
            ring.TossKind = kind;
            ring.TossP = from + dir * 0.45f;
            ring.TossV = dir * speed;
            ring.TossPower = power;
            ring.TossAge = 0f;
            ring.TossHold = 0f;
            ring.TossWho = -1;
            ring.TossMask = 0;
        }

        public static void Tick(Ring ring, float dt)
        {
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                Foe f = ring.Foes[i];
                if (f.Slow != 1f) { f.Slow = 1f; ring.Foes[i] = f; }
            }
            if (!ring.TossOn) return;
            ring.TossAge += dt;
            if (ring.TossKind == Gullet.Spore) Cloud(ring, dt);
            else if (ring.TossKind == Gullet.Stone) Stone(ring, dt);
            else if (ring.TossKind == Gullet.Jaw) Jaw(ring, dt);
            else Bolt(ring, dt);
        }

        static int HitsOf(float power) => Mathf.Max(1, Mathf.RoundToInt(power / 4.5f));

        static void Cloud(Ring ring, float dt)
        {
            if (ring.TossAge > 0.22f) ring.TossV = Vector2.MoveTowards(ring.TossV, Vector2.zero, 16f * dt);
            ring.TossP += ring.TossV * dt;
            if (ring.TossAge > 1.35f) { ring.TossOn = false; return; }
            float rad = Mathf.Lerp(0.85f, 1.85f, Mathf.Clamp01(ring.TossAge / 0.16f));
            float slow = Mathf.Clamp(0.72f - ring.TossPower * 0.045f, 0.22f, 0.62f);
            float r2 = rad * rad;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                if ((ring.Foes[i].P - ring.TossP).sqrMagnitude > r2) continue;
                Foe f = ring.Foes[i];
                f.Slow = slow;
                ring.Foes[i] = f;
            }
        }

        static void Stone(Ring ring, float dt)
        {
            Vector2 a = ring.TossP;
            Vector2 b = a + ring.TossV * dt;
            Vector2 dir = ring.TossV.sqrMagnitude > 1e-4f ? ring.TossV.normalized : Vector2.up;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live || (ring.TossMask & (1 << i)) != 0) continue;
                float need = ring.Foes[i].Radius + 0.42f;
                if (SegDist(ring.Foes[i].P, a, b) > need) continue;
                bool first = ring.TossMask == 0;
                ring.TossMask |= 1 << i;
                ring.HurtFoe(i, dir, ring.TossPower, HitsOf(ring.TossPower), first ? 0.06f : 0.02f, true, true);
                if (i < ring.FoeN && ring.Foes[i].Live)
                {
                    Foe f = ring.Foes[i];
                    f.Stun = Mathf.Max(f.Stun, 0.55f);
                    f.Squash = 1f;
                    ring.Foes[i] = f;
                }
            }
            ring.TossP = b;
            Vector2 pushed = Yard.Push(b, 0.3f, out bool wall, out _);
            if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > 1.05f) ring.TossOn = false;
        }

        static void Jaw(Ring ring, float dt)
        {
            if (!ring.TossLatched)
            {
                ring.TossP += ring.TossV * dt;
                int who = -1;
                float best = 0.62f;
                for (int i = 0; i < ring.FoeN; i++)
                {
                    if (!ring.Foes[i].Live) continue;
                    float d = (ring.Foes[i].P - ring.TossP).magnitude - ring.Foes[i].Radius;
                    if (d < best) { best = d; who = i; }
                }
                Vector2 dir = ring.TossV.sqrMagnitude > 1e-4f ? ring.TossV.normalized : Vector2.up;
                Vector2 pushed = Yard.Push(ring.TossP, 0.2f, out bool wall, out _);
                if (who < 0)
                {
                    if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > 0.48f) ring.TossOn = false;
                    return;
                }
                ring.HurtFoe(who, dir, ring.TossPower * 0.65f, HitsOf(ring.TossPower), 0.06f, true, true);
                if (!ring.Foes[who].Live) { ring.TossOn = false; return; }
                Foe f = ring.Foes[who];
                f.Pinned = true;
                f.Stun = 1.2f;
                f.V = Vector2.zero;
                f.Mode = FoeMode.Stagger;
                f.Attacking = false;
                ring.Foes[who] = f;
                ring.TossWho = who;
                ring.TossLatched = true;
                ring.TossHold = 1.2f;
                ring.TossP = f.P;
                return;
            }
            ring.TossHold -= dt;
            int held = ring.TossWho;
            if (ring.TossHold <= 0f || held < 0 || held >= ring.FoeN || !ring.Foes[held].Live)
            {
                if (held >= 0 && held < ring.FoeN && ring.Foes[held].Live)
                {
                    Foe done = ring.Foes[held];
                    done.Pinned = false;
                    done.Stun = 0.12f;
                    ring.Foes[held] = done;
                }
                ring.TossOn = false;
                ring.TossLatched = false;
                return;
            }
            Foe g = ring.Foes[held];
            g.Pinned = true;
            g.Stun = Mathf.Max(0.08f, ring.TossHold);
            g.V = Vector2.zero;
            g.Mode = FoeMode.Stagger;
            g.Attacking = false;
            ring.Foes[held] = g;
            ring.TossP = g.P;
        }

        static void Bolt(Ring ring, float dt)
        {
            Vector2 a = ring.TossP;
            ring.TossP += ring.TossV * dt;
            Vector2 dir = ring.TossV.sqrMagnitude > 1e-4f ? ring.TossV.normalized : Vector2.up;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                float need = ring.Foes[i].Radius + 0.28f;
                if (SegDist(ring.Foes[i].P, a, ring.TossP) > need) continue;
                ring.HurtFoe(i, dir, ring.TossPower, HitsOf(ring.TossPower), 0.05f, true, true);
                ring.TossOn = false;
                return;
            }
            Vector2 pushed = Yard.Push(ring.TossP, 0.2f, out bool wall, out _);
            if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > 0.6f) ring.TossOn = false;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float d = ab.sqrMagnitude;
            if (d < 1e-6f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / d);
            return (p - (a + ab * t)).magnitude;
        }
    }
}
