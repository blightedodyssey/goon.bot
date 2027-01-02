using UnityEngine;

namespace Gutrot
{
    public enum HeroPhase : byte { Idle, Charge, Windup, Active, Recover, Roll }

    public enum HeroAct : byte
    {
        Idle, Run, Sprint, Skid, Dodge, Blink, Swallow, Spit, Attack, Plunge, Flinch, Down, Rise, Death, Finish
    }

    public enum Btn : byte { None, Light, Heavy, Second, Roll, Swap, Cycle, Swallow, Spit }

    public enum Gullet : byte { Empty, Spore, Stone, Jaw, Bolt }

    /// <summary>What a person or the bot wants this frame. Move is screen-relative. Aim is a world direction on the floor.</summary>
    public struct DungeonWant
    {
        public Vector2 Move, Aim;
        public bool Light, Second, Roll, Swap, Swallow;
        public int Wheel;
    }

    /// <summary>
    /// The man the orb became. Top speed in 0.08 s, a 0.28 s step with 0.18 s of safety,
    /// a second step within 0.3 s that blinks, a 0.15 s buffer, and a hole through his middle.
    /// </summary>
    public sealed class Hero
    {
        public const float Top = Feel.Top, Reach = Feel.Reach, RollTime = Feel.RollTime, SafeTime = Feel.SafeTime, BufferTime = Feel.BufferTime;
        public const float ChainWindow = Feel.ChainWindow, FallTime = Feel.FallTime, DeathTime = Feel.DeathTime, Radius = Feel.Radius;
        public const float OpenMax = Feel.OpenMax, WhiffTime = Feel.WhiffTime, PerfectWindow = Feel.PerfectWindow, Mouth = Feel.Mouth;
        public const int Full = Feel.Full;
        public const int RunFrames = Feel.RunFrames;
        public const float SkidTime = Feel.SkidTime, SprintTime = Feel.SprintTime, SprintSpeed = Feel.SprintSpeed;
        public const float BlinkChain = Feel.BlinkChain, BlinkDist = Feel.BlinkDist, PetalHide = Feel.PetalHide, BlinkGap = Feel.BlinkGap;
        public const float GrazeWindow = Feel.GrazeWindow, CounterTime = Feel.CounterTime;
        public const float MouthWalk = Feel.MouthWalk, BlastRadius = Feel.BlastRadius, BlastBack = Feel.BlastBack, PlungeRadius = Feel.PlungeRadius;
        public const float FlinchTime = Feel.FlinchTime, DownTime = Feel.DownTime, HitSafe = Feel.HitSafe;
        const float BlinkBeat = Feel.BlinkBeat, RiseBeat = Feel.RiseBeat;

        public Vector2 P = new Vector2(0f, 2.2f), V = Vector2.up, Face = Vector2.up, SafeSpot, FallFrom, Aim = Vector2.up;
        public IGround Ground = Yard.Floor;
        public float GroundY;
        public int Petals = Full, Slot, Swings, Chain;
        public WeaponKind A = WeaponKind.Rib, B = WeaponKind.Jaw;
        public WeaponKind Hand => Slot == 0 ? A : B;
        public WeaponKind SwingKind;
        public HeroPhase Phase;
        public HeroAct Act;
        public int Move = -1, LastMove = -1, SwingId;
        public float At, Wind, Live, Back, ChargeT, IdleFor, RollLeft, SafeLeft, BufLeft, HoldT, Hurt, NoFall, FallT, Down;
        public float OpenFor, WhiffLeft, HeldPower, Air, ActT;
        public float Stun, DodgeAge = 9f, CounterLeft, HideLeft, BlinkDry, LinkLeft, RunFor, SkidLeft, PlungeFrom;
        public float FinishLeft;
        public int HurtWho = -1, HurtSwing = -1, FinishWho = -1;
        public Btn Buf;
        public Gullet Gullet;
        public bool Falling, Dead, Fired, Open, Perfect, Downed, Plunging, ToBlast;
        public WeaponKind LastKind;
        public bool Warding => SwingKind == WeaponKind.Bell && Move == WeaponBook.Heavy && (Phase == HeroPhase.Windup || Phase == HeroPhase.Active);
        float _airV, _runT, BlinkLeft;
        bool _runAt;
        Vector2 _skidDir, _turnTo;

