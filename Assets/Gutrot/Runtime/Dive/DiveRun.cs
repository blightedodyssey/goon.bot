using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    public struct DiveControls
    {
        /// <summary>World directions. Move may be shorter than 1. A zero Aim keeps facing the same way.</summary>
        public Vector3 Move, Aim;
        /// <summary>Held, and pressed this frame.</summary>
        public bool Swallow, Spit;
    }

    [Flags]
    public enum DiveEvents { None = 0, Opened = 1, Ate = 2, Closed = 4, Spat = 8, Struck = 16, Hurt = 32, Entered = 64, Won = 128, Blocked = 256 }

    public sealed class DiveShot { public Vector3 At, Velocity; public FoodKind Kind; public float Left = 1f; }

    /// <summary>One visit to the belly: the small orb, what is in its mouth, and every room it can see into.</summary>
    public sealed class DiveRun
    {
        public const float Radius = 0.6f, Speed = 7f, ShotSpeed = 17f, ShotRadius = 0.35f, GoalReach = 1.6f;
        public const int MaxPetals = 7, MaxHeld = 3;
        public const float HeartFall = 0.9f;
        const float Mercy = 1.3f, Landing = 2f, Knock = 11f;

        readonly RoomRule[] _rules;
        readonly List<FoodKind> _held = new List<FoodKind>();
        readonly List<DiveShot> _shots = new List<DiveShot>();
        Vector3 _walk, _knock;
        float _spitWish, _heartFree;
        /// <summary>A spit was asked for and goes off as soon as the mouth is shut.</summary>
        public bool SpitPending => _spitWish > 0f && _held.Count > 0;

        public readonly DivePlan Plan;
        public readonly Swallow Mouth = new Swallow();
        public Vector3 Position { get; private set; }
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public Vector3 Velocity => _walk + _knock;
        public DiveRoom Room { get; private set; }
        public int Petals { get; private set; } = MaxPetals;
        /// <summary>Seconds left in which nothing can hurt.</summary>
        public float Safe { get; private set; } = Landing;
        public float Dark { get; private set; }
        public bool Won { get; private set; }
        public int Hits { get; private set; }
        /// <summary>What is in the mouth. The last one is spat first.</summary>
        public IReadOnlyList<FoodKind> Held => _held;
        public IReadOnlyList<DiveShot> Shots => _shots;
        public RoomRule RuleOf(DiveRoom room) => _rules[room.Index];

        readonly PowerSet _powers;
        /// <summary>Hits the barbs will still take for you.</summary>
        public int Shields { get; private set; }

        public DiveRun(DivePlan plan, PowerSet powers = null)
        {
            Plan = plan;
            _powers = powers ?? new PowerSet();
            Shields = _powers.Shields;
            _rules = Array.ConvertAll(plan.Rooms, RoomRule.For);
            foreach (RoomRule r in _rules) r.Powers = _powers;
            Position = plan.StartPoint;
            Room = plan.Start;
            RuleOf(Room).Enter(Position - Room.Centre);
        }

        public DiveEvents Tick(float dt, in DiveControls c)
        {
            dt = Mathf.Min(dt, 0.05f);
            var events = DiveEvents.None;
            if (Won) return events;
            Safe = Mathf.Max(0f, Safe - dt);
            if (c.Aim.sqrMagnitude > 1e-4f) Facing = new Vector3(c.Aim.x, 0f, c.Aim.z).normalized;

            RoomRule here = RuleOf(Room);
            DivePart bite = here.InMouth(Position - Room.Centre, Facing, Radius * _powers.Breath);
            // A spit asked for in the middle of a gulp closes the mouth and goes off as soon as it can.
            _spitWish = c.Spit ? 0.5f : _spitWish - dt;
            switch (Mouth.Tick(dt, c.Swallow && _spitWish <= 0f, bite != null))
            {
                case MouthEvent.Opened: events |= DiveEvents.Opened; break;
                case MouthEvent.Bit:
                    here.Eat(bite);
                    // A full mouth never refuses: the oldest bite goes down for good.
                    if (_held.Count == MaxHeld) _held.RemoveAt(0);
                    _held.Add(Room.Behaves);
                    events |= DiveEvents.Ate;
                    break;
                case MouthEvent.ClosedFull:
                case MouthEvent.ClosedEmpty: events |= DiveEvents.Closed; break;
            }
            if (_spitWish > 0f && _held.Count > 0 && !Mouth.Inhaling)
            {
                _spitWish = 0f;
                _shots.Add(new DiveShot { At = Position, Velocity = Facing * ShotSpeed, Kind = _held[_held.Count - 1] });
                _held.RemoveAt(_held.Count - 1);
                here.Spat(_held.Contains(here.Room.Behaves));
                events |= DiveEvents.Spat;
            }
            events |= FlyShots(dt);

            RoomEffect effect = here.Tick(dt * _powers.Slow, Input(Room, true));
            // Neighbours keep their beat, so a room can be read from its doorway.
            foreach (Doorway d in Room.Doors) _rules[d.To].Tick(dt * _powers.Slow, Input(Plan.Rooms[d.To], false));
            Petals = Mathf.Min(MaxPetals, Petals + here.Gift);
            here.Gift = 0;
            if (here.Spill) { _held.RemoveAll(k => k == here.Room.Behaves); here.Spill = false; }
            Dark = effect.Dark;
            if (effect.Hit && Safe <= 0f && Shields > 0)
            {
                Shields--;
                Safe = Mercy;
                _knock = effect.Away * (Knock * 0.5f);
                events |= DiveEvents.Blocked;
            }
            else if (effect.Hit && Safe <= 0f)
            {
                Hits++;
                Petals = Mathf.Max(0, Petals - 1);
                Safe = Mercy;
                _knock = effect.Away * Knock;
                _walk = Vector3.zero;
                events |= DiveEvents.Hurt;
            }

            Vector3 wish = Vector3.ClampMagnitude(new Vector3(c.Move.x, 0f, c.Move.z), 1f) * (Speed * _powers.Speed * (_powers.Speed > 1f ? 1f : effect.Pace));
            _walk = Vector3.Lerp(_walk, wish, 1f - Mathf.Exp(-14f * dt));
            _knock *= Mathf.Exp(-6f * dt);
            Position = Plan.Resolve(Position, Position + (_walk + _knock + effect.Push) * dt, Radius);

            DiveRoom now = Plan.RoomAt(Position);
            if (now != Room)
            {
                // It only fizzes in the room it came from.
                if (here.Fuse > 0f) { _held.RemoveAll(k => k == here.Room.Behaves); here.Spat(false); }
                Room = now;
                RuleOf(now).Enter(Position - now.Centre);
                events |= DiveEvents.Entered;
            }
            // The heart has to come down first, and you have to swallow it.
            if (RuleOf(Plan.Heart).Solved) _heartFree += dt;
            if (_heartFree > HeartFall && Mouth.CanBite && Room.IsHeart && (Position - Plan.Goal).magnitude < GoalReach)
            {
                Won = true;
                events |= DiveEvents.Won;
            }
            return events;
        }

        DiveEvents FlyShots(float dt)
        {
            var events = DiveEvents.None;
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                DiveShot s = _shots[i];
                s.Left -= dt;
                // Half steps: at the slowest frame a whole one could jump past a cap.
                for (int half = 0; half < 2 && s.Left > 0f; half++)
                {
                    s.At += s.Velocity * (dt * 0.5f);
                    if (!Plan.Walkable(s.At, ShotRadius)) { s.Left = 0f; break; }
                    DiveRoom room = Plan.RoomAt(s.At);
                    if (!RuleOf(room).Strike(s.At - room.Centre, ShotRadius)) continue;
                    s.Left = 0f;
                    events |= DiveEvents.Struck;
                }
                if (s.Left <= 0f) _shots.RemoveAt(i);
            }
            return events;
        }

        DiveInput Input(DiveRoom room, bool inside) => new DiveInput
        {
            Player = Position - room.Centre, Velocity = Velocity, Facing = Facing, Radius = Radius,
            Inside = inside, Inhaling = inside && Mouth.CanBite
        };
    }
}
