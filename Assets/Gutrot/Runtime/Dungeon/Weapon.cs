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
            S(Feel.Rib1Wind, Feel.Rib1Live, Feel.Rib1Back, Feel.Rib1Reach, Feel.Rib1Arc, Feel.Rib1Push, Feel.Rib1Freeze, Feel.Rib1Hurt),
            S(Feel.Rib2Wind, Feel.Rib2Live, Feel.Rib2Back, Feel.Rib2Reach, Feel.Rib2Arc, Feel.Rib2Push, Feel.Rib2Freeze, Feel.Rib2Hurt),
            S(Feel.Rib3Wind, Feel.Rib3Live, Feel.Rib3Back, Feel.Rib3Reach, Feel.Rib3Arc, Feel.Rib3Push, Feel.Rib3Freeze, Feel.Rib3Hurt),
            S(Feel.RibHeavyWind, Feel.RibHeavyLive, Feel.RibHeavyBack, Feel.RibHeavyReach, Feel.RibHeavyArc, Feel.RibHeavyPush, Feel.RibHeavyFreeze, Feel.RibHeavyHurt),
            S(Feel.RibSecondWind, Feel.RibSecondLive, Feel.RibSecondBack, Feel.RibSecondReach, Feel.RibSecondArc, Feel.RibSecondPush, Feel.RibSecondFreeze, Feel.RibSecondHurt),
        };
        static readonly Swing[] Jaws =
        {
            S(Feel.Jaw1Wind, Feel.Jaw1Live, Feel.Jaw1Back, Feel.Jaw1Reach, Feel.Jaw1Arc, Feel.Jaw1Push, Feel.Jaw1Freeze, Feel.Jaw1Hurt),
            S(Feel.Jaw2Wind, Feel.Jaw2Live, Feel.Jaw2Back, Feel.Jaw2Reach, Feel.Jaw2Arc, Feel.Jaw2Push, Feel.Jaw2Freeze, Feel.Jaw2Hurt),
            S(Feel.Jaw3Wind, Feel.Jaw3Live, Feel.Jaw3Back, Feel.Jaw3Reach, Feel.Jaw3Arc, Feel.Jaw3Push, Feel.Jaw3Freeze, Feel.Jaw3Hurt),
            S(Feel.JawHeavyWind, Feel.JawHeavyLive, Feel.JawHeavyBack, Feel.JawHeavyReach, Feel.JawHeavyArc, Feel.JawHeavyPush, Feel.JawHeavyFreeze, Feel.JawHeavyHurt),
            S(Feel.JawSecondWind, Feel.JawSecondLive, Feel.JawSecondBack, Feel.JawSecondReach, Feel.JawSecondArc, Feel.JawSecondPush, Feel.JawSecondFreeze, Feel.JawSecondHurt),
        };
        static readonly Swing[] Bells =
        {
            S(Feel.Bell1Wind, Feel.Bell1Live, Feel.Bell1Back, Feel.Bell1Reach, Feel.Bell1Arc, Feel.Bell1Push, Feel.Bell1Freeze, Feel.Bell1Hurt),
            S(Feel.Bell2Wind, Feel.Bell2Live, Feel.Bell2Back, Feel.Bell2Reach, Feel.Bell2Arc, Feel.Bell2Push, Feel.Bell2Freeze, Feel.Bell2Hurt),
            S(Feel.Bell3Wind, Feel.Bell3Live, Feel.Bell3Back, Feel.Bell3Reach, Feel.Bell3Arc, Feel.Bell3Push, Feel.Bell3Freeze, Feel.Bell3Hurt),
            S(Feel.BellHeavyWind, Feel.BellHeavyLive, Feel.BellHeavyBack, Feel.BellHeavyReach, Feel.BellHeavyArc, Feel.BellHeavyPush, Feel.BellHeavyFreeze, Feel.BellHeavyHurt),
            S(Feel.BellSecondWind, Feel.BellSecondLive, Feel.BellSecondBack, Feel.BellSecondReach, Feel.BellSecondArc, Feel.BellSecondPush, Feel.BellSecondFreeze, Feel.BellSecondHurt),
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

        public static float Hold(WeaponKind kind) => kind == WeaponKind.Jaw ? Feel.HoldJaw : kind == WeaponKind.Bell ? Feel.HoldBell : Feel.HoldRib;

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
            ring.HookV = face * Feel.HookSpeed;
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
                if (Bite(ring) || ring.HookAge > Feel.HookLife && !ring.HookPull) { if (!ring.HookPull) ring.HookOn = false; }
                return;
            }
            if (ring.HookSmall && ring.HookWho >= 0 && ring.HookWho < ring.FoeN && ring.Foes[ring.HookWho].Live)
            {
                Foe f = ring.Foes[ring.HookWho];
                Vector2 to = ring.Hero.P - f.P;
                float m = to.magnitude;
                if (m < Feel.HookGrab) { ring.HookOn = false; return; }
                f.P += to / m * Feel.HookPull * dt;
                f.Stun = 0.12f;
                f.P = Yard.Push(f.P, f.Radius, out _, out _);
                ring.Foes[ring.HookWho] = f;
            }
            else
            {
                Vector2 to = ring.HookP - ring.Hero.P;
                float m = to.magnitude;
                if (m < Feel.HookHome) { ring.HookOn = false; return; }
                ring.Hero.P += to / m * Feel.HookPull * dt;
                ring.Hero.V = to / m * 10f;
            }
            if (ring.HookAge > Feel.HookMax) ring.HookOn = false;
        }

        static bool Bite(Ring ring)
        {
            for (int i = 0; i < Yard.Ring.Length; i++)
            {
                if ((ring.HookP - Yard.Ring[i]).sqrMagnitude > Feel.HookBite * Feel.HookBite) continue;
                ring.HookP = Yard.Ring[i];
                Stick(ring, false, -1);
                return true;
            }
            float best = Feel.HookCatch;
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
            Vector2 clamped = Yard.Push(ring.HookP, Feel.HookWall, out bool hit, out _);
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
                    if (pull.sqrMagnitude > 0.04f) f.P += pull.normalized * Feel.JawPull * dt;
                    ring.Foes[who] = f;
                    if (pull.sqrMagnitude > 0.04f) ring.Hero.Face = -pull.normalized;
                }
                if (ring.JawT <= 0f)
                {
                    if (who < ring.FoeN && ring.Foes[who].Live)
                    {
                        ring.HurtFoe(who, ring.Hero.Face, Feel.JawBitePush, 1, Feel.JawBiteFreeze, true);
                        Vector2 aim = ring.Hero.Face.sqrMagnitude > 1e-4f ? ring.Hero.Face.normalized : Vector2.up;
                        ring.ShotOn = true;
                        ring.ShotFrom = who;
                        ring.ShotP = ring.Foes[who].P;
                        ring.ShotV = aim * Feel.JawShotSpeed;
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
                float reach = Hero.Radius + Feel.JawShotReach;
                if ((ring.Hero.P - ring.ShotP).sqrMagnitude <= reach * reach && ring.InFront(ring.ShotP))
                {
                    ring.TryHitHero(ring.ShotP, Feel.JawShotHit, Gullet.Bolt);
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
                ring.HurtFoe(i, dir, Feel.JawShotFoe, 1, 0.08f, true);
                ring.ShotOn = false;
                return;
            }
            if (ring.ShotAge > Feel.JawShotLife || !Yard.Inside(ring.ShotP.x, ring.ShotP.y)) ring.ShotOn = false;
        }

        public static void Grab(Ring ring, int who)
        {
            if (ring.JawWho >= 0 || who < 0) return;
            ring.JawWho = who;
            ring.JawT = Feel.JawGrabTime;
            ring.Hero.V *= 0.2f;
        }
    }

    /// <summary>A cone of spores. Ring again and they go off in the order they settled. Left alone, each one is a mine.</summary>
    public static class SporeBell
    {
        public static void Drop(Ring ring, bool heavy)
        {
            int n = heavy ? Feel.SporeHeavy : Feel.SporeLight;
            Vector2 face = ring.Hero.Face.sqrMagnitude > 1e-4f ? ring.Hero.Face.normalized : Vector2.up;
            Vector2 side = new Vector2(-face.y, face.x);
            float spread = heavy ? Feel.SporeHeavySpread : Feel.SporeSpread;
            for (int i = 0; i < n; i++)
            {
                float along = Feel.SporeStart + i * (heavy ? Feel.SporeHeavyStep : Feel.SporeStep);
                float lateral = (i - (n - 1) * 0.5f) * spread;
                Vector2 at = ring.Hero.P + face * along + side * lateral;
                int who = -1;
                for (int f = 0; f < ring.FoeN; f++)
                {
                    if (!ring.Foes[f].Live) continue;
                    if ((ring.Foes[f].P - at).sqrMagnitude <= (ring.Foes[f].Radius + Feel.SporeTouch) * (ring.Foes[f].Radius + Feel.SporeTouch)) who = f;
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
                else if (s.Who >= 0) { s.Who = -1; s.Age = Feel.SporeMine + 0.05f; }
                if (!ring.Popping && s.Who < 0 && s.Age > Feel.SporeMine) s.Mine = true;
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
            ring.PopIn = Feel.SporePop;
        }

        static void Mine(Ring ring, int i)
        {
            Vector2 p = ring.Spores[i].P;
            for (int f = 0; f < ring.FoeN; f++)
            {
                if (!ring.Foes[f].Live) continue;
                if ((ring.Foes[f].P - p).sqrMagnitude < Feel.SporeMineEnemy * Feel.SporeMineEnemy) { Pop(ring, i); return; }
            }
            if ((ring.Hero.P - p).sqrMagnitude < Feel.SporeMineHero * Feel.SporeMineHero && ring.Hero.SafeLeft <= 0f)
            {
                if (ring.Hero.Open && ring.InFront(p) && ring.TryHitHero(p, Feel.SporeMinePush, Gullet.Spore))
                {
                    Spore eaten = ring.Spores[i];
                    eaten.On = false;
                    ring.Spores[i] = eaten;
                    return;
                }
                Pop(ring, i);
                ring.TryHitHero(p, Feel.SporeMinePush, Gullet.Spore);
            }
        }

        static void Pop(Ring ring, int i)
        {
            Vector2 p = ring.Spores[i].P;
            Spore s = ring.Spores[i];
            s.On = false;
            ring.Spores[i] = s;
            ring.Say(Note.Spore, s.Who, p, Vector2.up, Feel.SporeBlastPush, Feel.SporeBlastFreeze);
            ring.Stop = Mathf.Max(ring.Stop, Feel.SporeBlastFreeze);
            for (int f = 0; f < ring.FoeN; f++)
            {
                if (!ring.Foes[f].Live) continue;
                Vector2 d = ring.Foes[f].P - p;
                if (d.sqrMagnitude > Feel.SporeBlast * Feel.SporeBlast) continue;
                Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : ring.Hero.Face;
                ring.HurtFoe(f, dir, Feel.SporeBlastPush, 1, Feel.SporeBlastFreeze, true);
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
            float speed = kind == Gullet.Stone ? Feel.GulpStoneSpeed + power * Feel.GulpStonePower
                : kind == Gullet.Jaw ? Feel.GulpJawSpeed
                : kind == Gullet.Spore ? Feel.GulpSporeSpeed
                : Feel.GulpBoltSpeed + power * Feel.GulpBoltPower;
            ring.TossOn = true;
            ring.TossLatched = false;
            ring.TossKind = kind;
            ring.TossP = from + dir * Feel.GulpStart;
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

        static int HitsOf(float power) => Mathf.Max(1, Mathf.RoundToInt(power / Feel.GulpHitStep));

        static void Cloud(Ring ring, float dt)
        {
            if (ring.TossAge > Feel.CloudDrift) ring.TossV = Vector2.MoveTowards(ring.TossV, Vector2.zero, Feel.CloudDrag * dt);
            ring.TossP += ring.TossV * dt;
            if (ring.TossAge > Feel.CloudLife) { ring.TossOn = false; return; }
            float rad = Mathf.Lerp(Feel.CloudFrom, Feel.CloudTo, Mathf.Clamp01(ring.TossAge / Feel.CloudGrow));
            float slow = Mathf.Clamp(Feel.CloudSlowBase - ring.TossPower * Feel.CloudSlowPower, Feel.CloudSlowMin, Feel.CloudSlowMax);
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
                float need = ring.Foes[i].Radius + Feel.StoneRadius;
                if (SegDist(ring.Foes[i].P, a, b) > need) continue;
                bool first = ring.TossMask == 0;
                ring.TossMask |= 1 << i;
                ring.HurtFoe(i, dir, ring.TossPower, HitsOf(ring.TossPower), first ? 0.06f : 0.02f, true, true);
                if (i < ring.FoeN && ring.Foes[i].Live)
                {
                    Foe f = ring.Foes[i];
                    f.Stun = Mathf.Max(f.Stun, Feel.StoneStun);
                    f.Squash = 1f;
                    ring.Foes[i] = f;
                }
            }
            ring.TossP = b;
            Vector2 pushed = Yard.Push(b, Feel.StoneWall, out bool wall, out _);
            if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > Feel.StoneLife) ring.TossOn = false;
        }

        static void Jaw(Ring ring, float dt)
        {
            if (!ring.TossLatched)
            {
                ring.TossP += ring.TossV * dt;
                int who = -1;
                float best = Feel.JawSearch;
                for (int i = 0; i < ring.FoeN; i++)
                {
                    if (!ring.Foes[i].Live) continue;
                    float d = (ring.Foes[i].P - ring.TossP).magnitude - ring.Foes[i].Radius;
                    if (d < best) { best = d; who = i; }
                }
                Vector2 dir = ring.TossV.sqrMagnitude > 1e-4f ? ring.TossV.normalized : Vector2.up;
                Vector2 pushed = Yard.Push(ring.TossP, Feel.JawWall, out bool wall, out _);
                if (who < 0)
                {
                    if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > Feel.JawFlight) ring.TossOn = false;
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
                ring.TossHold = Feel.JawHold;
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
                float need = ring.Foes[i].Radius + Feel.BoltHit;
                if (SegDist(ring.Foes[i].P, a, ring.TossP) > need) continue;
                ring.HurtFoe(i, dir, ring.TossPower, HitsOf(ring.TossPower), 0.05f, true, true);
                ring.TossOn = false;
                return;
            }
            Vector2 pushed = Yard.Push(ring.TossP, Feel.JawWall, out bool wall, out _);
            if (wall || !Yard.Inside(pushed.x, pushed.y) || ring.TossAge > Feel.BoltLife) ring.TossOn = false;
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
