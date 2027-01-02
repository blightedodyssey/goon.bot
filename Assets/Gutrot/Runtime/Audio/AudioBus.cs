using System;
using UnityEngine;

namespace Gutrot
{
    public enum AudioMood : byte
    {
        Silent,
        Prelude,
        Hub,
        Explore,
        Tension,
        Combat,
        Boss,
        Recognition,
        Victory,
        Defeat
    }

    public enum AudioBusChannel : byte
    {
        Master,
        Music,
        Sfx,
        Ambience,
        Ui
    }

    public struct StemWeights
    {
        public float Explore;
        public float Combat;
        public float Boss;
        public float Ambience;
    }

    /// <summary>Pure mixing math for vertical stem layering and dB conversion. EditMode-testable with no audio hardware.</summary>
    public static class AudioMixMath
    {
        public const float MinDecibels = -80f;

        public static float LinearToDecibels(float linear01)
        {
            float clamped = Mathf.Clamp01(linear01);
            if (clamped <= 0.0001f) return MinDecibels;
            return Mathf.Clamp(20f * Mathf.Log10(clamped), MinDecibels, 0f);
        }

        public static StemWeights TargetStemWeights(AudioMood mood)
        {
            switch (mood)
            {
                case AudioMood.Prelude:
                case AudioMood.Hub:
                case AudioMood.Recognition:
                    return new StemWeights { Explore = 0.85f, Combat = 0f, Boss = 0f, Ambience = 0.70f };
                case AudioMood.Explore:
                    return new StemWeights { Explore = 1f, Combat = 0f, Boss = 0f, Ambience = 0.65f };
                case AudioMood.Tension:
                    return new StemWeights { Explore = 1f, Combat = 0.35f, Boss = 0f, Ambience = 0.55f };
                case AudioMood.Combat:
                    return new StemWeights { Explore = 1f, Combat = 1f, Boss = 0f, Ambience = 0.30f };
                case AudioMood.Boss:
                    return new StemWeights { Explore = 0.60f, Combat = 1f, Boss = 1f, Ambience = 0.20f };
                case AudioMood.Victory:
                    return new StemWeights { Explore = 0.75f, Combat = 0f, Boss = 0f, Ambience = 0.50f };
                case AudioMood.Defeat:
                    return new StemWeights { Explore = 0.25f, Combat = 0f, Boss = 0f, Ambience = 0.80f };
                default:
                    return default;
            }
        }
    }

    /// <summary>
    /// Decoupled C# audio event bus for Gutrot.
    /// Gameplay systems publish actions and mood transitions here; AudioManager (or future audio banks)
    /// subscribes without coupling gameplay simulation to audio playback.
    /// </summary>
    public static class AudioBus
    {
        public static event Action<Vector3, bool> OnFootstep;
        public static event Action<Vector3, Vector2> OnBlink;
        public static event Action<WeaponKind, bool> OnAttackSwing;
        public static event Action<Vector3, int, float, bool> OnHitLanded;
        public static event Action<Vector3, float> OnPlayerHurt;
        public static event Action<Vector3, int> OnEnemyTell;
        public static event Action<Vector3, float> OnSwallow;
        public static event Action<Vector3, float> OnSpit;
        public static event Action<string, Vector3> OnPartBroken;
        public static event Action<string> OnZoneEntered;
        public static event Action<AudioMood, AudioMood> OnCombatStateChanged;

        public static void Footstep(Vector3 pos, bool sprinting) => OnFootstep?.Invoke(pos, sprinting);
        public static void Blink(Vector3 pos, Vector2 dir) => OnBlink?.Invoke(pos, dir);
        public static void AttackSwing(WeaponKind weapon, bool heavy) => OnAttackSwing?.Invoke(weapon, heavy);
        public static void HitLanded(Vector3 pos, int targetId, float force, bool lethal) => OnHitLanded?.Invoke(pos, targetId, force, lethal);
        public static void PlayerHurt(Vector3 pos, float force) => OnPlayerHurt?.Invoke(pos, force);
        public static void EnemyTell(Vector3 pos, int who) => OnEnemyTell?.Invoke(pos, who);
        public static void Swallow(Vector3 pos, float intensity) => OnSwallow?.Invoke(pos, intensity);
        public static void Spit(Vector3 pos, float intensity) => OnSpit?.Invoke(pos, intensity);
        public static void PartBroken(string partName, Vector3 pos) => OnPartBroken?.Invoke(partName, pos);
        public static void ZoneEntered(string zoneId) => OnZoneEntered?.Invoke(zoneId);

