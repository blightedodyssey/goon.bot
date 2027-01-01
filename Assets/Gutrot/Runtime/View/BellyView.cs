using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Draws the belly map as a tiny world hanging inside the orb. It keeps its own sense of up and lags behind.</summary>
    public sealed class BellyView : MonoBehaviour
    {
        sealed class Piece
        {
            public Room Room;
            public Transform At;
            public MeshFilter Mesh;
            public MeshRenderer Rend;
            public float Size, Speed, Delay, Key, Flash, GnawClock = -1f, Dim, FlashSet;
            public bool Leaving, Torn, TearAway, Tagged;
        }

        static readonly int TownId = Shader.PropertyToID("_GutTown"), DimId = Shader.PropertyToID("_GutRoomDim"), FlashId = Shader.PropertyToID("_GutRoomFlash");
        const float GnawFlash = 0.15f, GnawTear = 0.06f, GnawGone = 0.11f;

        readonly Dictionary<Room, Piece> _pieces = new Dictionary<Room, Piece>();
        readonly List<Piece> _all = new List<Piece>();
        MaterialPropertyBlock _block;
        BellyMap _map;
        Transform _tray;
        float _fit = 0.35f;
        Vector3 _offset;
        Vector2 _tilt, _tiltSpeed;
        float _turn;

        /// <summary>Only the player's own belly shows hunger; other bellies (the elder's) leave these at zero.</summary>
        public bool Player;
        /// <summary>0 well fed, 1 starving: the town dims, its lights go out and it shivers.</summary>
        public float Hunger;
        /// <summary>A real meal: the lights flood back from the mouth outwards.</summary>
        public float ReliefFront, ReliefGlow;
        public Vector3 ReliefMouth;

        public float Turn => _turn;

        public void Build(BellyMap map)
        {
            _map = map;
            _tray = new GameObject("Tray").transform;
            _tray.SetParent(transform, false);
        }

        /// <summary>Where a room sits right now, in world space, so a falling meal can land on it.</summary>
        public Vector3 Place(Room room) => _tray.TransformPoint(room.Cell.Centre);
        public float RoomSize => _tray.lossyScale.x;

        public void Show(Room room, float delay)
        {
            if (!_pieces.TryGetValue(room, out Piece p))
            {
                var go = new GameObject("Room " + room.Kind);
                go.transform.SetParent(_tray, false);
                go.transform.localPosition = room.Cell.Centre;
                go.transform.localScale = Vector3.zero;
                p = new Piece
                {
                    Room = room, At = go.transform, Mesh = go.AddComponent<MeshFilter>(),
                    Key = 0.10f + 0.82f * Mathf.Repeat(Mathf.Sin(room.Seed * 0.1273f + 1.7f) * 43758.5453f, 1f)
                };
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Look.Inside;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.Rend = r;
                _pieces.Add(room, p);
                _all.Add(p);
                Paint(p, 0f, 0f);
            }
            else p.Speed += 6f;
            p.Delay = delay;
            Rebuild(p);
        }

        public void Redraw(Room room)
        {
            if (room != null && _pieces.TryGetValue(room, out Piece p)) { Rebuild(p); p.Speed += 3f; }
        }

        public void Remove(Room room)
        {
            if (!_pieces.TryGetValue(room, out Piece p)) return;
            _pieces.Remove(room);
            p.Leaving = true;
        }

        /// <summary>A gnaw: the room flashes raw red, then tears into blocks sucked into the middle and vanishes.</summary>
        public void Gnaw(Room room, bool gone)
        {
            if (!_pieces.TryGetValue(room, out Piece p)) return;
            p.GnawClock = 0.0001f;
            p.Flash = 1f;
            p.Torn = false;
            p.TearAway = gone;
            if (gone) _pieces.Remove(room);
            Paint(p, 0f, 1f);
        }

        void Paint(Piece p, float dim, float flash)
        {
            if (!Player || p.Rend == null) return;
            if (p.Tagged && Mathf.Abs(dim - p.Dim) < 0.002f && Mathf.Abs(flash - p.FlashSet) < 0.002f) return;
            p.Dim = dim;
            p.FlashSet = flash;
            p.Tagged = true;
            if (_block == null) _block = new MaterialPropertyBlock();
            _block.Clear();
            _block.SetFloat(TownId, 1f);
            _block.SetFloat(DimId, dim);
            _block.SetFloat(FlashId, flash);
            p.Rend.SetPropertyBlock(_block);
        }

        void Tear(Piece p)
        {
            float size = Mathf.Max(0.01f, _tray.lossyScale.x);
            Vector3 at = p.At.position + Vector3.up * (size * 0.35f);
            Color c = Color.Lerp(Look.Of(p.Room.Kind), new Color(1f, 0.10f, 0.04f), 0.65f);
            Fx.Tear(at, transform.position, c, 34, size * 0.24f, size * 0.85f, 0.42f);
        }

        static void Rebuild(Piece p)
        {
            if (p.Mesh.sharedMesh != null) Destroy(p.Mesh.sharedMesh);
            p.Mesh.sharedMesh = Shapes.Room(p.Room);
        }

        /// <summary>Called by the orb with this object's transform already at the orb's centre and scaled to its radius.</summary>
        public void Tick(float dt, Vector3 acceleration, float peek)
        {
            float k = 1f - Mathf.Exp(-5f * dt);
            // The map grows to one side or the other, so keep its middle, not its first room, in the middle of the orb.
            Vector3 low = Vector3.zero, high = Vector3.zero;
            foreach (Room r in _map.Rooms) { low = Vector3.Min(low, r.Cell.Centre); high = Vector3.Max(high, r.Cell.Centre); }
            Vector3 middle = (low + high) * 0.5f;
            float extent = 0.75f;
            foreach (Room r in _map.Rooms) extent = Mathf.Max(extent, (r.Cell.Centre - middle).magnitude);
            _fit = Mathf.Lerp(_fit, 0.9f / (extent + 1f), k);
            _offset = Vector3.Lerp(_offset, Vector3.down * 0.14f - middle * _fit, k);

            Vector2 push = Vector2.ClampMagnitude(new Vector2(acceleration.x, acceleration.z) * 0.9f, 16f);
            _tiltSpeed += ((push - _tilt) * 60f - _tiltSpeed * 7f) * dt;
            _tilt += _tiltSpeed * dt;
            _turn += dt * Mathf.Lerp(7f, 14f, peek);

            float tremble = Player ? Mathf.Clamp01(Hunger) : 0f;
            float shiverRot = 0f;
            Vector3 shiverPos = Vector3.zero;
            if (tremble > 0.001f)
            {
                float time = Time.time;
                shiverPos = new Vector3(
                    Mathf.Sin(time * 39.1f) + 0.5f * Mathf.Sin(time * 61.7f + 1.3f),
                    Mathf.Sin(time * 43.7f + 2.1f) * 0.6f,
                    Mathf.Sin(time * 36.3f + 4.2f) + 0.5f * Mathf.Sin(time * 57.9f + 0.7f)) * (0.018f * tremble);
                shiverRot = (Mathf.Sin(time * 47.3f) + 0.5f * Mathf.Sin(time * 71.9f + 2f)) * (1.4f * tremble);
            }
            transform.rotation = Quaternion.Euler(-_tilt.y + shiverRot * 0.7f, 0f, _tilt.x + shiverRot) * Quaternion.Euler(0f, _turn, 0f);
            _tray.localPosition = _offset + shiverPos;
            _tray.localScale = Vector3.one * _fit;

            float radius = Mathf.Max(transform.lossyScale.x, 1e-4f);
            float reliefFront = ReliefGlow > 0.001f ? ReliefFront * 2.3f : 0f;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                Piece p = _all[i];
                if (p.Delay > 0f) { p.Delay -= dt; continue; }
                if (p.GnawClock > 0f)
                {
                    p.GnawClock += dt;
                    float t = p.GnawClock;
                    p.Flash = Mathf.Clamp01(1f - t / GnawFlash);
                    if (!p.Torn && t >= GnawTear)
                    {
                        p.Torn = true;
                        Tear(p);
                    }
                    if (p.TearAway)
                    {
                        if (t >= GnawGone)
                        {
                            Destroy(p.Mesh.sharedMesh);
                            Destroy(p.At.gameObject);
                            _all.RemoveAt(i);
                            continue;
                        }
                        Paint(p, 0f, p.Flash);
                        continue;
                    }
                    if (t >= GnawFlash) { p.GnawClock = -1f; p.Flash = 0f; }
                }
                p.Speed += ((p.Leaving ? 0f : 1f) - p.Size) * 210f * dt - p.Speed * 12f * dt;
                p.Size = Mathf.Max(0f, p.Size + p.Speed * dt);
                if (p.Leaving && p.Size < 0.03f)
                {
                    Destroy(p.Mesh.sharedMesh);
                    Destroy(p.At.gameObject);
                    _all.RemoveAt(i);
                    continue;
                }
                p.At.localScale = new Vector3(1f, p.Size, 1f) * Mathf.Min(1f, p.Size * 1.2f);
                if (Player)
                {
                    float dim = Mathf.SmoothStep(p.Key - 0.06f, p.Key + 0.06f, Mathf.Clamp01(Hunger));
                    if (ReliefGlow > 0.001f && reliefFront > 0f)
                    {
                        float d = (p.At.position - ReliefMouth).magnitude / radius;
                        if (d < reliefFront + 0.25f)
                        {
                            float pass = Mathf.Clamp01((reliefFront - d) / 0.25f);
                            dim *= 1f - pass * Mathf.Clamp01(ReliefGlow);
                        }
                    }
                    Paint(p, dim, p.Flash);
                }
            }
        }

        Vector3[] _fly;

        /// <summary>The burst: every room is thrown out into the meadow.</summary>
        public void Scatter(float radius)
        {
            _fly = new Vector3[_all.Count];
            for (int i = 0; i < _all.Count; i++)
            {
                Piece p = _all[i];
                Transform t = p.At;
                if (Player && p.Rend != null)
                {
                    if (_block == null) _block = new MaterialPropertyBlock();
                    _block.Clear();
                    _block.SetFloat(TownId, 0f);
                    _block.SetFloat(DimId, 0f);
                    _block.SetFloat(FlashId, 0f);
                    p.Rend.SetPropertyBlock(_block);
                    p.Tagged = false;
                }
                Vector3 out_ = t.position - transform.position;
                t.SetParent(null, true);
                _fly[i] = (out_.normalized + Vector3.up * 0.9f + Random.insideUnitSphere * 0.5f) * (3f + radius * 3f);
                t.localScale = Vector3.one * Mathf.Max(0.15f, _fit * radius * 1.8f);
            }
        }

        public void Drift(float dt)
        {
            for (int i = 0; i < _fly.Length; i++)
            {
                Transform t = _all[i].At;
                float floor = Ground.Height(t.position) + 0.05f;
                if (t.position.y <= floor && _fly[i].y < 0f) { _fly[i] *= 0.4f; _fly[i].y *= -1f; }
                _fly[i] += Vector3.down * (11f * dt);
                Vector3 p = t.position + _fly[i] * dt;
                p.y = Mathf.Max(p.y, floor);
                t.position = p;
                t.Rotate(new Vector3(60f + i * 7 % 90, 90f, 40f) * (dt * Mathf.Clamp01(_fly[i].magnitude * 0.3f)));
            }
        }

        void OnDestroy()
        {
            foreach (Piece p in _all) if (p.Mesh != null) Destroy(p.Mesh.sharedMesh);
        }
    }
}
