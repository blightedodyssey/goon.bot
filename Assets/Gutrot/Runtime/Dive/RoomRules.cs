using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>SWALLOW. Caps swell and let go of puffs that drift after you. Eat a puff, or spit at a cap to shut it.</summary>
    public sealed class PuffcapRule : RoomRule
    {
        static readonly int[] Caps = { 2, 3, 3, 4 };
        static readonly float[] Period = { 3.2f, 2.9f, 2.5f, 2.2f }, Drift = { 2.4f, 2.7f, 3f, 3.3f };
        const float Swell = 0.8f, Life = 5f, Ripe = 0.4f;

        readonly int _caps;
        readonly float[] _clock;
        readonly List<float> _age = new List<float>();

        public PuffcapRule(DiveRoom room) : base(room)
        {
            _caps = Caps[Tier];
            _clock = new float[_caps];
            float turn = Roll(0f, 6.28f);
            for (int i = 0; i < _caps; i++)
            {
                Add(PartKind.Cap, Around(turn + i * 6.2832f / _caps, 3.6f), 0.9f);
                _clock[i] = Period[Tier] * i / _caps;
            }
        }

        public override bool Solved
        {
            get { for (int i = 0; i < _caps; i++) if (Parts[i].Reach < 1f) return false; return true; }
        }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            for (int i = 0; i < _caps; i++)
            {
                DivePart cap = Parts[i];
                if (exposed && Near(input.Player, cap.At, cap.Size * 0.6f + input.Radius)) effect.Push = (input.Player - cap.At).normalized * 8f;
                if (cap.Reach >= 1f) continue;
                _clock[i] += dt;
                cap.Warn = Mathf.Clamp01((_clock[i] - Period[Tier] + Swell) / Swell);
                if (_clock[i] < Period[Tier]) continue;
                _clock[i] = 0f;
                DivePart puff = Add(PartKind.Puff, cap.At, 0.5f, true);
                puff.Facing = cap.At.normalized;
                _age.Add(0f);
            }

            for (int i = Parts.Count - 1; i >= _caps; i--)
            {
                DivePart puff = Parts[i];
                float age = _age[i - _caps] += dt;
                if (exposed) puff.Facing = (input.Player - puff.At).normalized;
                puff.At += puff.Facing * Drift[Tier] * dt;
                puff.Warn = exposed ? Mathf.Clamp01(2f - (input.Player - puff.At).magnitude / 2f) : 0f;
                // A newborn puff cannot hurt yet, so standing by a cap is a warning and not a trap.
                bool touch = exposed && !puff.Gone && age > Ripe && Near(input.Player, puff.At, input.Radius + puff.Size);
                if (touch) Hurt(ref effect, puff.Facing);
                if (!touch && !puff.Gone && age < Life && DivePlan.Outward(puff.At, out _) < DivePlan.Wall - puff.Size) continue;
                Parts.RemoveAt(i);
                _age.RemoveAt(i - _caps);
            }
        }

        public override bool Strike(Vector3 at, float radius)
        {
            for (int i = 0; i < _caps; i++)
            {
                if (Parts[i].Reach >= 1f || !Near(at, Parts[i].At, radius + Parts[i].Size)) continue;
                Parts[i].Reach = 1f;
                Parts[i].Warn = 0f;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// MOVE, and wait. Six stones grind in from the walls, every other one at a time. The middle never closes.
    /// Reach 1 is shut. Facing points from the middle to the stone's wall.
    /// </summary>
    public sealed class PebbletRule : RoomRule
    {
        static readonly float[] Beat = { 2.5f, 2.1f, 1.8f, 1.6f };
        const float Slide = 0.3f, Shake = 0.55f;
        /// <summary>Distance from the middle to a shut stone's face.</summary>
        public const float ShutAt = 2.4f;
        float _clock;

        public PebbletRule(DiveRoom room) : base(room)
        {
            _clock = Roll(0f, Beat[Tier] * 2f);
            for (int s = 0; s < 6; s++) Add(PartKind.Stone, Vector3.zero, 2f).Facing = DivePlan.Normal(s);
            Place();
        }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            _clock = (_clock + dt) % (Beat[Tier] * 2f);
            Place();
            if (!exposed) return;
            float far = DivePlan.Outward(input.Player, out int side);
            if (Parts[side].Reach <= 0f || far + input.Radius <= Face(Parts[side])) return;
            // Only the slam hurts. A stone that is already shut is a wall, and walls only push.
            float t = (_clock + side % 2 * Beat[Tier]) % (Beat[Tier] * 2f) - Beat[Tier];
            if (t < Slide + 0.05f) Hurt(ref effect, -Parts[side].Facing);
            else effect.Push = -Parts[side].Facing * 8f;
        }

        public static float Face(DivePart stone) => Mathf.Lerp(DivePlan.Wall, ShutAt, stone.Reach);

        void Place()
        {
            float beat = Beat[Tier];
            for (int s = 0; s < 6; s++)
            {
                // Each stone is open for one beat, then shut for one.
                float t = (_clock + s % 2 * beat) % (beat * 2f);
                DivePart stone = Parts[s];
                stone.Reach = t < beat ? 0f : Mathf.Clamp01(Mathf.Min(t - beat, beat * 2f - t) / Slide);
                stone.Warn = t < beat ? Mathf.Clamp01((t - beat + Shake) / Shake) : 0f;
                stone.At = stone.Facing * Face(stone);
            }
        }
    }

    /// <summary>
    /// MOVE at a slant. The pool slows you and your reflection walks where you were a moment ago, on the other side of
    /// the line. Cross straight and you meet yourself. Cross at a slant and it misses. You can also eat it.
    /// The pool's Facing is the direction across the line.
    /// </summary>
    public sealed class DewbeadRule : RoomRule
    {
        static readonly float[] Lag = { 0.95f, 0.8f, 0.68f, 0.58f };
        const float Pace = 0.65f, Calm = 5f, Rise = 1.6f;

        readonly DivePart _pool, _twin;
        readonly Queue<Vector4> _past = new Queue<Vector4>();
        float _clock, _calm;

        public DewbeadRule(DiveRoom room) : base(room)
        {
            _pool = Add(PartKind.Pool, Vector3.zero, 5.6f);
            _twin = Add(PartKind.Twin, Vector3.zero, 0.55f, true);
            _twin.Gone = true;

            // Of the three corner-to-corner lines, take the one that parts the most doorways and faces them squarest.
            float best = -1f;
            int turn = Rng.Next(3);
            for (int i = 0; i < 3; i++)
            {
                Vector3 across = DivePlan.Normal((turn + i) % 3);
                float left = 0f, right = 0f, square = 0f;
                foreach (Doorway d in room.Doors)
                {
                    float facing = Vector3.Dot(DivePlan.Normal(d.Side), across);
                    if (facing > 0f) left++; else right++;
                    square += Mathf.Abs(facing);
                }
                float score = left * right * 10f + square;
                if (score <= best) continue;
                best = score;
                _pool.Facing = across;
            }
        }

        public override void Enter(Vector3 at) { _past.Clear(); _twin.Gone = true; }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            _clock += dt;
            _calm -= dt;
            if (!input.Inside) return;
            if (Near(input.Player, _pool.At, _pool.Size)) effect.Pace = Pace;

            _past.Enqueue(new Vector4(input.Player.x, 0f, input.Player.z, _clock));
            while (_past.Count > 1 && _past.Peek().w < _clock - Lag[Tier]) _past.Dequeue();
            Vector3 was = _past.Peek();
            // It only rises while you stand clear of the line, never on top of you.
            if (_twin.Gone)
            {
                if (_calm > 0f || Mathf.Abs(Vector3.Dot(input.Player, _pool.Facing)) < Rise
                               || Mathf.Abs(Vector3.Dot(was, _pool.Facing)) < Rise) return;
                _twin.Gone = false;
            }
            _twin.At = Within(Vector3.Reflect(was, _pool.Facing), DivePlan.Wall - 0.5f);
            Vector3 gap = input.Player - _twin.At;
            _twin.Warn = Mathf.Clamp01(2f - gap.magnitude / 2f);
            if (!exposed || gap.magnitude >= input.Radius + _twin.Size) return;
            Hurt(ref effect, gap);
            _twin.Gone = true;
        }

        protected override void Eaten(DivePart part) { part.Gone = true; _calm = Calm; }
    }

    /// <summary>
    /// MOVE, then change your mind. Jaws aim where you are heading, lock, and bite: three bites, then a rest. Standing
    /// still and running straight both get bitten. Spit into a jaw to jam it. Reach 1 is the bite, Warn is the lock.
    /// </summary>
    public sealed class RibcurlRule : RoomRule
    {
        static readonly float[] Follow = { 1.1f, 1f, 0.9f, 0.8f }, Lock = { 0.85f, 0.75f, 0.65f, 0.58f };
        const float Bite = 0.18f, Rest = 1.3f, Jam = 4f;
        readonly float[] _jam;
        float _clock;
        int _bites;

        public RibcurlRule(DiveRoom room) : base(room)
        {
            int jaws = Tier < 2 ? 1 : 2;
            _jam = new float[jaws];
            for (int i = 0; i < jaws; i++) Add(PartKind.Jaw, Vector3.zero, 1.8f);
            _clock = -Roll(0f, 0.5f);
        }

        public override void Enter(Vector3 at) { _clock = 0f; _bites = 0; }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            float follow = Follow[Tier], bite = follow + Lock[Tier];
            _clock += dt;
            if (_clock < follow && !exposed) _clock = Mathf.Min(_clock, 0f);
            for (int i = 0; i < Parts.Count; i++)
            {
                DivePart jaw = Parts[i];
                _jam[i] -= dt;
                if (_clock < follow && input.Inside)
                {
                    // The first jaw leads you, the second sits on you.
                    Vector3 aim = input.Player + (i == 0 ? input.Velocity * Lock[Tier] : Vector3.zero);
                    jaw.At = Vector3.Lerp(jaw.At, Within(aim, DivePlan.Wall - 0.6f), 1f - Mathf.Exp(-14f * dt));
                }
                jaw.Warn = Mathf.Clamp01((_clock - follow) / Lock[Tier]);
                bool biting = _clock >= bite && _jam[i] <= 0f;
                jaw.Reach = biting ? 1f : 0f;
                if (biting && exposed && Near(input.Player, jaw.At, jaw.Size + input.Radius)) Hurt(ref effect, input.Player - jaw.At);
            }
            if (_clock < bite + Bite) return;
            _clock = ++_bites % 3 == 0 ? -Rest : 0f;
        }

        public override bool Strike(Vector3 at, float radius)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                if (_jam[i] > 0f || !Near(at, Parts[i].At, radius + Parts[i].Size)) continue;
                _jam[i] = Jam;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// SPIT. A shy vine hangs across every doorway. Swallow a bud from the floor and spit it at a vine: it flinches
    /// away for a few seconds. Reach 1 is across, Warn is it creeping back.
    /// </summary>
    public sealed class ThornbudRule : RoomRule
    {
        static readonly float[] Flinch = { 6f, 5f, 4f, 3.2f };
        static readonly int[] Buds = { 3, 3, 2, 2 };
        const float Creep = 0.7f, Regrow = 3f, Welcome = 2.5f, Thick = 0.25f;
        public const float VineAt = 5.9f;

        readonly int _vines;
        readonly float[] _timer;

        public ThornbudRule(DiveRoom room) : base(room)
        {
            _vines = room.Doors.Length;
            _timer = new float[_vines + Buds[Tier]];
            foreach (Doorway d in room.Doors)
            {
                DivePart vine = Add(PartKind.Vine, DivePlan.Normal(d.Side) * VineAt, DivePlan.DoorHalf);
                vine.Facing = DivePlan.Normal(d.Side);
                vine.Reach = 1f;
            }
            float turn = Roll(0f, 6.28f);
            for (int i = 0; i < Buds[Tier]; i++) Add(PartKind.Bud, Around(turn + i * 6.2832f / Buds[Tier], 2.6f), 0.4f, true);
        }

        public override void Enter(Vector3 at)
        {
            for (int i = 0; i < _vines; i++)
                if (Near(at, Parts[i].At, 3.5f)) _timer[i] = Mathf.Max(_timer[i], Welcome);
        }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                DivePart p = Parts[i];
                _timer[i] = Mathf.Max(0f, _timer[i] - dt);
                if (i >= _vines)
                {
                    if (p.Gone && _timer[i] <= 0f) p.Gone = false;
                    continue;
                }
                p.Reach = _timer[i] > 0f ? 0f : 1f;
                p.Warn = _timer[i] > 0f ? Mathf.Clamp01(1f - _timer[i] / Creep) : 0f;
                if (p.Reach < 1f || !exposed) continue;
                float off = Vector3.Dot(input.Player, p.Facing) - VineAt;
                float along = Mathf.Abs(Vector3.Dot(input.Player, Vector3.Cross(p.Facing, Vector3.up)));
                if (Mathf.Abs(off) < Thick + input.Radius && along < p.Size) Hurt(ref effect, off < 0f ? -p.Facing : p.Facing);
            }
        }

        public override bool Strike(Vector3 at, float radius)
        {
            for (int i = 0; i < _vines; i++)
            {
                if (Parts[i].Reach < 1f || !Near(at, Parts[i].At, radius + Parts[i].Size * 0.7f)) continue;
                _timer[i] = Flinch[Tier];
                return true;
            }
            return false;
        }

        protected override void Eaten(DivePart part) { part.Gone = true; _timer[Parts.IndexOf(part)] = Regrow; }
    }

    /// <summary>
    /// MOVE gently. The only light is a few slow grubs that follow you. Leave them behind and the dark closes in, then
    /// bites. Swallow one and you glow yourself, but only briefly.
    /// </summary>
    public sealed class GlowgrubRule : RoomRule
    {
        static readonly float[] Speed = { 3.4f, 3.1f, 2.8f, 2.5f }, Nerve = { 0.6f, 0.55f, 0.5f, 0.45f };
        static readonly int[] Grubs = { 3, 3, 2, 2 };
        public const float Light = 2.4f;
        const float Glow = 2.5f, Back = 5f;

        readonly float[] _away;
        float _fear, _glow;

        public GlowgrubRule(DiveRoom room) : base(room)
        {
            _away = new float[Grubs[Tier]];
            float turn = Roll(0f, 6.28f);
            for (int i = 0; i < _away.Length; i++) Add(PartKind.Grub, Around(turn + i * 6.2832f / _away.Length, 1.2f), 0.35f, true);
        }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            _glow -= dt;
            bool lit = _glow > 0f;
            Vector3 nearest = Vector3.zero;
            for (int i = 0; i < Parts.Count; i++)
            {
                DivePart grub = Parts[i];
                _away[i] -= dt;
                if (grub.Gone)
                {
                    if (_away[i] > 0f) continue;
                    grub.Gone = false;
                    grub.At = Vector3.zero;
                }
                if (!input.Inside) continue;
                Vector3 to = Within(input.Player + Around(i * 6.2832f / Parts.Count, 1.1f), DivePlan.Wall - 0.5f) - grub.At;
                grub.At += Vector3.ClampMagnitude(to, Speed[Tier] * dt);
                if (Near(input.Player, grub.At, Light)) lit = true;
                if ((grub.At - input.Player).sqrMagnitude < (nearest - input.Player).sqrMagnitude) nearest = grub.At;
            }
            _fear = lit || !exposed ? Mathf.Max(0f, _fear - dt * 2f) : _fear + dt / Nerve[Tier];
            effect.Dark = Mathf.Clamp01(_fear);
            if (_fear < 1f) return;
            _fear = 0f;
            Hurt(ref effect, nearest - input.Player);
        }

        protected override void Eaten(DivePart part) { part.Gone = true; _glow = Glow; _away[Parts.IndexOf(part)] = Back; }
    }

    /// <summary>
    /// All three verbs. The old tooth aims, locks, charges, and sticks in the wall. Each charge knocks a chip loose.
    /// Swallow the chip and spit it at the tooth while it is stuck. Warn is the lock, Reach is how cracked it is.
    /// </summary>
    public sealed class OldToothRule : RoomRule
    {
        public enum Mood { Aiming, Charging, Stuck, Broken }
        static readonly float[] Aim = { 1.6f, 1.4f, 1.2f, 1f }, Lock = { 0.65f, 0.55f, 0.48f, 0.42f }, Stay = { 2.6f, 2.2f, 1.9f, 1.6f };
        static readonly int[] Toughness = { 3, 3, 4, 4 };
        const float Charge = 15f;
        const int MostChips = 3;

        readonly DivePart _tooth;
        float _clock;
        int _cracks;

        public Mood State { get; private set; }
        public override bool Solved => State == Mood.Broken;

        public OldToothRule(DiveRoom room) : base(room) { _tooth = Add(PartKind.Tooth, Vector3.zero, 1.5f); }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            Parts.RemoveAll(p => p.Gone && p != _tooth);
            if (State == Mood.Broken) return;
            _clock += dt;
            Vector3 gap = input.Player - _tooth.At;
            bool touch = exposed && gap.magnitude < _tooth.Size + input.Radius;
            switch (State)
            {
                case Mood.Aiming:
                    float free = Aim[Tier] - Lock[Tier];
                    if (_tooth.Warn <= 0f)
                    {
                        if (input.Inside && gap.sqrMagnitude > 0.01f) _tooth.Facing = gap.normalized;
                        // Leaving a doorway always buys a full aim, so nobody is pinned in the entrance.
                        if (!exposed) _clock = 0f;
                        if (_clock < free) break;
                    }
                    _tooth.Warn = Mathf.Clamp01(0.01f + (_clock - free) / Lock[Tier]);
                    if (_clock >= Aim[Tier]) Go(Mood.Charging);
                    break;

                case Mood.Charging:
                    _tooth.At += _tooth.Facing * Charge * dt;
                    if (touch) Hurt(ref effect, Vector3.Cross(_tooth.Facing, Vector3.up) * (Vector3.Cross(_tooth.Facing, gap).y > 0f ? -1f : 1f));
                    float limit = DivePlan.Wall - _tooth.Size;
                    if (DivePlan.Outward(_tooth.At, out _) < limit) return;
                    _tooth.At = Within(_tooth.At, limit);
                    if (Parts.Count <= MostChips)
                        Add(PartKind.Chip, _tooth.At * 0.3f + Around(Roll(0f, 6.28f), 1f), 0.4f, true);
                    Go(Mood.Stuck);
                    break;

                default:
                    if (_clock >= Stay[Tier] + Powers.Stuck) Go(Mood.Aiming);
                    break;
            }
            // When it is not charging it is only in the way.
            if (touch && State != Mood.Charging) effect.Push = gap.normalized * 8f;
        }

        void Go(Mood next) { State = next; _clock = 0f; if (next != Mood.Charging) _tooth.Warn = 0f; }

        public override bool Strike(Vector3 at, float radius)
        {
            if (State == Mood.Broken || !Near(at, _tooth.At, radius + _tooth.Size)) return false;
            if (State != Mood.Stuck) return true;
            _cracks++;
            _tooth.Reach = _cracks / (float)Toughness[Tier];
            Go(Mood.Aiming);
            if (_cracks < Toughness[Tier]) return true;
            _tooth.Gone = true;
            State = Mood.Broken;
            return true;
        }
    }
}