        public float Feet
        {
            get
            {
                if (!Falling) return Ground.Height(P.x, P.y, GroundY) + Air;
                float u = Mathf.Clamp01(FallT / FallTime) * 2f;
                return u < 1f ? Mathf.Lerp(Ground.Height(FallFrom.x, FallFrom.y, GroundY), Yard.PoolY - 1.9f, u * u) : Ground.Height(SafeSpot.x, SafeSpot.y, GroundY);
            }
        }

        public void Toggle() { Slot ^= 1; }

        public void Calm()
        {
            Stun = 0f;
            Downed = false;
            Plunging = false;
            HideLeft = 0f;
            CounterLeft = 0f;
            SkidLeft = 0f;
            LinkLeft = 0f;
            BlinkDry = 0f;
            BlinkLeft = 0f;
            RunFor = 0f;
            DodgeAge = 9f;
            HurtWho = -1;
            HurtSwing = -1;
            Air = 0f;
            _airV = 0f;
            ToBlast = false;
            _runT = 0f;
            _runAt = false;
            FinishLeft = 0f;
            FinishWho = -1;
            Act = HeroAct.Idle;
            ActT = 0f;
        }

        public void Cycle(int dir)
        {
            int n = (int)Hand;
            WeaponKind other = Slot == 0 ? B : A;
            for (int k = 0; k < 3; k++)
            {
                n = (n + (dir < 0 ? 2 : 1)) % 3;
                if ((WeaponKind)n != other) break;
            }
            if (Slot == 0) A = (WeaponKind)n;
            else B = (WeaponKind)n;
        }

