using UnityEngine;

namespace Gutrot
{
    public enum DoorSide : byte { N, E, S, W }

    public struct RoomDoor
    {
        public DoorSide Side;
        public Vector2 Pos;
        public float Y;
        public Vector2 In;
    }

    public sealed class RoomInfo
    {
        public string Name;
        public RoomDoor[] Doors;
        public Vector2 Start;
        public float StartY;
    }

    /// <summary>Every room's name, doors and start, written once.</summary>
    public static class RoomBook
    {
        static RoomDoor D(DoorSide side, float x, float z, float y)
        {
            Vector2 into = side == DoorSide.N ? new Vector2(0f, -1f)
                : side == DoorSide.S ? new Vector2(0f, 1f)
                : side == DoorSide.E ? new Vector2(-1f, 0f)
                : new Vector2(1f, 0f);
            return new RoomDoor { Side = side, Pos = new Vector2(x, z), Y = y, In = into };
        }

        public static readonly RoomInfo Arena = new RoomInfo
        {
            Name = "arena", Start = new Vector2(0f, 2.2f), StartY = 0f,
            Doors = new[]
            {
                D(DoorSide.N, -8f, 11f, 0f), D(DoorSide.N, -3.5f, 11f, 0f), D(DoorSide.N, 0.2f, 11f, 0f),
                D(DoorSide.E, 11f, 6.2f, 1.65f), D(DoorSide.E, 11f, -7.6f, 0f),
            },
        };

        public static readonly RoomInfo ToothLadder = new RoomInfo
        {
            Name = "tooth_ladder", Start = new Vector2(-8f, -14.35f), StartY = 0f,
            Doors = new[] { D(DoorSide.S, -8f, -15.55f, 0f), D(DoorSide.E, 13.5f, -1.6f, 3.2f), D(DoorSide.N, -3.6f, 17.05f, 6.4f) },
        };

        public static readonly RoomInfo ToothNursery = new RoomInfo
        {
            Name = "tooth_nursery", Start = new Vector2(-14.8f, -15.35f), StartY = 0f,
            Doors = new[] { D(DoorSide.S, -14.8f, -16.55f, 0f), D(DoorSide.W, -15.6f, -0.4f, 1.6f), D(DoorSide.N, 9.6f, 20.85f, 5f) },
        };

        public static readonly RoomInfo ToothKitchen = new RoomInfo
        {
            Name = "tooth_kitchen", Start = new Vector2(0f, -16.8f), StartY = 0f,
            Doors = new[] { D(DoorSide.S, 0f, -18f, 0f), D(DoorSide.E, 15.7f, -1.6f, 1.6f), D(DoorSide.N, 12f, 18.8f, 6.6f) },
        };

        public static readonly RoomInfo ToothAqueduct = new RoomInfo
        {
            Name = "tooth_aqueduct", Start = new Vector2(-16.8f, 4.6f), StartY = 4.6f,
            Doors = new[] { D(DoorSide.W, -18f, 4.6f, 4.6f), D(DoorSide.N, -4f, 16f, 6.8f), D(DoorSide.E, 18.9f, -10.4f, -0.15f) },
        };

        public static readonly RoomInfo ToothGate = new RoomInfo
        {
            Name = "tooth_gate", Start = new Vector2(-7f, 16.8f), StartY = 8.4f,
            Doors = new[] { D(DoorSide.N, -7f, 18f, 8.4f), D(DoorSide.E, 18f, 8f, 4.8f), D(DoorSide.S, 5f, -16f, 0f) },
        };

        public static readonly RoomInfo ToothTower = new RoomInfo
        {
            Name = "tooth_tower", Start = new Vector2(17.8f, 0f), StartY = 0.03f,
            Doors = new[] { D(DoorSide.E, 19f, 0f, 0.03f), D(DoorSide.S, 0f, -19f, 0.03f), D(DoorSide.W, -19f, -0.7f, 0.03f) },
        };

        public static readonly RoomInfo ToothBoss = new RoomInfo
        {
            Name = "tooth_boss", Start = new Vector2(-15.3f, 0f), StartY = 0f,
            Doors = new[] { D(DoorSide.W, -16.5f, 0f, 0f) },
        };

        public static readonly RoomInfo[] All =
        {
            Arena, ToothLadder, ToothNursery, ToothKitchen, ToothAqueduct, ToothGate, ToothTower, ToothBoss,
        };

        public static RoomInfo Find(string name)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return All[i];
            return null;
        }

        public static byte[] Bytes(string name)
        {
            var asset = Resources.Load<TextAsset>("Rooms/" + name + "/room");
            return asset != null ? asset.bytes : null;
        }

        public static RoomGround MakeGround(RoomInfo room) => MakeGround(room, Bytes(room.Name));

        public static RoomGround MakeGround(RoomInfo room, byte[] bytes)
        {
            var b = new RoomGroundBuilder(room.Name, bytes, room.Doors);
            b.Finish();
            return b.Ground;
        }
    }
}
