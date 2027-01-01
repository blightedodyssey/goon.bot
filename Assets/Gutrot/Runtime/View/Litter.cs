using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>The others that were raised like you: the one that lives in this evening, and the ones you kept.</summary>
    public sealed class Litter : MonoBehaviour
    {
        sealed class One { public Littermate Mate; public ElderBody Body; public int Place; public float Hop; }

        static readonly Color[] Skins = { Hex(0xFFB054), Hex(0x6FD6E0), Hex(0x9BE07A), Hex(0xC9A2FF) };
        static readonly string[] Meet = { "it was raised the way you were", "it is hungry, like you", "it has been alone for a long time", "it is afraid of the dark" };

        public string Hint { get; private set; } = "";
        public string Big { get; private set; } = "";
        public string Small { get; private set; } = "";
        /// <summary>You decided. Which one, and what became of it.</summary>
        public System.Action<int, Fate> Decided;

        Orb _orb;
        Meadow _meadow;
        readonly List<One> _kept = new List<One>();
        readonly Meal[] _pods = new Meal[Littermate.Spots];
        One _here;
        int _evening, _eaten, _seed;
        float _told, _no, _age;
        Transform _icon, _lantern;
        FoodKind _shown = (FoodKind)(-1);
        static Mesh _cold, _lit;

        public int Kept => _kept.Count;
        static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        public void Build(Orb orb, Meadow meadow, int evening, int[] fates, int seed)
        {
            _orb = orb; _meadow = meadow; _evening = evening; _seed = seed;
            for (int i = 0; i < fates.Length; i++)
            {
                if (fates[i] == (int)Fate.Eaten) _eaten++;
                if (fates[i] != (int)Fate.Kept) continue;
                Littermate old = Littermate.Old((Littermate.Game)i, seed, orb.Position + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * (orb.Radius + 1.6f), orb.Radius);
                _kept.Add(Embody(old, i));
            }
            if (evening < fates.Length && fates[evening] == (int)Fate.Unmet) _here = new One { Mate = new Littermate((Littermate.Game)evening, seed), Place = evening };
        }

        One Embody(Littermate mate, int place)
        {
            var body = new GameObject("Littermate").AddComponent<ElderBody>();
            body.transform.SetParent(transform, false);
            body.Build(place + 11);
            body.Fill(2 + place, place + 11);
            body.Paint(Skins[place], Color.Lerp(Skins[place], Look.Flesh, 0.7f), Color.Lerp(Skins[place], Color.white, 0.35f));
            body.Trail(Skins[place], Color.Lerp(Skins[place], Color.white, 0.5f));
            return new One { Mate = mate, Body = body, Place = place };
        }

        void Say(string big, string small, float seconds) { Big = big; Small = small; _told = seconds; }

        /// <summary>Calm is false while the evening has other plans: you are swallowing the old one, or the end has begun.</summary>
        public void Tick(float dt, Intent want, int rooms, bool bright, bool calm)
        {
            _age += dt;
            _told -= dt;
            _no -= dt;
            if (_told <= 0f) Big = Small = "";
            Hint = "";
            var input = new MateInput { Player = _orb.Position, Radius = _orb.Radius, TopSpeed = _orb.TopSpeed, Bright = bright, Swallow = want.Swallow, Peek = !calm };
            float shy = _eaten > 0 ? 2.2f : 1f;
            foreach (One k in _kept)
            {
                if (k.Mate.Follow(dt, input, k.Place, shy, _orb.PetalCount < OrbSkin.Petals && !_orb.HasBurst) == MateEvents.Gift)
                {
                    _orb.Bloom();
                    k.Body.Jolt(0.12f);
                    Fx.Puff(k.Body.Centre, Skins[k.Place], 12, 0.12f, 4f);
                    Sfx.Open(0.4f);
                }
                Pose(k, dt, 0f);
            }
            if (_here != null) Here(dt, input, rooms, calm);
        }

        void Here(float dt, in MateInput input, int rooms, bool calm)
        {
            Littermate m = _here.Mate;
            if (m.Now == Littermate.Stage.Away)
            {
                if (!calm || _age < 20f || rooms < (_evening == 0 ? 9 : 7)) return;
                m.Come(_orb.Position);
                _here = Embody(m, _evening);
            }
            MateEvents e = m.Tick(dt, input);
            if ((e & MateEvents.Trusts) != 0) ClearShots();
            if (m.Now == Littermate.Stage.Playing && m.Plays == Littermate.Game.Hide && m.Hidden >= 0 && _pods[m.Hidden] != null) e |= Pods(m);
            if ((e & MateEvents.Trusts) != 0) ClearShots();
            if (m.Now == Littermate.Stage.Trusting || m.Now == Littermate.Stage.Playing && m.Plays == Littermate.Game.Feed)
            {
                MateEvents offered = Offered(m);
                if ((offered & MateEvents.Trusts) != 0) ClearShots();
                e |= offered;
            }
            React(m, e);
            if (_here == null) return;

            Props(m, dt);
            _orb.Swell = Mathf.Lerp(1f, 1.3f, m.Going);
            bool mouth = m.Now == Littermate.Stage.Playing && m.Plays == Littermate.Game.Feed;
            Pose(_here, dt, mouth ? 0.35f + 0.35f * Mathf.Sin(Time.time * 4f) : 0f);
            bool aims = calm && (m.Now == Littermate.Stage.Trusting || mouth);
            _orb.Mark = aims ? _here.Body.Centre : (Vector3?)null;
            _orb.MarkWidth = aims ? 40f : 28f;
            if (calm) Hint = Line(m);
        }

        string Line(Littermate m)
        {
            string spit = Hands.Pad ? "LEFT TRIGGER" : "RIGHT MOUSE", hold = Hands.Pad ? "hold RIGHT TRIGGER" : "hold LEFT MOUSE", count = $"  ·  {m.Count} of {m.Need}";
            if (m.Now == Littermate.Stage.Trusting)
                return m.Going > 0.04f ? "you are eating it" : $"{spit} to feed it, and it comes with you  ·  {hold} to eat it";
            if (m.Now != Littermate.Stage.Playing) return "";
            if (_no > 0f) return "it does not want that one";
            switch (m.Plays)
            {
                case Littermate.Game.Tag: return "catch it" + count;
                case Littermate.Game.Feed: return $"it wants a {m.Wants}  ·  swallow one, then spit it over" + count;
                case Littermate.Game.Hide: return m.Hidden < 0 ? "" : "it is in one of the pods  ·  listen, and spit at the right one" + count;
                default: return !m.Tired ? "bring it to the cold lantern" + count : _bright ? "it lost you  ·  go back for it" : "it will not move in the dark  ·  eat a glowgrub";
            }
        }
        bool _bright;

        /// <summary>A pod that is gone was opened, by spit or by your spikes.</summary>
        MateEvents Pods(Littermate m)
        {
            for (int i = 0; i < _pods.Length; i++)
            {
                if (_pods[i] == null || _meadow.Meals.Contains(_pods[i])) continue;
                _pods[i] = null;
                if (i == m.Hidden) { Forget(); return m.Open(i); }
                Sfx.Chomp(0.4f);
            }
            return MateEvents.None;
        }

        void Forget()
        {
            for (int i = 0; i < _pods.Length; i++)
            {
                if (_pods[i] != null && _meadow.Meals.Contains(_pods[i])) _meadow.Remove(_pods[i]);
                _pods[i] = null;
            }
        }

        /// <summary>A shot that was already in the air when it begins to trust you must not decide for you.</summary>
        void ClearShots() { foreach (Meal shot in _meadow.Meals) if (shot.SpatFor > 0f) shot.SpatFor = 0f; }

        MateEvents Offered(Littermate m)
        {
            foreach (Meal shot in _meadow.Meals)
            {
                if (shot.SpatFor <= 0f || shot.Dropped || (shot.Position - _here.Body.Centre).magnitude > shot.Size + m.Size + 1f) continue;
                MateEvents e = m.Offer(shot.Food.Kind);
                if (e == MateEvents.Refused)
                {
                    shot.Velocity = -shot.Velocity * 0.4f + Vector3.up * 4f;
                    shot.SpatFor = 0f;
                    return e;
                }
                Fx.Puff(shot.Position, Look.Of(shot.Food.Kind), 14, 0.14f, 3f);
                _here.Body.Take(shot.Food.Kind);
                _meadow.Remove(shot);
                return e;
            }
            return MateEvents.None;
        }

        void React(Littermate m, MateEvents e)
        {
            if (e == MateEvents.None) return;
            ElderBody body = _here.Body;
            Color c = Skins[_here.Place];
            if ((e & MateEvents.Met) != 0) { Say("Another one like you.", Meet[_evening], 5f); Sfx.Sting(); body.Jolt(0.14f); Debug.Log($"PILOT: littermate {m.Plays} met at {_age:0} s"); }
            if ((e & MateEvents.Caught) != 0) { Fx.Puff(body.Centre, c, 18, 0.14f, 5f); Sfx.Pop(0.5f); body.Jolt(0.16f); Game.Freeze(0.04f); Game.Shake(0.15f); }
            if ((e & MateEvents.Took) != 0) Sfx.Gulp(0.5f, 0.4f);
            if ((e & MateEvents.Refused) != 0) { Sfx.Chomp(0.4f); body.Jolt(0.1f); _no = 2f; }
            if ((e & MateEvents.Hid) != 0)
            {
                Fx.Puff(body.Centre, c, 20, 0.14f, 4f);
                Forget();
                for (int i = 0; i < _pods.Length; i++) { _pods[i] = _meadow.PlacePod(m.Places[i], Mathf.Clamp(_orb.Radius * 0.8f, 0.6f, 1.5f)); Fx.Puff(_pods[i].Position, Look.Leaf, 8, 0.12f, 3f); }
            }
            if ((e & MateEvents.Giggled) != 0 && m.Hidden >= 0 && _pods[m.Hidden] != null) { _pods[m.Hidden].Strain = 3.2f; Sfx.Giggle((_pods[m.Hidden].Position - _orb.Position).magnitude); }
            if ((e & MateEvents.Found) != 0) { Fx.Puff(body.Centre, c, 26, 0.16f, 6f); Sfx.Sting(); body.Jolt(0.2f); }
            if ((e & MateEvents.Lit) != 0)
            {
                _lantern.GetComponent<MeshFilter>().sharedMesh = Lantern(true);
                Fx.Puff(_lantern.position + Vector3.up * 4f, Look.Honey, 40, 0.2f, 5f);
                _lantern = null;
                Sfx.Sting();
            }
            if ((e & MateEvents.Trusts) != 0) { Say("It trusts you.", "", 4f); Debug.Log($"PILOT: littermate {m.Plays} trusts at {_age:0} s"); }
            if ((e & MateEvents.Kept) != 0) { Say("It comes with you.", "when you lose a petal, it brings you one", 5f); End(Fate.Kept); }
            else if ((e & MateEvents.Eaten) != 0) { Say("It trusted you.", _kept.Count > 0 ? "the others saw" : "", 4f); End(Fate.Eaten); }
        }

        void End(Fate fate)
        {
            One one = _here;
            _here = null;
            _orb.Mark = null;
            _orb.MarkWidth = 28f;
            _orb.Swell = 1f;
            if (_icon != null) Destroy(_icon.gameObject);
            if (fate == Fate.Kept) _kept.Add(new One { Mate = Littermate.Old(one.Mate.Plays, _seed, one.Mate.At, _orb.Radius), Body = one.Body, Place = one.Place });
            else
            {
                _eaten++;
                Fx.Puff(one.Body.Centre, Skins[one.Place], 40, 0.18f, 6f);
                Destroy(one.Body.gameObject);
                Sfx.Gulp(2.5f, 1f);
                Game.Freeze(0.14f);
                Game.Shake(0.6f);
            }
            Debug.Log($"PILOT: littermate {one.Mate.Plays} {fate} at {_age:0} s");
            Decided?.Invoke(one.Place, fate);
        }

        /// <summary>The old one is swallowed: one that already trusts you comes along instead of being lost.</summary>
        public void Settle()
        {
            if (_here == null || _here.Body == null || _here.Mate.Now != Littermate.Stage.Trusting) return;
            if (_lantern != null) { Destroy(_lantern.gameObject); _lantern = null; }
            End(Fate.Kept);
        }

        /// <summary>What it wants, over its head, and the lantern it is looking for.</summary>
        void Props(Littermate m, float dt)
        {
            bool wants = m.Now == Littermate.Stage.Playing && m.Plays == Littermate.Game.Feed;
            if (wants && (_icon == null || _shown != m.Wants))
            {
                if (_icon == null) _icon = DiveParts.Make("Wants", transform, null, Look.Inside, false);
                _icon.GetComponent<MeshFilter>().sharedMesh = DiveShapes.Food(_shown = m.Wants);
            }
            if (_icon != null)
            {
                _icon.gameObject.SetActive(wants);
                _icon.position = _here.Body.Centre + Vector3.up * (m.Size * 2.4f + 0.35f + Mathf.Sin(Time.time * 3f) * 0.08f);
                _icon.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
                _icon.localScale = Vector3.one * (m.Size * 0.9f);
            }
            if (m.Now != Littermate.Stage.Playing || m.Plays != Littermate.Game.Lead) return;
            if (_lantern == null)
            {
                _lantern = DiveParts.Make("Lantern", transform, Lantern(false), Look.Solid, true);
                _lantern.position = m.Goal + Vector3.up * (Ground.Height(m.Goal) - 0.2f);
                _lantern.rotation = Quaternion.Euler(0f, m.Goal.x * 40f, 0f);
            }
        }

        static Mesh Lantern(bool lit)
        {
            ref Mesh mesh = ref lit ? ref _lit : ref _cold;
            if (mesh != null) return mesh;
            var k = new MeshKit();
            Color glow = lit ? MeshKit.Tone(Look.Honey, 1f) : MeshKit.Tone(Look.Ash, 0.45f);
            Vector3 Stem(float t) => new Vector3(Mathf.Sin(t * 2.6f) * 0.9f, 4.6f * t, 0f);
            k.Tube(Stem, t => 0.2f - t * 0.12f, t => MeshKit.Tone(Color.Lerp(Look.MossDeep, Look.Plum, t)), 12, 7);
            k.Move(Stem(1f) + new Vector3(0.1f, -0.35f, 0f), 0.62f);
            k.Blob(glow, lit ? MeshKit.Tone(Color.white, 1f) : glow, 0.08f, 3f, 9, 12);
            for (int i = 0; i < 5; i++)
            {
                k.Move(Stem(1f) + new Vector3(0.1f, 0.12f, 0f), Quaternion.Euler(0f, i * 72f, 62f), new Vector3(0.24f, 0.75f, 0.06f));
                k.Blob(MeshKit.Tone(Look.Plum), MeshKit.Tone(Look.Ash, lit ? 0.4f : 0.1f), 0.05f, i, 5, 7);
            }
            return mesh = k.Bake(lit ? "LanternLit" : "LanternCold");
        }

        void Pose(One one, float dt, float open)
        {
            Littermate m = one.Mate;
            ElderBody b = one.Body;
            bool gone = m.Hidden >= 0;
            if (b.gameObject.activeSelf == gone) b.gameObject.SetActive(!gone);
            if (gone) return;
            b.Shrink = m.Size / Elder.Size * (1f - m.Going * 0.45f);
            b.Roll = m.Speed > _orb.TopSpeed * 0.7f ? 520f : 0f;
            b.Squash = m.Tired ? 0.7f + 0.3f * Mathf.Sin(Time.time * 9f) : m.Going;
            b.Openness = open;
            one.Hop -= dt;
            if (one.Hop < 0f) { one.Hop = Random.Range(0.9f, 2.2f); b.Jolt(m.Going > 0f ? 0.16f : 0.07f); }
            b.Tick(dt, m.At, m.Facing);
        }

        public void Lit(bool bright) => _bright = bright;

        // ---- for the test bot ----

        float _shot, _logAt;

        /// <summary>Plays with it the way a willing player would. Mood 1 keeps it, 2 eats it.</summary>
        public Intent Think(Intent i, Eye eye, float dt, int mood)
        {
            _shot -= dt;
            if (_here == null || i.Peek || _orb.HasBurst) return i;
            Littermate m = _here.Mate;
            if (m.Now != Littermate.Stage.Playing && m.Now != Littermate.Stage.Trusting) return i;
            foreach (Meal h in _meadow.Meals) if (h.Hunt != null && (h.Position - _orb.Position).magnitude < _orb.Radius * 8f + 3f) return i;
            if (_orb.PetalCount < 2 || _orb.Map.Meals < 3) return i;
            if (_age > _logAt) { _logAt = _age + 5f; Debug.Log($"PILOT: with {m.Plays} {m.Now}, {m.Count} of {m.Need}, bright {_bright}, tired {m.Tired}, {(m.At - Flat(_orb.Position)).magnitude:0} away, {(m.At - m.Goal).magnitude:0} to go"); }
            var o = new Intent();
            Vector3 goal = m.At;
            bool spit = false, stay = false;
            if (m.Now == Littermate.Stage.Trusting)
            {
                if (mood == 2) { o.Swallow = _age % 6f > 1f; stay = true; }
                else spit = true;
            }
            else if (m.Plays == Littermate.Game.Feed)
            {
                Morsel[] eaten = _orb.Map.Eaten;
                if (eaten[eaten.Length - 1].Kind == m.Wants) spit = true;
                else if (Nearest(m.Wants) is Meal food) { goal = food.Position; o.Swallow = (goal - _orb.Position).magnitude < _orb.Reach * 0.9f; }
                else return i;
            }
            else if (m.Plays == Littermate.Game.Hide) { if (m.Hidden < 0) stay = true; else spit = true; }
            else if (m.Plays == Littermate.Game.Lead)
            {
                if (!_bright)
                {
                    if (!(Nearest(FoodKind.Glowgrub) is Meal grub)) return i;
                    goal = grub.Position;
                    o.Swallow = (goal - _orb.Position).magnitude < _orb.Reach * 0.9f;
                }
                else if ((m.At - Flat(_orb.Position)).magnitude < 8f + _orb.Radius) goal = m.Goal;
            }
            Vector3 to = Flat(goal - _orb.Position);
            float turn = Mathf.DeltaAngle(eye.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            o.Look.x = Mathf.Clamp(turn, -220f * dt, 220f * dt);
            bool close = spit && to.magnitude < _orb.Radius * 4f + 3f;
            if (!stay && !close) o.Move = new Vector2(Mathf.Sin(_age * 0.7f) > 0.9f ? 1f : 0f, 1f);
            // Swallowing while you look inside would be falling in.
            if (eye.Peek > 0.2f && m.Now != Littermate.Stage.Trusting) o.Swallow = false;
            if (close && Mathf.Abs(turn) < 8f && _shot < 0f) { o.Spit = true; _shot = 1.6f; }
            return o;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        Meal Nearest(FoodKind kind)
        {
            Meal best = null;
            foreach (Meal m in _meadow.Meals)
                if (m.Food.Kind == kind && !m.IsPod && !m.IsGoal && m.Hunt == null && m.SpatFor <= 0f && _orb.Powers.CanSwallow(_orb.Radius, m.Size)
                    && (best == null || (m.Position - _orb.Position).sqrMagnitude < (best.Position - _orb.Position).sqrMagnitude)) best = m;
            return best;
        }
    }
}