        public void Tick(Ring ring, DungeonWant w, float dt, float clock = -1f)
        {
            if (clock < 0f) clock = dt;
            if (Dead)
            {
                Down += clock;
                if (Down >= DeathTime) ring.Revive();
                Pose(dt);
                return;
            }

            if (Phase == HeroPhase.Idle && !Open) IdleFor += dt;
            if (BufLeft > 0f) BufLeft -= dt;
            else Buf = Btn.None;
            Hurt = Mathf.Max(0f, Hurt - dt);
            NoFall = Mathf.Max(0f, NoFall - dt);
            if (SafeLeft > 0f) SafeLeft -= dt;
            if (FinishLeft > 0f)
            {
                FinishLeft -= dt;
                SafeLeft = Mathf.Max(SafeLeft, Mathf.Max(0f, FinishLeft));
                int who = FinishWho;
                if (who >= 0 && who < ring.FoeN && ring.Foes[who].Live)
                {
                    Foe held = ring.Foes[who];
                    Vector2 to = P - held.P;
                    float m = to.magnitude;
                    if (m > 0.05f) held.P += to / m * Mathf.Min(m, 8f * dt);
                    held.Pinned = true;
                    held.Gulped = true;
                    held.Pulled = true;
                    held.Attacking = false;
                    held.Mode = FoeMode.Stagger;
                    ring.Foes[who] = held;
                }
                if (FinishLeft <= 0f) ring.CompleteFinish();
                Pose(dt);
                return;
            }
            if (WhiffLeft > 0f) WhiffLeft -= dt;
            if (HideLeft > 0f) HideLeft -= dt;
            if (LinkLeft > 0f) LinkLeft -= dt;
            if (BlinkDry > 0f) BlinkDry -= dt;
            if (CounterLeft > 0f) CounterLeft -= dt;
            DodgeAge += dt;

            bool lightEdge = w.Light && !ring.WasLight;
            bool rollEdge = w.Roll && !ring.WasRoll;
            bool secondEdge = w.Second && !ring.WasSecond;
            bool swapEdge = w.Swap && !ring.WasSwap;
            bool swallowEdge = w.Swallow && !ring.WasSwallow;
            HeroPhase began = Phase;
            bool ready = Ready(began, Fired);
            if (Buf == Btn.Light && w.Light) { HoldT += dt; if (HoldT >= WeaponBook.Hold(Hand)) Buf = Btn.Heavy; }

            if (Falling) { Fall(ring, clock); Pose(dt); return; }

            if (w.Aim.sqrMagnitude > 0.0004f) Aim = w.Aim.normalized;
            Vector2 wish = Yard.FromScreen(Vector2.ClampMagnitude(w.Move, 1f));
            bool aimFace = Phase == HeroPhase.Charge || Phase == HeroPhase.Windup || Open || swallowEdge || lightEdge || secondEdge;
            if (aimFace) SkidLeft = 0f;
            if (!aimFace && Stun <= 0f && !Downed && Phase == HeroPhase.Idle && !Open && !Plunging && SkidLeft <= 0f
                && wish.sqrMagnitude > Feel.SkidMinMove && V.sqrMagnitude > Top * Top * Feel.SkidMinSpeed * Feel.SkidMinSpeed && Vector2.Dot(V.normalized, wish.normalized) < Feel.SkidDot)
            {
                SkidLeft = SkidTime;
                _skidDir = V.normalized;
                _turnTo = wish.normalized;
                RunFor = 0f;
            }
            // He looks where he runs. He looks where you aim only when he attacks or swallows.
            if (SkidLeft > 0f && !aimFace && _turnTo.sqrMagnitude > 1e-4f)
                Face = Vector2.Lerp(Face, _turnTo, 1f - Mathf.Exp(-Feel.TurnSnap * dt)).normalized;
            else if (aimFace && Phase != HeroPhase.Roll && Phase != HeroPhase.Active) Face = Aim;
            else if ((Phase == HeroPhase.Idle || Phase == HeroPhase.Recover) && wish.sqrMagnitude > Feel.FaceMinMove && SkidLeft <= 0f)
                Face = wish.normalized;

            if (SkidLeft > 0f || Phase != HeroPhase.Idle || Open || Plunging) RunFor = 0f;
            else if (wish.sqrMagnitude > Feel.SkidMinMove) RunFor += dt;
            else RunFor = 0f;

            bool rolled = false;
            if ((Stun > 0f || Downed) && (Downed && (rollEdge || Buf == Btn.Roll)))
            {
                Downed = false;
                Stun = 0f;
                rolled = true;
                StartRoll(ring, wish);
            }
            else if (Stun > 0f || Downed)
            {
                if (Stun > 0f) Stun -= clock;
                if (Stun <= 0f) Downed = false;
                if (Stun > 0f)
                {
                    if (rollEdge) Remember(Btn.Roll);
                    if (lightEdge) { Remember(Btn.Light); HoldT = 0f; _runAt = RunningNow(); }
                    if (secondEdge) Remember(Btn.Second);
                    if (swallowEdge) Remember(Gullet != Gullet.Empty ? Btn.Spit : Btn.Swallow);
                    if (swapEdge) Remember(Btn.Swap);
                    if (w.Wheel != 0) Remember(Btn.Cycle);
                    Drop(dt);
                    if (Plunging && Air <= 0f) LandPlunge(ring);
                    bool coast = SkidLeft > 0f;
                    if (coast) Coast(dt);
                    MoveBody(ring, Vector2.zero, dt, coast);
                    Pose(dt);
                    return;
                }
            }

            bool spat = false;
            bool blast = Gullet != Gullet.Empty && (ToBlast || (rollEdge && (w.Swallow || swallowEdge)) || (swallowEdge && w.Roll));
            if (Gullet != Gullet.Empty && (swallowEdge || Buf == Btn.Spit))
            {
                if (ready)
                {
                    if (blast) ring.Blast();
                    else ring.Spit();
                    ToBlast = false;
                    spat = true;
                }
                else
                {
                    Remember(Btn.Spit);
                    ToBlast = blast;
                }
            }
            else if (swallowEdge && Gullet == Gullet.Empty && !ready)
                Remember(Btn.Swallow);

            bool whiff = Open && WhiffLeft > 0f;
            bool canRoll = began == HeroPhase.Idle || began == HeroPhase.Charge || began == HeroPhase.Recover || (began == HeroPhase.Active && Fired);
            // Swallow beats dodge, except a bite, and except the blast when something is already inside.
            bool swallowWins = !spat && Gullet == Gullet.Empty && (swallowEdge || Buf == Btn.Swallow) && (ready || Open);
            if (!spat && !whiff && !rolled && !swallowWins && rollEdge && canRoll) StartRoll(ring, wish);
            else if (!rolled && rollEdge && !spat) Remember(Btn.Roll);
            if (!spat && !whiff && !rolled && Buf == Btn.Roll && (began == HeroPhase.Active && Fired || began == HeroPhase.Recover))
                StartRoll(ring, wish);

            bool started = spat;
            if (!spat && Phase == HeroPhase.Idle && !Open) started = IdleAct(ring, w, lightEdge, secondEdge, swapEdge);
            else if (!spat && Phase != HeroPhase.Charge)
            {
                if (secondEdge) Remember(Btn.Second);
                if (lightEdge) { Remember(Btn.Light); HoldT = 0f; _runAt = RunningNow(); }
                if (swapEdge) Remember(Btn.Swap);
                if (w.Wheel != 0) Remember(Btn.Cycle);
            }

            if (!spat && Phase == HeroPhase.Charge)
            {
                ChargeT += dt;
                if (!whiff && !swallowWins && rollEdge) StartRoll(ring, wish);
                else if (!(swallowEdge && Gullet == Gullet.Empty) && !Open && !w.Light) { Begin(ring, _runAt ? WeaponBook.Run : PickLight(), ChargeT); started = true; }
                else if (!(swallowEdge && Gullet == Gullet.Empty) && !Open && ChargeT >= WeaponBook.Hold(Hand)) { Begin(ring, WeaponBook.Heavy, 0f); started = true; }
            }

            if (Plunging) started = true;
            if (!started && (Phase == HeroPhase.Windup || Phase == HeroPhase.Active || Phase == HeroPhase.Recover))
            {
                At += dt;
                if (SwingKind == WeaponKind.Bell && Move == WeaponBook.Heavy && w.Light && Phase != HeroPhase.Recover)
                {
                    float gate = Wind + Live * 0.55f;
                    if (At > gate) At = gate;
                }
                Promote(ring);
            }
            else if (Phase == HeroPhase.Roll)
            {
                RollLeft -= dt;
                if (BlinkLeft > 0f) BlinkLeft = Mathf.Max(0f, BlinkLeft - dt);
                if (RollLeft <= 0f)
                {
                    Phase = HeroPhase.Idle;
                    IdleFor = 0f;
                    BlinkLeft = 0f;
                    Release(ring, wish);
                }
            }

            Hole(ring, w, swallowEdge, spat, began, dt);
            Drop(dt);
            if (Plunging && Air <= 0f) LandPlunge(ring);
            bool slide = SkidLeft > 0f;
            if (slide) Coast(dt);
            MoveBody(ring, slide ? Vector2.zero : wish, dt, slide);
            Pose(dt);
        }

