using UnityEngine;

namespace Gutrot
{
    public enum FoeKind : byte { Nurse, Roller, Hinge, DummyStill, DummyStrike, DummyWalk }

    public enum FoeMode : byte { Idle, Fold, Tell, Strike, Roll, Stagger }

    public struct Foe
    {
        public FoeKind Kind;
        public FoeMode Mode;
        public Vector2 P, V, Face, Snap, Goal;
        public int Parts, Max, HitId, Bounces;
        public float Radius, Stun, Down, Wait, ModeT, TellDur, Threat, HealIn, Turned, Enter, Squash, Slow, PullT, GroundY;
        public int Swing;
        public bool Live, Attacking, Open, Wet, Goaling, Pinned, Pulled, Gulped, Bite, Immortal;

        public static bool Ripe(Foe f)
        {
            if (!f.Live || f.Immortal || f.Max <= 0) return false;
            if (f.Stun > 0f || f.Down > 0f) return true;
            return f.Parts / (float)f.Max <= Feel.LowLife;
        }

        public static bool IsDummy(FoeKind kind) =>
            kind == FoeKind.DummyStill || kind == FoeKind.DummyStrike || kind == FoeKind.DummyWalk;

        public static Foe Spawn(FoeKind kind, Vector2 p, int loop)
        {
            if (IsDummy(kind))
            {
                return new Foe
                {
                    Kind = kind, P = p, Snap = p, Face = p.sqrMagnitude > 0.01f ? -p.normalized : Vector2.down,
                    Parts = 1, Max = 1, Live = true, Slow = 1f, Immortal = true,
                    Radius = kind == FoeKind.DummyStill ? 0.42f : kind == FoeKind.DummyStrike ? 0.58f : 0.52f,
                    Mode = FoeMode.Idle, HealIn = 0.6f,
                };
            }
            int max = (kind == FoeKind.Roller ? 6 : kind == FoeKind.Nurse ? 4 : 3) + loop;
            return new Foe
            {
                Kind = kind, P = p, Face = p.sqrMagnitude > 0.01f ? -p.normalized : Vector2.down,
                Parts = max, Max = max, Live = true, Slow = 1f,
                Radius = kind == FoeKind.Roller ? 0.52f : kind == FoeKind.Hinge ? 0.58f : 0.42f,
                Mode = kind == FoeKind.Hinge ? FoeMode.Fold : FoeMode.Idle,
                HealIn = 0.6f,
            };
        }
    }

