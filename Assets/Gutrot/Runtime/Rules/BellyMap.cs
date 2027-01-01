using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    public readonly struct Hex : IEquatable<Hex>
    {
        public static readonly Hex[] Around =
        {
            new Hex(1, 0), new Hex(0, 1), new Hex(-1, 1), new Hex(-1, 0), new Hex(0, -1), new Hex(1, -1)
        };

        public readonly int Q, R;
        public Hex(int q, int r) { Q = q; R = r; }
        public int Ring => (Mathf.Abs(Q) + Mathf.Abs(R) + Mathf.Abs(Q + R)) / 2;
        public Hex Step(int side) => new Hex(Q + Around[side].Q, R + Around[side].R);
        /// <summary>Centre of the cell when a room's corner radius is 1.</summary>
        public Vector3 Centre => new Vector3(1.7320508f * (Q + R * 0.5f), 0f, 1.5f * R);
        public bool Equals(Hex o) => Q == o.Q && R == o.R;
        public override bool Equals(object o) => o is Hex h && Equals(h);
        public override int GetHashCode() => Q * 397 ^ R;
    }

    public sealed class Room
    {
        public Hex Cell;
        public FoodKind Kind;
        public int Level = 1;
        public int Seed;
        /// <summary>Bit per side that is an open doorway into the neighbouring room.</summary>
        public int Doors;
    }

    /// <summary>
    /// The world inside the orb: one room per meal, always one connected maze. The belly view draws this, and the
    /// dive will build the walkable world from the same object.
    /// </summary>
    public sealed class BellyMap
    {
        public const int Rings = 3;
        public const int MaxRooms = 1 + 3 * Rings * (Rings + 1);
        public const int EarlyRooms = 12;

        struct Meal { public Morsel Food; public Room Room; public bool Upgrade; public Room Parent; public int Side; }

        readonly System.Random _random;
        readonly Dictionary<Hex, Room> _rooms = new Dictionary<Hex, Room>();
        readonly List<Room> _order = new List<Room>();
        readonly List<Meal> _meals = new List<Meal>();
        readonly List<Hex> _open = new List<Hex>();

        public BellyMap(int seed) { _random = new System.Random(seed); }

        public IReadOnlyList<Room> Rooms => _order;
        public int Meals => _meals.Count;
        /// <summary>Everything still in you, oldest first. Adding it to an empty map with the same seed grows this belly again.</summary>
        public Morsel[] Eaten => _meals.ConvertAll(m => m.Food).ToArray();
        public Room At(Hex cell) => _rooms.TryGetValue(cell, out var r) ? r : null;

        /// <summary>
        /// Early meals each grow a room. After that every second one makes an old room richer, so the belly keeps
        /// changing until the Old Tooth. The tooth always gets a room of its own.
        /// </summary>
        public bool WillGrow(FoodKind kind) =>
            kind == FoodKind.OldTooth ? _order.Count < MaxRooms
                : _order.Count < MaxRooms - 1 && (_order.Count < EarlyRooms || _meals.Count % 2 == 0);

        /// <summary>Adds a meal. The result is the room it became, or the room it enriched.</summary>
        /// <param name="own">An old one always gets a room of its own, whatever it is made of.</param>
        public Room Add(Morsel food, out Room changedNeighbour, bool own = false)
        {
            changedNeighbour = null;
            if (own ? _order.Count >= MaxRooms : !WillGrow(food.Kind))
            {
                Room richer = PickUpgrade(food.Kind);
                richer.Level++;
                _meals.Add(new Meal { Food = food, Room = richer, Upgrade = true });
                return richer;
            }

            var room = new Room { Cell = PickCell(food.Kind), Kind = food.Kind, Seed = _random.Next() };
            int side = PickDoor(room);
            if (side >= 0)
            {
                changedNeighbour = _rooms[room.Cell.Step(side)];
                room.Doors |= 1 << side;
                changedNeighbour.Doors |= 1 << (side + 3) % 6;
            }
            _rooms.Add(room.Cell, room);
            _order.Add(room);
            _meals.Add(new Meal { Food = food, Room = room, Parent = changedNeighbour, Side = side });
            return room;
        }

        /// <summary>Takes the last meal back out. Its room is always a dead end, so the maze stays connected.</summary>
        public bool TryTakeLast(out Morsel food, out Room room, out bool roomGone, out Room changedNeighbour)
        {
            food = default; room = null; roomGone = false; changedNeighbour = null;
            if (_meals.Count == 0) return false;
            Meal meal = _meals[_meals.Count - 1];
            _meals.RemoveAt(_meals.Count - 1);
            food = meal.Food;
            room = meal.Room;
            if (meal.Upgrade) { room.Level--; return true; }

            roomGone = true;
            _rooms.Remove(room.Cell);
            _order.Remove(room);
            if (meal.Parent != null)
            {
                changedNeighbour = meal.Parent;
                changedNeighbour.Doors &= ~(1 << (meal.Side + 3) % 6);
            }
            return true;
        }

        public int Count(FoodKind kind)
        {
            int n = 0;
            foreach (Room r in _order) if (r.Kind == kind) n += r.Level;
            return n;
        }

        /// <summary>Distance from the middle to the outermost wall, in room radii.</summary>
        public float Extent
        {
            get
            {
                float far = 0f;
                foreach (Room r in _order) far = Mathf.Max(far, r.Cell.Centre.magnitude);
                return far + 1f;
            }
        }

        Hex PickCell(FoodKind kind)
        {
            if (_order.Count == 0) return new Hex(0, 0);
            _open.Clear();
            foreach (Room r in _order)
                for (int s = 0; s < 6; s++)
                {
                    Hex c = r.Cell.Step(s);
                    if (c.Ring <= Rings && !_rooms.ContainsKey(c) && !_open.Contains(c)) _open.Add(c);
                }

            float total = 0f;
            foreach (Hex c in _open) total += Weight(c, kind);
            float pick = (float)_random.NextDouble() * total;
            foreach (Hex c in _open)
            {
                pick -= Weight(c, kind);
                if (pick <= 0f) return c;
            }
            return _open[_open.Count - 1];
        }

        float Weight(Hex cell, FoodKind kind)
        {
            float w = 1f / (cell.Ring * cell.Ring * cell.Ring);
            for (int s = 0; s < 6; s++)
                if (_rooms.TryGetValue(cell.Step(s), out Room n) && n.Kind == kind) return w * 3f;
            return w;
        }

        int PickDoor(Room room)
        {
            int best = -1, bestScore = -1;
            int turn = _random.Next(6);
            for (int i = 0; i < 6; i++)
            {
                int s = (turn + i) % 6;
                if (!_rooms.TryGetValue(room.Cell.Step(s), out Room n)) continue;
                int score = n.Kind == room.Kind ? 1 : 0;
                if (score > bestScore) { best = s; bestScore = score; }
            }
            return best;
        }

        Room PickUpgrade(FoodKind kind)
        {
            Room best = null;
            int start = _random.Next(_order.Count);
            for (int i = 0; i < _order.Count; i++)
            {
                Room r = _order[(start + i) % _order.Count];
                if (best == null || Score(r) < Score(best)) best = r;
            }
            return best;

            int Score(Room r) => r.Level * 2 + (r.Kind == kind ? 0 : 1);
        }
    }
}