        /// <summary>Idle, a charge, the recovery, or an active swing whose hit frame already landed.</summary>
        public static bool Ready(HeroPhase began, bool fired) =>
            began == HeroPhase.Idle || began == HeroPhase.Charge || began == HeroPhase.Recover || (began == HeroPhase.Active && fired);

        public void Suffer(Vector2 away, float push, bool heavy)
        {
            if (away.sqrMagnitude < 1e-4f) away = Vector2.right;
            else away.Normalize();
            Petals--;
            Open = false;
            WhiffLeft = 0f;
            OpenFor = 0f;
            Plunging = false;
            SkidLeft = 0f;
            Falling = false;
            Phase = HeroPhase.Idle;
            Buf = Btn.None;
            BufLeft = 0f;
            ToBlast = false;
            Fired = false;
            float dist = heavy ? Feel.HitKnockHeavy : Feel.HitKnockLight;
            P = Land(P, away, dist);
            V = away * (heavy ? push * Feel.HitPushHeavy : push * Feel.HitPushLight);
            Hurt = heavy ? DownTime : FlinchTime;
            SafeLeft = HitSafe;
            if (Petals <= 0)
            {
                Dead = true;
                Down = 0f;
                Stun = 0f;
                Downed = false;
                Open = false;
                Act = HeroAct.Death;
                ActT = 0f;
                return;
            }
            if (heavy) { Downed = true; Stun = DownTime; Act = HeroAct.Down; }
            else { Downed = false; Stun = FlinchTime; Act = HeroAct.Flinch; }
            ActT = 0f;
        }

