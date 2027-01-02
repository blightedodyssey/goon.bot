using UnityEngine;

namespace Gutrot
{
    public struct Note
    {
        public const byte Hit = 1, Hero = 2, Tell = 3, Fall = 4, Die = 5, Bounce = 6, Hook = 7, Spore = 8, Heal = 9, Roll = 10, Win = 11, Swallow = 12, Spit = 13;
        public byte What;
        public int Who;
        public Vector2 At, Dir;
        public float Push, Stop;
    }

    /// <summary>One pit, the hero, the weapons and the wave. Plain data, ticked by whoever is playing.</summary>
    public sealed class Ring
    {
        public readonly Hero Hero = new Hero();
        IGround _ground = Yard.Floor;
        public IGround Ground { get => _ground; set { _ground = value ?? Yard.Floor; Hero.Ground = _ground; } }
        public readonly Foe[] Foes = new Foe[8];
        public readonly Spore[] Spores = new Spore[24];
        public readonly Note[] Notes = new Note[32];
        public int FoeN, NoteN, Wave, Loop, Hits, Rolls, Deaths, Swallows, Spits, SporeOrder, SporeNext;
        public int JawWho = -1, HookWho = -1, ShotFrom = -1, TossWho = -1, TossMask, BellMask;
        public float Stop, Breath, PackIn, TradeIn = 1.2f, JawT, HookAge, ShotAge, PopIn, Scaled;
        public float MoodLeft, MoodScale = 1f, TossAge, TossPower, TossHold;
        public float Beat, ShockAge, BellAge, RingPulse;
        public int LastHitWho = -1, LastHitDamage, BeatHits, GoldSwing = -1;
        public float LastHitDist;
        public bool LastHitFromHero;
        public bool Waves = true, Between, Won, HookOn, HookPull, HookSmall, HookYank, ShotOn, Popping, TossOn, TossLatched;
        public bool ClampOn, BellOn, ShockOn;
        public Vector2 ClampP, BellP, BellV, ShockP;
        public bool WasLight, WasRoll, WasSecond, WasSwap, WasSwallow;
        public Gullet TossKind;
        public Vector2 HookP, HookV, ShotP, ShotV, TossP, TossV;

        struct Spawn
        {
            public FoeKind Kind;
            public int Gate;
            public float Wait;
        }
        static readonly Spawn[] First =
        {
            new Spawn { Kind = FoeKind.Nurse, Gate = 1, Wait = 0.8f },
            new Spawn { Kind = FoeKind.Nurse, Gate = 2, Wait = 1.3f },
        };
        static readonly Spawn[] Mix =
        {
            new Spawn { Kind = FoeKind.Nurse, Gate = 2, Wait = 0.4f },
            new Spawn { Kind = FoeKind.Roller, Gate = 4 },
            new Spawn { Kind = FoeKind.Hinge, Gate = 1 },
        };
        static readonly Spawn[] Low =
        {
            new Spawn { Kind = FoeKind.Roller, Gate = 0 },
            new Spawn { Kind = FoeKind.Hinge, Gate = 3 },
            new Spawn { Kind = FoeKind.Nurse, Gate = 4, Wait = 0.3f },
        };
        static readonly Spawn[] Hard =
        {
            new Spawn { Kind = FoeKind.Roller, Gate = 1 },
            new Spawn { Kind = FoeKind.Hinge, Gate = 2 },
            new Spawn { Kind = FoeKind.Nurse, Gate = 0 },
            new Spawn { Kind = FoeKind.Hinge, Gate = 4 },
            new Spawn { Kind = FoeKind.Roller, Gate = 3 },
        };

        public Ring(int seed) : this(seed, true) { }

        public Ring(int seed, bool waves)
        {
            Waves = waves;
            Hero.Ground = _ground;
            if (seed == 0) seed = 1;
            if (waves) BeginWave();
        }

