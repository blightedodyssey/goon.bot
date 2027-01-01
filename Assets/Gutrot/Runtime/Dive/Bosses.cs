using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// An old one, awake inside you. Three phases, each a little meaner than the last, and everything it throws at you
    /// can be swallowed and given back. A phase that ends gives you a petal.
    /// </summary>
    public abstract class BossRule : RoomRule
    {
        const float Pause = 1.4f;
        protected readonly DivePart Body;
        int _hits;
        float _rest;
        bool _over;

        /// <summary>0, 1 or 2.</summary>
        public int Phase { get; private set; }
        public override bool Solved => _over;
        /// <summary>1 is untouched, 0 is beaten.</summary>
        public float Left => _over ? 0f : 1f - (Phase + _hits / (float)Needs(Phase)) / 3f;
        /// <summary>One line until you have shown that you know.</summary>
        public abstract string Says { get; }
        protected bool Resting => _rest > 0f;

        protected BossRule(DiveRoom room, PartKind kind, float size) : base(room) { Body = Add(kind, Vector3.zero, size); }

        public static new RoomRule For(DiveRoom room)
        {
            switch (room.Kind)
            {
                case FoodKind.Dewbead: return new OldDropRule(room);
                case FoodKind.Ribcurl: return new OldRibRule(room);
                case FoodKind.Glowgrub: return new OldLampRule(room);
                default: return new OldTeethRule(room);
            }
        }

        protected abstract int Needs(int phase);
        protected abstract void Fight(float dt, in DiveInput input, bool exposed, ref RoomEffect effect);
        /// <summary>A new phase starts. Clear the floor.</summary>
        protected abstract void Begin(int phase);

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            if (_over || !input.Inside) return;
            _rest -= dt;
            if (!Resting) Fight(dt, input, exposed, ref effect);
        }

        /// <summary>True when that was the last of this phase.</summary>
        protected bool Wound()
        {
            if (++_hits < Needs(Phase)) return false;
            _hits = 0;
            _rest = Pause;
            if (Phase == 2)
            {
                _over = true;
                foreach (DivePart p in Parts) p.Gone = true;
                return true;
            }
            Phase++;
            Gift++;
            Begin(Phase);
            return true;
        }

        protected void Clear() => Parts.RemoveAll(p => p != Body);
        /// <summary>Food on the floor, never too much of it.</summary>
        protected void Drop(PartKind kind, Vector3 at, float size, int most)
        {
            int n = 0;
            foreach (DivePart p in Parts) if (p.Kind == kind && !p.Gone) n++;
            if (n < most) Add(kind, Within(at, DivePlan.Wall - 1f), size, true);
        }
        protected static Vector3 Side(Vector3 d) => new Vector3(-d.z, 0f, d.x);
    }

    /// <summary>It charges and sticks. Then it is two. Then it is four milk teeth, and those are small enough to eat.</summary>
    public sealed class OldTeethRule : BossRule
    {
        sealed class Fang { public DivePart Part; public float Clock; public int State, Cracks; }
        const float Free = 0.75f, Charge = 14.5f;
        static readonly float[] Lock = { 0.68f, 0.6f, 0.55f }, Stay = { 2.5f, 2.3f, 2.4f };
        static readonly int[] Count = { 1, 2, 4 }, Tough = { 3, 2, 1 }, Need = { 3, 4, 4 };
        static readonly float[] Big = { 1.5f, 1.1f, 0.62f };
        readonly List<Fang> _fangs = new List<Fang>();

        public OldTeethRule(DiveRoom room) : base(room, PartKind.Fang, 1.5f) { _fangs.Add(new Fang { Part = Body }); }
        protected override int Needs(int phase) => Need[phase];
        public override string Says => Phase < 2 ? "make it bite the wall  ·  swallow the chip  ·  spit it at the tooth" : "small enough now  ·  swallow them while they are stuck";

        protected override void Begin(int phase)
        {
            Vector3 from = Body.At;
            Clear();
            _fangs.Clear();
            for (int i = 0; i < Count[phase]; i++)
            {
                DivePart p = i == 0 ? Body : Add(PartKind.Fang, from, 1f);
                p.At = Within(from * 0.4f + Around(i * 6.2832f / Count[phase], 2.6f), 4.4f);
                p.Size = Big[phase];
                p.Reach = p.Warn = 0f;
                _fangs.Add(new Fang { Part = p, Clock = -i * 0.5f });
            }
        }

        protected override void Fight(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            int busy = 0;
            foreach (Fang f in _fangs) if (!f.Part.Gone && (f.State == 1 || f.State == 0 && f.Part.Warn > 0f)) busy++;
            foreach (Fang f in _fangs)
            {
                DivePart p = f.Part;
                if (p.Gone) continue;
                f.Clock += dt;
                Vector3 gap = input.Player - p.At;
                bool touch = exposed && gap.magnitude < p.Size + input.Radius;
                p.Edible = false;
                if (f.State == 0)
                {
                    if (p.Warn <= 0f)
                    {
                        if (gap.sqrMagnitude > 0.01f) p.Facing = gap.normalized;
                        if (!exposed) f.Clock = Mathf.Min(f.Clock, 0f);
                        // One at a time. The milk teeth come in pairs.
                        if (f.Clock < Free || busy >= (Phase == 2 ? 2 : 1)) { if (touch) effect.Push = gap.normalized * 8f; continue; }
                        busy++;
                        f.Clock = Free;
                    }
                    p.Warn = Mathf.Clamp01(0.01f + (f.Clock - Free) / Lock[Phase]);
                    if (f.Clock >= Free + Lock[Phase]) { f.State = 1; f.Clock = 0f; }
                }
                else if (f.State == 1)
                {
                    p.At += p.Facing * (Charge * dt);
                    if (touch) Hurt(ref effect, Side(p.Facing) * (Vector3.Dot(Side(p.Facing), gap) > 0f ? 1f : -1f));
                    float limit = DivePlan.Wall - p.Size;
                    if (DivePlan.Outward(p.At, out _) < limit) continue;
                    p.At = Within(p.At, limit);
                    f.State = 2; f.Clock = 0f; p.Warn = 0f; p.Mood = 2;
                    if (Phase < 2) Drop(PartKind.Chip, p.At * 0.3f + Around(Roll(0f, 6.28f), 1f), 0.4f, 3);
                    break;
                }
                else
                {
                    p.Edible = Phase == 2;
                    if (touch && Phase < 2) effect.Push = gap.normalized * 8f;
                    if (f.Clock > Stay[Phase] + Powers.Stuck) { f.State = 0; f.Clock = 0f; p.Mood = 0; p.At = Within(p.At, 4.6f); }
                }
            }
        }

        public override bool Strike(Vector3 at, float radius)
        {
            foreach (Fang f in _fangs)
            {
                if (f.Part.Gone || Resting || !Near(at, f.Part.At, radius + f.Part.Size)) continue;
                if (f.State != 2 || Phase == 2) return true;
                f.Cracks++;
                f.Part.Reach = f.Cracks / (float)Tough[Phase];
                f.State = 0; f.Clock = 0f; f.Part.Mood = 0;
                if (f.Cracks >= Tough[Phase] && Phase == 1) f.Part.Gone = true;
                if (Wound()) Body.Gone = Solved;
                return true;
            }
            return false;
        }

        protected override void Eaten(DivePart part)
        {
            part.Gone = true;
            if (part.Kind == PartKind.Fang) Wound();
        }
    }

    /// <summary>
    /// It sits in the middle and sends out rings of water. Every ring has one gap, and the drop leans towards it before
    /// it lets go. Facing is the way to the gap, Size is how far the ring has come.
    /// </summary>
    public sealed class OldDropRule : BossRule
    {
        public const float HalfGap = 0.48f, Thick = 0.3f;
        const float Swell = 0.8f;
        static readonly float[] Period = { 2.9f, 2.6f, 2.9f }, Speed = { 3.8f, 4.1f, 4.2f }, Turn = { 0f, 0.45f, 0.3f };
        static readonly int[] Need = { 3, 4, 4 };
        float _clock;
        int _sent;
        bool _second;

        public OldDropRule(DiveRoom room) : base(room, PartKind.Drop, 1.5f) { Body.Facing = Vector3.forward; }
        protected override int Needs(int phase) => Need[phase];
        public override string Says => "every ring has a gap  ·  swallow a bead and give it back";
        protected override void Begin(int phase) { Clear(); Body.Size = 1.5f - phase * 0.2f; Body.Warn = 0f; _clock = 0f; _second = false; }

        protected override void Fight(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            // It waits for you. A doorway is a place to rest, not a place to win from.
            if (!exposed) return;
            Parts.RemoveAll(p => p.Gone && p != Body);
            float was = Body.Warn;
            _clock += dt;
            Body.Warn = Mathf.Clamp01((_clock - Period[Phase] + Swell) / Swell);
            if (was <= 0f && Body.Warn > 0f)
            {
                // Never further round than you can run before the ring is there.
                float turn = Roll(0.35f, 1.15f) * (Rng.Next(2) == 0 ? -1f : 1f);
                Vector3 you = input.Player.sqrMagnitude > 0.1f ? input.Player.normalized : Vector3.forward;
                Body.Facing = Spin(you, turn);
            }
            if (_clock >= Period[Phase])
            {
                _clock = 0f;
                Send(Body.Facing);
                _second = Phase == 2;
                if (++_sent % 2 == 1 || Phase > 0) Drop(PartKind.Bead, Around(Roll(0f, 6.28f), Roll(3f, 4.8f)), 0.42f, 3);
            }
            if (_second && _clock > 1.15f) { _second = false; Send(Spin(Body.Facing, Rng.Next(2) == 0 ? 0.75f : -0.75f)); }

            float far = input.Player.magnitude;
            foreach (DivePart w in Parts)
            {
                if (w.Kind != PartKind.Wave) continue;
                w.Size += Speed[Phase] * dt;
                w.Facing = Spin(w.Facing, Turn[Phase] * w.Reach * dt);
                if (w.Size > DivePlan.Border) { w.Gone = true; continue; }
                if (!exposed || Mathf.Abs(far - w.Size) > Thick + input.Radius * 0.6f) continue;
                float off = Vector3.Angle(w.Facing, input.Player) * Mathf.Deg2Rad;
                if (off > HalfGap - input.Radius * 0.35f / Mathf.Max(1f, far)) Hurt(ref effect, input.Player);
            }
            if (far < Body.Size + input.Radius) effect.Push = (far > 0.05f ? input.Player.normalized : Vector3.forward) * 9f;
        }

        void Send(Vector3 gap)
        {
            DivePart w = Add(PartKind.Wave, Vector3.zero, Body.Size * 0.8f);
            w.Facing = gap;
            // Which way the gap wanders.
            w.Reach = Rng.Next(2) == 0 ? -1f : 1f;
        }

        public static Vector3 Spin(Vector3 d, float radians) => Quaternion.Euler(0f, radians * Mathf.Rad2Deg, 0f) * d;

        public override bool Strike(Vector3 at, float radius)
        {
            if (Solved || !Near(at, Body.At, radius + Body.Size)) return false;
            if (!Resting) { Body.Mood++; Wound(); }
            return true;
        }
    }

    /// <summary>
    /// A cage of ribs that turns. Then it stops and does what you do: it opens its mouth and breathes in. Hold on, and
    /// spit into it while it is open. Arms: Facing is where they point, Reach 1 is out. Body: Reach 1 is open.
    /// </summary>
    public sealed class OldRibRule : BossRule
    {
        public const float Half = 0.3f, Spins = 4.6f, Warns = 0.9f, Breathes = 2.5f;
        const int PerBreath = 2;
        static readonly int[] Arms = { 2, 3, 3 }, Need = { 3, 4, 4 };
        static readonly float[] Speed = { 0.75f, 0.8f, 1.05f }, Pull = { 4.2f, 4.8f, 5.2f };
        float _clock;
        int _taken, _way = 1;

        /// <summary>Radians per second, signed the way Quaternion.Euler turns.</summary>
        public float Turning => _way * Speed[Phase];
        public bool Open => Body.Reach >= 1f;

        public OldRibRule(DiveRoom room) : base(room, PartKind.Maw, 1.35f) { Begin(0); }
        protected override int Needs(int phase) => Need[phase];
        public override string Says => Open ? "its mouth is open  ·  spit into it, and do not get pulled in" : "run with the ribs  ·  swallow the splinters";

        protected override void Begin(int phase)
        {
            Clear();
            Body.Reach = Body.Warn = 0f;
            _clock = 0f;
            float turn = Roll(0f, 6.28f);
            for (int i = 0; i < Arms[phase]; i++) Add(PartKind.Arm, Vector3.zero, Half).Facing = Around(turn + i * 6.2832f / Arms[phase], 1f);
        }

        protected override void Fight(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            if (!exposed)
            {
                // It waits for you, and never with its mouth open.
                if (_clock >= Warns + Spins) { _clock = 0.001f; Body.Reach = Body.Warn = 0f; }
                return;
            }
            float was = _clock;
            _clock += dt;
            bool spinning = _clock > Warns && _clock < Warns + Spins;
            float shut = Warns + Spins, open = shut + 0.7f, end = open + Breathes;
            if (was < Warns && _clock >= Warns)
                for (int i = 0; i < 2; i++) Drop(PartKind.Chip, Around(Roll(0f, 6.28f), Roll(3.2f, 4.8f)), 0.4f, 3);

            foreach (DivePart a in Parts)
            {
                if (a.Kind != PartKind.Arm) continue;
                a.Warn = _clock < Warns ? Mathf.Clamp01(_clock / Warns) : 0f;
                a.Reach = spinning ? 1f : 0f;
                if (!spinning) continue;
                // Half a second to come up to speed, so the first step is never a surprise.
                a.Facing = OldDropRule.Spin(a.Facing, Turning * Mathf.Clamp01((_clock - Warns) * 2f) * dt);
                float along = Vector3.Dot(input.Player, a.Facing), off = Vector3.Dot(input.Player, Side(a.Facing));
                if (exposed && along > 0.5f && Mathf.Abs(off) < Half + input.Radius) Hurt(ref effect, Side(a.Facing) * Mathf.Sign(off));
            }

            float far = input.Player.magnitude;
            bool touch = far < Body.Size + input.Radius;
            Body.Warn = _clock > shut && _clock < open ? (_clock - shut) / 0.7f : 0f;
            bool breathing = _clock >= open && _clock < end;
            if (breathing && Body.Reach < 1f) { Body.Reach = 1f; _taken = 0; }
            if (!breathing) Body.Reach = 0f;
            if (breathing)
            {
                effect.Push = far > 0.1f ? input.Player / far * -Pull[Phase] : Vector3.zero;
                if (exposed && touch) Hurt(ref effect, input.Player);
            }
            else if (touch) effect.Push = (far > 0.05f ? input.Player.normalized : Vector3.forward) * 9f;
            if (_clock < end) return;
            _clock = 0.001f;
            _way = -_way;
        }

        public override bool Strike(Vector3 at, float radius)
        {
            if (Solved || !Near(at, Body.At, radius + Body.Size)) return false;
            if (Open && !Resting && _taken++ < PerBreath) { Body.Mood++; Wound(); }
            return true;
        }
    }

    /// <summary>
    /// The only light in the room is the thing that wants you gone. Stay in its glow or the dark bites. It coughs up
    /// embers that drift after you: swallow one and give it back. When it is hit it goes out and runs.
    /// </summary>
    public sealed class OldLampRule : BossRule
    {
        static readonly float[] Glow = { 4.4f, 3.8f, 3.3f }, Pace = { 1.7f, 2.2f, 2.7f }, Cough = { 2.6f, 2.2f, 1.8f }, Drift = { 2.5f, 2.9f, 3.3f };
        static readonly int[] Need = { 3, 4, 4 };
        const float Nerve = 0.85f, Out = 1.5f, Life = 5f, Ripe = 0.45f;
        readonly Dictionary<DivePart, float> _age = new Dictionary<DivePart, float>();
        Vector3 _to;
        float _cough, _out, _fear;

        /// <summary>How far its light reaches now. 0 while it is out.</summary>
        public float Light => _out > 0f ? 0f : Glow[Phase];

        public OldLampRule(DiveRoom room) : base(room, PartKind.Lamp, 1.15f) { _to = Around(Roll(0f, 6.28f), 2.5f); }
        protected override int Needs(int phase) => Need[phase];
        public override string Says => "stay in its light  ·  swallow an ember and give it back";
        protected override void Begin(int phase) { Clear(); _age.Clear(); _cough = -0.5f; _out = Out; _fear = 0f; Body.Size = 1.15f - phase * 0.12f; }

        protected override void Fight(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            Parts.RemoveAll(p => p.Gone && p != Body);
            _out -= dt;
            Vector3 way = _to - Body.At;
            Body.At = Vector3.MoveTowards(Body.At, _to, (_out > 0f ? 5.5f : Pace[Phase]) * dt);
            if (way.sqrMagnitude > 0.01f) Body.Facing = way.normalized;
            if (way.magnitude < 0.3f && _out <= 0f) _to = Around(Roll(0f, 6.28f), Roll(1f, 4f));
            Body.Reach = _out > 0f ? 1f : 0f;

            Vector3 gap = input.Player - Body.At;
            if (gap.magnitude < Body.Size + input.Radius) effect.Push = (gap.sqrMagnitude > 0.01f ? gap.normalized : Vector3.forward) * 8f;
            // While it is out, the dark is as blind as you are.
            bool lit = _out > -0.6f || gap.magnitude < Light;
            _fear = lit || !exposed ? Mathf.Max(0f, _fear - dt * 2f) : _fear + dt / Nerve;
            effect.Dark = Mathf.Max(Mathf.Clamp01(_fear), _out > 0f ? 0.55f : 0f);
            if (_fear >= 1f) { _fear = 0f; Hurt(ref effect, -gap); }

            if (_out <= 0f && exposed) _cough += dt;
            Body.Warn = _out > 0f ? 0f : Mathf.Clamp01((_cough - Cough[Phase] + 0.5f) / 0.5f);
            if (_cough >= Cough[Phase])
            {
                _cough = 0f;
                DivePart e = Add(PartKind.Ember, Body.At, 0.42f, true);
                e.Facing = gap.sqrMagnitude > 0.01f ? gap.normalized : Vector3.forward;
                _age[e] = 0f;
            }
            foreach (DivePart e in Parts)
            {
                if (e.Kind != PartKind.Ember) continue;
                float age = _age[e] += dt;
                Vector3 to = input.Player - e.At;
                // It turns slowly, so it can be led past you.
                if (to.sqrMagnitude > 0.01f) e.Facing = Vector3.RotateTowards(e.Facing, to.normalized, 1.6f * dt, 0f);
                e.At += e.Facing * (Drift[Phase] * dt);
                e.Warn = Mathf.Clamp01(2f - to.magnitude / 2f);
                bool touch = exposed && age > Ripe && to.magnitude < e.Size + input.Radius;
                if (touch) Hurt(ref effect, to);
                if (touch || age > Life || DivePlan.Outward(e.At, out _) > DivePlan.Wall - e.Size) e.Gone = true;
            }
        }

        public override bool Strike(Vector3 at, float radius)
        {
            if (Solved || !Near(at, Body.At, radius + Body.Size)) return false;
            if (Resting || _out > 0f) return true;
            Body.Mood++;
            _out = Out;
            _to = Body.At.magnitude > 1f ? Body.At.normalized * -3.5f : Around(Roll(0f, 6.28f), 3.5f);
            Wound();
            return true;
        }
    }
}
