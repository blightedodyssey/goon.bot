using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// LISTEN, then answer. Bells sing a short tune, and a bell booms when it rings. Then it is quiet: touch the bells, or
    /// spit at them, in the same order. A wrong one booms in your face. Warn is the bell drawing breath, Mood counts its
    /// rings, Reach 1 is at peace.
    /// </summary>
    public sealed class TidebellRule : RoomRule
    {
        static readonly float[] Gap = { 0.8f, 0.7f, 0.62f, 0.55f }, Silence = { 4.5f, 4f, 3.6f, 3.2f };
        static readonly int[] Length = { 3, 3, 4, 4 };
        static readonly int[][] Corners = { new[] { 0, 2, 4 }, new[] { 0, 2, 4 }, new[] { 0, 1, 3, 4 }, new[] { 0, 1, 3, 4 } };
        public const float Boom = 2.6f;
        const float Out = 4.2f, Breath = 0.7f;

        readonly int[] _song;
        readonly bool[] _touching;
        float _clock;
        int _note, _said;
        bool _quiet, _done;

        public override bool Solved => _done;
        /// <summary>The bell to answer with, or -1 while they sing.</summary>
        public int Next => _quiet && !_done ? _song[_said] : -1;
        /// <summary>Seconds of quiet left, 0 while they sing.</summary>
        public float Quiet => _quiet ? Silence[Tier] - _clock : 0f;

        public TidebellRule(DiveRoom room) : base(room)
        {
            foreach (int c in Corners[Tier]) Add(PartKind.Bell, Around((30f + c * 60f) * Mathf.Deg2Rad, Out), 0.9f);
            _touching = new bool[Parts.Count];
            _song = new int[Length[Tier]];
            // Never the same bell twice in a row, so every note is a new place.
            for (int i = 0; i < _song.Length; i++) _song[i] = i == 0 ? Rng.Next(Parts.Count) : (_song[i - 1] + 1 + Rng.Next(Parts.Count - 1)) % Parts.Count;
            _clock = -Roll(0f, 2f);
        }

        public override void Enter(Vector3 at) { if (!_done) Sing(); }

        void Sing() { _clock = -Breath; _note = _said = 0; _quiet = false; foreach (DivePart b in Parts) b.Warn = 0f; }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            int touched = -1;
            for (int i = 0; i < Parts.Count; i++)
            {
                Vector3 gap = input.Player - Parts[i].At;
                if (gap.sqrMagnitude > 0.01f) Parts[i].Facing = gap.normalized;
                bool touch = exposed && gap.magnitude < Parts[i].Size + input.Radius;
                if (touch) effect.Push = gap.normalized * 6f;
                if (touch && !_touching[i]) touched = i;
                // It pushes you off. Bouncing back against it is not a second touch.
                _touching[i] = touch || _touching[i] && gap.magnitude < Parts[i].Size + input.Radius + 0.8f;
            }
            if (_done) return;
            _clock += dt;
            if (_quiet)
            {
                if (touched >= 0) Answer(touched);
                if (_wrong >= 0) { Ring(_wrong, input, exposed, ref effect); _wrong = -1; Sing(); return; }
                if (_clock > Silence[Tier]) Sing();
                return;
            }
            if (_clock < 0f) return;
            DivePart bell = Parts[_song[_note]];
            bell.Warn = Mathf.Clamp01(0.01f + _clock / Gap[Tier]);
            if (_clock < Gap[Tier]) return;
            Ring(_song[_note], input, exposed, ref effect);
            _clock = 0f;
            if (++_note == _song.Length) _quiet = true;
        }

        int _wrong = -1;

        void Ring(int i, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            DivePart b = Parts[i];
            b.Warn = 0f;
            b.Mood++;
            if (exposed && Near(input.Player, b.At, Boom + input.Radius)) Hurt(ref effect, input.Player - b.At);
        }

        void Answer(int i)
        {
            if (i != _song[_said]) { _wrong = i; return; }
            Parts[i].Mood++;
            _clock = 0f;
            if (++_said < _song.Length) return;
            _done = true;
            Gift = 1;
            foreach (DivePart b in Parts) b.Reach = 1f;
        }

        public override bool Strike(Vector3 at, float radius)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                if (!Near(at, Parts[i].At, radius + Parts[i].Size)) continue;
                if (_quiet && !_done) Answer(i);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// SWALLOW, then hurry. Sneezels waddle after you and go off when they are close. Swallow one and it goes off inside you
    /// instead, unless you spit it out first. Spit them at the crusts on the walls. Crust Reach 1 is broken.
    /// </summary>
    public sealed class SneezelRule : RoomRule
    {
        static readonly float[] Walk = { 2.3f, 2.6f, 2.9f, 3.2f }, Swell = { 1.15f, 1f, 0.9f, 0.8f }, Hold = { 4f, 3.4f, 3f, 2.6f };
        static readonly int[] Crusts = { 2, 3, 3, 3 }, Most = { 2, 2, 3, 3 };
        public const float Blast = 2.3f;
        const float Shy = 2.3f, Back = 3f;

        readonly int _crusts;
        readonly float[] _away;
        float _fuse;

        public override bool Solved
        {
            get { for (int i = 0; i < _crusts; i++) if (Parts[i].Reach < 1f) return false; return true; }
        }

        public SneezelRule(DiveRoom room) : base(room)
        {
            _crusts = Crusts[Tier];
            int turn = Rng.Next(6);
            for (int i = 0; i < _crusts; i++)
            {
                DivePart crust = Add(PartKind.Crust, Around((30f + (turn + i * (6 / _crusts)) * 60f) * Mathf.Deg2Rad, 6.3f), 1f);
                crust.Facing = -crust.At.normalized;
            }
            _away = new float[Most[Tier]];
            for (int i = 0; i < _away.Length; i++) Add(PartKind.Fizz, Around(i * 6.2832f / _away.Length + turn, 1.6f), 0.5f, true);
        }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            if (Fuse > 0f)
            {
                _fuse += dt;
                Fuse = Mathf.Clamp01(0.01f + _fuse / Hold[Tier]);
                if (_fuse >= Hold[Tier])
                {
                    Spat(false);
                    Spill = true;
                    Hurt(ref effect, -input.Facing);
                }
            }
            for (int i = 0; i < _away.Length; i++)
            {
                DivePart f = Parts[_crusts + i];
                _away[i] -= dt;
                if (Solved) { f.Gone = true; continue; }
                if (f.Gone)
                {
                    if (_away[i] > 0f || !input.Inside) continue;
                    f.Gone = false;
                    f.Warn = 0f;
                    // Never on top of you.
                    f.At = input.Player.magnitude > 3.5f ? Vector3.zero : -input.Player.normalized * 3.5f;
                }
                if (!input.Inside) { f.Warn = 0f; continue; }
                Vector3 to = input.Player - f.At;
                f.Facing = to.sqrMagnitude > 0.01f ? to.normalized : f.Facing;
                if (!exposed) { f.Warn = Mathf.Max(0f, f.Warn - dt); continue; }
                if (f.Warn <= 0f && to.magnitude > Shy) { f.At = Within(f.At + f.Facing * (Walk[Tier] * dt), DivePlan.Wall - 0.6f); continue; }
                f.Warn = Mathf.Clamp01(f.Warn + dt / Swell[Tier]);
                if (to.magnitude > 1.2f) f.At = Within(f.At + f.Facing * (Walk[Tier] * 1.3f * dt), DivePlan.Wall - 0.6f);
                if (f.Warn < 1f) continue;
                f.Mood++;
                if (to.magnitude < Blast + input.Radius) Hurt(ref effect, to);
                Lose(i);
            }
        }

        void Lose(int i) { Parts[_crusts + i].Gone = true; _away[i] = Back; }

        protected override void Eaten(DivePart part)
        {
            Lose(Parts.IndexOf(part) - _crusts);
            if (Fuse > 0f) return;
            _fuse = 0f;
            Fuse = 0.01f;
        }

        public override void Spat(bool another) { _fuse = 0f; Fuse = another ? 0.01f : 0f; }

        public override bool Strike(Vector3 at, float radius)
        {
            for (int i = 0; i < _crusts; i++)
            {
                if (Parts[i].Reach >= 1f || !Near(at, Parts[i].At, radius + Parts[i].Size + 0.3f)) continue;
                Parts[i].Reach += 0.5f;
                if (Solved) Gift = 1;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// STOP. Moths come for you while you move and forget you while you are still. Swallow the three motes they guard.
    /// Spit at a moth to daze it. Moth Reach 1 is dazed or asleep, Warn is how close it is.
    /// </summary>
    public sealed class HushmothRule : RoomRule
    {
        static readonly float[] Fly = { 3.6f, 4.1f, 4.6f, 5.1f };
        static readonly int[] Moths = { 3, 3, 4, 5 };
        const float Hear = 1.4f, Startle = 0.14f, Forget = 0.45f, Homeward = 3.2f, Daze = 4f;
        public const int Motes = 3;

        readonly int _moths;
        readonly Vector3[] _perch;
        readonly float[] _daze;
        float _moving, _still;
        int _left = Motes;

        public override bool Solved => _left == 0;
        /// <summary>They are after you right now.</summary>
        public bool Awake => _moving > Startle;
        /// <summary>How long you have been quiet.</summary>
        public float Still => _still;
        public Vector3 PerchOf(DivePart moth) => _perch[Parts.IndexOf(moth)];

        public HushmothRule(DiveRoom room) : base(room)
        {
            _moths = Moths[Tier];
            _perch = new Vector3[_moths];
            _daze = new float[_moths];
            int turn = Rng.Next(6);
            for (int i = 0; i < _moths; i++)
            {
                _perch[i] = Around((30f + (turn + i * 6 / _moths) * 60f) * Mathf.Deg2Rad, 5.8f);
                Add(PartKind.Moth, _perch[i], 0.5f).Facing = -_perch[i].normalized;
            }
            for (int i = 0; i < Motes; i++) Add(PartKind.Mote, Around((turn + i * 2 + 1) * 60f * Mathf.Deg2Rad, 5.1f), 0.35f, true);
        }

        public override void Enter(Vector3 at) { _moving = 0f; }

        protected override void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect)
        {
            // Breathing in is as loud as running.
            bool loud = exposed && (input.Inhaling || input.Velocity.sqrMagnitude > Hear * Hear);
            _moving = loud ? _moving + dt : Mathf.Max(0f, Mathf.Min(_moving, Startle) - dt);
            _still = loud ? 0f : _still + dt;
            for (int i = 0; i < _moths; i++)
            {
                DivePart m = Parts[i];
                _daze[i] -= dt;
                m.Reach = Solved || _daze[i] > 0f ? 1f : 0f;
                Vector3 to = input.Player - m.At, home = _perch[i] - m.At;
                m.Warn = Solved || !exposed ? 0f : Mathf.Clamp01(1.6f - to.magnitude / 3f);
                if (_daze[i] > 0f) continue;
                if (!Solved && loud && Awake)
                {
                    m.Facing = to.normalized;
                    m.At = Within(m.At + m.Facing * (Fly[Tier] * dt), DivePlan.Wall - 0.5f);
                }
                else if (_still > Forget && home.sqrMagnitude > 0.01f)
                {
                    m.Facing = home.normalized;
                    m.At += Vector3.ClampMagnitude(home, Homeward * dt);
                }
                // At home it watches you.
                if (home.sqrMagnitude <= 0.01f && to.sqrMagnitude > 0.01f) m.Facing = to.normalized;
                if (Solved || !exposed || !Near(input.Player, m.At, m.Size + input.Radius)) continue;
                Hurt(ref effect, to);
                _daze[i] = 1.5f;
            }
        }

        protected override void Eaten(DivePart part)
        {
            part.Gone = true;
            if (--_left == 0) Gift = 1;
        }

        public override bool Strike(Vector3 at, float radius)
        {
            if (Solved) return false;
            for (int i = 0; i < _moths; i++)
            {
                if (_daze[i] > 0f || !Near(at, Parts[i].At, radius + Parts[i].Size + 0.2f)) continue;
                _daze[i] = Daze;
                return true;
            }
            return false;
        }
    }

    /// <summary>How a careful player crosses these rooms, for the test bots. Solve says whether to stay and finish them.</summary>
    public static class GuestBrain
    {
        public static bool Think(RoomRule rule, DiveRun run, Vector3 me, bool solve, ref DiveControls c)
        {
            switch (rule)
            {
                case TidebellRule t: Bells(t, run, me, solve, ref c); return true;
                case SneezelRule s: Sneezels(s, run, me, ref c); return true;
                case HushmothRule h: Moths(h, run, me, solve, ref c); return true;
            }
            return false;
        }

        static void Bells(TidebellRule rule, DiveRun run, Vector3 me, bool solve, ref DiveControls c)
        {
            if (rule.Solved) { Around(rule, me, -1, ref c); return; }
            bool inDoor = DivePlan.Outward(me, out _) > RoomRule.Threshold + 0.1f;
            if (rule.Next < 0)
            {
                // Singing. The middle and the doorways are out of reach of every boom.
                if (!inDoor) c.Move = Vector3.ClampMagnitude(-me, 1f);
                else c.Move = Vector3.zero;
                return;
            }
            if (!solve)
            {
                if (rule.Quiet < 1.3f) c.Move = inDoor ? Vector3.zero : Vector3.ClampMagnitude(-me, 1f);
                Around(rule, me, -1, ref c);
                return;
            }
            Vector3 to = rule.Parts[rule.Next].At - me;
            c.Aim = to;
            c.Move = to.normalized;
            Around(rule, me, rule.Next, ref c);
        }

        /// <summary>Walks round every bell but one.</summary>
        static void Around(RoomRule rule, Vector3 me, int but, ref DiveControls c)
        {
            for (int i = 0; i < rule.Parts.Count; i++)
            {
                if (i == but) continue;
                Vector3 off = me - rule.Parts[i].At;
                float clear = rule.Parts[i].Size + DiveRun.Radius + 0.45f;
                if (off.magnitude > clear + 0.4f || Vector3.Dot(c.Move, off) >= 0f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, off).normalized;
                if (Vector3.Dot(side, c.Move) < 0f) side = -side;
                c.Move = (side + off.normalized * 0.4f).normalized;
            }
        }

        static void Sneezels(SneezelRule rule, DiveRun run, Vector3 me, ref DiveControls c)
        {
            if (rule.Solved) return;
            DivePart crust = Closest(rule, PartKind.Crust, me), fizz = Closest(rule, PartKind.Fizz, me);
            if (run.Held.Count > 0 && crust != null)
            {
                c.Aim = crust.At - me;
                c.Move = c.Aim.magnitude > 6f ? c.Aim.normalized : Vector3.zero;
                c.Spit = run.Shots.Count == 0;
                return;
            }
            if (DivePlan.Outward(me, out _) > RoomRule.Threshold) { c.Move = -me.normalized; }
            if (fizz == null) { c.Move = Vector3.ClampMagnitude(-me, 1f); return; }
            c.Aim = fizz.At - me;
            c.Swallow = c.Aim.magnitude < 5f;
            c.Move = c.Aim.magnitude > 4.5f ? c.Aim.normalized : -c.Aim.normalized * 0.3f;
        }

        static void Moths(HushmothRule rule, DiveRun run, Vector3 me, bool solve, ref DiveControls c)
        {
            if (rule.Solved) return;
            DivePart mote = Closest(rule, PartKind.Mote, me);
            if (solve && mote != null)
            {
                c.Aim = mote.At - me;
                c.Move = c.Aim.normalized;
                c.Swallow = c.Aim.magnitude < 3.4f;
                if (c.Aim.magnitude < 1.1f) c.Move = Vector3.zero;
            }
            // Go in bursts: stop before one can reach you, and wait until they are back or well away.
            bool going = run.Velocity.magnitude > 1f;
            foreach (DivePart m in rule.Parts)
            {
                if (m.Kind != PartKind.Moth || m.Reach >= 1f) continue;
                Vector3 to = m.At - me;
                bool home = (m.At - rule.PerchOf(m)).magnitude < 0.4f;
                float closing = Mathf.Max(0f, Vector3.Dot(going ? run.Velocity : c.Move * DiveRun.Speed, to.normalized)) + 4.5f;
                if (to.magnitude < (going ? 1.3f + closing * 0.2f : home ? rule.Still > 2f ? 0f : 2f : 3.4f)) { c.Move = Vector3.zero; c.Swallow = false; }
            }
        }

        static DivePart Closest(RoomRule rule, PartKind kind, Vector3 me)
        {
            DivePart best = null;
            foreach (DivePart p in rule.Parts)
                if (p.Kind == kind && !p.Gone && !(kind == PartKind.Crust && p.Reach >= 1f) && (best == null || (p.At - me).sqrMagnitude < (best.At - me).sqrMagnitude)) best = p;
            return best;
        }
    }
}