        public Vector2 Land(Vector2 from, Vector2 dir, float dist)
        {
            if (dist <= 0f || dir.sqrMagnitude < 1e-6f) return from;
            dir.Normalize();
            Vector2 best = from;
            const int n = Feel.LandSteps;
            float step = dist / n;
            float near = Ground.Height(from.x, from.y, GroundY);
            for (int i = 1; i <= n; i++)
            {
                Vector2 raw = from + dir * (step * i);
                Vector2 p = Ground.Push(raw, Radius, near, out _, out _);
                if ((p - raw).sqrMagnitude > 0.0004f)
                {
                    if (!Ground.Voids(p.x, p.y)) best = p;
                    break;
                }
                if (Ground.Voids(p.x, p.y) || !Ground.Inside(p.x, p.y)) break;
                best = p;
            }
            return best;
        }

        public Vector2 March(Vector2 from, Vector2 dir, float dist)
        {
            if (dist <= 0f || dir.sqrMagnitude < 1e-6f) return from;
            dir.Normalize();
            Vector2 best = from;
            float near = Ground.Height(from.x, from.y, GroundY);
            int n = Feel.LandSteps;
            float step = dist / n;
            for (int i = 1; i <= n; i++)
            {
                Vector2 raw = from + dir * (step * i);
                Vector2 p = Ground.Push(raw, Radius, near, out bool hit, out _);
                if (hit || (p - raw).sqrMagnitude > 0.0004f) break;
                if (!Ground.Inside(p.x, p.y) || Ground.Voids(p.x, p.y)) break;
                if (Ground.Drops(best, p, near) || Ground.Swallows(best, p, near)) break;
                best = p;
            }
            return best;
        }

        bool RunningNow() => V.sqrMagnitude >= Top * Top * Feel.RunSpeed * Feel.RunSpeed || RunFor >= SprintTime;

        public void StartFinish(int who)
        {
            FinishWho = who;
            FinishLeft = Feel.FinishTime;
            Phase = HeroPhase.Idle;
            Move = -1;
            Fired = true;
            Open = false;
            WhiffLeft = 0f;
            Plunging = false;
            Buf = Btn.None;
            BufLeft = 0f;
            SkidLeft = 0f;
            ToBlast = false;
            V *= 0.2f;
            SafeLeft = Feel.FinishTime;
            Act = HeroAct.Finish;
            ActT = 0f;
        }

        void BendAndStep(Ring ring, Swing s)
        {
            float reach = s.Reach > 0.3f ? s.Reach : 2.4f;
            int who = -1;
            float best = reach;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                float d = (ring.Foes[i].P - P).magnitude;
                if (d < best) { best = d; who = i; }
            }
            if (who >= 0)
            {
                Vector2 to = ring.Foes[who].P - P;
                if (to.sqrMagnitude > 1e-6f)
                {
                    float ang = Mathf.Clamp(Vector2.SignedAngle(Face, to), -Feel.AimBend, Feel.AimBend);
                    float rad = ang * Mathf.Deg2Rad;
                    float c = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                    Face = new Vector2(Face.x * c - Face.y * sn, Face.x * sn + Face.y * c);
                    if (Face.sqrMagnitude > 1e-6f) Face.Normalize();
                    Aim = Face;
                }
            }
            P = March(P, Face, Mathf.Clamp(s.Step, Feel.StepMin, Feel.StepMax));
        }

        void Hole(Ring ring, DungeonWant w, bool swallowEdge, bool spat, HeroPhase began, float dt)
        {
            if (spat || Falling || Dead || Gullet != Gullet.Empty || Phase == HeroPhase.Roll)
            {
                Open = false;
                if (spat || Phase == HeroPhase.Roll || Gullet != Gullet.Empty) WhiffLeft = 0f;
                return;
            }
            bool ready = Ready(began, Fired);
            if (!Open)
            {
                bool ask = ready && (swallowEdge || Buf == Btn.Swallow);
                if (!ask) return;
                Open = true;
                OpenFor = 0f;
                WhiffLeft = 0f;
                Perfect = false;
                Buf = Btn.None;
                Phase = HeroPhase.Idle;
                ring.Say(Note.Swallow, -1, P, Face, 0f, 0f);
            }
            else if (Phase != HeroPhase.Idle) Phase = HeroPhase.Idle;

            OpenFor += dt;
            if (OpenFor >= OpenMax) { Open = false; WhiffLeft = 0f; return; }
            if (w.Swallow || WhiffLeft > 0f) return;
            if (OpenFor < WhiffTime) { WhiffLeft = WhiffTime - OpenFor; return; }
            Open = false;
        }

