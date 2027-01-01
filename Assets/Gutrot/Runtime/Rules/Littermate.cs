using UnityEngine;

namespace Gutrot
{
    /// <summary>What became of a littermate. Saved as a number, so only add at the end.</summary>
    public enum Fate { Unmet, Kept, Eaten }

    public struct MateInput
    {
        public Vector3 Player;
        public float Radius, TopSpeed;
        /// <summary>Your light is strong enough for two.</summary>
        public bool Bright;
        public bool Swallow;
        /// <summary>You are looking inside yourself; swallowing cannot be meant for it.</summary>
        public bool Peek;
    }

    [System.Flags]
    public enum MateEvents { None = 0, Met = 1, Caught = 2, Took = 4, Refused = 8, Hid = 16, Found = 32, Giggled = 64, Lit = 128, Trusts = 256, Kept = 512, Eaten = 1024, Gift = 2048 }

    /// <summary>
    /// Another one that was raised the way you were. It finds you, plays the one game it knows, and then it trusts you.
    /// After that it is yours to keep or to eat. Everything moves on the flat; the view puts it on the ground.
    /// </summary>
    public sealed class Littermate
    {
        public enum Game { Tag, Feed, Hide, Lead }
        public enum Stage { Away, Coming, Playing, Trusting, Kept, Eaten }

        public const int Spots = 4;
        public const float Hold = 2.4f, GiftTime = 30f, Near = 11f;
        static readonly int[] Needs = { 3, 3, 3, 3 };

        public readonly Game Plays;
        public Stage Now { get; private set; } = Stage.Away;
        public Vector3 At { get; private set; }
        public Vector3 Facing { get; private set; } = Vector3.back;
        public float Speed { get; private set; }
        public float Size { get; private set; } = 0.3f;
        public int Count { get; private set; }
        public int Need => Needs[(int)Plays];
        /// <summary>Feed: the only thing it will eat next.</summary>
        public FoodKind Wants { get; private set; }
        /// <summary>Hide: where it could be, and where it is. -1 while you can see it.</summary>
        public readonly Vector3[] Places = new Vector3[Spots];
        public int Hidden { get; private set; } = -1;
        /// <summary>Lead: the next cold lantern.</summary>
        public Vector3 Goal { get; private set; }
        /// <summary>Tag: out of breath. Lead: too dark to move.</summary>
        public bool Tired { get; private set; }
        /// <summary>0 to 1 while you are eating it.</summary>
        public float Going { get; private set; }

        readonly System.Random _rng;
        float _clock, _giggle, _gift;
        bool _letGo;

        public Littermate(Game plays, int seed) { Plays = plays; _rng = new System.Random(seed * 7 + (int)plays); }

