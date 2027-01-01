using UnityEngine;

namespace Gutrot
{
    public enum HeroPhase : byte { Idle, Charge, Windup, Active, Recover, Roll }

    public enum Btn : byte { None, Light, Heavy, Second, Roll, Swap, Cycle }

    /// <summary>What a person or the bot wants this frame. Move is screen-relative. Aim is a world direction on the floor.</summary>
    public struct DungeonWant
    {
        public Vector2 Move, Aim;
        public bool Light, Second, Roll, Swap;
        public int Wheel;
    }

    /// <summary>
    /// The tiny survivor. Top speed in 0.08 s, a 0.28 s roll with 0.18 s of safety,
    /// a 0.15 s input buffer, five petals. Rules only.
    /// </summary>
    public sealed class Hero
    {
        public const float Top = 6f, Reach = 0.08f, RollTime = 0.28f, SafeTime = 0.18f, BufferTime = 0.15f;
        public const float ChainWindow = 0.36f, FallTime = 0.55f, Radius = 0.28f;
        public const int Full = 5;

        public Vector2 P = new Vector2(0f, 2.2f), V = Vector2.up, Face = Vector2.up, SafeSpot, FallFrom;
        public int Petals = Full, Slot, Swings, Chain;
        public WeaponKind A = WeaponKind.Rib, B = WeaponKind.Jaw;
        public WeaponKind Hand => Slot == 0 ? A : B;
        public WeaponKind SwingKind;
        public HeroPhase Phase;
        public int Move = -1, LastMove = -1, SwingId;
        public float At, Wind, Live, Back, ChargeT, IdleFor, RollLeft, SafeLeft, BufLeft, HoldT, Hurt, NoFall, FallT, Down;
        public Btn Buf;
        public bool Falling, Dead, Fired;
        public WeaponKind LastKind;

        public float Feet
        {
            get
            {
                float stand = Yard.Height(P.x, P.y);
                if (!Falling) return stand;
                float u = Mathf.Clamp01(FallT / FallTime);
                float low = stand - 1.5f;
                return u < 0.5f ? Mathf.Lerp(stand, low, u * 2f) : Mathf.Lerp(low, Yard.Height(SafeSpot.x, SafeSpot.y), (u - 0.5f) * 2f);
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
                if (Down >= 0.85f) ring.Revive();
                return;
            }

            if (Phase == HeroPhase.Idle) IdleFor += dt;
            if (BufLeft > 0f) BufLeft -= dt;
            else Buf = Btn.None;
            Hurt = Mathf.Max(0f, Hurt - dt);
            NoFall = Mathf.Max(0f, NoFall - dt);
            if (SafeLeft > 0f) SafeLeft -= dt;

            bool lightEdge = w.Light && !ring.WasLight;
            bool rollEdge = w.Roll && !ring.WasRoll;
            bool secondEdge = w.Second && !ring.WasSecond;
            bool swapEdge = w.Swap && !ring.WasSwap;
            if (Buf == Btn.Light && w.Light) { HoldT += dt; if (HoldT >= WeaponBook.Hold(Hand)) Buf = Btn.Heavy; }

            if (Falling) { Fall(ring, dt); return; }

            if (w.Aim.sqrMagnitude > 0.0004f && Phase != HeroPhase.Roll && Phase != HeroPhase.Active)
                Face = w.Aim.normalized;
            Vector2 wish = Yard.FromScreen(Vector2.ClampMagnitude(w.Move, 1f));

            if (rollEdge && (Phase == HeroPhase.Idle || Phase == HeroPhase.Charge || Phase == HeroPhase.Recover))
                StartRoll(ring, wish);
            else if (rollEdge) Remember(Btn.Roll);

            if (Phase == HeroPhase.Recover && Buf == Btn.Roll) StartRoll(ring, wish);

            bool started = false;
            if (Phase == HeroPhase.Idle) started = IdleAct(ring, w, lightEdge, secondEdge, swapEdge);
            else if (Phase != HeroPhase.Charge)
            {
                if (secondEdge) Remember(Btn.Second);
                if (lightEdge) { Remember(Btn.Light); HoldT = 0f; }
                if (swapEdge) Remember(Btn.Swap);
                if (w.Wheel != 0) Remember(Btn.Cycle);
            }

            if (Phase == HeroPhase.Charge)
            {
                ChargeT += dt;
                if (rollEdge) StartRoll(ring, wish);
                else if (!w.Light) { Begin(ring, PickLight(), ChargeT); started = true; }
                else if (ChargeT >= WeaponBook.Hold(Hand)) { Begin(ring, WeaponBook.Heavy, 0f); started = true; }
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

            MoveBody(ring, wish, dt);
        }

        bool Release(Ring ring, Vector2 wish)
        {
            if (BufLeft <= 0f || Buf == Btn.None) return false;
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
            Falling = false;
            ring.Rolls++;
            ring.Say(Note.Roll, -1, P, d, 0f, 0f);
        }

        void MoveBody(Ring ring, Vector2 wish, float dt)
        {
            if (Phase != HeroPhase.Roll)
            {
                float scale = Phase == HeroPhase.Windup ? 0.45f : Phase == HeroPhase.Active ? 0.12f : Phase == HeroPhase.Recover ? 0.7f : 1f;
                V = Vector2.MoveTowards(V, wish * (Top * scale), Top / Reach * dt);
            }
            if (V.sqrMagnitude > 196f) V = V.normalized * 14f;
            Vector2 next = Yard.Push(P + V * dt, Radius, out bool hit, out Vector2 n);
            if (hit)
            {
                float into = Vector2.Dot(V, n);
                if (into < 0f) V -= n * into;
            }
            if (NoFall <= 0f && Yard.Drops(P, next)) StartFall(next);
            else P = next;
            if (Yard.InPool(P.x, P.y) && V.sqrMagnitude > 4.84f) V = V.normalized * 2.2f;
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
            V = Vector2.zero;
        }

        void Fall(Ring ring, float dt)
        {
            FallT += dt;
            float u = Mathf.Clamp01(FallT / FallTime);
            P = Vector2.Lerp(FallFrom, SafeSpot, u);
            V = Vector2.zero;
            if (u < 1f) return;
            Falling = false;
            P = SafeSpot;
            NoFall = 0.22f;
            Petals--;
            Hurt = 0.35f;
            ring.Say(Note.Fall, -1, P, Vector2.zero, 0f, 0.06f);
            if (Petals <= 0) { Dead = true; Down = 0f; }
        }
    }
}
