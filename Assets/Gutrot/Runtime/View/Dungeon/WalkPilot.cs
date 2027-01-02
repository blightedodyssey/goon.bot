using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Walks door to door on the RoomGround grid in -dungeon walk -pilot N mode.</summary>
    public sealed class WalkPilot
    {
        const float StuckLimit = 30f;
        readonly List<Vector2> _path = new List<Vector2>(512);
        readonly float _maxTime;
        float _roomTime, _totalTime;
        int _targetDoor, _way, _visited;
        string _roomName;
        bool _hasPath, _loopDone, _needOutFirst;
        Vector2 _outSpot;

        public bool Done => _loopDone;

        public WalkPilot(float maxTime)
        {
            _maxTime = maxTime > 0f ? maxTime : 180f;
        }

        public void OnEnter(RoomInfo info, RoomGround ground, int entryDoor, bool crossedDoor)
        {
            if (crossedDoor && !string.IsNullOrEmpty(_roomName))
            {
                Debug.Log($"PILOT: room {_roomName} ok {_roomTime:0.00}");
                _visited++;
                if (_visited >= RoomBook.All.Length)
                {
                    _loopDone = true;
                    Debug.Log("PILOT: done");
                    Application.Quit();
                    return;
                }
            }
            _roomName = info.Name;
            _roomTime = 0f;
            _hasPath = false;
            _way = 0;
            _needOutFirst = false;

            if (ground.DoorCount <= 1)
            {
                _targetDoor = 0;
                _needOutFirst = true;
                RoomDoor d0 = ground.DoorInfo(0);
                _outSpot = ground.DoorAt(0) + d0.In * 5f;
            }
            else
            {
                int best = -1;
                float bestDist = -1f;
                Vector2 from = entryDoor >= 0 && entryDoor < ground.DoorCount ? ground.DoorAt(entryDoor) : info.Start;
                for (int i = 0; i < ground.DoorCount; i++)
                {
                    if (i == entryDoor || !ground.DoorOk(i)) continue;
                    if (entryDoor >= 0 && entryDoor < ground.DoorCount && !ground.Reachable(entryDoor, i)) continue;
                    float dist = (ground.DoorAt(i) - from).sqrMagnitude;
                    if (dist > bestDist) { bestDist = dist; best = i; }
                }
                if (best < 0) best = (entryDoor + 1) % ground.DoorCount;
                _targetDoor = best;
            }
        }

        public void OnTeleportSkipped()
        {
            _visited++;
            if (_visited >= RoomBook.All.Length)
            {
                _loopDone = true;
                Debug.Log("PILOT: done");
                Application.Quit();
            }
        }

        public DungeonWant Think(Ring ring, RoomGround ground, float dt, out bool teleportNext)
        {
            teleportNext = false;
            var w = new DungeonWant();
            if (_loopDone || ground == null || ground.DoorCount == 0) return w;

            _roomTime += dt;
            _totalTime += dt;
            if (_totalTime >= _maxTime)
            {
                _loopDone = true;
                Debug.Log("PILOT: done");
                Application.Quit();
                return w;
            }
            if (_roomTime >= StuckLimit)
            {
                Debug.Log($"PILOT: room {ground.Name} STUCK at {ring.Hero.P.x:0.00} {ring.Hero.P.y:0.00}");
                teleportNext = true;
                return w;
            }

            Vector2 heroP = ring.Hero.P;
            if (_needOutFirst)
            {
                if ((_outSpot - heroP).magnitude < 1.5f) { _needOutFirst = false; _hasPath = false; }
            }

            Vector2 goalPos = _needOutFirst ? _outSpot : ground.DoorAt(_targetDoor);
            float goalY = _needOutFirst ? ground.Height(_outSpot.x, _outSpot.y, ring.Hero.GroundY) : ground.DoorHeight(_targetDoor);

            if (!_needOutFirst && (goalPos - heroP).magnitude <= 1.15f)
            {
                RoomDoor td = ground.DoorInfo(_targetDoor);
                Vector2 intoDoor = (goalPos - heroP);
                Vector2 dir = (intoDoor.sqrMagnitude > 0.04f ? intoDoor.normalized : Vector2.zero) - td.In * 1.5f;
                if (dir.sqrMagnitude < 1e-4f) dir = -td.In;
                dir.Normalize();
                w.Move = Yard.ScreenMove(dir);
                w.Aim = dir;
                return w;
            }

            if (!_hasPath)
            {
                _hasPath = ground.Path(heroP, ring.Hero.GroundY, goalPos, goalY, _path);
                _way = 0;
            }

            Vector2 steer = goalPos;
            if (_hasPath && _path.Count > 0)
            {
                while (_way < _path.Count - 1 && (_path[_way] - heroP).magnitude < 0.6f) _way++;
                int look = Mathf.Min(_path.Count - 1, _way + 2);
                steer = _path[look];
            }

            Vector2 to = steer - heroP;
            if (to.sqrMagnitude > 1e-4f)
            {
                Vector2 dir = to.normalized;
                w.Move = Yard.ScreenMove(dir);
                w.Aim = dir;
            }
            return w;
        }
    }
}