        public void Tick(DungeonWant w, float real)
        {
            float dt = real;
            float clock = dt > 0.05f ? 0.05f : dt;
            if (Stop > 0f)
            {
                float held = Mathf.Min(Stop, real);
                Stop -= held;
                dt = real - held + held * 0.04f;
            }
            if (MoodLeft > 0f)
            {
                float held = Mathf.Min(MoodLeft, real);
                MoodLeft -= held;
                float k = real > 1e-5f ? held / real : 1f;
                float scale = MoodScale <= 0f ? 0.3f : MoodScale;
                dt *= Mathf.Lerp(1f, scale, k);
            }
            if (dt > 0.05f) dt = 0.05f;
            Scaled = dt;
            NoteN = 0;
            Hero.Tick(this, w, dt, clock);
            BeatTick(dt);
            if (ShockOn)
            {
                ShockAge += dt;
                if (ShockAge > 0.45f) ShockOn = false;
            }
            if (RingPulse > 0f) RingPulse = Mathf.Max(0f, RingPulse - dt);
            if (Hero.Phase == HeroPhase.Active && !Hero.Plunging) Melee();
            RibHook.Tick(this, dt);
            Jawbone.Tick(this, dt);
            BoneBell.Tick(this, dt);
            SporeBell.Tick(this, dt);
            Gulp.Tick(this, dt);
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
            WasSwallow = w.Swallow;
        }

        public int Hot()
        {
            int n = 0;
            for (int i = 0; i < FoeN; i++) if (Foes[i].Live && !Foe.IsDummy(Foes[i].Kind) && FoeBrain.Busy(Foes[i].Mode)) n++;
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
            Foes[i].GroundY = Ground.Height(p.x, p.y, 0f);
            return i;
        }

        public void Say(byte what, int who, Vector2 at, Vector2 dir, float push, float stop)
        {
            if (NoteN >= Notes.Length) return;
            Notes[NoteN++] = new Note { What = what, Who = who, At = at, Dir = dir, Push = push, Stop = stop };
        }

        public bool OnBeat => Hero.Hand == WeaponKind.Bell && Beat >= Feel.BeatTime - Feel.BeatWindow;

        public void OnActive()
        {
            Swing s = WeaponBook.Get(Hero.SwingKind, Hero.Move);
            if (s.Shape == SwingShape.Yank) RibHook.Throw(this, true);
            else if (s.Shape == SwingShape.Grapple) RibHook.Throw(this, false);
            else if (s.Shape == SwingShape.Halt) BoneBell.Halt(this);
            else if (s.Shape == SwingShape.BellThrow) BoneBell.Throw(this);
            else if (s.Shape == SwingShape.Clamp) Jawbone.Clamp(this);
        }

        void BeatTick(float dt)
        {
            if (Hero.Hand != WeaponKind.Bell || Hero.Dead)
            {
                Beat = 0f;
                return;
            }
            Beat += dt;
            if (Beat < Feel.BeatTime) return;
            Beat -= Feel.BeatTime;
            RingPulse = Mathf.Max(RingPulse, 0.35f);
        }

        public bool InFront(Vector2 from)
        {
            Vector2 to = from - Hero.P;
            if (to.sqrMagnitude < 0.02f) return true;
            Vector2 face = Hero.Face.sqrMagnitude > 1e-4f ? Hero.Face : Vector2.up;
            return Vector2.Angle(face, to) <= Hero.Mouth;
        }

