using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Draws the belly map as a tiny world hanging inside the orb. It keeps its own sense of up and lags behind.</summary>
    public sealed class BellyView : MonoBehaviour
    {
        sealed class Piece { public Room Room; public Transform At; public MeshFilter Mesh; public float Size, Speed, Delay; public bool Leaving; }

        readonly Dictionary<Room, Piece> _pieces = new Dictionary<Room, Piece>();
        readonly List<Piece> _all = new List<Piece>();
        BellyMap _map;
        Transform _tray;
        float _fit = 0.35f;
        Vector3 _offset;
        Vector2 _tilt, _tiltSpeed;
        float _turn;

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
                p = new Piece { Room = room, At = go.transform, Mesh = go.AddComponent<MeshFilter>() };
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Look.Inside;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _pieces.Add(room, p);
                _all.Add(p);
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

            transform.rotation = Quaternion.Euler(-_tilt.y, 0f, _tilt.x) * Quaternion.Euler(0f, _turn, 0f);
            _tray.localPosition = _offset;
            _tray.localScale = Vector3.one * _fit;

            for (int i = _all.Count - 1; i >= 0; i--)
            {
                Piece p = _all[i];
                if (p.Delay > 0f) { p.Delay -= dt; continue; }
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
            }
        }

        Vector3[] _fly;

        /// <summary>The burst: every room is thrown out into the meadow.</summary>
        public void Scatter(float radius)
        {
            _fly = new Vector3[_all.Count];
            for (int i = 0; i < _all.Count; i++)
            {
                Transform t = _all[i].At;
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
