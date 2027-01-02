using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gutrot
{
    /// <summary>A room's floor built once from its triangles: 0.25 m cells, every reachable level kept, walls as circles.</summary>
    public sealed class RoomGround : IGround
    {
        public const float Cell = 0.25f, StepUp = 0.45f, Ledge = 0.45f, DropReach = 4f, Body = 0.35f, FreeAir = 2f;
        internal const int MaxSurf = 8;
        internal int _nx, _nz;
        internal float _minX, _minZ, _maxX, _maxZ;
        internal float[] _h;
        internal byte[] _n, _reach;
        internal float[] _water;
        internal bool[] _hasWater;
        internal RoomDoor[] _doors;
        internal Vector2[] _doorAt;
        internal float[] _doorY;
        internal bool[] _doorOk;
        internal int[] _doorCell, _doorSurf;
        internal float _near;
        public string Name { get; internal set; }
        public Vector3 LookCentre { get; internal set; }
        public float Wide { get; internal set; }
        public float MinX => _minX;
        public float MaxX => _maxX;
        public float MinZ => _minZ;
        public float MaxZ => _maxZ;
        public float MinFloorY { get; internal set; }
        public float MaxFloorY { get; internal set; }
        public int Nx => _nx;
        public int Nz => _nz;
        public int DoorCount => _doors != null ? _doors.Length : 0;

        internal RoomGround() { }

        public RoomGround(string name, Vector3[] solid, Vector3[] water, RoomDoor[] doors)
        {
            var b = new RoomGroundBuilder(name, solid, water, doors);
            while (!b.Step()) { }
            Copy(b.Ground);
        }

        void Copy(RoomGround o)
        {
            Name = o.Name; LookCentre = o.LookCentre; Wide = o.Wide;
            _nx = o._nx; _nz = o._nz; _minX = o._minX; _minZ = o._minZ; _maxX = o._maxX; _maxZ = o._maxZ;
            _h = o._h; _n = o._n; _reach = o._reach; _water = o._water; _hasWater = o._hasWater;
            _doors = o._doors; _doorAt = o._doorAt; _doorY = o._doorY; _doorOk = o._doorOk; _doorCell = o._doorCell; _doorSurf = o._doorSurf;
            MinFloorY = o.MinFloorY; MaxFloorY = o.MaxFloorY; _near = o._near;
        }

        public Vector2 DoorAt(int i) => _doorAt[i];
        public float DoorHeight(int i) => _doorY[i];
        public bool DoorOk(int i) => _doorOk[i];
        public RoomDoor DoorInfo(int i) => _doors[i];

        public bool IsLedge(int ix, int iz, int s)
        {
            int c = ix + iz * _nx;
            if ((_reach[c] & (1 << s)) == 0) return false;
            float h = _h[c * MaxSurf + s];
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            for (int d = 0; d < 4; d++)
            {
                int nx = ix + dx[d], nz = iz + dz[d];
                if (nx < 0 || nx >= _nx || nz < 0 || nz >= _nz) continue;
                int nc = nx + nz * _nx;
                byte nr = _reach[nc];
                if (nr == 0) continue;
                int nn = _n[nc], nb = nc * MaxSurf;
                bool hasSame = false, hasDrop = false;
                for (int j = 0; j < nn; j++)
                {
                    if ((nr & (1 << j)) == 0) continue;
                    float nh = _h[nb + j];
                    float diff = h - nh;
                    if (Mathf.Abs(diff) <= StepUp + 1e-4f) { hasSame = true; break; }
                    if (diff > Ledge && diff <= DropReach) hasDrop = true;
                }
                if (!hasSame && hasDrop) return true;
            }
            return false;
        }

        internal int CellAt(float x, float z)
        {
            if (_nx <= 0 || _nz <= 0) return -1;
            float fx = (x - _minX) / Cell, fz = (z - _minZ) / Cell;
            int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz);
            if (ix == _nx && x <= _maxX + 1e-4f) ix = _nx - 1;
            if (iz == _nz && z <= _maxZ + 1e-4f) iz = _nz - 1;
            if (ix < 0 || ix >= _nx || iz < 0 || iz >= _nz) return -1;
            return ix + iz * _nx;
        }

        public int IndexAt(float x, float z) => CellAt(x, z);

        public Vector2 Centre(int ix, int iz) => new Vector2(_minX + (ix + 0.5f) * Cell, _minZ + (iz + 0.5f) * Cell);
        public int SurfaceCount(int ix, int iz) => _n[ix + iz * _nx];
        public float SurfaceHeight(int ix, int iz, int s) => _h[(ix + iz * _nx) * MaxSurf + s];
        public bool SurfaceFloor(int ix, int iz, int s) => (_reach[ix + iz * _nx] & (1 << s)) != 0;
        public bool HasWater(int ix, int iz) => _hasWater[ix + iz * _nx];
        public float WaterAt(int ix, int iz) => _water[ix + iz * _nx];

        float Pick(int cell, float near, bool onlyFloor)
        {
            int n = _n[cell], b = cell * MaxSurf;
            byte reach = _reach[cell];
            bool found = false;
            float best = 0f, bd = float.MaxValue;
            bool nan = float.IsNaN(near);
            for (int i = 0; i < n; i++)
            {
                if (onlyFloor && (reach & (1 << i)) == 0) continue;
                float h = _h[b + i];
                float d = nan ? h : Mathf.Abs(h - near);
                if (!found || d < bd) { found = true; bd = d; best = h; }
            }
            if (found) return best;
            if (!onlyFloor) return float.NaN;
            return float.NaN;
        }

        public float Height(float x, float z, float near)
        {
            int c = CellAt(x, z);
            if (c < 0) return near;
            float h = Pick(c, near, true);
            if (!float.IsNaN(h)) { _near = h; return h; }
            h = Pick(c, near, false);
            if (!float.IsNaN(h)) { _near = h; return h; }
            if (_hasWater[c]) { _near = _water[c]; return _water[c]; }
            return near;
        }

        public bool Inside(float x, float z) => CellAt(x, z) >= 0;

        public bool InPool(float x, float z)
        {
            int c = CellAt(x, z);
            if (c < 0) return true;
            if ((_reach[c] & 0xFF) != 0) return false;
            return _n[c] == 0;
        }

        public bool Voids(float x, float z) => InPool(x, z);

        public bool Drops(Vector2 from, Vector2 to, float near)
        {
            float a = Height(from.x, from.y, near);
            float b = Height(to.x, to.y, a);
            return a - b > Ledge;
        }

        public bool Swallows(Vector2 from, Vector2 to, float near)
        {
            float a = Height(from.x, from.y, near);
            if (InPool(to.x, to.y)) return true;
            float b = Height(to.x, to.y, a);
            return a - b > DropReach;
        }

        public bool Climbs(Vector2 from, Vector2 to, float near)
        {
            float a = Height(from.x, from.y, near);
            float b = Height(to.x, to.y, a);
            return b - a > StepUp;
        }

        public Vector2 Slide(Vector2 from, Vector2 to, float near)
        {
            if (!Climbs(from, to, near)) return to;
            var x = new Vector2(to.x, from.y);
            if (!Climbs(from, x, near)) return x;
            var z = new Vector2(from.x, to.y);
            return Climbs(from, z, near) ? from : z;
        }

        public bool Drops(Vector2 from, Vector2 to) => Drops(from, to, _near);
        public bool Swallows(Vector2 from, Vector2 to) => Swallows(from, to, _near);
        public bool Climbs(Vector2 from, Vector2 to) => Climbs(from, to, _near);
        public Vector2 Slide(Vector2 from, Vector2 to) => Slide(from, to, _near);

        bool IsWall(int ix, int iz, float near)
        {
            int c = ix + iz * _nx, n = _n[c];
            if (n == 0) return false;
            byte reach = _reach[c];
            bool anyReach = false;
            for (int i = 0; i < n; i++)
            {
                if ((reach & (1 << i)) == 0) continue;
                anyReach = true;
                if (_h[c * MaxSurf + i] <= near + StepUp) return false;
            }
            if (anyReach) return true;
            for (int i = 0; i < n; i++) if (_h[c * MaxSurf + i] > near + StepUp) return true;
            for (int i = 0; i < n; i++) if (_h[c * MaxSurf + i] > near - Ledge) return true;
            return false;
        }

        public Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal) => Push(to, r, _near, out hit, out normal);

        public Vector2 Push(Vector2 to, float r, float near, out bool hit, out Vector2 normal)
        {
            if (float.IsNaN(near)) near = _near;
            hit = false;
            normal = Vector2.zero;
            float rr = Mathf.Max(r, Body);
            for (int pass = 0; pass < 3; pass++)
            {
                bool any = false;
                int ix0 = Mathf.FloorToInt((to.x - rr - _minX) / Cell), ix1 = Mathf.FloorToInt((to.x + rr - _minX) / Cell);
                int iz0 = Mathf.FloorToInt((to.y - rr - _minZ) / Cell), iz1 = Mathf.FloorToInt((to.y + rr - _minZ) / Cell);
                ix0 = Mathf.Max(0, ix0); iz0 = Mathf.Max(0, iz0);
                ix1 = Mathf.Min(_nx - 1, ix1); iz1 = Mathf.Min(_nz - 1, iz1);
                for (int iz = iz0; iz <= iz1; iz++)
                    for (int ix = ix0; ix <= ix1; ix++)
                    {
                        if (!IsWall(ix, iz, near)) continue;
                        float x0 = _minX + ix * Cell, x1 = x0 + Cell, z0 = _minZ + iz * Cell, z1 = z0 + Cell;
                        float qx = Mathf.Clamp(to.x, x0, x1), qz = Mathf.Clamp(to.y, z0, z1);
                        Vector2 d = to - new Vector2(qx, qz);
                        float sq = d.sqrMagnitude;
                        if (sq >= rr * rr) continue;
                        Vector2 n;
                        if (sq > 1e-8f)
                        {
                            float m = Mathf.Sqrt(sq);
                            n = d / m;
                            to = new Vector2(qx, qz) + n * rr;
                        }
                        else
                        {
                            float dl = to.x - x0, dr = x1 - to.x, dz0 = to.y - z0, dz1 = z1 - to.y;
                            float mn = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(dz0, dz1));
                            if (mn == dl) { n = Vector2.left; to.x = x0 - rr; }
                            else if (mn == dr) { n = Vector2.right; to.x = x1 + rr; }
                            else if (mn == dz0) { n = Vector2.down; to.y = z0 - rr; }
                            else { n = Vector2.up; to.y = z1 + rr; }
                        }
                        normal += n; hit = true; any = true;
                    }
                if (!any) break;
            }
            if (normal.sqrMagnitude > 1e-6f) normal.Normalize();
            return to;
        }

        int FindNode(Vector2 p, float y)
        {
            int c = CellAt(p.x, p.y);
            if (c < 0) return -1;
            int n = _n[c], b = c * MaxSurf;
            byte reach = _reach[c];
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if ((reach & (1 << i)) == 0) continue;
                float d = Mathf.Abs(_h[b + i] - y);
                if (d < bd) { bd = d; best = b + i; }
            }
            return best;
        }

        public bool Path(Vector2 from, float fromY, Vector2 to, float toY, List<Vector2> path)
        {
            if (path == null) return false;
            path.Clear();
            int start = FindNode(from, fromY), end = FindNode(to, toY);
            if (start < 0 || end < 0) return false;
            int cells = _nx * _nz, total = cells * MaxSurf;
            var parent = new int[total];
            for (int i = 0; i < total; i++) parent[i] = -2;
            var queue = new int[total];
            int head = 0, tail = 0;
            parent[start] = -1; queue[tail++] = start;
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (head < tail)
            {
                int node = queue[head++];
                if (node == end) break;
                int cell = node / MaxSurf, s = node - cell * MaxSurf;
                int ix = cell % _nx, iz = cell / _nx;
                float h = _h[node];
                for (int d = 0; d < 4; d++)
                {
                    int nx = ix + dx[d], nz = iz + dz[d];
                    if (nx < 0 || nx >= _nx || nz < 0 || nz >= _nz) continue;
                    int nc = nx + nz * _nx, nb = nc * MaxSurf, nn = _n[nc];
                    byte nr = _reach[nc];
                    for (int j = 0; j < nn; j++)
                    {
                        if ((nr & (1 << j)) == 0) continue;
                        int ni = nb + j;
                        if (parent[ni] != -2) continue;
                        if (Mathf.Abs(_h[ni] - h) > StepUp + 1e-4f) continue;
                        parent[ni] = node;
                        queue[tail++] = ni;
                    }
                }
            }
            if (parent[end] == -2) return false;
            int cur = end;
            while (cur >= 0)
            {
                int cell = cur / MaxSurf;
                path.Add(Centre(cell % _nx, cell / _nx));
                cur = parent[cur];
            }
            path.Reverse();
            return true;
        }

        public bool Reachable(int a, int b)
        {
            if (a < 0 || b < 0 || a >= DoorCount || b >= DoorCount) return false;
            if (!_doorOk[a] || !_doorOk[b]) return false;
            if (a == b) return true;
            var path = new List<Vector2>();
            return Path(_doorAt[a], _doorY[a], _doorAt[b], _doorY[b], path);
        }
    }

    /// <summary>Builds a RoomGround in small steps so a walk mode frame never stalls on the next room.</summary>
    public sealed class RoomGroundBuilder
    {
        const int MaxSurf = RoomGround.MaxSurf;
        const float Cell = RoomGround.Cell, StepUp = RoomGround.StepUp, FreeAir = RoomGround.FreeAir;
        readonly RoomGround _g = new RoomGround();
        Vector3[] _solid, _water;
        RoomDoor[] _doors;
        float _minX, _minZ, _maxX, _maxZ;
        int _nx, _nz;
        float[] _up, _down, _waterY;
        byte[] _upN, _downN;
        bool[] _hasWater;
        int _si, _wi, _cellCursor, _phase;
        int[] _queue;
        public RoomGround Ground => _g;

        public RoomGroundBuilder(string name, byte[] bytes, RoomDoor[] doors)
        {
            Vector3[] s, w;
            Vector3 centre;
            float wide;
            ParseBytes(bytes, out centre, out wide, out s, out w);
            _g.LookCentre = centre;
            _g.Wide = wide;
            Init(name, s, w, doors);
        }

        public RoomGroundBuilder(string name, Vector3[] solid, Vector3[] water, RoomDoor[] doors)
        {
            Init(name, solid, water, doors);
        }

        static void ParseBytes(byte[] bytes, out Vector3 centre, out float wide, out Vector3[] solid, out Vector3[] water)
        {
            centre = Vector3.zero; wide = 44f;
            solid = new Vector3[0]; water = new Vector3[0];
            if (bytes == null || bytes.Length < 20) return;
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                centre = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                wide = r.ReadSingle();
                solid = ReadGroup(r); water = ReadGroup(r);
            }
        }

        static Vector3[] ReadGroup(BinaryReader r)
        {
            if (r.BaseStream.Position + 4 > r.BaseStream.Length) return new Vector3[0];
            int n = r.ReadInt32();
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            return a;
        }

        void Init(string name, Vector3[] solid, Vector3[] water, RoomDoor[] doors)
        {
            _solid = solid ?? new Vector3[0]; _water = water ?? new Vector3[0];
            _doors = doors ?? new RoomDoor[0];
            _minX = _minZ = float.MaxValue; _maxX = _maxZ = float.MinValue;
            var src = _solid.Length > 0 ? _solid : _water;
            for (int i = 0; i < src.Length; i++)
            {
                Vector3 v = src[i];
                if (v.x < _minX) _minX = v.x; if (v.x > _maxX) _maxX = v.x;
                if (v.z < _minZ) _minZ = v.z; if (v.z > _maxZ) _maxZ = v.z;
            }
            if (_minX > _maxX) { _minX = _minZ = 0f; _maxX = _maxZ = 1f; }
            _nx = Mathf.Max(1, Mathf.CeilToInt((_maxX - _minX) / Cell));
            _nz = Mathf.Max(1, Mathf.CeilToInt((_maxZ - _minZ) / Cell));
            int cells = _nx * _nz;
            _up = new float[cells * MaxSurf]; _down = new float[cells * MaxSurf];
            _upN = new byte[cells]; _downN = new byte[cells];
            _waterY = new float[cells]; _hasWater = new bool[cells];
            _queue = new int[cells * MaxSurf];
            _g.Name = name; _g._nx = _nx; _g._nz = _nz; _g._minX = _minX; _g._minZ = _minZ; _g._maxX = _maxX; _g._maxZ = _maxZ;
            _g._h = _up; _g._n = _upN; _g._reach = new byte[cells]; _g._water = _waterY; _g._hasWater = _hasWater;
            _g._doors = _doors; _g._doorAt = new Vector2[_doors.Length]; _g._doorY = new float[_doors.Length]; _g._doorOk = new bool[_doors.Length];
            _g._doorCell = new int[_doors.Length]; _g._doorSurf = new int[_doors.Length];
            for (int i = 0; i < _doors.Length; i++) { _g._doorAt[i] = _doors[i].Pos; _g._doorY[i] = _doors[i].Y; _g._doorCell[i] = -1; _g._doorSurf[i] = -1; }
        }

        public bool Step()
        {
            if (_phase == 0)
            {
                int budget = 256;
                while (budget > 0)
                {
                    if (_si * 3 + 2 < _solid.Length) { Tri(_solid, _si * 3, false); _si++; budget--; }
                    else if (_wi * 3 + 2 < _water.Length) { Tri(_water, _wi * 3, true); _wi++; budget--; }
                    else { _phase = 1; _cellCursor = 0; break; }
                }
                return false;
            }
            if (_phase == 1)
            {
                int cells = _nx * _nz, end = Mathf.Min(cells, _cellCursor + 2048);
                for (; _cellCursor < end; _cellCursor++) FinalizeCell(_cellCursor);
                if (_cellCursor >= cells) _phase = 2;
                return false;
            }
            if (_phase == 2) { FitDoors(); _phase = 3; return false; }
            if (_phase == 3) { Bfs(); Stats(); _phase = 4; return true; }
            return true;
        }

        public void Finish() { while (!Step()) { } }

        void Tri(Vector3[] v, int i, bool water)
        {
            Vector3 a = v[i], b = v[i + 1], c = v[i + 2];
            float abx = b.x - a.x, aby = b.y - a.y, abz = b.z - a.z;
            float acx = c.x - a.x, acy = c.y - a.y, acz = c.z - a.z;
            float nx = aby * acz - abz * acy;
            float ny = abz * acx - abx * acz;
            float nz = abx * acy - aby * acx;
            float lenSq = nx * nx + ny * ny + nz * nz;
            if (lenSq < 1e-16f) return;
            if (ny * ny <= 0.36f * lenSq) return;
            bool up = ny > 0f;
            if (water && !up) return;
            float minx = a.x < b.x ? (a.x < c.x ? a.x : c.x) : (b.x < c.x ? b.x : c.x);
            float maxx = a.x > b.x ? (a.x > c.x ? a.x : c.x) : (b.x > c.x ? b.x : c.x);
            float minz = a.z < b.z ? (a.z < c.z ? a.z : c.z) : (b.z < c.z ? b.z : c.z);
            float maxz = a.z > b.z ? (a.z > c.z ? a.z : c.z) : (b.z > c.z ? b.z : c.z);
            float invCell = 1f / Cell;
            int ix0 = (int)System.Math.Floor((minx - _minX) * invCell); if (ix0 < 0) ix0 = 0; else if (ix0 >= _nx) ix0 = _nx - 1;
            int ix1 = (int)System.Math.Floor((maxx - _minX) * invCell); if (ix1 < 0) ix1 = 0; else if (ix1 >= _nx) ix1 = _nx - 1;
            int iz0 = (int)System.Math.Floor((minz - _minZ) * invCell); if (iz0 < 0) iz0 = 0; else if (iz0 >= _nz) iz0 = _nz - 1;
            int iz1 = (int)System.Math.Floor((maxz - _minZ) * invCell); if (iz1 < 0) iz1 = 0; else if (iz1 >= _nz) iz1 = _nz - 1;
            float bzCz = b.z - c.z, cxBx = c.x - b.x, czAz = c.z - a.z, axCx = a.x - c.x;
            float denom = bzCz * axCx + cxBx * (a.z - c.z);
            if (denom > -1e-9f && denom < 1e-9f) return;
            float invD = 1f / denom;
            float k0x = bzCz * invD, k0z = cxBx * invD;
            float k1x = czAz * invD, k1z = axCx * invD;
            float xStart = _minX + (ix0 + 0.5f) * Cell - c.x;
            float zCur = _minZ + (iz0 + 0.5f) * Cell - c.z;
            for (int iz = iz0; iz <= iz1; iz++, zCur += Cell)
            {
                int row = iz * _nx;
                float xCur = xStart;
                float l0Base = k0z * zCur, l1Base = k1z * zCur;
                for (int ix = ix0; ix <= ix1; ix++, xCur += Cell)
                {
                    float l0 = k0x * xCur + l0Base;
                    if (l0 < -0.001f) continue;
                    float l1 = k1x * xCur + l1Base;
                    if (l1 < -0.001f || l0 + l1 > 1.001f) continue;
                    float h = l0 * a.y + l1 * b.y + (1f - l0 - l1) * c.y;
                    int cell = ix + row;
                    if (water)
                    {
                        if (!_hasWater[cell] || h > _waterY[cell]) { _hasWater[cell] = true; _waterY[cell] = h; }
                    }
                    else if (up) Add(_up, _upN, cell, h);
                    else Add(_down, _downN, cell, h);
                }
            }
        }

        void Add(float[] arr, byte[] counts, int cell, float h)
        {
            int n = counts[cell], b = cell * MaxSurf;
            for (int i = 0; i < n; i++) if (Mathf.Abs(arr[b + i] - h) < 0.02f) return;
            if (n >= MaxSurf) return;
            arr[b + n] = h;
            counts[cell] = (byte)(n + 1);
        }

        void FinalizeCell(int cell)
        {
            int n = _upN[cell];
            if (n == 0) return;
            int b = cell * MaxSurf, dn = _downN[cell], outN = 0;
            for (int i = 0; i < n; i++)
            {
                float h = _up[b + i];
                if (_hasWater[cell] && h < _waterY[cell] - 0.02f) continue;
                bool bad = false;
                for (int j = 0; j < n && !bad; j++)
                {
                    float t = _up[b + j];
                    if (t <= h + 0.02f) continue;
                    bool ceil = false;
                    for (int k = 0; k < dn; k++)
                    {
                        float d = _down[b + k];
                        if (d > h + 0.02f && d < t - 0.02f) { ceil = true; break; }
                    }
                    if (!ceil) { bad = true; break; }
                }
                if (bad) continue;
                for (int k = 0; k < dn; k++)
                {
                    float d = _down[b + k];
                    if (d > h + 0.02f && d - h < FreeAir) { bad = true; break; }
                }
                if (bad) continue;
                _up[b + outN++] = h;
            }
            _upN[cell] = (byte)outN;
        }

        int CellOf(float x, float z)
        {
            float fx = (x - _minX) / Cell, fz = (z - _minZ) / Cell;
            int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz);
            if (ix == _nx && x <= _maxX + 1e-4f) ix = _nx - 1;
            if (iz == _nz && z <= _maxZ + 1e-4f) iz = _nz - 1;
            if (ix < 0 || ix >= _nx || iz < 0 || iz >= _nz) return -1;
            return ix + iz * _nx;
        }

        void FitDoors()
        {
            int rad = Mathf.CeilToInt(2.5f / Cell);
            for (int d = 0; d < _doors.Length; d++)
            {
                RoomDoor raw = _doors[d];
                int rc = CellOf(raw.Pos.x, raw.Pos.y);
                int cx = rc >= 0 ? rc % _nx : Mathf.Clamp(Mathf.FloorToInt((raw.Pos.x - _minX) / Cell), 0, _nx - 1);
                int cz = rc >= 0 ? rc / _nx : Mathf.Clamp(Mathf.FloorToInt((raw.Pos.y - _minZ) / Cell), 0, _nz - 1);
                int bestCell = -1, bestS = -1;
                float bestScore = float.MaxValue, bestY = raw.Y;
                Vector2 bestPos = raw.Pos;
                for (int dz = -rad; dz <= rad; dz++)
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        int ix = cx + dx, iz = cz + dz;
                        if (ix < 0 || ix >= _nx || iz < 0 || iz >= _nz) continue;
                        int cell = ix + iz * _nx, n = _upN[cell];
                        if (n == 0) continue;
                        float px = _minX + (ix + 0.5f) * Cell, pz = _minZ + (iz + 0.5f) * Cell;
                        float dxz = Mathf.Sqrt((px - raw.Pos.x) * (px - raw.Pos.x) + (pz - raw.Pos.y) * (pz - raw.Pos.y));
                        if (dxz > 2.5f + 1e-4f) continue;
                        for (int s = 0; s < n; s++)
                        {
                            float h = _up[cell * MaxSurf + s];
                            float dy = Mathf.Abs(h - raw.Y);
                            float score = dxz + dy * 0.75f;
                            if (score >= bestScore) continue;
                            bestScore = score; bestCell = cell; bestS = s; bestY = h;
                            bestPos = cell == rc && dy <= 0.35f ? raw.Pos : new Vector2(px, pz);
                        }
                    }
                if (bestCell >= 0)
                {
                    _g._doorAt[d] = bestPos; _g._doorY[d] = bestY; _g._doorOk[d] = true;
                    _g._doorCell[d] = bestCell; _g._doorSurf[d] = bestS;
                }
                else { _g._doorOk[d] = false; _g._doorCell[d] = -1; _g._doorSurf[d] = -1; }
            }
        }

        void Bfs()
        {
            int head = 0, tail = 0;
            for (int d = 0; d < _doors.Length; d++)
            {
                if (!_g._doorOk[d]) continue;
                int cell = _g._doorCell[d], s = _g._doorSurf[d];
                _g._reach[cell] |= (byte)(1 << s);
                _queue[tail++] = cell * MaxSurf + s;
            }
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (head < tail)
            {
                int node = _queue[head++];
                int cell = node / MaxSurf, ix = cell % _nx, iz = cell / _nx;
                float h = _up[node];
                for (int d = 0; d < 4; d++)
                {
                    int nx = ix + dx[d], nz = iz + dz[d];
                    if (nx < 0 || nx >= _nx || nz < 0 || nz >= _nz) continue;
                    int nc = nx + nz * _nx, nb = nc * MaxSurf, nn = _upN[nc];
                    byte nr = _g._reach[nc];
                    for (int j = 0; j < nn; j++)
                    {
                        if ((nr & (1 << j)) != 0) continue;
                        if (Mathf.Abs(_up[nb + j] - h) > StepUp + 1e-4f) continue;
                        _g._reach[nc] = (byte)(nr | (1 << j));
                        _queue[tail++] = nb + j;
                    }
                }
            }
        }

        void Stats()
        {
            float mn = float.MaxValue, mx = float.MinValue;
            int cells = _nx * _nz;
            for (int c = 0; c < cells; c++)
            {
                byte reach = _g._reach[c];
                if (reach == 0) continue;
                int n = _upN[c], b = c * MaxSurf;
                for (int s = 0; s < n; s++)
                {
                    if ((reach & (1 << s)) == 0) continue;
                    float h = _up[b + s];
                    if (h < mn) mn = h;
                    if (h > mx) mx = h;
                }
            }
            if (mn > mx) { mn = 0f; mx = 1f; }
            _g.MinFloorY = mn; _g.MaxFloorY = mx; _g._near = mn;
        }
    }
}
