using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>The belly at walking size. DiveRun decides everything that happens here; this shows it.</summary>
    public sealed class DiveWorld : MonoBehaviour
    {
        /// <summary>Far under the meadow, so neither place can see the other.</summary>
        public static readonly Vector3 Origin = new Vector3(0f, -500f, 0f);
        const float Climb = 0.7f, Savour = 1.9f, FallFrom = 26f;

        static readonly string[] Plants = { "fern", "mushrooms", "tuft" };
        static readonly string[] Hard = { "rock", "column", "lantern", "doorway" };
        static readonly string[] Creatures =
        {
            "puffcap", "pebblet", "dewbead", "ribcurl", "thornbud", "glowgrub", "oldtooth", "tidebell", "sneezel", "hushmoth"
        };

        sealed class Piece { public Transform Memory, Shell, Vault; }
        sealed class FarTown { public Transform At; public Vector3 Base; public float Phase, Rate; }

        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly List<Piece> _pieces = new List<Piece>();
        BellyMap _map;
        DiveParts _parts;
        DiveBody _body;
        Transform _heart, _lamps;
        FarTown[] _towns;
        int[] _towards;
        float _awake, _won = -1f, _climb, _lost, _beat, _fresh, _heartDown;
        bool _letGo, _landed, _trailsOff;
        int _said;

        public DiveRun Run { get; private set; }
        public bool Won => Run.Won;
        public bool Lost => _lost > 0f;
        /// <summary>True when it is time to go back out.</summary>
        public bool Leave { get; private set; }
        public Vector3 Body => _body.World;

        public void Build(BellyMap map, PowerSet powers, int seed, int harder, float cameraYaw, Room boss = null)
        {
            transform.position = Origin;
            _map = map;
            var plan = new DivePlan(map, seed, harder, boss);
            Run = new DiveRun(plan, powers);
            _towards = DiveSteer.Towards(plan, plan.Heart);
            _parts = new DiveParts(transform);
            _body = new DiveBody(transform, map, powers, DiveSteer.Turn(cameraYaw, 0f, 1f));
            _heart = DiveParts.Make("Heart", transform, DiveShapes.Heart(), Look.Inside, false);
            _lamps = DiveParts.Make("Lamps", transform, DiveShapes.Lamps(), Look.Actor != null ? Look.Actor : Look.Inside, false);
            if (Look.Actor != null)
            {
                var bulbs = new MaterialPropertyBlock();
                bulbs.SetFloat("_Coat", 1f);
                _lamps.GetComponent<MeshRenderer>().SetPropertyBlock(bulbs);
            }
            _heart.gameObject.SetActive(false);
            _lamps.gameObject.SetActive(false);
            HangHeart();
            HangTowns();
        }

        /// <summary>Builds some of the rooms, a few per frame, while the camera is still outside. True when all are there.</summary>
        public bool Grow(int count)
        {
            Material skin = Look.Belly != null ? Look.Belly : Look.Gut;
            while (count-- > 0 && _pieces.Count < Run.Plan.Rooms.Length)
            {
                DiveRoom at = Run.Plan.Rooms[_pieces.Count];
                Room room = _map.Rooms[at.Index];
                var piece = new Piece
                {
                    // The very mesh that hangs in the orb, so the landing starts from what was seen.
                    Memory = Show("Memory", at, Shapes.Room(room), Look.Inside, true),
                    Shell = Show("Shell", at, DiveShapes.Shell(room), skin, false),
                    Vault = Show("Vault", at, DiveShapes.Vault(room, at.IsHeart), skin, false)
                };
                if (Look.Belly != null)
                {
                    Tint(piece.Shell, room.Kind);
                    Tint(piece.Vault, room.Kind);
                }
                _pieces.Add(piece);
                Dress(at);
            }
            return _pieces.Count == Run.Plan.Rooms.Length;
        }

        static void Tint(Transform t, FoodKind kind)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_RoomTint", Look.Of(kind));
            t.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }

        static bool HasPaint(string name) =>
            Resources.Load<Texture2D>("Paint/" + name + "_0") != null || Resources.Load<Texture2D>("Paint/" + name + "_2") != null;

        static string Creature(FoodKind kind)
        {
            int i = (int)kind;
            return i >= 0 && i < Creatures.Length ? Creatures[i] : Plants[0];
        }

        void HangHeart()
        {
            if (!HasPaint("heart")) return;
            Card card = Card.Make("heart", 3.6f, Vector3.zero, false);
            var rend = card.GetComponent<MeshRenderer>();
            if (rend == null || !rend.enabled) { Destroy(card.gameObject); return; }
            rend.shadowCastingMode = ShadowCastingMode.Off;
            card.transform.SetParent(_heart, false);
            card.transform.localPosition = new Vector3(0f, -card.Height * 0.5f, 0f);
            _heart.GetComponent<MeshRenderer>().enabled = false;
        }

        void HangTowns()
        {
            if (!HasPaint("town")) return;
            _towns = new FarTown[5];
            for (int i = 0; i < _towns.Length; i++)
            {
                Card card = Card.Make("town", 8f + i * 0.7f, Vector3.zero, false);
                var rend = card.GetComponent<MeshRenderer>();
                if (rend == null || !rend.enabled) { Destroy(card.gameObject); continue; }
                rend.shadowCastingMode = ShadowCastingMode.Off;
                card.transform.SetParent(transform, false);
                float a = (i * 72f + 18f) * Mathf.Deg2Rad, radius = 36f + i * 8f;
                var basis = new Vector3(Mathf.Cos(a) * radius, 22f + i * 4.5f, Mathf.Sin(a) * radius);
                card.transform.localPosition = basis;
                _towns[i] = new FarTown { At = card.transform, Base = basis, Phase = i * 1.7f, Rate = 0.12f + i * 0.025f };
            }
        }

        /// <summary>Plants and the sleeping creature, in the corners. Never the middle, a door, or a part.</summary>
        void Dress(DiveRoom at)
        {
            var rng = new System.Random(_map.Rooms[at.Index].Seed);
            int want = 6 + rng.Next(5);
            var put = new Vector3[want];
            int n = 0;
            RoomRule rule = Run.RuleOf(at);
            for (int t = 0; t < 48 && n < want; t++)
            {
                int s = rng.Next(6);
                Vector3 dir = DivePlan.Normal(s) + DivePlan.Normal((s + 1) % 6);
                if (dir.sqrMagnitude < 1e-4f) continue;
                dir.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                float along = ((float)rng.NextDouble() - 0.5f) * 1.5f;
                float rad = DivePlan.Wall * (0.78f + (float)rng.NextDouble() * 0.1f);
                Vector3 local = dir * rad + side * along;
                float keep = DivePlan.Wall - 0.55f;
                if (local.magnitude > keep) local = local.normalized * keep;
                if (local.magnitude < DivePlan.Wall * 0.7f) continue;
                if (!Open(at, rule, local, put, n)) continue;
                int roll = rng.Next(10);
                string name = roll < 5 ? Plants[rng.Next(Plants.Length)] : roll < 8 ? Creature(at.Kind) : Hard[rng.Next(Hard.Length)];
                float h = (roll < 5 ? 1.8f : 1.1f) + (float)rng.NextDouble() * (roll < 5 ? 1.8f : 0.7f);
                if (!Stand(name, h, at.Centre + local, roll < 5)) continue;
                put[n++] = local;
            }
        }

        static bool Open(DiveRoom room, RoomRule rule, Vector3 local, Vector3[] put, int n)
        {
            float door = DivePlan.DoorHalf + 0.9f;
            for (int i = 0; i < room.Doors.Length; i++)
            {
                Vector3 d = local - DivePlan.Normal(room.Doors[i].Side) * DivePlan.Wall;
                d.y = 0f;
                if (d.sqrMagnitude < door * door) return false;
            }
            for (int i = 0; i < rule.Parts.Count; i++)
            {
                DivePart p = rule.Parts[i];
                Vector3 d = local - p.At;
                d.y = 0f;
                float need = p.Size + 1.7f;
                if (d.sqrMagnitude < need * need) return false;
            }
            for (int i = 0; i < n; i++)
                if ((local - put[i]).sqrMagnitude < 4.84f) return false;
            return true;
        }

        bool Stand(string name, float height, Vector3 at, bool sway)
        {
            if (!HasPaint(name)) return false;
            Card card = Card.Make(name, height, Vector3.zero, sway);
            var rend = card.GetComponent<MeshRenderer>();
            if (rend == null || !rend.enabled) { Destroy(card.gameObject); return false; }
            rend.shadowCastingMode = ShadowCastingMode.Off;
            card.transform.SetParent(transform, false);
            card.transform.localPosition = at;
            card.StandAside();
            return true;
        }

        Transform Show(string name, DiveRoom at, Mesh mesh, Material material, bool shown)
        {
            _meshes.Add(mesh);
            Transform t = DiveParts.Make(name, transform, mesh, material, false);
            t.localPosition = at.Centre;
            t.localScale = Vector3.one * DivePlan.Scale;
            t.gameObject.SetActive(shown);
            return t;
        }

        /// <summary>The way down, 0 to 1. Each meal melts into its floor, the ribs close overhead, and what it turned into wakes up.</summary>
        public void Fall(float dt, float u)
        {
            float melt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.85f, u)), rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u));
            foreach (Piece p in _pieces)
            {
                Stand(p.Memory, 1f - melt, melt > 0f ? 0.985f : 1f, melt > 0f ? -0.06f : 0f);
                Stand(p.Shell, melt > 0f ? 1f : 0f, 1f, 0f);
                Stand(p.Vault, rise, 1f, 0f);
            }
            _awake = Mathf.InverseLerp(0.65f, 1f, u);
            float left = 1f - u;
            Show(dt, DiveEvents.None, left * left * FallFrom);
            if (u < 1f || _landed) return;
            _landed = true;
            _body.Splash();
            Sfx.Land(Run.Room.Kind, _map.Rooms.Count);
            Sfx.Bump(1.4f, 9f);
            Game.Shake(0.5f);
            Fx.Puff(Body, Look.Of(Run.Room.Kind), 22, 0.2f, 5f);
        }

        /// <summary>The way up, 0 to 1: the rooms turn back into the ones that hang in the orb.</summary>
        public void Rise(float dt, float u)
        {
            float fold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, u));
            foreach (Piece p in _pieces)
            {
                Stand(p.Memory, fold, fold < 1f ? 0.985f : 1f, fold < 1f ? -0.06f : 0f);
                Stand(p.Shell, fold < 1f ? 1f : 0f, 1f, 0f);
                Stand(p.Vault, 1f - fold, 1f, 0f);
            }
            _awake = 1f - Mathf.Clamp01(u * 2.5f);
            Show(dt, DiveEvents.None, u * u * FallFrom);
            if (u >= 1f) EndTrails();
        }

        static void Stand(Transform t, float tall, float wide, float y)
        {
            bool shown = tall > 0.001f;
            if (t.gameObject.activeSelf != shown) t.gameObject.SetActive(shown);
            if (!shown) return;
            t.localScale = new Vector3(wide, tall, wide) * DivePlan.Scale;
            Vector3 p = t.localPosition;
            p.y = y;
            t.localPosition = p;
        }

        public void Tick(float dt, Intent want, float cameraYaw)
        {
            _awake = 1f;
            DiveEvents e = Run.Tick(dt, DiveSteer.Read(Run, want, cameraYaw));
            if ((e & DiveEvents.Entered) != 0) { _fresh = 1f; Sfx.Land(Run.Room.Kind, ++_said); }
            if ((e & DiveEvents.Won) != 0)
            {
                _won = 0f;
                Sfx.Gulp(1.4f, 1f);
                Sfx.Sting();
                Game.Freeze(0.12f);
                Game.Shake(0.6f);
                Fx.Puff(Body, Look.Honey, 40, 0.25f, 7f);
            }
            if (_won >= 0f) { _won += dt; Leave |= _won > Savour; }

            // The peek button climbs out, but not while it is still held from diving in.
            if (!want.Peek) { _letGo = true; _climb = Mathf.Max(0f, _climb - dt * 2f); }
            else if (_letGo) _climb += dt;
            // With the last petal gone there is nothing to hold on with, and the belly throws you back up.
            if (Run.Petals == 0 && !Won) _lost += dt;
            // Something big is awake and in the way.
            if (Run.Plan.Heart.Boss) _climb = Mathf.Min(_climb, 0.3f);
            Leave |= _climb > Climb || _lost > 0.8f;
            Show(dt, e, _climb * _climb * 2f);
        }

        void Show(float dt, DiveEvents e, float height)
        {
            _body.Tick(dt, Run, e, height);
            _parts.Tick(dt, Run, _awake);
            Drift();

            // Two knocks and a rest. It gets louder the closer you are, in rooms.
            _beat = Mathf.Repeat(_beat + dt / 1.1f, 1f);
            float knock = Mathf.Exp(-_beat * 9f) + Mathf.Exp(-Mathf.Repeat(_beat - 0.24f, 1f) * 11f) * 0.7f;
            DiveRoom last = Run.Plan.Heart;
            _heartDown = Mathf.MoveTowards(_heartDown, Run.RuleOf(last).Solved ? 1f : 0f, dt * 1.1f);
            float drop = _heartDown * _heartDown * (3f - 2f * _heartDown);
            Vector3 hang = last.Centre + Vector3.up * Mathf.Lerp(7.4f, 1.3f, drop);
            float size = Mathf.Lerp(0.8f, 1f, drop) * (1f + knock * 0.14f) * _awake;
            if (_won >= 0f)
            {
                float t = Mathf.Clamp01(_won / 0.3f);
                hang = Vector3.Lerp(hang, Run.Position + Vector3.up * 0.85f, t);
                size *= 1f - t * 0.8f;
            }
            Put(_heart, size > 0.01f, hang, Quaternion.Euler(0f, Time.time * 12f, 0f), Vector3.one * size);

            int way = _towards[Run.Room.Index];
            _fresh = Mathf.Max(0f, _fresh - dt);
            Put(_lamps, way >= 0 && _awake > 0f, Run.Room.Centre + Vector3.up * 0.05f,
                way >= 0 ? Quaternion.LookRotation(DivePlan.Normal(way)) : Quaternion.identity,
                new Vector3(1f, 0.9f + knock * 0.12f, 1f) * (_awake * (1f - 0.15f * _fresh)));
        }

        void Drift()
        {
            if (_towns == null) return;
            float time = Time.time;
            for (int i = 0; i < _towns.Length; i++)
            {
                FarTown town = _towns[i];
                if (town == null) continue;
                Vector3 p = town.Base;
                p.x += Mathf.Sin(time * town.Rate + town.Phase) * 1.2f;
                p.z += Mathf.Cos(time * town.Rate * 0.8f + town.Phase) * 1.2f;
                p.y += Mathf.Sin(time * town.Rate * 0.55f + town.Phase) * 0.35f;
                town.At.localPosition = p;
            }
        }

        static void Put(Transform t, bool shown, Vector3 at, Quaternion turn, Vector3 size)
        {
            if (t.gameObject.activeSelf != shown) t.gameObject.SetActive(shown);
            if (!shown) return;
            t.localPosition = at;
            t.localRotation = turn;
            t.localScale = size;
        }

        public void Light(DiveLight light, float dt, float haze)
        {
            Vector3? grub = null;
            if (Run.Room.Behaves == FoodKind.Glowgrub)
            {
                float close = float.MaxValue;
                foreach (DivePart p in Run.RuleOf(Run.Room).Parts)
                {
                    Vector3 at = Origin + Run.Room.Centre + p.At + Vector3.up * 1.3f;
                    float d = (at - Body).sqrMagnitude;
                    if (p.Gone || d >= close || p.Kind != PartKind.Grub && p.Kind != PartKind.Lamp) continue;
                    close = d;
                    grub = at;
                }
            }
            // No grub left: the only light is the one in you.
            if (Run.Room.Behaves == FoodKind.Glowgrub) grub ??= Body;
            light.Tick(dt, Body, _body.Glow + (Won ? 1f : 0f), Look.Of(Run.Room.Kind), grub, Run.Dark, haze);
        }

        void EndTrails()
        {
            if (_trailsOff) return;
            _trailsOff = true;
            _body?.EndTrails();
            _parts?.EndTrails();
        }

        void OnDestroy()
        {
            EndTrails();
            foreach (Mesh m in _meshes) Destroy(m);
        }
    }
}
