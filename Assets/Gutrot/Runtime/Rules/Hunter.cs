using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// Something you left uneaten, turned and hungry. It circles, crouches with its aim locked, lunges, and is then tired.
    /// Everything it does can be seen coming. All flat: height is the meadow's business.
    /// </summary>
    public sealed class Hunter
    {
        public enum Mood { Turning, Stalking, Crouching, Lunging, Tired, Stunned }

        public const float TurnTime = 1.6f, CrouchTime = 0.74f, LungeTime = 0.55f, TiredTime = 1.5f, StunTime = 3.5f, GiveUp = 32f;
        const float Lock = 0.38f, StalkPace = 0.85f, ChasePace = 1.2f, CreepPace = 0.9f, LungePace = 3f, Lead = 0.5f;
        const int Patience = 5;

        readonly float _side, _bold;
        float _wait;
        int _missed;

        public Mood State { get; private set; }
        public float Clock { get; private set; }
        public Vector3 At, Facing = Vector3.forward;
        public bool LostInterest { get; private set; }
        /// <summary>0 to 1 while it winds up. Always show it.</summary>
        public float Warn => State == Mood.Crouching ? Mathf.Clamp01(Clock / CrouchTime) : 0f;

        /// <summary>Bold, 0 to 1, shortens the waits between jumps. The warning before a jump never gets shorter.</summary>
        public Hunter(Vector3 at, int seed, float bold = 0f)
        {
            _bold = bold;
            At = at;
            _side = seed % 2 == 0 ? 1f : -1f;
            _wait = (1.2f + seed % 7 * 0.2f) * (1f - 0.5f * bold);
        }

        float _stun = StunTime;
        /// <summary>Below 1 it circles longer before it jumps.</summary>
        public float Nerve = 1f;

        public void Stun(float seconds = StunTime) { _stun = seconds; Go(Mood.Stunned); }

        /// <summary>Speed is how fast the prey can go. It aims where the prey is heading, so running straight does not help and a sidestep does. True on the frame it bites.</summary>
        public bool Tick(float dt, float size, Vector3 prey, Vector3 velocity, float radius, float speed, bool mayJump = true)
        {
            Clock += dt;
            Vector3 to = prey - At;
            to.y = 0f;
            float far = to.magnitude;
            Vector3 toward = far > 1e-3f ? to / far : Facing;
            switch (State)
            {
                case Mood.Turning:
                    Facing = toward;
                    if (Clock > TurnTime) Go(Mood.Stalking);
                    break;
                case Mood.Stalking:
                    Clock -= dt * (1f - Nerve);
                    LostInterest = far > GiveUp + radius * 6f || _missed >= Patience;
                    float ring = radius * 3.4f + size + speed * 0.25f;
                    Vector3 way = toward * Mathf.Clamp((far - ring) / radius, -1f, 1f) + Vector3.Cross(Vector3.up, toward) * (_side * 0.7f);
                    At += Vector3.ClampMagnitude(way, 1f) * (speed * (far > ring ? ChasePace : StalkPace) * dt);
                    Facing = Vector3.Slerp(Facing, toward, 1f - Mathf.Exp(-9f * dt)).normalized;
                    if (far > ring * 1.4f) Clock = Mathf.Min(Clock, _wait * 0.5f);
                    if (Clock > _wait && mayJump) Go(Mood.Crouching);
                    break;
                case Mood.Crouching:
                    // The aim locks before the jump, so a late step aside works.
                    if (Clock < CrouchTime - Lock)
                    {
                        Vector3 going = new Vector3(velocity.x, 0f, velocity.z), aim = to + going * Lead;
                        if (aim.sqrMagnitude > 0.01f) Facing = aim.normalized;
                        // It slides along with prey that runs from it, so turning your back is no answer.
                        At += toward * (Mathf.Clamp(Vector3.Dot(going, toward), 0f, speed) * CreepPace * dt);
                    }
                    if (Clock > CrouchTime) Go(Mood.Lunging);
                    break;
                case Mood.Lunging:
                    At += Facing * (speed * LungePace * dt);
                    if (far < radius * 0.9f + size * 0.85f) { Go(Mood.Tired); return true; }
                    if (Clock > LungeTime) { _missed++; Go(Mood.Tired); }
                    break;
                case Mood.Tired:
                    if (Clock > TiredTime * (1f - 0.25f * _bold)) Go(Mood.Stalking);
                    break;
                default:
                    if (Clock > _stun) Go(Mood.Stalking);
                    break;
            }
            return false;
        }

        void Go(Mood next) { State = next; Clock = 0f; }
    }
}
