using UnityEngine;

namespace Gutrot
{
    /// <summary>Fights the pit, swaps through every weapon, and logs PILOT: dungeon lines.</summary>
    public sealed class DungeonPilot
    {
        float _time, _logIn = 1f, _toolIn, _secondIn = 1.2f, _rollIn, _hold, _blinkIn = 4.5f, _hopIn = 7f, _again = -1f, _dt;
        int _tool, _taps, _mask, _plan, _seenMove;
        bool _holding, _arm, _grazeNext, _plunged;
        const float LengthMin = 1f;

        public DungeonWant Think(Ring ring, float dt)
        {
            var w = new DungeonWant();
            _dt = dt;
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
                return Spice(ring, w);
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
                return Spice(ring, w);
            }
            Vector2 to = ring.Foes[foe].P - ring.Hero.P;
            float dist = to.magnitude;
            Vector2 aim = dist > 0.05f ? to / dist : ring.Hero.Face;
            w.Aim = aim;
            if (Mouth(ring, ref aim))
            {
                w.Aim = aim;
                bool late = false;
                for (int i = 0; i < ring.FoeN; i++)
                {
                    Foe f = ring.Foes[i];
                    if (!f.Live || f.Mode != FoeMode.Tell) continue;
                    if (f.ModeT <= Hero.GrazeWindow && f.ModeT > 0.02f) late = true;
                }
                if (late && _grazeNext)
                {
                    _grazeNext = false;
                    w.Roll = true;
                    w.Move = Yard.ScreenMove(new Vector2(-aim.y, aim.x));
                }
                else
                {
                    if (late) _grazeNext = true;
                    w.Swallow = true;
                    w.Move = dist < 1.1f ? Yard.ScreenMove(new Vector2(-aim.y, aim.x)) : Yard.ScreenMove(aim);
                    NoteWeapon(ring);
                    return Spice(ring, w);
                }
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
                return Spice(ring, w);
            }
            float reach = want == WeaponKind.Jaw ? 1.35f : want == WeaponKind.Bell ? 1.9f : 2.1f;
            if (dist > reach)
                w.Move = Yard.ScreenMove(aim);
            else if (dist < 0.7f)
                w.Move = Yard.ScreenMove(new Vector2(-aim.y, aim.x));
            if (ring.FinishNear(Feel.FinishReach) && ring.Hero.Phase == HeroPhase.Idle)
            {
                w.Second = true;
                NoteWeapon(ring);
                return Spice(ring, w);
            }
            if (_holding)
            {
                _hold -= dt;
                w.Light = _hold > 0f;
                if (!w.Light) { _holding = false; _plan = 4; }
                NoteWeapon(ring);
                return w;
            }
            _secondIn -= dt;
            bool close = dist <= reach + 0.35f && ring.Hero.Phase == HeroPhase.Idle;
            if (close && _plan == 4)
            {
                w.Move = Yard.ScreenMove(aim);
                bool fast = ring.Hero.V.sqrMagnitude >= Feel.Top * Feel.Top * Feel.RunSpeed * Feel.RunSpeed || ring.Hero.RunFor >= Feel.SprintTime;
                if (fast) { w.Light = true; _plan = 5; }
            }
            else if (close && _plan == 5)
            {
                w.Second = true;
                _plan = 0;
            }
            else if (close && _plan == 3)
            {
                _holding = true;
                _hold = WeaponBook.Hold(ring.Hero.Hand) + 0.12f;
                w.Light = true;
            }
            else if (close)
            {
                _taps++;
                w.Light = true;
                _plan = _plan >= 2 ? 3 : _plan + 1;
            }
            else if (_plan != 4 && _secondIn <= 0f)
            {
                _secondIn = 2.8f;
                w.Second = true;
            }
            NoteWeapon(ring);
            return Spice(ring, w);
        }

        DungeonWant Spice(Ring ring, DungeonWant w)
        {
            if (ring.Hero.Air <= 0f) _plunged = false;
            if (ring.Hero.Air > 0.25f && !_plunged && ring.Hero.Gullet == Gullet.Empty)
            {
                w.Light = true;
                _plunged = true;
            }
            if (ring.Hero.Gullet != Gullet.Empty || w.Swallow) return w;
            Hop(ring, ref w);
            if (_again > 0f)
            {
                if (_time >= _again)
                {
                    w.Roll = true;
                    _again = -1f;
                }
                return w;
            }
            _blinkIn -= _dt;
            if (_blinkIn <= 0f && ring.Hero.BlinkDry <= 0f && ring.Hero.Phase != HeroPhase.Roll && ring.Hero.Stun <= 0f)
            {
                _blinkIn = 6.5f;
                w.Roll = true;
                _again = _time + 0.18f;
            }
            return w;
        }

        void Hop(Ring ring, ref DungeonWant w)
        {
            if (Yard.GreyMode || ring.Hero.Air > 0f) return;
            _hopIn -= _dt;
            if (_hopIn > 0f) return;
            Vector2 lip = new Vector2(3.2f, 4.4f);
            Vector2 off = new Vector2(3.2f, 3.05f);
            bool high = ring.Hero.P.y >= 4.05f && ring.Hero.P.x >= 1.4f;
            Vector2 goal = high ? off : lip;
            if (!high && ring.Hero.P.y < 3.4f && ring.Hero.P.x > 2.2f && ring.Hero.P.x < 4.2f)
            {
                _hopIn = 9f;
                return;
            }
            Vector2 d = goal - ring.Hero.P;
            if (d.sqrMagnitude < 0.04f) return;
            w.Move = Yard.ScreenMove(d.normalized);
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
            if (ring.Hero.Phase != HeroPhase.Active && ring.Hero.Phase != HeroPhase.Windup) return;
            int bit = 1 << (int)ring.Hero.SwingKind;
            if ((_mask & bit) == 0)
            {
                _mask |= bit;
                if (_mask == 7) Debug.Log("PILOT: dungeon weapons rib jaw bell");
            }
            if (ring.Hero.Move < 0 || ring.Hero.Move > WeaponBook.Run) return;
            int move = 1 << ring.Hero.Move;
            if ((_seenMove & move) != 0) return;
            _seenMove |= move;
            if (_seenMove == 63) Debug.Log("PILOT: dungeon moves light heavy run tool");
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
