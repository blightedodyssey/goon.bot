using UnityEngine;

namespace Gutrot
{
    public enum HeroPhase : byte { Idle, Charge, Windup, Active, Recover, Roll }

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
    /// The man the orb became. Top speed in 0.08 s, a 0.28 s roll with 0.18 s of safety,
    /// a 0.15 s buffer, and a hole through his middle that swallows what is coming.
    /// </summary>
    public sealed class Hero
    {
        public const float Top = 6f, Reach = 0.08f, RollTime = 0.28f, SafeTime = 0.18f, BufferTime = 0.15f;
        public const float ChainWindow = 0.36f, FallTime = 0.55f, DeathTime = 0.8f, Radius = 0.28f;
        public const float OpenMax = 0.8f, WhiffTime = 0.35f, PerfectWindow = 0.15f, Mouth = 60f;
        public const int Full = 5;

        public Vector2 P = new Vector2(0f, 2.2f), V = Vector2.up, Face = Vector2.up, SafeSpot, FallFrom, Aim = Vector2.up;
        public int Petals = Full, Slot, Swings, Chain;
        public WeaponKind A = WeaponKind.Rib, B = WeaponKind.Jaw;
        public WeaponKind Hand => Slot == 0 ? A : B;
        public WeaponKind SwingKind;
        public HeroPhase Phase;
        public int Move = -1, LastMove = -1, SwingId;
        public float At, Wind, Live, Back, ChargeT, IdleFor, RollLeft, SafeLeft, BufLeft, HoldT, Hurt, NoFall, FallT, Down;
        public float OpenFor, WhiffLeft, HeldPower, Air;
        float _airV;
        public Btn Buf;
        public Gullet Gullet;
        public bool Falling, Dead, Fired, Open, Perfect;
        public WeaponKind LastKind;

        public float Feet
        {
            get
            {
                if (!Falling) return Yard.Height(P.x, P.y) + Air;
                float u = Mathf.Clamp01(FallT / FallTime) * 2f;
                return u < 1f ? Mathf.Lerp(Yard.Height(FallFrom.x, FallFrom.y), Yard.PoolY - 1.9f, u * u) : Yard.Height(SafeSpot.x, SafeSpot.y);
            }
        }

        public void Toggle() { Slot ^= 1; }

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

        public void Tick(Ring ring, DungeonWant w, float dt)
        {
            if (Dead)
            {
                Down += dt;
                if (Down >= DeathTime) ring.Revive();
                return;
            }

            if (Phase == HeroPhase.Idle) IdleFor += dt;
            if (BufLeft > 0f) BufLeft -= dt;
            else Buf = Btn.None;
            Hurt = Mathf.Max(0f, Hurt - dt);
            NoFall = Mathf.Max(0f, NoFall - dt);
            if (SafeLeft > 0f) SafeLeft -= dt;
            if (WhiffLeft > 0f) WhiffLeft -= dt;

            bool lightEdge = w.Light && !ring.WasLight;
            bool rollEdge = w.Roll && !ring.WasRoll;
            bool secondEdge = w.Second && !ring.WasSecond;
            bool swapEdge = w.Swap && !ring.WasSwap;
            bool swallowEdge = w.Swallow && !ring.WasSwallow;
            HeroPhase began = Phase;
            bool ready = Ready(began, Fired);
            if (Buf == Btn.Light && w.Light) { HoldT += dt; if (HoldT >= WeaponBook.Hold(Hand)) Buf = Btn.Heavy; }

            if (Falling) { Fall(ring, dt); return; }

            if (w.Aim.sqrMagnitude > 0.0004f) Aim = w.Aim.normalized;
            Vector2 wish = Yard.FromScreen(Vector2.ClampMagnitude(w.Move, 1f));
            // He looks where he runs. He looks where you aim only when he does something about it.
            if (Phase == HeroPhase.Charge || Phase == HeroPhase.Windup || Open || swallowEdge || lightEdge || secondEdge) { if (Phase != HeroPhase.Roll && Phase != HeroPhase.Active) Face = Aim; }
            else if ((Phase == HeroPhase.Idle || Phase == HeroPhase.Recover) && wish.sqrMagnitude > 0.04f) Face = wish.normalized;
            if (Air > 0f) { _airV += 30f * dt; Air = Mathf.Max(0f, Air - _airV * dt); } else _airV = 0f;

            bool spat = false;
            if (Gullet != Gullet.Empty && (swallowEdge || Buf == Btn.Spit))
            {
                if (ready) { ring.Spit(); spat = true; }
                else Remember(Btn.Spit);
            }
            else if (swallowEdge && Gullet == Gullet.Empty && !ready)
                Remember(Btn.Swallow);

            bool whiff = Open && WhiffLeft > 0f;
            bool canRoll = began == HeroPhase.Idle || began == HeroPhase.Charge || began == HeroPhase.Recover || (began == HeroPhase.Active && Fired);
            if (!spat && !whiff && rollEdge && canRoll) StartRoll(ring, wish);
            else if (rollEdge) Remember(Btn.Roll);
            if (!spat && !whiff && Buf == Btn.Roll && (began == HeroPhase.Active && Fired || began == HeroPhase.Recover))
                StartRoll(ring, wish);

            bool started = spat;
            if (!spat && Phase == HeroPhase.Idle && !Open) started = IdleAct(ring, w, lightEdge, secondEdge, swapEdge);
            else if (!spat && Phase != HeroPhase.Charge)
            {
                if (secondEdge) Remember(Btn.Second);
                if (lightEdge) { Remember(Btn.Light); HoldT = 0f; }
                if (swapEdge) Remember(Btn.Swap);
                if (w.Wheel != 0) Remember(Btn.Cycle);
            }

            if (!spat && Phase == HeroPhase.Charge)
            {
                ChargeT += dt;
                if (!whiff && rollEdge) StartRoll(ring, wish);
                else if (!(swallowEdge && Gullet == Gullet.Empty) && !Open && !w.Light) { Begin(ring, PickLight(), ChargeT); started = true; }
                else if (!(swallowEdge && Gullet == Gullet.Empty) && !Open && ChargeT >= WeaponBook.Hold(Hand)) { Begin(ring, WeaponBook.Heavy, 0f); started = true; }
            }

            if (!started && (Phase == HeroPhase.Windup || Phase == HeroPhase.Active || Phase == HeroPhase.Recover))
            {
                At += dt;
                Promote(ring);
            }
            else if (Phase == HeroPhase.Roll)
            {
                RollLeft -= dt;
                if (RollLeft <= 0f)
                {
                    Phase = HeroPhase.Idle;
                    IdleFor = 0f;
                    Release(ring, wish);
                }
            }

            Hole(ring, w, swallowEdge, spat, began, dt);
            MoveBody(ring, wish, dt);
        }