        bool Release(Ring ring, Vector2 wish)
        {
            if (BufLeft <= 0f || Buf == Btn.None || Buf == Btn.Swallow || Buf == Btn.Spit) return false;
            if (Buf == Btn.Roll) { StartRoll(ring, wish); return false; }
            if (Buf == Btn.Second) { if (ring.TryFinish()) return true; Begin(ring, WeaponBook.Second, 0f); return true; }
            if (Buf == Btn.Heavy) { Begin(ring, WeaponBook.Heavy, 0f); return true; }
            if (Buf == Btn.Light) { Begin(ring, _runAt ? WeaponBook.Run : PickLight(), 0f); return true; }
            if (Buf == Btn.Swap) { Toggle(); Buf = Btn.None; return false; }
            Cycle(1);
            Buf = Btn.None;
            return false;
        }

        bool IdleAct(Ring ring, DungeonWant w, bool lightEdge, bool secondEdge, bool swapEdge)
        {
            Vector2 wish = Yard.FromScreen(Vector2.ClampMagnitude(w.Move, 1f));
            if (Buf == Btn.Swallow || Buf == Btn.Spit) return false;
            if (Buf != Btn.None && BufLeft > 0f) return Release(ring, wish);
            if (secondEdge) { if (ring.TryFinish()) return true; Begin(ring, WeaponBook.Second, 0f); return true; }
            if (swapEdge) { Toggle(); return false; }
            if (w.Wheel != 0) { Cycle(w.Wheel); return false; }
            if (lightEdge)
            {
                if (Air > 0.001f) { StartPlunge(ring); return true; }
                _runAt = RunningNow();
                Phase = HeroPhase.Charge;
                ChargeT = 0f;
                HoldT = 0f;
            }
            return false;
        }

        void Remember(Btn b)
        {
            Buf = b;
            BufLeft = BufferTime;
            if (b == Btn.Light) HoldT = 0f;
        }

        int PickLight()
        {
            if (IdleFor <= ChainWindow && LastKind == Hand && LastMove >= 0 && LastMove < 2) return LastMove + 1;
            return 0;
        }

        public void Begin(Ring ring, int move, float head)
        {
            if (move == WeaponBook.Heavy && Gullet != Gullet.Empty)
            {
                ring.Spit();
                return;
            }
            if (Air > 0.001f) { StartPlunge(ring); return; }
            Face = Aim;
            _runAt = false;
            Swing s = WeaponBook.Get(Hand, move);
            BendAndStep(ring, s);
            SwingKind = Hand;
            Move = move;
            if (move <= 2) { LastMove = move; LastKind = Hand; Chain = move; }
            else { LastMove = -1; Chain = 0; }
            Phase = HeroPhase.Windup;
            Wind = s.Wind; Live = s.Live; Back = s.Back;
            At = head;
            Fired = false;
            SwingId++;
            Swings++;
            IdleFor = 0f;
            Buf = Btn.None;
            SkidLeft = 0f;
            Promote(ring);
        }

        void StartPlunge(Ring ring)
        {
            if (Plunging) return;
            Plunging = true;
            PlungeFrom = Mathf.Max(Air, 0.05f);
            SwingKind = Hand;
            Move = 0;
            Phase = HeroPhase.Windup;
            Wind = Feel.PlungeWind;
            Live = Feel.PlungeLive;
            Back = Feel.PlungeBack;
            At = 0f;
            Fired = false;
            SwingId++;
            Swings++;
            IdleFor = 0f;
            Buf = Btn.None;
            Open = false;
            WhiffLeft = 0f;
            SkidLeft = 0f;
            RunFor = 0f;
            if (Aim.sqrMagnitude > 1e-4f) Face = Aim.normalized;
        }

        void LandPlunge(Ring ring)
        {
            if (!Plunging) return;
            Plunging = false;
            Phase = HeroPhase.Idle;
            Fired = false;
            At = 0f;
            int hurt = WeaponBook.Get(SwingKind, 0).Hurt * 2;
            if (hurt < Feel.PlungeMinHurt) hurt = Feel.PlungeMinHurt;
            ring.Pound(hurt);
        }

