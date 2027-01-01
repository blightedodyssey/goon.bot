using UnityEngine;

namespace Gutrot
{
    /// <summary>Fights the pit, swaps through every weapon, and logs PILOT: dungeon lines.</summary>
    public sealed class DungeonPilot
    {
        float _time, _logIn = 1f, _toolIn, _secondIn = 1.2f, _rollIn, _hold;
        int _tool, _taps, _mask;
        bool _holding, _arm;
        const float LengthMin = 1f;

        public DungeonWant Think(Ring ring, float dt)
        {
            var w = new DungeonWant();
            _time += dt;
            _toolIn -= dt;
            if (_toolIn <= 0f) { _toolIn = 7f; _tool = (_tool + 1) % 3; }
            int foe = Nearest(ring);
            if (ring.Hero.Gullet != Gullet.Empty)
            {
                AimAt(ring, foe, ref w);
                if (!_arm) { w.Swallow = false; _arm = true; }
                else { w.Swallow = true; _arm = false; }
                NoteWeapon(ring);
                return w;
            }
            _arm = false;
            WeaponKind want = (WeaponKind)_tool;
            if (ring.Hero.Phase == HeroPhase.Idle && ring.Hero.Hand != want)
            {
                WeaponKind other = ring.Hero.Slot == 0 ? ring.Hero.B : ring.Hero.A;
                if (other == want) w.Swap = true;
                else w.Wheel = 1;
            }
            if (foe < 0)
            {
                float s = _time * 0.7f;
                w.Move = Yard.ScreenMove(new Vector2(Mathf.Cos(s), Mathf.Sin(s)));
                w.Aim = new Vector2(Mathf.Cos(s), Mathf.Sin(s));
                return w;
            }
            Vector2 to = ring.Foes[foe].P - ring.Hero.P;
            float dist = to.magnitude;
            Vector2 aim = dist > 0.05f ? to / dist : ring.Hero.Face;
            w.Aim = aim;
            if (Mouth(ring, ref aim))
            {
                w.Aim = aim;
                w.Swallow = true;
                w.Move = dist < 1.1f ? Yard.ScreenMove(new Vector2(-aim.y, aim.x)) : Yard.ScreenMove(aim);
                NoteWeapon(ring);
                return w;
            }
            bool danger = false;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live || ring.Foes[i].Mode != FoeMode.Tell) continue;
                if ((ring.Foes[i].P - ring.Hero.P).sqrMagnitude < 2.7f * 2.7f) danger = true;
            }
            _rollIn -= dt;
            if (danger && _rollIn <= 0f)
            {
                _rollIn = 0.75f;
                w.Roll = true;
                Vector2 side = new Vector2(-aim.y, aim.x);
                w.Move = Yard.ScreenMove(side);
                return w;
            }
            float reach = want == WeaponKind.Jaw ? 1.35f : want == WeaponKind.Bell ? 2.5f : 1.7f;
            if (dist > reach)
                w.Move = Yard.ScreenMove(aim);
            else if (dist < 0.75f)
                w.Move = Yard.ScreenMove(new Vector2(-aim.y, aim.x));
            _secondIn -= dt;
            if (_secondIn <= 0f) { _secondIn = 3.4f; w.Second = true; }
            if (_holding)
            {
                _hold -= dt;
                w.Light = _hold > 0f;
                if (!w.Light) _holding = false;
            }
            else if (dist <= reach + 0.3f && ring.Hero.Phase == HeroPhase.Idle)
            {
                _taps++;
                if (_taps % 4 == 0) { _holding = true; _hold = 0.26f; w.Light = true; }
                else w.Light = true;
            }
            NoteWeapon(ring);
            return w;
        }

        public void Log(Ring ring, float ms, float length)
        {
            _logIn -= Time.unscaledDeltaTime;
            if (_logIn > 0f && _time < length) return;
            _logIn = 2f;
            Debug.Log("PILOT: dungeon hits " + ring.Hits + " rolls " + ring.Rolls + " deaths " + ring.Deaths + " wave " + (ring.Wave + 1) + " swallows " + ring.Swallows + " spits " + ring.Spits + " ms " + ms.ToString("0.00"));
            if (_time >= length) { Debug.Log("PILOT: done"); Application.Quit(); }
        }

        void NoteWeapon(Ring ring)
        {
            if (ring.Hero.Phase != HeroPhase.Active) return;
            int bit = 1 << (int)ring.Hero.SwingKind;
            if ((_mask & bit) != 0) return;
            _mask |= bit;
            if (_mask == 7) Debug.Log("PILOT: dungeon weapons rib jaw bell");
        }

        static void AimAt(Ring ring, int foe, ref DungeonWant w)
        {
            if (foe < 0)
            {
                Vector2 dir = ring.Hero.Face.sqrMagnitude > 0.01f ? ring.Hero.Face : Vector2.up;
                w.Aim = dir;
                w.Move = Yard.ScreenMove(dir);
                return;
            }
            Vector2 to = ring.Foes[foe].P - ring.Hero.P;
            float dist = to.magnitude;
            Vector2 aim = dist > 0.05f ? to / dist : ring.Hero.Face;
            w.Aim = aim;
            w.Move = dist < 1.2f ? Yard.ScreenMove(new Vector2(-aim.y, aim.x)) : Yard.ScreenMove(aim);
        }

        static bool Mouth(Ring ring, ref Vector2 aim)
        {
            int who = -1;
            float best = 1e9f;
            for (int i = 0; i < ring.FoeN; i++)
            {
                Foe f = ring.Foes[i];
                if (!f.Live) continue;
                if (f.Mode != FoeMode.Tell && f.Mode != FoeMode.Roll && f.Mode != FoeMode.Strike) continue;
                if (f.Mode == FoeMode.Tell && f.ModeT > 0.14f) continue;
                float m = (f.P - ring.Hero.P).magnitude;
                float limit = f.Mode == FoeMode.Roll ? 2.4f : 3.3f;
                if (m > limit || m < 0.05f || m >= best) continue;
                best = m;
                who = i;
            }
            if (who < 0) return false;
            Vector2 to = ring.Foes[who].P - ring.Hero.P;
            aim = to / Mathf.Max(0.05f, to.magnitude);
            return true;
        }

        static int Nearest(Ring ring)
        {
            int who = -1;
            float best = 1e9f;
            for (int i = 0; i < ring.FoeN; i++)
            {
                if (!ring.Foes[i].Live) continue;
                float d = (ring.Foes[i].P - ring.Hero.P).sqrMagnitude;
                if (d < best) { best = d; who = i; }
            }
            return who;
        }

        public static float Span(float arg) => arg < LengthMin ? 8f : arg;
    }
}
