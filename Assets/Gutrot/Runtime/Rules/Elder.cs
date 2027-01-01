using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// The one who raised you. It throws, rolls and breathes in, always in an order you can learn. All flat, like the hunters.
    /// </summary>
    public sealed class Elder
    {
        public enum Mood { Resting, Throwing, Aiming, Rolling, Tired, Breathing, Fallen }

        /// <summary>Something it threw, on its way to a spot you can see.</summary>
        public sealed class Gob { public Vector3 From, To; public float Clock; }

        public const float Size = 4.5f, MaxHealth = 40f, Flight = 1.15f, Splash = 1.5f, BreathTime = 4.2f, Range = 24f, Half = 38f, Windup = 1.1f;
        const float Lock = 0.5f, RollTime = 0.85f, RollPace = 2.9f, Gap = 0.42f, Room = 13f;
        static readonly float[] Aim = { 1.15f, 1f, 0.85f }, Rest = { 1.3f, 0.9f, 0.55f };
        static readonly int[] Count = { 3, 5, 7 };
        static readonly string[] Turns = { "TRB", "TRRB", "TRTRRB" };

        readonly System.Random _rng;
        int _turn = -1, _thrown, _choked;

        public Mood State { get; private set; }
        public float Clock { get; private set; }
        public Vector3 At, Facing = Vector3.back;
        public float Health { get; private set; } = MaxHealth;
        public int Phase => Health > MaxHealth * 0.66f ? 0 : Health > MaxHealth * 0.33f ? 1 : 2;
        public readonly List<Gob> Gobs = new List<Gob>();

        /// <summary>What happened in the last tick.</summary>
        public Gob Threw { get; private set; }
        public int Bite { get; private set; }
        public Vector3 BiteFrom { get; private set; }

        public bool MouthOpen => State == Mood.Breathing && Clock > Windup;
        public float Warn => State == Mood.Aiming ? Mathf.Clamp01(Clock / Aim[Phase]) : State == Mood.Breathing ? Mathf.Clamp01(Clock / Windup) : 0f;

        public Elder(int seed) { _rng = new System.Random(seed); }

        public void Tick(float dt, Vector3 prey, Vector3 velocity, float radius, float speed)
        {
            Clock += dt;
            Threw = null;
            Bite = 0;
            Vector3 to = Flat(prey - At);
            float far = to.magnitude;
            Vector3 toward = far > 1e-3f ? to / far : Facing;

            for (int i = Gobs.Count - 1; i >= 0; i--)
            {
                Gob g = Gobs[i];
                g.Clock += dt;
                if (g.Clock < Flight) continue;
                Gobs.RemoveAt(i);
                if (State != Mood.Fallen && Flat(prey - g.To).magnitude < Splash + radius * 0.5f) Hurt(1, g.To);
            }

            switch (State)
            {
                case Mood.Resting:
                    Face(toward, 4f, dt);
                    if (Clock > Rest[Phase]) Next();
                    break;
                case Mood.Throwing:
                    Face(toward, 5f, dt);
                    if (_thrown < Count[Phase] && Clock > 0.5f + _thrown * Gap)
                    {
                        // Some lead you and some land beside you, so neither standing still nor running straight is safe.
                        Vector3 spread = Quaternion.Euler(0f, (float)_rng.NextDouble() * 360f, 0f) * Vector3.forward * (_thrown % 2 == 0 ? 0.6f : 3.2f);
                        Threw = new Gob { From = At, To = Ground.Contain(Flat(prey) + Flat(velocity) * (Flight * 0.75f) + spread, 2f) };
                        Gobs.Add(Threw);
                        _thrown++;
                    }
                    if (Clock > 1.1f + Count[Phase] * Gap) Go(Mood.Resting);
                    break;
                case Mood.Aiming:
                    if (Clock < Aim[Phase] - Lock)
                    {
                        Face(Flat(to + velocity * 0.3f).normalized, 12f, dt);
                        BackOff();
                    }
                    if (Clock > Aim[Phase]) Go(Mood.Rolling);
                    break;
                case Mood.Rolling:
                    At = Ground.Contain(At + Facing * (speed * RollPace * dt), Size);
                    if (far < Touch(radius)) { Hurt(2, At); Go(Mood.Tired); }
                    else if (Clock > RollTime) Go(Mood.Tired);
                    break;
                case Mood.Tired:
                    if (Clock > 1f + _choked * 0.5f) { _choked = 0; Go(Mood.Resting); }
                    break;
                case Mood.Breathing:
                    Face(toward, MouthOpen ? 0.55f : 6f, dt);
                    if (!MouthOpen) BackOff();
                    if (MouthOpen && far < Touch(radius) && Ahead(toward)) { Hurt(2, At); Go(Mood.Tired); }
                    else if (Clock > BreathTime || _choked >= 4) Go(Mood.Tired);
                    break;
            }

            // It always makes room first, so you never meet an attack at arm's length.
            void BackOff() { if (far < Room) At = Ground.Contain(At - toward * Mathf.Min(speed * 1.3f * dt, Room - far), Size); }
        }

        public static float Touch(float radius) => Size * 0.85f + radius;

        /// <summary>How fast the breath drags something at this place. Stepping out of the cone ends it.</summary>
        public Vector3 Pull(Vector3 prey, float speed)
        {
            Vector3 to = Flat(prey - At);
            if (!MouthOpen || to.magnitude > Range || !Ahead(to.normalized)) return Vector3.zero;
            return -to.normalized * (speed * Mathf.Lerp(0.95f, 0.5f, to.magnitude / Range));
        }

        /// <summary>Your spit arrived. Returns true if it went down the open mouth, which hurts three times as much.</summary>
        public bool Hit(Vector3 from)
        {
            if (State == Mood.Fallen) return false;
            bool mouth = MouthOpen && Ahead(Flat(from - At).normalized);
            Health -= mouth ? 3f : 1f;
            if (mouth) _choked++;
            if (Health <= 0f) { Health = 0f; Gobs.Clear(); Go(Mood.Fallen); }
            return mouth;
        }

        bool Ahead(Vector3 dir) => Vector3.Dot(dir, Facing) > Mathf.Cos(Half * Mathf.Deg2Rad);

        void Hurt(int petals, Vector3 from) { if (petals > Bite) { Bite = petals; BiteFrom = from; } }

        void Next()
        {
            string turns = Turns[Phase];
            char c = turns[++_turn % turns.Length];
            Go(c == 'T' ? Mood.Throwing : c == 'R' ? Mood.Aiming : Mood.Breathing);
        }

        void Go(Mood next) { State = next; Clock = 0f; if (next == Mood.Throwing) _thrown = 0; }
        void Face(Vector3 dir, float quick, float dt) { if (dir.sqrMagnitude > 0.01f) Facing = Vector3.Slerp(Facing, dir, 1f - Mathf.Exp(-quick * dt)).normalized; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
