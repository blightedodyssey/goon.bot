using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    public readonly struct Doorway
    {
        public readonly int Side, To;
        /// <summary>World point in the middle of the opening, on the border between the two rooms.</summary>
        public readonly Vector3 At;
        public Doorway(int side, int to, Vector3 at) { Side = side; To = to; At = at; }
    }

    public sealed class DiveRoom
    {
        public int Index, Level, Depth, Seed, DoorBits;
        public Hex Cell;
        public FoodKind Kind;
        public Vector3 Centre;
        public bool IsStart, IsHeart, Boss;
        public Doorway[] Doors;
        /// <summary>The guardian lives in the heart, whatever meal the heart was made of.</summary>
        public FoodKind Behaves => IsHeart && !Boss ? FoodKind.OldTooth : Kind;
    }

    /// <summary>The belly at walking size: the rooms and doorways of a BellyMap, copied at the moment of the dive.</summary>
    public sealed class DivePlan
    {
        // These follow the walls and doorways drawn by Shapes.Room, where a room's corner radius is 1.
        public const float Scale = 9f;
        public const float Border = 0.8660254f * Scale;
        public const float Wall = 0.73f * Scale;
        public const float DoorHalf = 0.245f * Scale;
        const float Step = 0.4f;
        public const int FarEnough = 3;

        static readonly Vector3[] Normals = Array.ConvertAll(Hex.Around, h => h.Centre.normalized);

        readonly Dictionary<Hex, DiveRoom> _at = new Dictionary<Hex, DiveRoom>();

        public readonly DiveRoom[] Rooms;
        public readonly DiveRoom Start, Heart;
        public readonly Vector3 StartPoint, Goal;

        /// <summary>A boss is the room of an old one you swallowed whole: it is the heart, and it is awake. Harder adds to every room's level, so later dives stay dangerous.</summary>
        public DivePlan(BellyMap map, int seed, int harder = 0, Room boss = null)
        {
            if (map.Rooms.Count == 0) throw new ArgumentException("An empty belly has nowhere to land.");
            var rng = new System.Random(seed);
            Rooms = new DiveRoom[map.Rooms.Count];
            for (int i = 0; i < Rooms.Length; i++)
            {
                Room r = map.Rooms[i];
                Rooms[i] = new DiveRoom
                {
                    Index = i, Cell = r.Cell, Kind = r.Kind, Level = r.Level + harder, DoorBits = r.Doors, Depth = -1,
                    Centre = r.Cell.Centre * Scale, Seed = r.Seed ^ rng.Next()
                };
                _at.Add(r.Cell, Rooms[i]);
            }
            foreach (DiveRoom r in Rooms)
            {
                var doors = new List<Doorway>();
                for (int s = 0; s < 6; s++)
                    if ((r.DoorBits & 1 << s) != 0) doors.Add(new Doorway(s, _at[r.Cell.Step(s)].Index, r.Centre + Normals[s] * Border));
                r.Doors = doors.ToArray();
            }

            // The first meal sits in the middle of the orb, right under the falling camera.
            Start = Rooms[0];
            Start.IsStart = true;
            Start.Depth = 0;
            var queue = new Queue<DiveRoom>();
            queue.Enqueue(Start);
            var from = new int[Rooms.Length];
            int deepest = 0;
            while (queue.Count > 0)
            {
                DiveRoom r = queue.Dequeue();
                deepest = Mathf.Max(deepest, r.Depth);
                foreach (Doorway d in r.Doors)
                {
                    if (Rooms[d.To].Depth >= 0) continue;
                    Rooms[d.To].Depth = r.Depth + 1;
                    from[d.To] = r.Index;
                    queue.Enqueue(Rooms[d.To]);
                }
            }

            // Any far room can be the heart, so the way differs between dives. Ways through many kinds of room are likelier.
            Heart = Start;
            float total = 0f;
            foreach (DiveRoom r in Rooms)
            {
                if (r.Depth < Mathf.Min(FarEnough, deepest)) continue;
                int kinds = 0;
                for (DiveRoom at = r; at != Start; at = Rooms[from[at.Index]]) kinds |= 1 << (int)Rooms[from[at.Index]].Kind;
                int many = 0;
                for (int k = kinds; k != 0; k &= k - 1) many++;
                float weight = r.Kind == FoodKind.OldTooth ? 1e6f : Mathf.Pow(4f, many) * r.Depth + 0.01f;
                total += weight;
                if (rng.NextDouble() * total < weight) Heart = r;
            }
            if (boss != null) { Heart = _at[boss.Cell]; Heart.Boss = true; }
            Heart.IsHeart = true;
            Goal = Heart.Centre;
            // A one-room belly has the guardian in the middle, so land beside it.
            StartPoint = Start.Centre + (Start == Heart ? Normals[rng.Next(6)] * 4.5f : Vector3.zero);
        }

        public static Vector3 Normal(int side) => Normals[side];

        /// <summary>How far a point, relative to its room's centre, is towards the nearest side.</summary>
        public static float Outward(Vector3 local, out int side)
        {
            side = 0;
            float best = float.MinValue;
            for (int s = 0; s < 6; s++)
            {
                float d = Vector3.Dot(local, Normals[s]);
                if (d > best) { best = d; side = s; }
            }
            return best;
        }

        /// <summary>The room whose cell holds this point, or null.</summary>
        public DiveRoom RoomAt(Vector3 p)
        {
            float r = p.z / (1.5f * Scale), q = p.x / (1.7320508f * Scale) - r * 0.5f;
            int cq = Mathf.RoundToInt(q), cr = Mathf.RoundToInt(r), cs = Mathf.RoundToInt(-q - r);
            float dq = Mathf.Abs(cq - q), dr = Mathf.Abs(cr - r), ds = Mathf.Abs(cs + q + r);
            if (dq > dr && dq > ds) cq = -cr - cs;
            else if (dr > ds) cr = -cq - cs;
            return _at.TryGetValue(new Hex(cq, cr), out DiveRoom room) ? room : null;
        }

        public bool Walkable(Vector3 p, float radius)
        {
            DiveRoom room = RoomAt(p);
            if (room == null) return false;
            return (Nearest(room, p, radius) - Flat(p)).sqrMagnitude < 1e-6f;
        }

        /// <summary>
        /// Moves a circle, sliding along walls and passing only through doorways. A start outside is put back inside first.
        /// </summary>
        public Vector3 Resolve(Vector3 from, Vector3 to, float radius)
        {
            Vector3 at = Flat(from), end = Flat(to);
            if (!Walkable(at, radius)) at = Rescue(at, radius);
            Vector3 move = end - at;
            int steps = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / Step));
            move /= steps;
            for (int i = 0; i < steps; i++)
            {
                Vector3 next = at + move;
                // Steps are shorter than any wall is thick, so a free spot is always one we could walk to.
                if (!Walkable(next, radius)) next = Nearest(RoomAt(at), next, radius);
                if ((next - at).sqrMagnitude < 1e-10f) break;
                at = next;
            }
            return new Vector3(at.x, to.y, at.z);
        }

        Vector3 Rescue(Vector3 p, float radius)
        {
            Vector3 best = Start.Centre;
            float close = float.MaxValue;
            foreach (DiveRoom r in Rooms)
            {
                Vector3 n = Nearest(r, p, radius);
                float d = (n - p).sqrMagnitude;
                if (d < close) { close = d; best = n; }
            }
            return best;
        }

        /// <summary>A room's floor is one hexagon plus one strip per doorway, all shrunk by the radius.</summary>
        static Vector3 Nearest(DiveRoom room, Vector3 p, float radius)
        {
            Vector3 local = Flat(p) - room.Centre, best = local;
            float inner = Wall - radius, far = Outward(local, out int side);
            if (far <= inner) return Flat(p);
            best = OnSide(local, side, inner, inner, inner * 0.57735027f);
            float close = (best - local).sqrMagnitude;
            foreach (Doorway d in room.Doors)
            {
                // Reaches a little past the border, so the strips of two rooms overlap.
                Vector3 n = OnSide(local, d.Side, inner, Border + 0.05f, DoorHalf - radius);
                float away = (n - local).sqrMagnitude;
                if (away < close) { close = away; best = n; }
            }
            return room.Centre + best;
        }

        static Vector3 OnSide(Vector3 local, int side, float near, float far, float half)
        {
            Vector3 n = Normals[side], t = new Vector3(-n.z, 0f, n.x);
            return n * Mathf.Clamp(Vector3.Dot(local, n), near, far) + t * Mathf.Clamp(Vector3.Dot(local, t), -half, half);
        }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);
    }
}
