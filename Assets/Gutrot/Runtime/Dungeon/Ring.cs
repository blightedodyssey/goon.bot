using UnityEngine;

namespace Gutrot
{
    public struct Note
    {
        public const byte Hit = 1, Hero = 2, Tell = 3, Fall = 4, Die = 5, Bounce = 6, Hook = 7, Spore = 8, Heal = 9, Roll = 10;
        public byte What;
        public int Who;
        public Vector2 At, Dir;
        public float Push, Stop;
    }

    /// <summary>One pit, the hero, the weapons and the wave. Plain data, ticked by whoever is playing.</summary>
    public sealed class Ring
    {
        public readonly Hero Hero = new Hero();
        public readonly Foe[] Foes = new Foe[8];
        public readonly Spore[] Spores = new Spore[24];
        public readonly Note[] Notes = new Note[32];
        public int FoeN, NoteN, Wave, Loop, Hits, Rolls, Deaths, SporeOrder, SporeNext = 0;
        public int JawWho = -1, HookWho = -1, ShotFrom = -1;
        public float Stop, Breath, PackIn, TradeIn = 1.2f, JawT, HookAge, ShotAge, PopIn, Scaled;
        public bool Waves = true, Between, HookOn, HookPull, HookSmall, ShotOn, Popping;
        public bool WasLight, WasRoll, WasSecond, WasSwap;
        public Vector2 HookP, HookV, ShotP, ShotV;

        static readonly FoeKind[] Script =
        {
            FoeKind.Nurse, FoeKind.Roller,
            FoeKind.Roller, FoeKind.Roller, FoeKind.Hinge,
            FoeKind.Nurse, FoeKind.Roller, FoeKind.Hinge,
            FoeKind.Nurse, FoeKind.Nurse, FoeKind.Roller, FoeKind.Roller, FoeKind.Hinge,
        };
        static readonly int[] At = { 0, 2, 5, 8 };
        static readonly int[] Len = { 2, 3, 3, 5 };
        static readonly Vector2[] Gate =
        {
            new Vector2(-8f, 8.4f), new Vector2(7.2f, 8.2f), new Vector2(-8.2f, -8.2f),
            new Vector2(8.2f, 0.2f), new Vector2(0.2f, 8.6f), new Vector2(-8.4f, 0.6f),
        };
        static readonly Vector2[] Plate =
        {
            new Vector2(6.4f, 1.4f), new Vector2(-6.2f, 1.6f), new Vector2(5.6f, -8.6f), new Vector2(-2.2f, 2.5f),
        };

        public Ring(int seed) : this(seed, true) { }

        public Ring(int seed, bool waves)
        {
            Waves = waves;
            if (seed == 0) seed = 1;
            if (waves) BeginWave();
        }

        public void Tick(DungeonWant w, float real)
        {
            float dt = real;
            if (Stop > 0f)
            {
                float held = Mathf.Min(Stop, real);
                Stop -= held;
                dt = real - held + held * 0.04f;
            }
            if (dt > 0.05f) dt = 0.05f;
            Scaled = dt;
            NoteN = 0;
            Hero.Tick(this, w, dt);
            if (Hero.Phase == HeroPhase.Active) Melee();
            RibHook.Tick(this, dt);
            Jawbone.Tick(this, dt);
            SporeBell.Tick(this, dt);
            PackIn -= dt;
            if (PackIn <= 0f) { PackIn = 0.45f; FoeBrain.Assign(this); }
            TradeIn -= dt;
            if (TradeIn <= 0f) { TradeIn = 3.1f; FoeBrain.Trade(this); }
            int n = FoeN;
            for (int i = 0; i < n; i++) FoeBrain.Tick(this, i, dt);
            if (Waves && !Hero.Dead) WaveClock(dt);
            WasLight = w.Light;
            WasRoll = w.Roll;
            WasSecond = w.Second;
            WasSwap = w.Swap;
        }

        public int Hot()
        {
            int n = 0;
            for (int i = 0; i < FoeN; i++) if (Foes[i].Live && FoeBrain.Busy(Foes[i].Mode)) n++;
            return n;
        }

        public void Wipe()
        {
            for (int i = 0; i < Foes.Length; i++) Foes[i].Live = false;
            FoeN = 0;
            Between = false;
        }

        public int Add(FoeKind kind, Vector2 p)
        {
            if (FoeN >= Foes.Length) return -1;
            int i = FoeN++;
            Foes[i] = Foe.Spawn(kind, p, Loop);
            return i;
        }

        public void Say(byte what, int who, Vector2 at, Vector2 dir, float push, float stop)
        {
            if (NoteN >= Notes.Length) return;
            Notes[NoteN++] = new Note { What = what, Who = who, At = at, Dir = dir, Push = push, Stop = stop };
        }

        public void OnActive()
        {
            if (Hero.SwingKind == WeaponKind.Rib && Hero.Move == WeaponBook.Second) RibHook.Throw(this);
            else if (Hero.SwingKind == WeaponKind.Bell && Hero.Move == WeaponBook.Second) SporeBell.Detonate(this);
            else if (Hero.SwingKind == WeaponKind.Bell) SporeBell.Drop(this, Hero.Move == WeaponBook.Heavy);
        }

