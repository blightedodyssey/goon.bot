using UnityEngine;

namespace Gutrot
{
    public enum HungerEvent { None, Warn, GnawMeal, GnawPetal, Starved }

    /// <summary>From the second evening the belly empties. Empty, it eats you from the inside until you swallow something.</summary>
    public sealed class Hunger
    {
        /// <summary>Seconds from full to empty. The first evening has none.</summary>
        public static readonly float[] EmptyIn = { 0f, 75f, 60f, 48f, 38f };
        public const float WarnAt = 0.25f, FirstGnaw = 4f, GnawEvery = 5f, GnawTighten = 0.5f, GnawFastest = 2.5f;
        /// <summary>Meals the belly will not take. After that it takes a petal.</summary>
        public const int MealsKept = 3;

        readonly float _seconds;
        float _since;
        int _gnaws;
        bool _warned;

        /// <summary>1 is full, 0 is empty.</summary>
        public float Level { get; private set; }
        public bool Empty => Level <= 0f;
        /// <summary>Empty, and eating you. A real meal stops it.</summary>
        public bool Gnawing { get; private set; }

        public Hunger(int evening, float level = 1f)
        {
            _seconds = evening < 0 || evening >= EmptyIn.Length ? 0f : EmptyIn[evening];
            Level = Mathf.Clamp01(level);
        }

        /// <summary>
        /// Bite is the size just swallowed, beside your radius. A bite as big as you fills you.
        /// One you spat and ate again fills nothing and does not reset the gnawing.
        /// </summary>
        public HungerEvent Tick(float dt, float bite, float radius, bool again, int meals, int petals)
        {
            if (bite > 0f && !again)
            {
                Level = Mathf.Min(1f, Level + (radius > 1e-4f ? bite / radius : 0f));
                _gnaws = 0;
                _since = 0f;
                if (Level > WarnAt) _warned = false;
            }

            float before = Level;
            float spare = 0f;
            if (_seconds > 0f && Level > 0f && dt > 0f)
            {
                float until = Level * _seconds;
                if (dt < until) Level -= dt / _seconds;
                else { Level = 0f; spare = dt - until; }
            }
            else if (Level <= 0f && dt > 0f) spare = dt;

            Gnawing = _seconds > 0f && Level <= 0f;
            if (Gnawing) _since += spare;
            else { _since = 0f; _gnaws = 0; }

            // Still above empty: say so once while a quarter is left. Hitting empty in one jump is not a second warning.
            bool warn = !_warned && before > WarnAt && Level <= WarnAt && Level > 0f;
            if (Gnawing && _since >= Gap() - 1e-4f)
            {
                _since -= Gap();
                if (_since < 0f) _since = 0f;
                _gnaws++;
                _warned = true;
                if (meals > MealsKept) return HungerEvent.GnawMeal;
                if (petals > 0) return HungerEvent.GnawPetal;
                return HungerEvent.Starved;
            }
            if (warn) { _warned = true; return HungerEvent.Warn; }
            return HungerEvent.None;
        }

        float Gap() => _gnaws == 0 ? FirstGnaw : Mathf.Max(GnawFastest, GnawEvery - (_gnaws - 1) * GnawTighten);
    }
}