        /// <summary>Idle, a charge, the recovery, or an active swing whose hit frame already landed.</summary>
        public static bool Ready(HeroPhase began, bool fired) =>
            began == HeroPhase.Idle || began == HeroPhase.Charge || began == HeroPhase.Recover || (began == HeroPhase.Active && fired);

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
            if (Buf == Btn.Second) { Begin(ring, WeaponBook.Second, 0f); return true; }
            if (Buf == Btn.Heavy) { Begin(ring, WeaponBook.Heavy, 0f); return true; }
            if (Buf == Btn.Light) { Begin(ring, PickLight(), 0f); return true; }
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
            if (secondEdge) { Begin(ring, WeaponBook.Second, 0f); return true; }
            if (swapEdge) { Toggle(); return false; }
            if (w.Wheel != 0) { Cycle(w.Wheel); return false; }
            if (lightEdge) { Phase = HeroPhase.Charge; ChargeT = 0f; HoldT = 0f; }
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
            Face = Aim;
            Swing s = WeaponBook.Get(Hand, move);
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
            Promote(ring);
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
            Face = d;
            V = d * 9f;
            Phase = HeroPhase.Roll;
            RollLeft = RollTime;
            SafeLeft = SafeTime;
            Buf = Btn.None;
            Open = false;
            WhiffLeft = 0f;
            Falling = false;
            ring.Rolls++;
            ring.Say(Note.Roll, -1, P, d, 0f, 0f);
        }

        void MoveBody(Ring ring, Vector2 wish, float dt)
        {
            if (Phase != HeroPhase.Roll)
            {
                float scale = Phase == HeroPhase.Windup ? 0.45f : Phase == HeroPhase.Active ? 0.12f : Phase == HeroPhase.Recover ? 0.7f : 1f;
                if (Open && WhiffLeft > 0f) scale *= 0.5f;
                else if (Open) scale *= 0.92f;
                V = Vector2.MoveTowards(V, wish * (Top * scale), Top / Reach * dt);
            }
            if (V.sqrMagnitude > 196f) V = V.normalized * 14f;
            Vector2 next = Yard.Push(P + V * dt, Radius, out bool hit, out Vector2 n);
            if (hit)
            {
                float into = Vector2.Dot(V, n);
                if (into < 0f) V -= n * into;
            }
            next = Yard.Slide(P, next);
            if (Yard.Swallows(P, next)) { if (NoFall <= 0f) StartFall(next); else V = Vector2.zero; return; }
            if (Yard.Drops(P, next)) Air += Yard.Height(P.x, P.y) - Yard.Height(next.x, next.y);
            P = next;
        }

        void StartFall(Vector2 next)
        {
            Falling = true;
            FallT = 0f;
            FallFrom = P;
            Vector2 away = P - next;
            if (away.sqrMagnitude < 1e-4f) away = -Face;
            SafeSpot = Yard.Push(P + away.normalized * 0.45f, Radius, out _, out _);
            Phase = HeroPhase.Idle;
            Open = false;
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
            NoFall = 0.22f;
            Petals--;
            Hurt = 0.35f;
            ring.Say(Note.Fall, -1, P, Vector2.zero, 0f, 0.06f);
            if (Petals <= 0) { Dead = true; Down = 0f; Open = false; }
        }
    }
}
