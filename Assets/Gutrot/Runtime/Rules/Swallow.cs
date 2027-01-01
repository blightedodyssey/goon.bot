using UnityEngine;

namespace Gutrot
{
    public enum MouthPhase { Shut, Opening, Open, Snapping, Resting }
    public enum MouthEvent { None, Opened, Bit, ClosedFull, ClosedEmpty }

    /// <summary>The timing of one swallow, with nothing visual in it. Holding chains swallow after swallow.</summary>
    public sealed class Swallow
    {
        public const float OpenTime = 0.13f;
        public const float SnapTime = 0.085f;
        public const float RestTime = 0.06f;
        public const float MinOpen = 0.24f;
        public const float LongestBreath = 3.5f;

        public MouthPhase Phase { get; private set; } = MouthPhase.Shut;
        /// <summary>0 is shut, 1 is fully inside out. Overshoots slightly on the way open.</summary>
        public float Openness { get; private set; }
        public bool Inhaling => Phase == MouthPhase.Opening || Phase == MouthPhase.Open;
        public bool CanBite => Inhaling && Openness > 0.55f;

        float _clock, _openFor, _snapFrom, _spare;
        bool _full, _outOfBreath;

        /// <summary>Runs in small steps, and saves the rest of the frame after an event, so eating speed ignores frame rate.</summary>
        public MouthEvent Tick(float dt, bool held, bool touching)
        {
            dt += _spare;
            _spare = 0f;
            while (dt > 0f)
            {
                float step = Mathf.Min(dt, 1f / 240f);
                dt -= step;
                MouthEvent e = Step(step, held, touching);
                if (e == MouthEvent.None) continue;
                _spare = dt;
                return e;
            }
            return MouthEvent.None;
        }

        MouthEvent Step(float dt, bool held, bool touching)
        {
            if (!held) _outOfBreath = false;
            _clock += dt;
            switch (Phase)
            {
                case MouthPhase.Shut:
                    Openness = 0f;
                    if (!held || _outOfBreath) return MouthEvent.None;
                    _openFor = 0f;
                    Go(MouthPhase.Opening);
                    return MouthEvent.Opened;

                case MouthPhase.Opening:
                case MouthPhase.Open:
                    _openFor += dt;
                    if (Phase == MouthPhase.Opening)
                    {
                        float t = Mathf.Clamp01(_clock / OpenTime);
                        Openness = OutBack(t);
                        if (t >= 1f) Go(MouthPhase.Open);
                    }
                    else Openness = 1f;

                    if (touching && CanBite) return Snap(true);
                    if (_openFor >= LongestBreath) { _outOfBreath = true; return Snap(false); }
                    if (!held && _openFor >= MinOpen) return Snap(false);
                    return MouthEvent.None;

                case MouthPhase.Snapping:
                    float s = Mathf.Clamp01(_clock / SnapTime);
                    Openness = _snapFrom * (1f - s * s);
                    if (s < 1f) return MouthEvent.None;
                    Openness = 0f;
                    Go(MouthPhase.Resting);
                    return _full ? MouthEvent.ClosedFull : MouthEvent.ClosedEmpty;

                default:
                    if (_clock >= RestTime) Go(MouthPhase.Shut);
                    return MouthEvent.None;
            }
        }

        MouthEvent Snap(bool full)
        {
            _full = full;
            _snapFrom = Openness;
            Go(MouthPhase.Snapping);
            return full ? MouthEvent.Bit : MouthEvent.None;
        }

        void Go(MouthPhase p) { Phase = p; _clock = 0f; }

        static float OutBack(float t)
        {
            const float c = 1.3f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }
    }
}