        public void TryHitHero(Vector2 from, float push)
        {
            if (Hero.SafeLeft > 0f || Hero.Dead || Hero.Falling) return;
            Hero.Petals--;
            Vector2 dir = Hero.P - from;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.right;
            else dir.Normalize();
            Hero.V += dir * push * 0.45f;
            Hero.Hurt = 0.32f;
            if (Hero.Phase == HeroPhase.Windup || Hero.Phase == HeroPhase.Active || Hero.Phase == HeroPhase.Charge)
                Hero.Phase = HeroPhase.Idle;
            Say(Note.Hero, -1, Hero.P, dir, push, 0.07f);
            Stop = Mathf.Max(Stop, 0.07f);
            if (Hero.Petals <= 0) { Hero.Dead = true; Hero.Down = 0f; }
        }

        public void Strike(int i, Vector2 dir, float push, int hurt) => HurtFoe(i, dir, push, hurt, 0.08f, true);

        public void HurtFoe(int i, Vector2 dir, float push, int hurt, float freeze, bool fromHero)
        {
            if (i < 0 || i >= FoeN || !Foes[i].Live) return;
            Foe f = Foes[i];
            if (dir.sqrMagnitude > 1e-4f) dir.Normalize();
            else dir = Vector2.right;
            bool rolling = f.Kind == FoeKind.Roller && f.Mode == FoeMode.Roll;
            if (rolling && f.V.sqrMagnitude > 0.5f)
            {
                float speed = f.V.magnitude;
                f.V = (f.V.normalized + dir * 0.9f).normalized * speed;
                f.Face = f.V.normalized;
            }
            bool crack = fromHero && (Hero.SwingKind == WeaponKind.Jaw || Hero.Move == WeaponBook.Heavy);
            if (f.Kind == FoeKind.Roller && !f.Open && !crack) hurt = 0;
            f.HitId = Hero.SwingId;
            if (hurt > 0)
            {
                f.Parts -= hurt;
                if (fromHero) Hits++;
                Say(Note.Hit, i, f.P, dir, push, freeze);
                Stop = Mathf.Max(Stop, freeze);
            }
            if (!rolling)
            {
                float mass = f.Kind == FoeKind.Roller ? 2.6f : f.Kind == FoeKind.Hinge ? 1.5f : 1f;
                f.V += dir * (push / mass);
                f.Stun = Mathf.Max(f.Stun, 0.16f + push * 0.03f);
                f.Mode = FoeMode.Stagger;
                f.Attacking = false;
            }
            if (f.Kind == FoeKind.Nurse) f.Turned = 2f;
            if (f.Parts <= 0)
            {
                f.Live = false;
                f.Attacking = false;
                Say(Note.Die, i, f.P, dir, 0f, 0.08f);
            }
            Foes[i] = f;
        }

        void Melee()
        {
            Swing s = WeaponBook.Get(Hero.SwingKind, Hero.Move);
            if (Hero.SwingKind == WeaponKind.Jaw && Hero.Move == WeaponBook.Second)
            {
                int who = Closest(s.Reach + 0.3f, s.Arc);
                if (who >= 0 && Foes[who].HitId != Hero.SwingId)
                {
                    Foe f = Foes[who];
                    f.HitId = Hero.SwingId;
                    Foes[who] = f;
                    Jawbone.Grab(this, who);
                }
                return;
            }
            if (s.Reach <= 0f) return;
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foes[i].Live || Foes[i].HitId == Hero.SwingId) continue;
                if (!WeaponBook.Arc(Hero.P, Hero.Face, Foes[i].P, s.Reach + Foes[i].Radius * 0.6f, s.Arc)) continue;
                HurtFoe(i, Hero.Face, s.Push, s.Hurt, s.Freeze, true);
            }
        }

        int Closest(float reach, float arc)
        {
            int who = -1;
            float best = reach;
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foes[i].Live || Foes[i].HitId == Hero.SwingId) continue;
                float d = (Foes[i].P - Hero.P).magnitude;
                if (d < best && WeaponBook.Arc(Hero.P, Hero.Face, Foes[i].P, reach + Foes[i].Radius, arc)) { best = d; who = i; }
            }
            return who;
        }

        void WaveClock(float dt)
        {
            bool any = false;
            for (int i = 0; i < FoeN; i++) if (Foes[i].Live) any = true;
            if (!any && !Between) { Between = true; Breath = 2.4f; }
            if (!Between) return;
            Breath -= dt;
            if (Breath > 0f) return;
            Between = false;
            Wave++;
            if (Wave >= 4) { Wave = 0; Loop++; }
            BeginWave();
        }

        public void BeginWave()
        {
            int w = Wave % 4;
            FoeN = 0;
            int hinge = 0;
            for (int i = 0; i < Len[w]; i++)
            {
                FoeKind kind = Script[At[w] + i];
                Vector2 p = kind == FoeKind.Hinge ? Plate[hinge++ % Plate.Length] : Gate[i % Gate.Length];
                Add(kind, p);
            }
            for (int i = 0; i < Spores.Length; i++) Spores[i].On = false;
            HookOn = false;
            ShotOn = false;
            JawWho = -1;
            Popping = false;
            PackIn = 0f;
            FoeBrain.Assign(this);
        }

        public void Revive()
        {
            Deaths++;
            Hero.Dead = false;
            Hero.Petals = Hero.Full;
            Hero.P = new Vector2(0f, 2.2f);
            Hero.V = Vector2.zero;
            Hero.Phase = HeroPhase.Idle;
            Hero.Falling = false;
            Hero.SafeLeft = 0.55f;
            Hero.Down = 0f;
            Hero.Hurt = 0f;
            if (Waves) BeginWave();
        }
    }
}