        void Promote(Ring ring)
        {
            HeroPhase was = Phase;
            if (Phase == HeroPhase.Windup && At >= Wind) Phase = HeroPhase.Active;
            if (Phase == HeroPhase.Active && At >= Wind + Live) Phase = HeroPhase.Recover;
            if (Phase == HeroPhase.Recover && At >= Wind + Live + Back) { Phase = HeroPhase.Idle; IdleFor = 0f; At = 0f; }
            if (!Fired && was != HeroPhase.Active && At >= Wind && Move >= 0)
            {
                Fired = true;
                ring.OnActive();
            }
        }

        void StartRoll(Ring ring, Vector2 wish)
        {
            Vector2 d = wish.sqrMagnitude > 0.04f ? wish.normalized : Face;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
            if (LinkLeft > 0f && BlinkDry <= 0f)
            {
                StartBlink(ring, d);
                return;
            }
            StartStep(ring, d);
        }

        void StartStep(Ring ring, Vector2 d)
        {
            Face = d;
            V = d * Feel.RollSpeed;
            Phase = HeroPhase.Roll;
            RollLeft = RollTime;
            SafeLeft = SafeTime;
            DodgeAge = 0f;
            LinkLeft = BlinkChain;
            BlinkLeft = 0f;
            Buf = Btn.None;
            Open = false;
            WhiffLeft = 0f;
            Falling = false;
            Downed = false;
            Stun = 0f;
            Plunging = false;
            SkidLeft = 0f;
            ring.Rolls++;
            ring.Say(Note.Roll, -1, P, d, 0f, 0f);
        }

        void StartBlink(Ring ring, Vector2 d)
        {
            Vector2 land = Land(P, d, BlinkDist);
            LinkLeft = 0f;
            if ((land - P).sqrMagnitude < Feel.BlinkMin * Feel.BlinkMin)
            {
                StartStep(ring, d);
                return;
            }
            P = land;
            V = Vector2.zero;
            Face = d;
            Phase = HeroPhase.Roll;
            RollLeft = BlinkBeat;
            BlinkLeft = BlinkBeat;
            SafeLeft = PetalHide;
            HideLeft = PetalHide;
            BlinkDry = PetalHide + BlinkGap;
            DodgeAge = 0f;
            Buf = Btn.None;
            Open = false;
            WhiffLeft = 0f;
            Falling = false;
            Downed = false;
            Stun = 0f;
            Plunging = false;
            SkidLeft = 0f;
            ring.Rolls++;
            ring.Say(Note.Roll, 1, P, d, BlinkDist, 0f);
        }

        void Drop(float dt)
        {
            if (Air > 0f) { _airV += Feel.Gravity * dt; Air = Mathf.Max(0f, Air - _airV * dt); }
            else _airV = 0f;
        }

        void Coast(float dt)
        {
            SkidLeft -= dt;
            if (SkidLeft < 0f) SkidLeft = 0f;
            float spd = V.magnitude;
            V = _skidDir * Mathf.Max(0f, spd - Top / SkidTime * dt);
        }

        void MoveBody(Ring ring, Vector2 wish, float dt, bool coast)
        {
            if (Phase != HeroPhase.Roll && !coast)
            {
                float scale = Phase == HeroPhase.Windup ? Feel.MoveWindupScale : Phase == HeroPhase.Active ? Feel.MoveActiveScale : Phase == HeroPhase.Recover ? Feel.MoveRecoverScale : 1f;
                if (Open && WhiffLeft > 0f) scale *= Feel.OpenWhiffScale;
                else if (Open) scale *= MouthWalk;
                float cap = RunFor >= SprintTime ? SprintSpeed : Top;
                V = Vector2.MoveTowards(V, wish * (cap * scale), Top / Reach * dt);
            }
            if (V.sqrMagnitude > Feel.MaxSpeed * Feel.MaxSpeed) V = V.normalized * Feel.MaxSpeed;
            float near = Ground.Height(P.x, P.y, GroundY);
            GroundY = near;
            Vector2 next = Ground.Push(P + V * dt, Radius, near, out bool hit, out Vector2 n);
            if (hit)
            {
                float into = Vector2.Dot(V, n);
                if (into < 0f) V -= n * into;
            }
            next = Ground.Slide(P, next, near);
            if (Ground.Swallows(P, next, near)) { if (NoFall <= 0f) StartFall(next); else V = Vector2.zero; return; }
            if (Ground.Drops(P, next, near)) Air += Ground.Height(P.x, P.y, near) - Ground.Height(next.x, next.y, near);
            P = next;
            GroundY = Ground.Height(P.x, P.y, near);
        }

