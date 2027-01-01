using System;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Every sound, made from sums at start-up. Bigger orb, deeper voice.</summary>
    public static class Sfx
    {
        const int Rate = 44100;
        public static float Volume = 0.8f;
        static AudioSource[] _voices;
        static AudioSource _breath, _bed;
        static AudioSource[] _choir;
        static AudioClip _gulp, _gulpTail, _open, _chomp, _spit, _pop, _bump, _tonk, _sting;
        static AudioClip[] _notes;
        static int _next;
        static readonly float[] Scale = { 1f, 9f / 8f, 5f / 4f, 3f / 2f, 5f / 3f, 2f, 9f / 4f };
        static readonly int[] Chord = { 0, 2, 3, 5, 6 };

        public static void Build(Transform parent)
        {
            var rng = new System.Random(7);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;
            float low = 0f;

            _gulp = Clip("gulp", 0.3f, t =>
            {
                float f = Mathf.Lerp(420f, 75f, Mathf.Sqrt(t / 0.3f));
                low += (Noise() - low) * 0.12f;
                return (Mathf.Sin(6.283f * f * t * 0.55f) * 0.9f + low * 0.9f * Mathf.Exp(-t * 30f)) * Mathf.Exp(-t * 11f);
            });
            _gulpTail = Clip("tail", 0.34f, t =>
            {
                float bubble = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float u = t - 0.05f - i * 0.06f;
                    if (u > 0f) bubble += Mathf.Sin(6.283f * (210f + i * 75f + u * 1500f) * u) * Mathf.Exp(-u * 48f);
                }
                return bubble * 0.4f;
            });
            _open = Clip("open", 0.16f, t => { low += (Noise() - low) * Mathf.Lerp(0.05f, 0.5f, t / 0.16f); return low * 0.9f * Mathf.Sin(Mathf.PI * t / 0.16f) + Mathf.Sin(6.283f * (130f + 900f * t) * t) * 0.3f * Mathf.Exp(-t * 18f); });
            _chomp = Clip("chomp", 0.12f, t => (Mathf.Sin(6.283f * (190f - 500f * t) * t) + Noise() * 0.25f * Mathf.Exp(-t * 90f)) * Mathf.Exp(-t * 34f) * 0.6f);
            _spit = Clip("spit", 0.22f, t => { low += (Noise() - low) * 0.35f; return (Mathf.Sin(6.283f * (110f + 1700f * t) * t) * 0.6f + low * 0.7f) * Mathf.Exp(-t * 20f); });
            _pop = Clip("pop", 0.5f, t => { low += (Noise() - low) * 0.2f; return Mathf.Sin(6.283f * Mathf.Lerp(300f, 50f, t * 4f) * t) * Mathf.Exp(-t * 14f) + low * Mathf.Exp(-t * 9f) * 0.9f; });
            _bump = Clip("bump", 0.14f, t => Mathf.Sin(6.283f * (115f - 250f * t) * t) * Mathf.Exp(-t * 28f) * 0.7f);
            _tonk = Clip("tonk", 0.6f, t => (Mathf.Sin(6.283f * 146f * t) + 0.5f * Mathf.Sin(6.283f * 397f * t) * Mathf.Exp(-t * 9f) + 0.3f * Mathf.Sin(6.283f * 771f * t) * Mathf.Exp(-t * 20f)) * Mathf.Exp(-t * 7f) * 0.5f);
            _sting = Clip("sting", 3.2f, t =>
            {
                float v = 0f;
                for (int i = 0; i < 5; i++)
                {
                    float u = t - i * 0.16f;
                    if (u > 0f) v += Mathf.Sin(6.283f * 196f * Scale[Chord[i]] * u) * Mathf.Exp(-u * 1.5f) * Mathf.Min(1f, u * 60f);
                }
                return v * 0.22f;
            });
            _notes = new AudioClip[Scale.Length];
            for (int i = 0; i < Scale.Length; i++)
            {
                float f = 392f * Scale[i];
                _notes[i] = Clip("note" + i, 0.7f, t => (Mathf.Sin(6.283f * f * t) + 0.35f * Mathf.Sin(6.283f * f * 2.76f * t) * Mathf.Exp(-t * 14f)) * Mathf.Exp(-t * 6.5f) * 0.3f);
            }

            _voices = new AudioSource[14];
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(parent, null, false);

            float b = 0f, b2 = 0f;
            _breath = Source(parent, Loop("breath", 2f, t => { b += (Noise() - b) * 0.16f; b2 += (b - b2) * 0.3f; return (b - b2 * 0.4f) * 1.5f; }), true);
            float w = 0f;
            _bed = Source(parent, Loop("bed", 8f, t => { w += (Noise() - w) * 0.012f; return w * 1.5f * (0.7f + 0.3f * Mathf.Sin(6.283f * t / 8f)) + 0.05f * Mathf.Sin(6.283f * 98f * t) * (0.5f + 0.5f * Mathf.Sin(6.283f * t / 4f)); }), true);

            // One humming voice for each kind eaten: the belly slowly becomes a chord.
            _choir = new AudioSource[6];
            for (int i = 0; i < 6; i++)
            {
                float f = Mathf.Round(98f * Scale[i] * 8f) / 8f;
                float beat = (i + 1) / 8f;
                _choir[i] = Source(parent, Loop("choir" + i, 8f, t => (Mathf.Sin(6.283f * f * t) + 0.4f * Mathf.Sin(6.283f * f * 2f * t)) * (0.55f + 0.45f * Mathf.Sin(6.283f * beat * t)) * 0.25f), true);
            }
        }

        static AudioClip Clip(string name, float length, Func<float, float> wave)
        {
            int n = (int)(length * Rate), edge = Rate / 250;
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f) * Mathf.Min(1f, Mathf.Min(i * 4, n - 1 - i) / (float)edge);
            return Make(name, d);
        }

        static AudioClip Loop(string name, float length, Func<float, float> wave)
        {
            int n = (int)(length * Rate), blend = Rate / 4;
            var d = new float[n + blend];
            for (int i = 0; i < d.Length; i++) d[i] = wave(i / (float)Rate);
            for (int i = 0; i < blend; i++) { float t = i / (float)blend; d[i] = d[i] * t + d[n + i] * (1f - t); }
            Array.Resize(ref d, n);
            return Make(name, d);
        }

        static AudioClip Make(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioSource Source(Transform parent, AudioClip loop, bool play)
        {
            var s = new GameObject("Voice").AddComponent<AudioSource>();
            s.transform.SetParent(parent, false);
            s.spatialBlend = 0f;
            s.clip = loop;
            s.loop = play;
            s.volume = 0f;
            if (play) s.Play();
            return s;
        }

        static void Say(AudioClip clip, float volume, float pitch, float wander = 0.06f)
        {
            AudioSource s = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            s.clip = clip;
            s.pitch = pitch * UnityEngine.Random.Range(1f - wander, 1f + wander);
            s.volume = volume * Volume;
            s.Play();
        }

        static float Deep(float size) => Mathf.Pow(0.5f / Mathf.Max(0.2f, size), 0.4f);

        public static void Open(float r) => Say(_open, 0.35f, Deep(r));
        public static void Chomp(float r) => Say(_chomp, 0.5f, Deep(r));
        public static void Spit(float r) => Say(_spit, 0.7f, Deep(r));
        public static void Pop(float size) => Say(_pop, 0.9f, Deep(size) * 1.1f);
        public static void Bump(float r, float hit) => Say(_bump, Mathf.Clamp01(hit * 0.08f), Deep(r));
        public static void Tonk(float r) => Say(_tonk, 0.5f, Deep(r));
        /// <summary>Only ever means one thing: something is about to jump at you.</summary>
        public static void Snarl() => Say(_open, 1f, 0.55f);
        public static void Sting() => Say(_sting, 0.9f, 1f, 0f);
        /// <summary>One clear note for each bell in a room, far enough apart to tell them by ear.</summary>
        public static void Bell(int which) => Say(_notes[new[] { 0, 2, 3, 5 }[which % 4]], 0.75f, which == 3 ? 2f : 1f, 0f);
        /// <summary>Something small is trying not to laugh. The closer, the louder.</summary>
        public static void Giggle(float far) { Say(_open, Mathf.Lerp(0.8f, 0.06f, far / 22f), 2.1f, 0.03f); Say(_chomp, Mathf.Lerp(0.5f, 0.04f, far / 22f), 2.6f, 0.03f); }
        public static void Tick(float how) => Say(_bump, 0.35f, 1.6f + how * 1.6f, 0f);
        public static void Land(FoodKind kind, int rooms) => Say(_notes[(int)kind % _notes.Length], 0.4f, rooms % 8 == 0 ? 2f : 1f, 0.004f);

        public static void Gulp(float r, float weight)
        {
            Say(_gulp, Mathf.Lerp(0.65f, 1f, weight), Deep(r) * Mathf.Lerp(1.25f, 0.8f, weight));
            Say(_gulpTail, 0.5f, Deep(r));
        }

        public static void Breath(float open, float strain, float r)
        {
            float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            _breath.volume = Mathf.Lerp(_breath.volume, open * 0.5f * Volume, k);
            _breath.pitch = Mathf.Lerp(_breath.pitch, Deep(r) * (0.7f + open * 0.5f - strain * 0.35f + Mathf.Sin(Time.time * 40f) * strain * 0.06f), k);
        }

        public static void Hum(BellyMap map, float peek)
        {
            float k = 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime);
            _bed.volume = Mathf.Lerp(_bed.volume, 0.35f * Volume, k);
            for (int i = 0; i < _choir.Length; i++)
            {
                float want = Mathf.Min(1f, map.Count((FoodKind)i) / 5f) * Mathf.Lerp(0.1f, 0.34f, peek) * Volume;
                _choir[i].volume = Mathf.Lerp(_choir[i].volume, want, k);
            }
        }
    }
}