        /// <summary>One from an earlier evening, already with you.</summary>
        public static Littermate Old(Game plays, int seed, Vector3 at, float radius) =>
            new Littermate(plays, seed) { Now = Stage.Kept, At = Flat(at), Size = radius * 0.4f };

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static Vector3 In(Vector3 p) => Ground.Contain(p, 7f);
        float Roll(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        static Vector3 Way(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;

        /// <summary>It has been watching you, and now it dares.</summary>
        public void Come(Vector3 player)
        {
            if (Now != Stage.Away) return;
            player = Flat(player);
            // From the side with the most room, so it never squeezes past the edge.
            Vector3 inward = player.sqrMagnitude > 1f ? -player.normalized : Vector3.forward;
            At = In(player + Quaternion.Euler(0f, Roll(-50f, 50f), 0f) * inward * 26f);
            Now = Stage.Coming;
            _clock = 0f;
        }

        public MateEvents Tick(float dt, in MateInput input)
        {
            Vector3 you = Flat(input.Player), to = you - At;
            float d = to.magnitude;
            Vector3 dir = d > 1e-3f ? to / d : Vector3.forward;
            _clock += dt;
            Speed = 0f;
            if (Now != Stage.Away && Now != Stage.Eaten) Size = Mathf.MoveTowards(Size, input.Radius * 0.4f, dt * 0.3f);
            switch (Now)
            {
                case Stage.Coming:
                    Go(dt, dir, d > 7f + input.Radius ? input.TopSpeed * 1.15f : 0f);
                    Facing = dir;
                    if (d > 7.2f + input.Radius) return MateEvents.None;
                    Now = Stage.Playing;
                    _clock = 0f;
                    Begin(you);
                    return MateEvents.Met;
                case Stage.Playing:
                    switch (Plays)
                    {
                        case Game.Tag: return Tag(dt, input, d, dir);
                        case Game.Feed: Trail(dt, input, d, dir, 4f); return MateEvents.None;
                        case Game.Hide: return Hide(dt, input, you);
                        default: return Lead(dt, input, d, dir);
                    }
                case Stage.Trusting: return Trust(dt, input, d, dir);
                default: return MateEvents.None;
            }
        }

        void Begin(Vector3 you)
        {
            if (Plays == Game.Feed) Crave();
            if (Plays == Game.Lead) Lantern(you);
        }

        void Go(float dt, Vector3 dir, float speed)
        {
            Speed = speed;
            if (speed <= 0f) return;
            At = In(At + dir * (speed * dt));
            Facing = Vector3.Slerp(Facing, dir, 1f - Mathf.Exp(-9f * dt)).normalized;
        }

        /// <summary>Stays a little way off and looks at you.</summary>
        void Trail(float dt, in MateInput input, float d, Vector3 dir, float gap)
        {
            gap += input.Radius;
            if (d > gap + 0.6f) Go(dt, dir, Mathf.Min(input.TopSpeed * 1.25f, (d - gap) * 2.5f));
            else if (d < gap - 1.2f) Go(dt, -dir, input.TopSpeed * 0.5f);
            Facing = Vector3.Slerp(Facing, dir, 1f - Mathf.Exp(-6f * dt)).normalized;
        }

        MateEvents Tag(float dt, in MateInput input, float d, Vector3 dir)
        {
            float run = 2.5f, rest = 1.5f - Count * 0.15f;
            if (d > Near + input.Radius && !Tired)
            {
                // Too far to be fun. It waits, and comes to fetch you if you forget it.
                _clock = Mathf.Min(_clock, run * 0.5f);
                if (d > 22f) Go(dt, dir, input.TopSpeed); else Facing = Vector3.Slerp(Facing, dir, 1f - Mathf.Exp(-6f * dt)).normalized;
                return MateEvents.None;
            }
            if (_clock > (Tired ? rest : run)) { Tired = !Tired; _clock = 0f; }
            if (d < input.Radius + Size + 0.35f && Caught < 0f)
            {
                Count++;
                Caught = 1.1f;
                Tired = false;
                _clock = 0f;
                return MateEvents.Caught | Won();
            }
            Caught -= dt;
            // Away from you, and round the edge instead of into it.
            Vector3 flee = -dir, home = At.sqrMagnitude > 1f ? -At.normalized : Vector3.forward;
            float edge = Mathf.InverseLerp(Ground.Edge - 22f, Ground.Edge - 8f, At.magnitude);
            Vector3 round = Vector3.Cross(Vector3.up, home);
            if (Vector3.Dot(round, flee) < 0f) round = -round;
            flee = Vector3.Lerp(flee, (round + home * 0.45f).normalized, edge).normalized;
            Go(dt, flee, input.TopSpeed * (Caught > 0f ? 1.8f : Tired ? 0.4f : 1.1f));
            return MateEvents.None;
        }

        /// <summary>Seconds in which it cannot be touched again.</summary>
        float Caught { get; set; } = -1f;

        void Crave()
        {
            FoodKind was = Wants;
            do Wants = (FoodKind)_rng.Next(6); while (Count > 0 && Wants == was);
        }

        MateEvents Hide(float dt, in MateInput input, Vector3 you)
        {
            if (Hidden < 0)
            {
                // It runs off first, so you know it is playing.
                if (_clock < 1.4f) { Go(dt, (At - you).sqrMagnitude > 0.1f ? (At - you).normalized : Vector3.forward, input.TopSpeed * 1.2f); return MateEvents.None; }
                Scatter(you);
                return MateEvents.Hid;
            }
            if ((At - you).magnitude > 42f) { Scatter(you); return MateEvents.Hid; }
            _giggle -= dt;
            if (_giggle > 0f) return MateEvents.None;
            _giggle = 2f + Count * 0.7f;
            return MateEvents.Giggled;
        }

        void Scatter(Vector3 you)
        {
            float turn = Roll(0f, 360f);
            for (int i = 0; i < Spots; i++)
            {
                Places[i] = In(you + Way(turn + i * 90f + Roll(-22f, 22f)) * Roll(10f, 15f));
                // The edge pushes places together, so those go the other way.
                for (int j = 0, tries = 0; j < i; j++)
                    if ((Places[i] - Places[j]).magnitude < 5f && tries++ < 12) { Places[i] = In(you + Way(Roll(0f, 360f)) * Roll(9f, 20f)); j = -1; }
            }
            Hidden = _rng.Next(Spots);
            At = Places[Hidden];
            _giggle = 1.2f;
        }

        /// <summary>Somebody opened one of its hiding places.</summary>
        public MateEvents Open(int place)
        {
            if (Now != Stage.Playing || Plays != Game.Hide || place != Hidden) return MateEvents.None;
            Hidden = -1;
            _clock = 0f;
            Count++;
            return MateEvents.Found | Won();
        }

        void Lantern(Vector3 from)
        {
            Vector3 best = Vector3.zero;
            float most = -1f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = In(from + Way(Roll(0f, 360f)) * Roll(30f, 38f));
                float score = Mathf.Min(34f, (p - from).magnitude) + Roll(0f, 3f);
                if (score > most) { most = score; best = p; }
            }
            Goal = best;
        }

        MateEvents Lead(float dt, in MateInput input, float d, Vector3 dir)
        {
            Tired = !input.Bright || d > 12f + input.Radius;
            if (!Tired) { if (d > input.Radius + 1.6f) Go(dt, dir, input.TopSpeed * 0.62f); else Facing = dir; }
            if ((At - Goal).magnitude > 4f + input.Radius) return MateEvents.None;
            Count++;
            MateEvents e = MateEvents.Lit | Won();
            if (Now == Stage.Playing) Lantern(At);
            return e;
        }

        MateEvents Won()
        {
            if (Count < Need) return MateEvents.None;
            Now = Stage.Trusting;
            Tired = false;
            _clock = 0f;
            _letGo = false;
            return MateEvents.Trusts;
        }

        MateEvents Trust(float dt, in MateInput input, float d, Vector3 dir)
        {
            Trail(dt, input, d, dir, 1.6f);
            // A mouth that was already open does not count. This has to be meant.
            _letGo |= !input.Swallow && _clock > 1.5f;
            bool eating = _letGo && input.Swallow && !input.Peek && d < input.Radius + 5f;
            Going = Mathf.Clamp01(Going + (eating ? dt / Hold : -dt * 0.7f));
            if (Going < 1f) return MateEvents.None;
            Now = Stage.Eaten;
            return MateEvents.Eaten;
        }

        /// <summary>Something you spat landed next to it.</summary>
        public MateEvents Offer(FoodKind kind)
        {
            if (Now == Stage.Trusting) { Now = Stage.Kept; Going = 0f; return MateEvents.Took | MateEvents.Kept; }
            if (Now != Stage.Playing || Plays != Game.Feed) return MateEvents.None;
            if (kind != Wants) return MateEvents.Refused;
            Count++;
            MateEvents e = MateEvents.Took | Won();
            if (Now == Stage.Playing) Crave();
            return e;
        }

        /// <summary>It is with you. Shy is 1 when nobody saw you eat another, and more when they did.</summary>
        public MateEvents Follow(float dt, in MateInput input, int place, float shy, bool missing)
        {
            Size = Mathf.MoveTowards(Size, input.Radius * 0.4f, dt * 0.3f);
            Vector3 spot = In(Flat(input.Player) + Way(45f + place * 90f) * ((input.Radius + 1.6f) * shy)), to = spot - At;
            float d = to.magnitude;
            Speed = 0f;
            if (d > 30f) At = spot;
            else if (d > 0.9f) Go(dt, to / d, Mathf.Min(input.TopSpeed * 1.35f, d * 2f));
            _gift = missing ? _gift + dt : Mathf.Min(_gift, GiftTime * 0.5f);
            if (_gift < GiftTime * shy) return MateEvents.None;
            _gift = 0f;
            return MateEvents.Gift;
        }
    }
}