        void StartFall(Vector2 next)
        {
            Falling = true;
            FallT = 0f;
            FallFrom = P;
            Vector2 away = P - next;
            if (away.sqrMagnitude < 1e-4f) away = -Face;
            SafeSpot = Ground.Push(P + away.normalized * Feel.FallBack, Radius, GroundY, out _, out _);
            Phase = HeroPhase.Idle;
            Open = false;
            Plunging = false;
            Stun = 0f;
            Downed = false;
            SkidLeft = 0f;
            V = Vector2.zero;
        }

        void Fall(Ring ring, float dt)
        {
            FallT += dt;
            float u = Mathf.Clamp01(FallT / FallTime);
            P = u < 0.5f ? FallFrom + (FallFrom - SafeSpot).normalized * (u * 2.2f) : SafeSpot;
            V = Vector2.zero;
            if (u < 1f) return;
            Falling = false;
            P = SafeSpot;
            GroundY = Ground.Height(SafeSpot.x, SafeSpot.y, GroundY);
            NoFall = Feel.FallSafe;
            Petals--;
            Hurt = Feel.FallHurt;
            ring.Say(Note.Fall, -1, P, Vector2.zero, 0f, 0.06f);
            if (Petals <= 0) { Dead = true; Down = FallTime; Open = false; }
        }

        void Pose(float dt)
        {
            HeroAct act;
            float t;
            if (Dead) { act = HeroAct.Death; t = Mathf.Clamp01(Down / DeathTime); }
            else if (FinishLeft > 0f) { act = HeroAct.Finish; t = Mathf.Clamp01(1f - FinishLeft / Feel.FinishTime); }
            else if (Plunging) { act = HeroAct.Plunge; t = PlungeFrom > 0.001f ? Mathf.Clamp01(1f - Air / PlungeFrom) : 1f; }
            else if (Downed && Stun > RiseBeat) { act = HeroAct.Down; t = Mathf.Clamp01(1f - Stun / DownTime); }
            else if (Downed && Stun > 0f) { act = HeroAct.Rise; t = Mathf.Clamp01(1f - Stun / RiseBeat); }
            else if (Stun > 0f) { act = HeroAct.Flinch; t = Mathf.Clamp01(1f - Stun / FlinchTime); }
            else if (Phase == HeroPhase.Roll && BlinkLeft > 0f) { act = HeroAct.Blink; t = Mathf.Clamp01(1f - RollLeft / BlinkBeat); }
            else if (Phase == HeroPhase.Roll) { act = HeroAct.Dodge; t = Mathf.Clamp01(1f - RollLeft / RollTime); }
            else if (Open) { act = HeroAct.Swallow; t = Mathf.Clamp01(OpenFor / OpenMax); }
            else if ((Phase == HeroPhase.Recover || Phase == HeroPhase.Windup) && Move < 0) { act = HeroAct.Spit; t = Back > 0.001f ? Mathf.Clamp01(At / Back) : 1f; }
            else if (Phase == HeroPhase.Windup || Phase == HeroPhase.Active || Phase == HeroPhase.Recover || Phase == HeroPhase.Charge)
            {
                act = HeroAct.Attack;
                if (Phase == HeroPhase.Charge)
                    t = Mathf.Clamp01(ChargeT / Mathf.Max(0.05f, WeaponBook.Hold(Hand)));
                else
                {
                    float span = Wind + Live + Back;
                    t = span > 0.001f ? Mathf.Clamp01(At / span) : 0f;
                }
                if (Move < 0) Move = PickLight();
            }
            else if (SkidLeft > 0f) { act = HeroAct.Skid; t = Mathf.Clamp01(1f - SkidLeft / SkidTime); }
            else if (V.sqrMagnitude > Feel.RunPoseSpeed && RunFor >= SprintTime) { act = HeroAct.Sprint; t = Stride(dt); }
            else if (V.sqrMagnitude > Feel.RunPoseSpeed) { act = HeroAct.Run; t = Stride(dt); }
            else { act = HeroAct.Idle; t = 0f; }
            Act = act;
            ActT = Mathf.Clamp01(t);
        }

        float Stride(float dt)
        {
            _runT += dt;
            return Mathf.Repeat(_runT * 60f, RunFrames) / RunFrames;
        }
    }
}