        /// <summary>True when the hole ate it. False when it landed, or when he was not there to be hit. A bite cannot be eaten. The same swing connects once.</summary>
        public bool TryHitHero(Vector2 from, float push, Gullet kind = Gullet.Bolt, int swing = 0, int who = -1, bool bite = false, bool heavy = false)
        {
            bool tracked = who >= 0;
            if (tracked && who == Hero.HurtWho && swing == Hero.HurtSwing) return false;
            if (Hero.Dead || Hero.Falling) return false;
            if (Hero.Warding && !bite && !heavy)
            {
                Say(Note.Bounce, -1, Hero.P, Hero.Face, 0f, 0f);
                return false;
            }
            if (Hero.SafeLeft > 0f || Hero.HideLeft > 0f)
            {
                if (tracked) { Hero.HurtWho = who; Hero.HurtSwing = swing; }
                if (Hero.DodgeAge <= Hero.GrazeWindow) Hero.CounterLeft = Hero.CounterTime;
                return false;
            }
            if (!bite && Hero.Open && Hero.Gullet == Gullet.Empty && InFront(from))
            {
                if (tracked) { Hero.HurtWho = who; Hero.HurtSwing = swing; }
                if (kind == Gullet.Empty) kind = Gullet.Bolt;
                Hero.Gullet = kind;
                Hero.HeldPower = push;
                Hero.Perfect = Hero.OpenFor <= Hero.PerfectWindow;
                Hero.Open = false;
                Hero.WhiffLeft = 0f;
                Swallows++;
                if (Hero.Perfect)
                {
                    MoodLeft = Mathf.Max(MoodLeft, 0.25f);
                    MoodScale = 0.3f;
                }
                Vector2 dir = Hero.P - from;
                if (dir.sqrMagnitude < 1e-4f) dir = Hero.Face.sqrMagnitude > 1e-4f ? Hero.Face : Vector2.up;
                else dir.Normalize();
                Say(Note.Swallow, (int)kind, Hero.P, dir, Hero.Perfect ? 2f : 1f, 0f);
                return true;
            }
            if (tracked) { Hero.HurtWho = who; Hero.HurtSwing = swing; }
            float hitDist = (from - Hero.P).magnitude;
            Vector2 away = Hero.P - from;
            if (away.sqrMagnitude < 1e-4f) away = Vector2.right;
            else away.Normalize();
            Hero.Suffer(away, push, heavy);
            LastHitWho = who;
            LastHitDamage = 1;
            LastHitDist = hitDist;
            LastHitFromHero = false;
            Say(Note.Hero, heavy ? 1 : 0, Hero.P, away, push, heavy ? 0.1f : 0.07f);
            Stop = Mathf.Max(Stop, heavy ? 0.1f : 0.07f);
            return false;
        }

        public void Spit()
        {
            if (Hero.Gullet == Gullet.Empty || Hero.Dead) return;
            Hero.ToBlast = false;
            bool perfect = Hero.Perfect;
            float mul = perfect ? 3f : 1.5f;
            float power = Mathf.Max(0.5f, Hero.HeldPower * mul);
            Hero.Face = Hero.Aim;
            Vector2 dir = Hero.Face.sqrMagnitude > 1e-4f ? Hero.Face.normalized : Vector2.up;
            Gulp.Launch(this, Hero.Gullet, Hero.P, dir, power);
            Hero.Gullet = Gullet.Empty;
            Hero.Perfect = false;
            Hero.Open = false;
            Hero.WhiffLeft = 0f;
            Spits++;
            Say(Note.Spit, perfect ? 1 : 0, Hero.P, dir, power, 0.02f);
            Hero.Phase = HeroPhase.Recover;
            Hero.Wind = 0f;
            Hero.Live = 0f;
            Hero.Back = 0.1f;
            Hero.At = 0f;
            Hero.Fired = true;
            Hero.Move = -1;
            Hero.Buf = Btn.None;
            Hero.BufLeft = 0f;
            Hero.V -= dir * 2.4f;
        }