        public static void SetCombatState(ref AudioMood current, AudioMood next)
        {
            if (current == next) return;
            AudioMood prev = current;
            current = next;
            OnCombatStateChanged?.Invoke(prev, next);
        }

        /// <summary>Translates one tick of Ring simulation Notes and state into decoupled AudioBus events.</summary>
        public static void EmitFromRing(
            Ring ring,
            bool isBoss,
            ref AudioMood currentMood,
            ref int lastSwingId,
            ref float stepClock,
            float dt)
        {
            if (ring == null) return;

            var hero = ring.Hero;
            Vector3 heroPos = new Vector3(hero.P.x, hero.Feet, hero.P.y);

            // Swing detection via monotonic Hero.SwingId
            if (hero.SwingId != lastSwingId)
            {
                lastSwingId = hero.SwingId;
                if (hero.SwingId > 0)
                    AttackSwing(hero.SwingKind, hero.Move == WeaponBook.Heavy);
            }

            // Footstep cadence when running/sprinting on the floor
            if ((hero.Act == HeroAct.Run || hero.Act == HeroAct.Sprint) && hero.Air <= 0.01f && !hero.Falling)
            {
                bool sprinting = hero.Act == HeroAct.Sprint;
                float interval = sprinting ? 0.24f : 0.34f;
                stepClock += dt;
                if (stepClock >= interval)
                {
                    stepClock -= interval;
                    Footstep(heroPos, sprinting);
                }
            }
            else
            {
                stepClock = 0f;
            }

            // Dispatch discrete Ring.Notes emitted this tick
            for (int i = 0; i < ring.NoteN; i++)
            {
                Note n = ring.Notes[i];
                Vector3 at = new Vector3(n.At.x, Yard.Height(n.At.x, n.At.y), n.At.y);
                switch (n.What)
                {
                    case Note.Hit:
                        HitLanded(at, n.Who, n.Push, false);
                        break;
                    case Note.Die:
                        HitLanded(at, n.Who, n.Push, true);
                        break;
                    case Note.Hero:
                        PlayerHurt(at, n.Push);
                        break;
                    case Note.Tell:
                        EnemyTell(at, n.Who);
                        break;
                    case Note.Roll:
                        Blink(at, n.Dir);
                        break;
                    case Note.Swallow:
                        Swallow(at, n.Push);
                        break;
                    case Note.Spit:
                        Spit(at, n.Push);
                        break;
                }
            }

            // Derive adaptive combat mood from live ring state
            bool anyLiveFoe = false;
            for (int f = 0; f < ring.FoeN; f++)
            {
                if (ring.Foes[f].Live)
                {
                    anyLiveFoe = true;
                    break;
                }
            }

            AudioMood nextMood;
            if (ring.Won) nextMood = AudioMood.Victory;
            else if (hero.Dead) nextMood = AudioMood.Defeat;
            else if (anyLiveFoe) nextMood = isBoss ? AudioMood.Boss : AudioMood.Combat;
            else if (ring.Between) nextMood = AudioMood.Tension;
            else nextMood = AudioMood.Explore;

            SetCombatState(ref currentMood, nextMood);
        }

        /// <summary>Clears all subscribers. Intended for EditMode tests and scene teardown.</summary>
        public static void ClearAll()
        {
            OnFootstep = null;
            OnBlink = null;
            OnAttackSwing = null;
            OnHitLanded = null;
            OnPlayerHurt = null;
            OnEnemyTell = null;
            OnSwallow = null;
            OnSpit = null;
            OnPartBroken = null;
            OnZoneEntered = null;
            OnCombatStateChanged = null;
        }
    }
}
