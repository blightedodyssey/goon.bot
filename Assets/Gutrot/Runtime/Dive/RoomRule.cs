using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    public enum PartKind { Cap, Puff, Stone, Pool, Twin, Jaw, Vine, Bud, Grub, Tooth, Chip, Fang, Drop, Wave, Bead, Maw, Arm, Lamp, Ember, Bell, Fizz, Crust, Moth, Mote }

    /// <summary>One moving thing in a room. Positions are relative to the room's centre, in world units.</summary>
    public sealed class DivePart
    {
        public PartKind Kind;
        public Vector3 At, Facing = Vector3.forward;
        public float Size;
        /// <summary>0 is open, asleep or whole. 1 is shut, across or spent. Each rule says which.</summary>
        public float Reach;
        /// <summary>Rises from 0 to 1 just before the part can hurt. Always show it.</summary>
        public float Warn;
        public bool Edible, Gone;
        /// <summary>For the old ones: 2 is a tooth stuck in the wall, and for the others it counts the hits.</summary>
        public int Mood;
    }

    public struct DiveInput
    {
        /// <summary>Relative to the room's centre.</summary>
        public Vector3 Player, Velocity, Facing;
        public float Radius;
        /// <summary>False for a neighbouring room that only keeps its beat so it can be read from the doorway.</summary>
        public bool Inside, Inhaling;
    }

    public struct RoomEffect
    {
        public bool Hit;
        /// <summary>Direction to be knocked in, when hit.</summary>
        public Vector3 Away;
        /// <summary>Harmless shove, in units per second.</summary>
        public Vector3 Push;
        /// <summary>Speed multiplier.</summary>
        public float Pace;
        /// <summary>0 is lit, 1 is when the dark bites.</summary>
        public float Dark;
    }

    /// <summary>How one room behaves. Doorways are safe in every room, so the player can always stop there and look.</summary>
    public abstract class RoomRule
    {
        public const float Threshold = 6.75f;
        const float BreathReach = 4.5f, BreathPull = 7f;

        public readonly List<DivePart> Parts = new List<DivePart>();
        public readonly DiveRoom Room;
        protected readonly int Tier;
        /// <summary>What the visitor brought. Set by DiveRun.</summary>
        public PowerSet Powers = new PowerSet();
        protected readonly System.Random Rng;

        protected RoomRule(DiveRoom room)
        {
            Room = room;
            Tier = Mathf.Clamp(room.Level, 1, 4) - 1;
            Rng = new System.Random(room.Seed);
        }

        public static RoomRule For(DiveRoom room)
        {
            if (room.IsHeart && room.Boss) return BossRule.For(room);
            switch (room.Behaves)
            {
                case FoodKind.Puffcap: return new PuffcapRule(room);
                case FoodKind.Pebblet: return new PebbletRule(room);
                case FoodKind.Dewbead: return new DewbeadRule(room);
                case FoodKind.Ribcurl: return new RibcurlRule(room);
                case FoodKind.Thornbud: return new ThornbudRule(room);
                case FoodKind.Glowgrub: return new GlowgrubRule(room);
                case FoodKind.Tidebell: return new TidebellRule(room);
                case FoodKind.Sneezel: return new SneezelRule(room);
                case FoodKind.Hushmoth: return new HushmothRule(room);
                default: return new OldToothRule(room);
            }
        }

        /// <summary>True once the room is beaten for good. Rooms that are only crossed never are.</summary>
        public virtual bool Solved => false;
        /// <summary>Petals this room gives you, until DiveRun hands them over.</summary>
        public int Gift;
        /// <summary>0 when nothing in you is about to go off, up to 1 when it does.</summary>
        public float Fuse { get; protected set; }
        /// <summary>What you hold from here is gone. DiveRun takes it out.</summary>
        public bool Spill;
        /// <summary>You spat here, at anything. Another is true while you still hold one from this room.</summary>
        public virtual void Spat(bool another) { }
        public virtual void Enter(Vector3 at) { }
        /// <summary>Something spat landed here. True if the room took it.</summary>
        public virtual bool Strike(Vector3 at, float radius) => false;
        protected virtual void Eaten(DivePart part) { part.Gone = true; }
        protected abstract void Step(float dt, in DiveInput input, bool exposed, ref RoomEffect effect);

        public RoomEffect Tick(float dt, in DiveInput input)
        {
            if (input.Inside && input.Inhaling)
                foreach (DivePart p in Parts)
                {
                    Vector3 to = input.Player - p.At;
                    if (!p.Edible || p.Gone || to.magnitude > BreathReach * Powers.Breath || Vector3.Dot(-to, input.Facing) <= 0f) continue;
                    p.At += Vector3.ClampMagnitude(to, BreathPull * Powers.Breath * dt);
                }
            var effect = new RoomEffect { Pace = 1f };
            Step(dt, input, input.Inside && DivePlan.Outward(input.Player, out _) < Threshold, ref effect);
            return effect;
        }

        public DivePart InMouth(Vector3 player, Vector3 facing, float radius)
        {
            foreach (DivePart p in Parts)
                if (p.Edible && !p.Gone && Near(player, p.At, radius + p.Size + 0.5f) && Vector3.Dot(p.At - player, facing) >= 0f) return p;
            return null;
        }

        public void Eat(DivePart part) => Eaten(part);

        protected DivePart Add(PartKind kind, Vector3 at, float size, bool edible = false)
        {
            var p = new DivePart { Kind = kind, At = at, Size = size, Edible = edible };
            Parts.Add(p);
            return p;
        }

        protected float Roll(float from, float to) => Mathf.Lerp(from, to, (float)Rng.NextDouble());

        protected static bool Near(Vector3 a, Vector3 b, float distance) => (a - b).sqrMagnitude < distance * distance;

        protected static Vector3 Around(float angle, float distance) =>
            new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

        /// <summary>Keeps a part on the floor.</summary>
        protected static Vector3 Within(Vector3 p, float limit)
        {
            float far = DivePlan.Outward(p, out _);
            return far > limit ? p * (limit / far) : p;
        }

        protected static void Hurt(ref RoomEffect effect, Vector3 away)
        {
            effect.Hit = true;
            effect.Away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward;
        }
    }
}