        /// <summary>Swallow and dodge with something inside. The meal goes straight down: everyone within 3 m, and he is thrown back 4 m.</summary>
        public void Blast()
        {
            if (Hero.Gullet == Gullet.Empty || Hero.Dead) return;
            bool perfect = Hero.Perfect;
            float mul = perfect ? 3f : 1.5f;
            float power = Mathf.Max(0.5f, Hero.HeldPower * mul);
            if (Hero.Aim.sqrMagnitude > 1e-4f) Hero.Face = Hero.Aim.normalized;
            Vector2 back = Hero.Face.sqrMagnitude > 1e-4f ? -Hero.Face.normalized : Vector2.down;
            int hurt = Mathf.Max(1, Mathf.RoundToInt(power / 4.5f));
            Vector2 at = Hero.P;
            Hero.Gullet = Gullet.Empty;
            Hero.Perfect = false;
            Hero.Open = false;
            Hero.WhiffLeft = 0f;
            Hero.ToBlast = false;
            Spits++;
            Say(Note.Spit, perfect ? 1 : 0, at, Vector2.zero, power, 0.04f);
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foes[i].Live) continue;
                Vector2 d = Foes[i].P - at;
                if (d.magnitude > Hero.BlastRadius) continue;
                Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : back;
                HurtFoe(i, dir, power, hurt, 0.06f, true, true);
            }
            Hero.P = Hero.Land(at, back, Hero.BlastBack);
            Hero.V = back * 3f;
            Hero.Phase = HeroPhase.Recover;
            Hero.Wind = 0f;
            Hero.Live = 0f;
            Hero.Back = 0.12f;
            Hero.At = 0f;
            Hero.Fired = true;
            Hero.Move = -1;
            Hero.Buf = Btn.None;
            Hero.BufLeft = 0f;
        }

        /// <summary>The landing of a plunge. Double the light, and everyone within 2 m goes down.</summary>
        public void Pound(int hurt)
        {
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foes[i].Live) continue;
                Vector2 d = Foes[i].P - Hero.P;
                if (d.magnitude > Hero.PlungeRadius) continue;
                Vector2 dir = d.sqrMagnitude > 1e-4f ? d.normalized : Hero.Face;
                HurtFoe(i, dir, 7f, hurt, 0.08f, true, true);
                if (i < FoeN && Foes[i].Live)
                {
                    Foe f = Foes[i];
                    f.Stun = Mathf.Max(f.Stun, Hero.DownTime);
                    f.Mode = FoeMode.Stagger;
                    Foes[i] = f;
                }
            }
        }

        public void Strike(int i, Vector2 dir, float push, int hurt) => HurtFoe(i, dir, push, hurt, 0.08f, true);

        public void HurtFoe(int i, Vector2 dir, float push, int hurt, float freeze, bool fromHero, bool knock = false)
        {
            if (i < 0 || i >= FoeN || !Foes[i].Live) return;
            Foe f = Foes[i];
            if (dir.sqrMagnitude > 1e-4f) dir.Normalize();
            else dir = Vector2.right;
            bool rolling = f.Kind == FoeKind.Roller && f.Mode == FoeMode.Roll;
            if (rolling && f.V.sqrMagnitude > 0.5f && !knock)
            {
                float speed = f.V.magnitude;
                f.V = (f.V.normalized + dir * 0.9f).normalized * speed;
                f.Face = f.V.normalized;
            }
            bool heavy = fromHero && Hero.Move == WeaponBook.Heavy;
            bool counter = fromHero && Hero.CounterLeft > 0f;
            bool crack = knock || (fromHero && (Hero.SwingKind == WeaponKind.Jaw || heavy));
            if (rolling && !f.Open && !crack) hurt = 0;
            bool landed = hurt > 0;
            f.HitId = Hero.SwingId;
            if (landed && fromHero && Hero.SwingKind == WeaponKind.Bell && OnBeat)
            {
                BeatHits++;
                if (BeatHits % 3 == 0) hurt *= 2;
                GoldSwing = Hero.SwingId;
            }
            if (hurt > 0)
            {
                if (f.Enter > 0f) { f.Enter = 0f; f.Goaling = false; }
                if (counter)
                {
                    hurt *= 2;
                    Hero.CounterLeft = 0f;
                }
                if (!f.Immortal) f.Parts -= hurt;
                if (fromHero) Hits++;
                LastHitWho = i;
                LastHitDamage = hurt;
                LastHitDist = (Hero.P - f.P).magnitude;
                LastHitFromHero = fromHero;
                Say(Note.Hit, i, f.P, dir, push, freeze);
                Stop = Mathf.Max(Stop, freeze);
            }
            f.Squash = 1f;
            if (f.Immortal) { Foes[i] = f; return; }
            if (!rolling || knock)
            {
                float mass = f.Kind == FoeKind.Roller ? 2.6f : f.Kind == FoeKind.Hinge ? 1.5f : 1f;
                f.V += dir * (push / mass);
                bool busy = FoeBrain.Busy(f.Mode);
                bool breakAtk = landed && (knock || heavy || counter);
                if (breakAtk || !busy)
                {
                    f.Stun = Mathf.Max(f.Stun, breakAtk ? 0.35f : 0.16f + push * 0.03f);
                    if (breakAtk && (heavy || knock))
                    {
                        f.Down = Mathf.Max(f.Down, 0.55f);
                        f.Stun = Mathf.Max(f.Stun, f.Down);
                    }
                    f.Mode = FoeMode.Stagger;
                    f.Attacking = false;
                }
            }
            if (f.Kind == FoeKind.Nurse) f.Turned = 2f;
            if (f.Parts <= 0)
            {
                f.Live = false;
                f.Attacking = false;
                f.Pinned = false;
                Say(Note.Die, i, f.P, dir, 0f, 0.08f);
                bool last = true;
                for (int j = 0; j < FoeN; j++) if (j != i && Foes[j].Live) last = false;
                if (last)
                {
                    if (MoodLeft < 0.55f) MoodLeft = 0.55f;
                    MoodScale = 0.28f;
                }
            }
            Foes[i] = f;
        }

        void Melee()
        {
            Swing s = WeaponBook.Get(Hero.SwingKind, Hero.Move);
            if (s.Shape == SwingShape.Bite)
            {
                int who = Closest(s.Reach + 0.3f, s.Arc);
                if (who >= 0 && Foes[who].HitId != Hero.SwingId)
                {
                    Foe f = Foes[who];
                    f.HitId = Hero.SwingId;
                    f.Pulled = true;
                    f.PullT = Feel.JawGrabTime;
                    Foes[who] = f;
                    Jawbone.Grab(this, who);
                }
                return;
            }
            if (s.Shape == SwingShape.Shock)
            {
                if (!ShockOn) { ShockOn = true; ShockP = Hero.P; ShockAge = 0f; }
                for (int i = 0; i < FoeN; i++)
                {
                    if (!Foes[i].Live || Foes[i].HitId == Hero.SwingId) continue;
                    Vector2 d = Foes[i].P - Hero.P;
                    if (d.magnitude > Feel.ShockRadius) continue;
                    Vector2 dir = d.sqrMagnitude > 1e-4f ? d : Hero.Face;
                    HurtFoe(i, dir, s.Push, s.Hurt, s.Freeze, true);
                }
                return;
            }
            if (s.Shape == SwingShape.Pull)
            {
                for (int i = 0; i < FoeN; i++)
                {
                    if (!Foes[i].Live || Foes[i].HitId == Hero.SwingId) continue;
                    if (!WeaponBook.Arc(Hero.P, Hero.Face, Foes[i].P, s.Reach + Foes[i].Radius * 0.6f, s.Arc)) continue;
                    Vector2 inward = Hero.P - Foes[i].P;
                    float mag = inward.magnitude;
                    if (mag < 0.05f) continue;
                    Vector2 dir = inward / mag;
                    float hop = Mathf.Min(Feel.PullIn, Mathf.Max(0f, mag - 0.35f));
                    Foe f = Foes[i];
                    if (hop > 0f) f.P = TowFoe(Ground, f.GroundY, f.P, dir, hop, f.Radius);
                    f.Pulled = true;
                    f.PullT = 0.35f;
                    Foes[i] = f;
                    HurtFoe(i, dir, s.Push, s.Hurt, s.Freeze, true);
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

        static Vector2 TowFoe(IGround g, float near, Vector2 from, Vector2 dir, float dist, float radius)
        {
            if (dist <= 0f || dir.sqrMagnitude < 1e-6f) return from;
            dir.Normalize();
            Vector2 best = from;
            int n = Feel.LandSteps;
            float step = dist / n;
            for (int i = 1; i <= n; i++)
            {
                Vector2 raw = from + dir * (step * i);
                Vector2 p = g.Push(raw, radius, near, out bool hit, out _);
                if (hit || (p - raw).sqrMagnitude > 0.0004f) break;
                if (!g.Inside(p.x, p.y) || g.Voids(p.x, p.y)) break;
                if (g.Drops(best, p, near) || g.Swallows(best, p, near)) break;
                best = p;
            }
            return best;
        }

        public bool FinishNear(float reach)
        {
            if (Hero.Gullet != Gullet.Empty || Hero.FinishLeft > 0f || Hero.Dead) return false;
            float r2 = reach * reach;
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foe.Ripe(Foes[i])) continue;
                if ((Foes[i].P - Hero.P).sqrMagnitude <= r2) return true;
            }
            return false;
        }

        public bool TryFinish()
        {
            if (Hero.Gullet != Gullet.Empty || Hero.FinishLeft > 0f || Hero.Dead) return false;
            int who = -1;
            float best = Feel.FinishReach;
            for (int i = 0; i < FoeN; i++)
            {
                if (!Foe.Ripe(Foes[i])) continue;
                float d = (Foes[i].P - Hero.P).magnitude;
                if (d < best) { best = d; who = i; }
            }
            if (who < 0) return false;
            Foe f = Foes[who];
            f.Pinned = true;
            f.Gulped = true;
            f.Pulled = true;
            f.Attacking = false;
            f.Mode = FoeMode.Stagger;
            f.Stun = Mathf.Max(f.Stun, Feel.FinishTime);
            f.Down = Mathf.Max(f.Down, Feel.FinishTime);
            Foes[who] = f;
            Hero.StartFinish(who);
            Stop = Mathf.Max(Stop, Feel.FinishStop);
            return true;
        }

        public void CompleteFinish()
        {
            int who = Hero.FinishWho;
            Hero.FinishWho = -1;
            Hero.FinishLeft = 0f;
            if (who < 0 || who >= FoeN || !Foes[who].Live)
            {
                Hero.Act = HeroAct.Idle;
                return;
            }
            Foe f = Foes[who];
            Gullet power = f.Kind == FoeKind.Roller ? Gullet.Stone
                : f.Kind == FoeKind.Hinge ? Gullet.Jaw
                : f.Kind == FoeKind.Nurse ? Gullet.Spore
                : Gullet.Bolt;
            Hero.Gullet = power;
            Hero.HeldPower = 4.5f;
            Hero.Perfect = false;
            if (Hero.Petals < Hero.Full) Hero.Petals++;
            f.Live = false;
            f.Gulped = false;
            f.Pinned = false;
            f.Pulled = false;
            f.Attacking = false;
            Foes[who] = f;
            Say(Note.Swallow, (int)power, Hero.P, Hero.Face, 1f, 0f);
            bool last = true;
            for (int j = 0; j < FoeN; j++) if (Foes[j].Live) last = false;
            if (last)
            {
                if (MoodLeft < 0.55f) MoodLeft = 0.55f;
                MoodScale = 0.28f;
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
            if (!any && !Between)
            {
                Between = true;
                if (Wave == 3)
                {
                    Won = true;
                    Breath = 2.8f;
                    Stop = Mathf.Max(Stop, 0.22f);
                    Say(Note.Win, -1, Hero.P, Vector2.zero, 0f, 0f);
                }
                else Breath = 2.4f;
            }
            if (!Between) return;
            Breath -= dt;
            if (Breath > 0f) return;
            Between = false;
            Won = false;
            Wave++;
            Loop = Wave / 4;
            BeginWave();
        }

        void Enter(FoeKind kind, int gate, float wait)
        {
            Vector2 from = Yard.Ring[gate];
            int i = Add(kind, from);
            if (i < 0) return;
            Foe f = Foes[i];
            Vector2 inward = from.sqrMagnitude > 1e-4f ? -from.normalized : Vector2.down;
            f.Goal = Ground.Push(from + inward * 1.5f, f.Radius, Ground.Height(from.x, from.y, 0f), out _, out _);
            f.Goaling = true;
            f.Enter = 0.6f;
            f.Attacking = false;
            f.Wait = Mathf.Max(f.Wait, wait);
            if (Wave == 0) f.HealIn = 2.4f;
            Foes[i] = f;
        }

        public void BeginWave()
        {
            FoeN = 0;
            if (Wave < 4)
            {
                Spawn[] plan = Wave == 0 ? First : Wave == 1 ? Mix : Wave == 2 ? Low : Hard;
                for (int i = 0; i < plan.Length; i++) Enter(plan[i].Kind, plan[i].Gate, plan[i].Wait);
            }
            else
            {
                int count = Mathf.Min(Foes.Length, 4 + (Wave - 3));
                for (int i = 0; i < count; i++)
                {
                    FoeKind kind = (FoeKind)((Wave + i) % 3);
                    int gate = (Wave + i) % Yard.Ring.Length;
                    Enter(kind, gate, i * 0.08f);
                }
            }
            for (int i = 0; i < Spores.Length; i++) Spores[i].On = false;
            HookOn = false;
            HookYank = false;
            ShotOn = false;
            JawWho = -1;
            Popping = false;
            TossOn = false;
            TossLatched = false;
            ClampOn = false;
            BellOn = false;
            ShockOn = false;
            RingPulse = 0f;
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
            Hero.Open = false;
            Hero.Perfect = false;
            Hero.Gullet = Gullet.Empty;
            Hero.WhiffLeft = 0f;
            Hero.OpenFor = 0f;
            Hero.HeldPower = 0f;
            Hero.Calm();
            TossOn = false;
            MoodLeft = 0f;
            MoodScale = 1f;
            if (Waves)
            {
                Wave = 0;
                Loop = 0;
                Won = false;
                Between = false;
                Breath = 0f;
                BeginWave();
            }
        }
    }
}
