using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace Gutrot.Tests
{
    public sealed class RoomGroundTests
    {
        static void AddBox(List<Vector3> tris, float x0, float x1, float z0, float z1, float y0, float y1)
        {
            var a = new Vector3(x0, y1, z0);
            var b = new Vector3(x0, y1, z1);
            var c = new Vector3(x1, y1, z1);
            var d = new Vector3(x1, y1, z0);
            // Top (+Y)
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);

            var e = new Vector3(x0, y0, z0);
            var f = new Vector3(x0, y0, z1);
            var g = new Vector3(x1, y0, z1);
            var h = new Vector3(x1, y0, z0);
            // Bottom (-Y)
            tris.Add(e); tris.Add(g); tris.Add(f);
            tris.Add(e); tris.Add(h); tris.Add(g);
        }

        static RoomDoor Door(DoorSide side, float x, float z, float y)
        {
            Vector2 into = side == DoorSide.N ? new Vector2(0f, -1f)
                : side == DoorSide.S ? new Vector2(0f, 1f)
                : side == DoorSide.E ? new Vector2(-1f, 0f)
                : new Vector2(1f, 0f);
            return new RoomDoor { Side = side, Pos = new Vector2(x, z), Y = y, In = into };
        }

        [Test]
        public void FlatFloorAndCornerWallPush()
        {
            var solid = new List<Vector3>();
            AddBox(solid, -5f, 5f, -5f, 5f, -1f, 0f);
            AddBox(solid, 1f, 4f, 1f, 4f, 0f, 3f);
            var doors = new[] { Door(DoorSide.S, 0f, -4f, 0f), Door(DoorSide.N, -3f, 4f, 0f) };
            var g = new RoomGround("flat", solid.ToArray(), null, doors);

            Assert.IsTrue(g.DoorOk(0));
            Assert.IsTrue(g.DoorOk(1));
            Assert.IsTrue(g.Reachable(0, 1));
            Assert.IsTrue(g.Inside(0f, 0f));
            Assert.IsFalse(g.InPool(0f, 0f));
            Assert.AreEqual(0f, g.Height(0f, 0f, 0f), 0.05f);

            // Push smoothly out of a wall corner with 0.35 m circle
            Vector2 corner = new Vector2(0.85f, 0.85f);
            Vector2 pushed = g.Push(corner, RoomGround.Body, 0f, out bool hit, out Vector2 n);
            Assert.IsTrue(hit);
            Assert.Greater(n.sqrMagnitude, 0.5f);
            Assert.Less(pushed.x, 1f);
            Assert.Less(pushed.y, 1f);
            Assert.GreaterOrEqual((pushed - new Vector2(1f, 1f)).magnitude, RoomGround.Body - 0.02f);
        }

        [Test]
        public void StepOf04MetresIsWalkable()
        {
            var solid = new List<Vector3>();
            AddBox(solid, -4f, 0f, -3f, 3f, -1f, 0f);
            AddBox(solid, 0f, 4f, -3f, 3f, -1f, 0.4f);
            var doors = new[] { Door(DoorSide.W, -3f, 0f, 0f), Door(DoorSide.E, 3f, 0f, 0.4f) };
            var g = new RoomGround("step", solid.ToArray(), null, doors);

            Assert.IsTrue(g.DoorOk(0));
            Assert.IsTrue(g.DoorOk(1));
            Assert.IsTrue(g.Reachable(0, 1));
            Assert.AreEqual(0f, g.Height(-1f, 0f, 0f), 0.05f);
            Assert.AreEqual(0.4f, g.Height(1f, 0f, 0f), 0.05f);
            Assert.IsFalse(g.Climbs(new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), 0f));
            Assert.IsFalse(g.Drops(new Vector2(0.2f, 0f), new Vector2(-0.2f, 0f), 0.4f));
        }

        [Test]
        public void ShelfOf15MetresBlocksClimbAndAllowsDrop()
        {
            var solid = new List<Vector3>();
            AddBox(solid, -4f, 0f, -3f, 3f, -1f, 0f);
            AddBox(solid, 0f, 4f, -3f, 3f, -1f, 1.5f);
            var doors = new[] { Door(DoorSide.W, -3f, 0f, 0f), Door(DoorSide.E, 3f, 0f, 1.5f) };
            var g = new RoomGround("shelf", solid.ToArray(), null, doors);

            Assert.IsTrue(g.DoorOk(0));
            Assert.IsTrue(g.DoorOk(1));
            Assert.IsFalse(g.Reachable(0, 1));
            Assert.IsTrue(g.Climbs(new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), 0f));
            Assert.IsTrue(g.Drops(new Vector2(0.2f, 0f), new Vector2(-0.2f, 0f), 1.5f));
            Assert.IsFalse(g.Swallows(new Vector2(0.2f, 0f), new Vector2(-0.2f, 0f), 1.5f));

            // From below, the shelf pushes the hero back
            Vector2 pushed = g.Push(new Vector2(-0.1f, 0f), RoomGround.Body, 0f, out bool hit, out _);
            Assert.IsTrue(hit);
            Assert.LessOrEqual(pushed.x, -RoomGround.Body + 0.05f);
        }

        [Test]
        public void BridgeOverPathKeepsBothHeightsAndRejectsLowOverhang()
        {
            var solid = new List<Vector3>();
            // Lower path along X: y = 0
            AddBox(solid, -5f, 5f, -2f, 2f, -1f, 0f);
            // Bridge along Z over the path at y = 3.0 (underside at 2.75 => 2.75 m headroom >= 2 m)
            AddBox(solid, -1.5f, 1.5f, -5f, 5f, 2.75f, 3.0f);
            // Low overhang at x in [2.5, 4.5] with underside at 1.4 (< 2 m headroom)
            AddBox(solid, 2.5f, 4.5f, -2f, 2f, 1.4f, 1.8f);

            var doors = new[]
            {
                Door(DoorSide.W, -4f, 0f, 0f),
                Door(DoorSide.S, 0f, -4f, 3.0f),
                Door(DoorSide.N, 0f, 4f, 3.0f),
            };
            var g = new RoomGround("bridge", solid.ToArray(), null, doors);

            Assert.IsTrue(g.DoorOk(0));
            Assert.IsTrue(g.DoorOk(1));
            Assert.IsTrue(g.DoorOk(2));
            Assert.IsTrue(g.Reachable(1, 2));

            // At (0, 0) both y=0 and y=3 are kept and selected by near
            Assert.AreEqual(0f, g.Height(0f, 0f, 0.1f), 0.05f);
            Assert.AreEqual(3.0f, g.Height(0f, 0f, 2.9f), 0.05f);

            // Under the low overhang (3.5, 0), y=0 has < 2 m headroom so it is not kept as floor
            int cell = g.IndexAt(3.5f, 0f);
            Assert.GreaterOrEqual(cell, 0);
            int ix = cell % g.Nx, iz = cell / g.Nx;
            bool lowKept = false;
            for (int s = 0; s < g.SurfaceCount(ix, iz); s++)
                if (Mathf.Abs(g.SurfaceHeight(ix, iz, s)) < 0.2f && g.SurfaceFloor(ix, iz, s)) lowKept = true;
            Assert.IsFalse(lowKept);
        }

        [Test]
        public void PoolDeepDropAndUnreachableCap()
        {
            var solid = new List<Vector3>();
            var water = new List<Vector3>();
            // Floor on left and right, pool gap in middle (x in [-1, 1])
            AddBox(solid, -5f, -1f, -3f, 3f, -1f, 0f);
            AddBox(solid, 1f, 5f, -3f, 3f, -1f, 0f);
            AddBox(water, -1f, 1f, -3f, 3f, -2f, -1.2f);
            // High platform 5 m above right floor (drop > 4 m => Swallows)
            AddBox(solid, 3f, 5f, -2f, 2f, 4.5f, 5.0f);
            // Floating mushroom cap disconnected from doors
            AddBox(solid, -4f, -2f, 4f, 6f, 2.0f, 2.4f);

            var doors = new[]
            {
                Door(DoorSide.W, -4f, 0f, 0f),
                Door(DoorSide.E, 4f, 0f, 5.0f),
            };
            var g = new RoomGround("pool", solid.ToArray(), water.ToArray(), doors);

            Assert.IsTrue(g.InPool(0f, 0f));
            Assert.IsTrue(g.Swallows(new Vector2(-1.2f, 0f), new Vector2(0f, 0f), 0f));
            Assert.IsTrue(g.Swallows(new Vector2(3.2f, 0f), new Vector2(2.5f, 0f), 5.0f));

            // Floating cap is not reachable floor
            int capCell = g.IndexAt(-3f, 5f);
            Assert.GreaterOrEqual(capCell, 0);
            int cx = capCell % g.Nx, cz = capCell / g.Nx;
            for (int s = 0; s < g.SurfaceCount(cx, cz); s++)
                Assert.IsFalse(g.SurfaceFloor(cx, cz, s));
        }

        [Test]
        public void RoomBookEveryRoomDoorsAndReachability()
        {
            // Warm up JIT before timing
            RoomBook.MakeGround(RoomBook.Arena, RoomBook.Bytes(RoomBook.Arena.Name));

            foreach (RoomInfo room in RoomBook.All)
            {
                byte[] bytes = RoomBook.Bytes(room.Name);
                Assert.IsNotNull(bytes, $"Missing room.bytes for {room.Name}");

                var sw = Stopwatch.StartNew();
                RoomGround g = RoomBook.MakeGround(room, bytes);
                sw.Stop();
                long ms = sw.ElapsedMilliseconds;
                if (ms >= 60L)
                {
                    sw.Restart();
                    g = RoomBook.MakeGround(room, bytes);
                    sw.Stop();
                    ms = System.Math.Min(ms, sw.ElapsedMilliseconds);
                }
                UnityEngine.Debug.Log($"ROOMTEST: {room.Name} build={ms}ms grid={g.Nx}x{g.Nz} doors={g.DoorCount} y=[{g.MinFloorY:0.00},{g.MaxFloorY:0.00}]");
                Assert.Less(ms, 60L, $"{room.Name} build took {ms}ms (budget < 60ms)");

                for (int i = 0; i < g.DoorCount; i++)
                {
                    Vector2 at = g.DoorAt(i);
                    UnityEngine.Debug.Log($"ROOMTEST:   door {i} ({room.Doors[i].Side}) ok={g.DoorOk(i)} raw={room.Doors[i].Pos}@{room.Doors[i].Y:0.00} -> snap={at}@{g.DoorHeight(i):0.00}");
                    Assert.IsTrue(g.DoorOk(i), $"{room.Name} door {i} ({room.Doors[i].Side}) has no floor within 2.5 m");
                }

                for (int a = 0; a < g.DoorCount; a++)
                    for (int b = a + 1; b < g.DoorCount; b++)
                    {
                        bool ok = g.Reachable(a, b);
                        UnityEngine.Debug.Log($"ROOMTEST:   reach {room.Name} {a}({room.Doors[a].Side})->{b}({room.Doors[b].Side}): {ok}");
                        Assert.IsTrue(ok, $"{room.Name}: door {a} ({room.Doors[a].Side}) cannot reach door {b} ({room.Doors[b].Side}) on foot");
                    }
            }
        }
    }
}
