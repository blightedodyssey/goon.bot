using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The small copy of you: the same skin and springs as outside, at one fixed size.</summary>
    public sealed class DiveBody
    {
        const float Hover = 0.85f;

        readonly Transform _at, _turn, _shadow;
        readonly OrbSkin _skin;
        float _tick;
        readonly Transform[] _held = new Transform[DiveRun.MaxHeld];
        readonly List<Transform> _shots = new List<Transform>();
        readonly Transform _parent;
        Vector3 _face = Vector3.forward, _prev;
        float _stretch = 1f, _stretchSpeed, _bulge = 2f, _jelly, _pulse, _hurt;
        bool _full, _ready;
        readonly PowerSet _powers;
        readonly Beads _beads;

        public float Glow { get; private set; }
        public Vector3 World => _at.position;

        public DiveBody(Transform parent, BellyMap map, PowerSet powers, Vector3 face)
        {
            _powers = powers;
            _parent = parent;
            _face = face;
            _at = new GameObject("Small orb").transform;
            _at.SetParent(parent, false);
            _beads = new Beads(_at);
            _turn = new GameObject("Body").transform;
            _turn.SetParent(_at, false);
            _skin = _turn.gameObject.AddComponent<OrbSkin>();
            _skin.Build();
            // Your petals are your last meals, here too.
            for (int i = Mathf.Max(0, map.Rooms.Count - OrbSkin.Petals); i < map.Rooms.Count; i++) _skin.Regrow(Look.Of(map.Rooms[i].Kind));

            var ball = new MeshKit();
            ball.Blob(Color.white, Color.white, 0f, 0f, 8, 12);
            _shadow = DiveParts.Make("Shadow", _at, ball.Bake("Shadow"), Look.Solid, true);
            _shadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            _shadow.localScale = Vector3.one * (DiveRun.Radius * 0.95f);
            for (int i = 0; i < _held.Length; i++)
            {
                _held[i] = DiveParts.Make("Held", _at, null, Look.Inside, false);
                _held[i].gameObject.SetActive(false);
            }
        }

        public void Splash() { _stretchSpeed = -11f; _jelly = 0.14f; }

        public void Tick(float dt, DiveRun run, DiveEvents e, float fall)
        {
            React(run, e);

            _stretchSpeed += ((1f - _stretch) * 260f - _stretchSpeed * 15f) * dt;
            _stretch = Mathf.Clamp(_stretch + _stretchSpeed * dt, 0.62f, 1.5f);
            _jelly *= Mathf.Exp(-4.5f * dt);
            _bulge += dt / 0.4f;
            _pulse = Mathf.Max(0f, _pulse - dt * 6f);
            Glow = Mathf.Max(0f, Glow - dt * 1.6f);
            _hurt = Mathf.Max(0f, _hurt - dt);

            float speed = Mathf.Clamp01(run.Velocity.magnitude / DiveRun.Speed), R = DiveRun.Radius;
            _face = Vector3.Slerp(_face, run.Facing, 1f - Mathf.Exp(-(run.Mouth.Inhaling ? 22f : 12f) * dt));
            _face.y = 0f;
            if (_face.sqrMagnitude < 1e-3f) _face = run.Facing;
            float along = _stretch * (1f + speed * 0.05f), across = 1f / Mathf.Sqrt(along);
            _at.localPosition = run.Position + Vector3.up * (Hover + Mathf.Sin(Time.time * 2.4f) * 0.05f + fall);
            _turn.localRotation = Quaternion.LookRotation(_face) * Quaternion.Euler(speed * 7f - fall * 20f, 0f, 0f);
            // While nothing can hurt, it flutters.
            float flutter = _hurt > 0f ? 1f + Mathf.Sin(Time.time * 45f) * 0.07f : 1f;
            // Something in there is about to go off: it swells, faster and faster, and ticks.
            float fuse = run.RuleOf(run.Room).Fuse;
            _tick = fuse > 0f ? _tick + dt * Mathf.Lerp(3f, 13f, fuse) : 0f;
            if (fuse > 0f)
            {
                flutter *= 1f + fuse * 0.35f + Mathf.Abs(Mathf.Sin(_tick * Mathf.PI)) * 0.16f;
                Glow = Mathf.Max(Glow, fuse);
                if ((int)_tick != (int)(_tick - dt * Mathf.Lerp(3f, 13f, fuse))) Sfx.Tick(fuse);
            }
            _turn.localScale = new Vector3(across, across, along) * (R * flutter);

            // A petal won back is a petal you can see.
            if (_skin.PetalCount < run.Petals) _skin.Regrow(Look.Of(run.Room.Kind));
            _skin.Openness = Mathf.Max(run.Mouth.Openness, _pulse * 0.5f);
            _skin.BulgeAt = _bulge;
            _skin.Jelly = _jelly;
            _skin.Lift = Mathf.Max(speed, Mathf.Clamp01(fall));
            _skin.Refresh(dt);
            Sfx.Breath(run.Mouth.Inhaling ? Mathf.Clamp01(run.Mouth.Openness) : 0f, 0f, R);

            for (int i = 0; i < _held.Length; i++)
            {
                bool has = i < run.Held.Count;
                if (_held[i].gameObject.activeSelf != has) _held[i].gameObject.SetActive(has);
                if (!has) continue;
                _held[i].GetComponent<MeshFilter>().sharedMesh = DiveShapes.Food(run.Held[i]);
                float a = Time.time * 1.2f + i * 2.1f;
                _held[i].localPosition = new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a * 1.3f) * 0.08f, Mathf.Sin(a) * 0.22f);
                _held[i].localScale = Vector3.one * 0.17f;
            }
            _beads.Tick(_powers, R, 1f);
            Shots(run);
            Trail(dt);
        }

        /// <summary>Stops every trail this body started. Call before the dive is destroyed.</summary>
        public void EndTrails()
        {
            Smear.Untrack(_at);
            _ready = false;
            for (int i = 0; i < _shots.Count; i++) Smear.Untrack(_shots[i]);
        }

        void Trail(float dt)
        {
            Vector3 now = _at.position;
            if (_ready && dt > 1e-5f)
            {
                Vector3 step = now - _prev;
                if (step.sqrMagnitude <= 16f)
                {
                    if (step.sqrMagnitude > 4f * dt * dt) Smear.Track(_at, DiveRun.Radius * 0.7f, Look.Skin, Look.Honey);
                    else Smear.Untrack(_at);
                }
            }
            _prev = now;
            _ready = true;
        }

        void React(DiveRun run, DiveEvents e)
        {
            if (e == DiveEvents.None) return;
            float R = DiveRun.Radius;
            if ((e & DiveEvents.Opened) != 0) { _stretchSpeed -= 3.5f; Sfx.Open(R); }
            if ((e & DiveEvents.Ate) != 0) { _full = true; Fx.Puff(World + run.Facing * R, Look.Honey, 6, 0.1f, 2f); }
            if ((e & DiveEvents.Closed) != 0)
            {
                if (_full)
                {
                    _bulge = 0f;
                    _skin.BulgeSize = 0.3f;
                    _stretchSpeed += 9f;
                    _jelly = 0.08f;
                    Glow = 1f;
                    Game.Freeze(0.05f);
                    Game.Shake(0.18f);
                    Sfx.Gulp(R, 0.5f);
                }
                else { _stretchSpeed += 3f; Sfx.Chomp(R); }
                _full = false;
            }
            if ((e & DiveEvents.Spat) != 0)
            {
                _stretchSpeed -= 9f;
                _pulse = 1f;
                _jelly = 0.07f;
                Game.Shake(0.15f);
                Sfx.Spit(R);
                Fx.Puff(World + run.Facing * R, Look.Skin, 8, 0.1f, 4f);
            }
            if ((e & DiveEvents.Struck) != 0) { Sfx.Pop(0.7f); Game.Freeze(0.05f); Game.Shake(0.3f); }
            if ((e & DiveEvents.Blocked) != 0)
            {
                _hurt = 0.8f;
                _jelly = 0.1f;
                Game.Freeze(0.05f);
                Game.Shake(0.25f);
                Sfx.Bump(R, 8f);
                Fx.Puff(World, Look.Leaf, 16, 0.1f, 6f);
            }
            if ((e & DiveEvents.Hurt) != 0)
            {
                _skin.Shed();
                _hurt = 1.2f;
                _jelly = 0.16f;
                _stretchSpeed -= 10f;
                Game.Freeze(0.08f);
                Game.Shake(0.55f);
                Sfx.Tonk(R);
                Fx.Puff(World, Look.Skin, 18, 0.16f, 5f);
            }
        }

        void Shots(DiveRun run)
        {
            for (int i = 0; i < Mathf.Max(run.Shots.Count, _shots.Count); i++)
            {
                if (i == _shots.Count) _shots.Add(DiveParts.Make("Shot", _parent, null, Look.Inside, false));
                Transform t = _shots[i];
                bool flying = i < run.Shots.Count;
                // It went out this frame, so it hit something where it was last drawn.
                if (!flying && t.gameObject.activeSelf) Fx.Puff(t.position, Look.Butter, 10, 0.14f, 5f);
                if (t.gameObject.activeSelf != flying) t.gameObject.SetActive(flying);
                if (!flying) { Smear.Untrack(t); continue; }
                DiveShot s = run.Shots[i];
                t.GetComponent<MeshFilter>().sharedMesh = s.Kind == FoodKind.OldTooth ? DiveShapes.Part(PartKind.Chip) : Shapes.Food(s.Kind, 0);
                t.localPosition = s.At + Vector3.up * Hover;
                t.localRotation = Quaternion.Euler(Time.time * 700f, Time.time * 500f, 0f);
                t.localScale = Vector3.one * DiveRun.ShotRadius;
                if (s.Velocity.sqrMagnitude > 4f) Smear.Track(t, DiveRun.ShotRadius * 1.4f, Look.Of(s.Kind), Look.Butter);
                else Smear.Untrack(t);
            }
        }
    }
}