    /// <summary>Three hunters. At most two are in a tell, a strike or a roll. The rest circle, threaten and trade places.</summary>
    public static class FoeBrain
    {
        public static void Assign(Ring ring)
        {
            int hot = 0;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live || ring.Foes[i].Enter > 0f || Foe.IsDummy(ring.Foes[i].Kind)) continue;
                if (Busy(ring.Foes[i].Mode)) { Foe f = ring.Foes[i]; f.Attacking = true; ring.Foes[i] = f; hot++; }
            }
            for (int pass = 0; pass < 2 && hot < 2; pass++)
            {
                int best = -1;
                float bd = 1e9f;
                for (int i = 0; i < ring.FoeN; i++)
                {
                    Foe f = ring.Foes[i];
                    if (!f.Live || f.Attacking || f.Enter > 0f || Foe.IsDummy(f.Kind)) continue;
                    if (pass == 0 && f.Kind == FoeKind.Nurse) continue;
                    float d = (f.P - ring.Hero.P).sqrMagnitude;
                    if (d < bd) { bd = d; best = i; }
                }
                if (best < 0) continue;
                Foe g = ring.Foes[best];
                g.Attacking = true;
                ring.Foes[best] = g;
                hot++;
            }
        }

        public static void Trade(Ring ring)
        {
            int a = -1, c = -1;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live || ring.Foes[i].Kind == FoeKind.Hinge || Foe.IsDummy(ring.Foes[i].Kind) || ring.Foes[i].Enter > 0f) continue;
                if (ring.Foes[i].Attacking && a < 0) a = i;
                else if (!ring.Foes[i].Attacking && c < 0) c = i;
            }
            if (a < 0 || c < 0) return;
            Foe atk = ring.Foes[a], cir = ring.Foes[c];
            atk.Goal = cir.P; cir.Goal = atk.P;
            atk.Goaling = cir.Goaling = true;
            ring.Foes[a] = atk; ring.Foes[c] = cir;
        }

        public static void Tick(Ring ring, int i, float dt)
        {
            Foe f = ring.Foes[i];
            if (!f.Live) return;
            f.Squash = Mathf.Max(0f, f.Squash - dt * 5f);
            f.Turned = Mathf.Max(0f, f.Turned - dt);
            f.Wait = Mathf.Max(0f, f.Wait - dt);
            Vector2 prev = f.P;

            if (f.PullT > 0f) f.PullT = Mathf.Max(0f, f.PullT - dt);
            f.Pulled = f.Pinned || f.Gulped || f.PullT > 0f;
            if (f.Down > 0f) f.Down = Mathf.Max(0f, f.Down - dt);
            if (f.Stun > 0f || f.Down > 0f || f.Gulped)
            {
                if (f.Stun > 0f) f.Stun -= dt;
                f.Mode = FoeMode.Stagger;
                f.Attacking = false;
                Slide(ring, ref f, dt, false);
                After(ring, i, ref f, prev);
                return;
            }
            if (f.Pinned) f.Pinned = false;
            if (f.Enter > 0f)
            {
                f.Enter -= dt;
                f.Attacking = false;
                Vector2 to = f.Goal - f.P;
                float m = to.magnitude;
                if (m > 0.05f)
                {
                    f.P += to / m * Mathf.Min(m, 5.5f * dt);
                    f.Face = to / m;
                }
                f.P = ring.Ground.Push(f.P, f.Radius, f.GroundY, out _, out _);
                f.GroundY = ring.Ground.Height(f.P.x, f.P.y, f.GroundY);
                f.V = Vector2.zero;
                f.Mode = f.Kind == FoeKind.Hinge ? FoeMode.Fold : FoeMode.Idle;
                if (f.Enter <= 0f) f.Goaling = false;
                After(ring, i, ref f, prev);
                return;
            }
            if (f.Mode == FoeMode.Stagger) { f.Mode = f.Kind == FoeKind.Hinge ? FoeMode.Fold : FoeMode.Idle; f.Attacking = false; }

            if (Foe.IsDummy(f.Kind)) Dummy(ring, i, ref f, dt);
            else if (f.Kind == FoeKind.Nurse) Nurse(ring, i, ref f, dt);
            else if (f.Kind == FoeKind.Roller) Roller(ring, i, ref f, dt);
            else Hinge(ring, i, ref f, dt);

            if (f.Mode != FoeMode.Roll && f.Mode != FoeMode.Strike) Slide(ring, ref f, dt, f.Mode != FoeMode.Roll);
            After(ring, i, ref f, prev);
        }

        static void Dummy(Ring ring, int self, ref Foe f, float dt)
        {
            if (f.Kind == FoeKind.DummyStill)
            {
                f.P = f.Snap;
                f.V = Vector2.zero;
                f.Attacking = false;
                f.Mode = FoeMode.Idle;
                return;
            }
            if (f.Kind == FoeKind.DummyStrike)
            {
                f.P = f.Snap;
                f.V = Vector2.zero;
                f.Attacking = false;
                Vector2 to = ring.Hero.P - f.P;
                float dist = to.magnitude;
                if (f.Mode == FoeMode.Tell)
                {
                    f.ModeT -= dt;
                    if (to.sqrMagnitude > 0.01f) f.Face = to.normalized;
                    if (f.ModeT <= 0f)
                    {
                        f.Mode = FoeMode.Strike;
                        f.ModeT = 0.12f + f.ModeT;
                        f.Swing++;
                        if (dist < Feel.DummyReach && Vector2.Angle(f.Face, to) <= Feel.DummyArc)
                            ring.TryHitHero(f.P, Feel.DummyPush, Gullet.Spore, f.Swing, self);
                    }
                    return;
                }
                if (f.Mode == FoeMode.Strike)
                {
                    f.ModeT -= dt;
                    if (f.ModeT <= 0f)
                    {
                        f.Mode = FoeMode.Idle;
                        f.ModeT = Feel.DummyStrikeEvery - Feel.DummyTell - 0.12f + f.ModeT;
                    }
                    return;
                }
                f.Mode = FoeMode.Idle;
                f.ModeT -= dt;
                if (f.ModeT <= 0f)
                {
                    f.Mode = FoeMode.Tell;
                    f.ModeT = Feel.DummyTell + f.ModeT;
                    f.TellDur = Feel.DummyTell;
                    if (to.sqrMagnitude > 0.01f) f.Face = to.normalized;
                    ring.Say(Note.Tell, self, f.P, f.Face, 0f, 0f);
                }
                return;
            }
            f.Attacking = false;
            f.Mode = FoeMode.Idle;
            Vector2 away = f.P - ring.Hero.P;
            float d = away.magnitude;
            Vector2 radial = d > 0.05f ? away / d : Vector2.right;
            Vector2 tangent = new Vector2(-radial.y, radial.x);
            float pull = (d - Feel.DummyWalkRadius) * Feel.DummyWalkPull;
            Vector2 want = tangent * Feel.DummyWalkSpeed + radial * pull;
            f.V = want;
            if (want.sqrMagnitude > 0.0001f) f.Face = want.normalized;
        }

        static void Nurse(Ring ring, int self, ref Foe f, float dt)
        {
            Vector2 to = ring.Hero.P - f.P;
            float dist = to.magnitude;
            if (dist > 0.05f && dist < 2.6f && Vector2.Dot(f.Face, to / dist) < -0.25f)
            {
                f.Turned = 1.8f;
                f.Face = to / dist;
            }
            if (!f.Attacking)
            {
                f.HealIn -= dt;
                if (f.Turned <= 0f && f.HealIn <= 0f)
                {
                    f.HealIn = 1.15f;
                    int ally = -1, missing = 0;
                    for (int i = 0; i < ring.FoeN; i++)
                    {
                        if (!ring.Foes[i].Live || ring.Foes[i].Kind == FoeKind.Nurse || Foe.IsDummy(ring.Foes[i].Kind)) continue;
                        int gap = ring.Foes[i].Max - ring.Foes[i].Parts;
                        if (gap > missing) { missing = gap; ally = i; }
                    }
                    if (ally >= 0)
                    {
                        Foe o = ring.Foes[ally];
                        o.Parts = Mathf.Min(o.Max, o.Parts + 1);
                        ring.Foes[ally] = o;
                        Vector2 look = o.P - f.P;
                        if (look.sqrMagnitude > 0.01f) f.Face = look.normalized;
                        ring.Say(Note.Heal, ally, f.P, f.Face, 0f, 0f);
                    }
                }
                Wander(ring, ref f, dt);
                return;
            }
            if (f.Mode == FoeMode.Tell) { f.ModeT -= dt; if (f.ModeT <= 0f) Strike(ring, self, ref f, dist < 2.15f && Mathf.Abs(Vector2.Angle(f.Face, to)) < 70f); return; }
            if (f.Mode == FoeMode.Strike) { f.ModeT -= dt; if (f.ModeT <= 0f) Rest(ref f, 0.7f); return; }
            if (f.Wait <= 0f && dist < 6.5f && ring.Hot() < 2) BeginTell(ring, self, ref f, 0.5f);
            else Wander(ring, ref f, dt);
        }

        static void Roller(Ring ring, int self, ref Foe f, float dt)
        {
            if (f.Mode == FoeMode.Roll)
            {
                float speed = RollSpeed(ring, f);
                if (f.V.sqrMagnitude < 1f) f.V = f.Face * speed;
                f.V = f.V.normalized * speed;
                Vector2 next = f.P + f.V * dt;
                next = ring.Ground.Push(next, f.Radius, f.GroundY, out bool hit, out Vector2 n);
                if (hit && Vector2.Dot(f.V, n) < 0f)
                {
                    f.V = Vector2.Reflect(f.V, n);
                    f.Face = f.V.normalized;
                    f.Bounces++;
                    ring.Say(Note.Bounce, 0, next, n, 0f, 0f);
                    if (f.Bounces >= 3) { f.Open = true; f.Mode = FoeMode.Idle; f.Attacking = false; f.V = Vector2.zero; f.Wait = 2.2f; }
                }
                f.P = next;
                for (int i = 0; i < ring.FoeN; i++)
                {
                    if (i == self || !ring.Foes[i].Live) continue;
                    Vector2 d = ring.Foes[i].P - f.P;
                    float need = f.Radius + ring.Foes[i].Radius;
                    if (d.sqrMagnitude > need * need) continue;
                    Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : f.Face;
                    ring.Foes[i].V += dir * 4f;
                    ring.Foes[i].Stun = Mathf.Max(ring.Foes[i].Stun, 0.28f);
                    if (ring.Foes[i].Parts > 0) ring.HurtFoe(i, dir, 3f, 1, 0.06f, false);
                    f.V = Vector2.Reflect(f.V, dir);
                    f.Bounces++;
                    break;
                }
                Vector2 hero = ring.Hero.P - f.P;
                if (!ring.Hero.Dead && hero.sqrMagnitude < (f.Radius + Hero.Radius) * (f.Radius + Hero.Radius))
                {
                    if (ring.TryHitHero(f.P, 4.5f, Gullet.Stone, f.Swing, self, false, true))
                    {
                        f.Mode = FoeMode.Stagger;
                        f.Attacking = false;
                        f.V = -f.Face * 4f;
                        f.Stun = Mathf.Max(f.Stun, 0.4f);
                        f.Squash = 1f;
                        return;
                    }
                }
                if (f.Open) return;
                return;
            }
            if (f.Open) { f.Wait -= 0f; if (f.Wait <= 0f) f.Open = false; }
            if (f.Mode == FoeMode.Tell)
            {
                f.ModeT -= dt;
                if (f.ModeT <= 0f)
                {
                    f.Mode = FoeMode.Roll;
                    f.Swing++;
                    f.Bite = false;
                    f.Bounces = 0;
                    f.Open = false;
                    Vector2 aim = ring.Hero.P - f.P;
                    f.Face = aim.sqrMagnitude > 0.01f ? aim.normalized : f.Face;
                    f.V = f.Face * RollSpeed(ring, f);
                }
                return;
            }
            float dist = (ring.Hero.P - f.P).magnitude;
            if (f.Attacking && f.Wait <= 0f && dist < 8f && ring.Hot() < 2) BeginTell(ring, self, ref f, 0.5f);
            else Wander(ring, ref f, dt);
        }

        static float RollSpeed(Ring ring, Foe f) => (7.2f + ring.Loop * 0.45f) * (f.Slow > 0.01f ? f.Slow : 1f);

        static void Hinge(Ring ring, int self, ref Foe f, float dt)
        {
            if (f.Mode == FoeMode.Tell)
            {
                f.ModeT -= dt;
                if (f.ModeT <= 0f)
                {
                    f.Mode = FoeMode.Strike;
                    f.ModeT = 0.12f;
                    f.Swing++;
                    f.Bite = true;
                    Vector2 d = ring.Hero.P - f.Snap;
                    if (!ring.Hero.Dead && d.sqrMagnitude < 0.9f * 0.9f) ring.TryHitHero(f.P, 5f, Gullet.Jaw, f.Swing, self, true, true);
                }
                return;
            }
            if (f.Mode == FoeMode.Strike) { f.ModeT -= dt; if (f.ModeT <= 0f) { f.Mode = FoeMode.Fold; Rest(ref f, 1.1f); } return; }
            f.Mode = FoeMode.Fold;
            float dist = (ring.Hero.P - f.P).magnitude;
            if (f.Attacking && f.Wait <= 0f && dist < 7f && ring.Hot() < 2)
            {
                f.Snap = ring.Hero.P + ring.Hero.V * 0.35f;
                BeginTell(ring, self, ref f, 0.48f);
            }
            else Wander(ring, ref f, dt);
        }

        static void BeginTell(Ring ring, int self, ref Foe f, float time)
        {
            if (ring.Hot() >= 2) { f.Attacking = false; return; }
            float t = Mathf.Max(0.40f, time - ring.Loop * 0.02f);
            f.Mode = FoeMode.Tell;
            f.ModeT = t;
            f.TellDur = t;
            f.Attacking = true;
            Vector2 to = ring.Hero.P - f.P;
            if (to.sqrMagnitude > 0.01f) f.Face = to.normalized;
            ring.Foes[self] = f;
            ring.Say(Note.Tell, self, f.P, f.Face, 0f, 0f);
        }

        static void Strike(Ring ring, int self, ref Foe f, bool hit)
        {
            f.Mode = FoeMode.Strike;
            f.ModeT = 0.12f;
            f.Swing++;
            f.Bite = false;
            if (hit) ring.TryHitHero(f.P, 3.4f, Gullet.Spore, f.Swing, self, false, false);
        }

        static void Rest(ref Foe f, float wait)
        {
            f.Mode = f.Kind == FoeKind.Hinge ? FoeMode.Fold : FoeMode.Idle;
            f.Attacking = false;
            f.Wait = wait;
        }

        static void Wander(Ring ring, ref Foe f, float dt)
        {
            if (f.Goaling)
            {
                if ((f.Goal - f.P).sqrMagnitude < 0.35f * 0.35f) f.Goaling = false;
                else { Steer(ref f, f.Goal, 3.2f, dt); return; }
            }
            Vector2 to = ring.Hero.P - f.P;
            float m = to.magnitude;
            Vector2 side = m > 0.05f ? new Vector2(-to.y, to.x) / m : Vector2.right;
            if (((int)f.Kind + f.Max) % 2 == 0) side = -side;
            Vector2 goal = ring.Hero.P + side * 4.6f;
            Steer(ref f, goal, 2.6f, dt);
            if (m > 0.05f) f.Face = Vector2.Lerp(f.Face, to / m, 1f - Mathf.Exp(-6f * dt)).normalized;
        }

        static void Steer(ref Foe f, Vector2 goal, float speed, float dt)
        {
            Vector2 d = goal - f.P;
            float slow = f.Slow > 0.01f ? f.Slow : 1f;
            Vector2 wish = d.sqrMagnitude > 0.04f ? d.normalized * speed * slow : Vector2.zero;
            f.V = Vector2.MoveTowards(f.V, wish, 28f * dt);
        }

        static void Slide(Ring ring, ref Foe f, float dt, bool avoid)
        {
            if (f.Pinned) { f.V = Vector2.zero; return; }
            float slow = f.Slow > 0.01f ? f.Slow : 1f;
            float near = ring.Ground.Height(f.P.x, f.P.y, f.GroundY);
            f.GroundY = near;
            Vector2 next = ring.Ground.Push(f.P + f.V * dt * slow, f.Radius, near, out bool hit, out Vector2 n);
            if (hit && Vector2.Dot(f.V, n) < 0f)
            {
                f.V = Vector2.Reflect(f.V, n) * 0.4f;
                if (f.V.sqrMagnitude > 4f) { f.Stun = Mathf.Max(f.Stun, 0.2f); ring.Say(Note.Bounce, 0, next, n, 0f, 0f); }
            }
            next = ring.Ground.Slide(f.P, next, near);
            if (avoid && ring.Ground.Drops(f.P, next, near)) { f.V = Vector2.zero; return; }
            f.P = next;
            f.GroundY = ring.Ground.Height(f.P.x, f.P.y, near);
            f.V = Vector2.MoveTowards(f.V, Vector2.zero, (f.Mode == FoeMode.Stagger ? 6f : 10f) * dt);
        }

        static void After(Ring ring, int i, ref Foe f, Vector2 prev)
        {
            if (f.Stun > 0f && ring.Ground.Drops(prev, f.P, f.GroundY))
            {
                f.Parts--;
                f.P = prev;
                f.V = Vector2.zero;
                f.Stun = Mathf.Max(f.Stun, 0.45f);
                ring.Say(Note.Fall, i, f.P, Vector2.zero, 0f, 0.05f);
            }
            if (ring.Ground.InPool(f.P.x, f.P.y))
            {
                f.V *= 0.9f;
                if (!f.Wet && f.Stun > 0f) { f.Wet = true; f.Parts--; ring.Say(Note.Fall, i, f.P, Vector2.zero, 0f, 0.05f); }
            }
            else f.Wet = false;
            Separate(ring, i, ref f);
            f.GroundY = ring.Ground.Height(f.P.x, f.P.y, f.GroundY);
            if (f.Parts <= 0) Die(ring, i, ref f);
            ring.Foes[i] = f;
        }

        static void Separate(Ring ring, int i, ref Foe f)
        {
            for (int j = 0; j < ring.FoeN; j++)
            {
                if (j == i || !ring.Foes[j].Live) continue;
                Vector2 d = f.P - ring.Foes[j].P;
                float need = f.Radius + ring.Foes[j].Radius;
                if (d.sqrMagnitude >= need * need || d.sqrMagnitude < 1e-6f) continue;
                float m = Mathf.Sqrt(d.sqrMagnitude);
                Vector2 n = d / m;
                float push = (need - m) * 0.5f;
                if (!f.Pinned) f.P += n * push;
                Foe o = ring.Foes[j];
                if (!o.Pinned) o.P -= n * push;
                if (f.V.sqrMagnitude + o.V.sqrMagnitude > 16f)
                {
                    o.Stun = Mathf.Max(o.Stun, 0.16f);
                    f.Stun = Mathf.Max(f.Stun, 0.12f);
                }
                ring.Foes[j] = o;
            }
            Vector2 hero = f.P - ring.Hero.P;
            float gap = f.Radius + Hero.Radius;
            if (!f.Pinned && !ring.Hero.Dead && hero.sqrMagnitude < gap * gap && hero.sqrMagnitude > 1e-6f)
                f.P += hero.normalized * (gap - Mathf.Sqrt(hero.sqrMagnitude));
        }

        static void Die(Ring ring, int i, ref Foe f)
        {
            f.Live = false;
            f.Attacking = false;
            f.Pinned = false;
            f.Pulled = false;
            f.Gulped = false;
            f.V = Vector2.zero;
            ring.Say(Note.Die, i, f.P, Vector2.zero, 0f, 0.08f);
            bool last = true;
            for (int j = 0; j < ring.FoeN; j++) if (j != i && ring.Foes[j].Live) last = false;
            if (last)
            {
                if (ring.MoodLeft < 0.55f) ring.MoodLeft = 0.55f;
                ring.MoodScale = 0.28f;
            }
        }

        public static bool Busy(FoeMode mode) => mode == FoeMode.Tell || mode == FoeMode.Strike || mode == FoeMode.Roll;
    }
}
