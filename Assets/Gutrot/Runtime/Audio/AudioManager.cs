using UnityEngine;
using UnityEngine.Audio;

namespace Gutrot
{
    /// <summary>
    /// Centralized audio router for Gutrot supporting:
    /// - Dedicated mixer buses (Master, Music, SFX, Ambience, UI)
    /// - Vertical stem layering (Explore, Combat, Boss, Ambience kept phase-locked)
    /// - Horizontal re-sequencing (sample-accurate Intro -> Loop scheduling + Stingers)
    /// Remains completely silent until AudioClips are assigned.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [Header("Mixer Routing (Optional until AudioMixer asset is wired)")]
        [SerializeField] AudioMixer _mixer;
        [SerializeField] AudioMixerGroup _musicGroup;
        [SerializeField] AudioMixerGroup _sfxGroup;
        [SerializeField] AudioMixerGroup _ambienceGroup;
        [SerializeField] AudioMixerGroup _uiGroup;

        [Header("Vertical Music Stems (Phase-Locked Loops)")]
        [SerializeField] AudioClip _exploreStem;
        [SerializeField] AudioClip _combatStem;
        [SerializeField] AudioClip _bossStem;
        [SerializeField] AudioClip _ambienceStem;
        [SerializeField] float _crossfadeSeconds = 0.85f;

        [Header("One-Shot SFX Banks (Optional)")]
        [SerializeField] AudioClip _footstepClip;
        [SerializeField] AudioClip _blinkClip;
        [SerializeField] AudioClip _hitClip;
        [SerializeField] AudioClip _hurtClip;
        [SerializeField] AudioClip _swallowClip;
        [SerializeField] AudioClip _spitClip;
        [SerializeField] AudioClip _partBreakStinger;

        AudioSource _exploreSrc;
        AudioSource _combatSrc;
        AudioSource _bossSrc;
        AudioSource _ambienceSrc;
        AudioSource _introSrc;
        AudioSource _sfxSrc;
        AudioSource _uiSrc;

        readonly float[] _busGain = { 1f, 1f, 1f, 1f, 1f };
        StemWeights _targetWeights;
        StemWeights _currentWeights;

        public AudioMood CurrentMood { get; private set; } = AudioMood.Silent;

        static readonly string[] MixerParams = { "MasterVol", "MusicVol", "SfxVol", "AmbienceVol", "UiVol" };

        void Awake()
        {
            _exploreSrc = MakeSource("Music_Explore", _musicGroup, true);
            _combatSrc = MakeSource("Music_Combat", _musicGroup, true);
            _bossSrc = MakeSource("Music_Boss", _musicGroup, true);
            _ambienceSrc = MakeSource("Ambience_Bed", _ambienceGroup, true);
            _introSrc = MakeSource("Music_Intro", _musicGroup, false);
            _sfxSrc = MakeSource("Sfx_OneShot", _sfxGroup, false);
            _uiSrc = MakeSource("Ui_OneShot", _uiGroup, false);

            StartVerticalStems();
        }

        void OnEnable()
        {
            AudioBus.OnFootstep += HandleFootstep;
            AudioBus.OnBlink += HandleBlink;
            AudioBus.OnHitLanded += HandleHitLanded;
            AudioBus.OnPlayerHurt += HandlePlayerHurt;
            AudioBus.OnSwallow += HandleSwallow;
            AudioBus.OnSpit += HandleSpit;
            AudioBus.OnPartBroken += HandlePartBroken;
            AudioBus.OnCombatStateChanged += HandleMoodChanged;
        }

        void OnDisable()
        {
            AudioBus.OnFootstep -= HandleFootstep;
            AudioBus.OnBlink -= HandleBlink;
            AudioBus.OnHitLanded -= HandleHitLanded;
            AudioBus.OnPlayerHurt -= HandlePlayerHurt;
            AudioBus.OnSwallow -= HandleSwallow;
            AudioBus.OnSpit -= HandleSpit;
            AudioBus.OnPartBroken -= HandlePartBroken;
            AudioBus.OnCombatStateChanged -= HandleMoodChanged;
        }

        void Update()
        {
            float step = _crossfadeSeconds > 0.01f ? Time.unscaledDeltaTime / _crossfadeSeconds : 1f;
            _currentWeights.Explore = Mathf.MoveTowards(_currentWeights.Explore, _targetWeights.Explore, step);
            _currentWeights.Combat = Mathf.MoveTowards(_currentWeights.Combat, _targetWeights.Combat, step);
            _currentWeights.Boss = Mathf.MoveTowards(_currentWeights.Boss, _targetWeights.Boss, step);
            _currentWeights.Ambience = Mathf.MoveTowards(_currentWeights.Ambience, _targetWeights.Ambience, step);

            float master = _busGain[(int)AudioBusChannel.Master];
            float music = master * _busGain[(int)AudioBusChannel.Music];
            float amb = master * _busGain[(int)AudioBusChannel.Ambience];

            if (_exploreSrc != null) _exploreSrc.volume = _currentWeights.Explore * music;
            if (_combatSrc != null) _combatSrc.volume = _currentWeights.Combat * music;
            if (_bossSrc != null) _bossSrc.volume = _currentWeights.Boss * music;
            if (_ambienceSrc != null) _ambienceSrc.volume = _currentWeights.Ambience * amb;
        }

        public void SetBusVolume(AudioBusChannel bus, float linear01)
        {
            int idx = (int)bus;
            _busGain[idx] = Mathf.Clamp01(linear01);
            if (_mixer != null)
                _mixer.SetFloat(MixerParams[idx], AudioMixMath.LinearToDecibels(_busGain[idx]));
        }

        public float GetBusVolume(AudioBusChannel bus) => _busGain[(int)bus];

        /// <summary>Horizontal re-sequencing: schedules an intro clip followed sample-accurately by a seamless loop.</summary>
        public void PlaySequence(AudioClip intro, AudioClip loop)
        {
            if (_introSrc == null || _exploreSrc == null) return;
            _introSrc.Stop();
            _exploreSrc.Stop();
            double start = AudioSettings.dspTime + 0.05;
            if (intro != null)
            {
                _introSrc.clip = intro;
                _introSrc.volume = _busGain[(int)AudioBusChannel.Master] * _busGain[(int)AudioBusChannel.Music];
                _introSrc.PlayScheduled(start);
                if (loop != null)
                {
                    _exploreSrc.clip = loop;
                    _exploreSrc.PlayScheduled(start + (double)intro.samples / intro.frequency);
                }
            }
            else if (loop != null)
            {
                _exploreSrc.clip = loop;
                _exploreSrc.PlayScheduled(start);
            }
        }

        public void PlayStinger(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _sfxSrc == null) return;
            float gain = _busGain[(int)AudioBusChannel.Master] * _busGain[(int)AudioBusChannel.Sfx] * Mathf.Clamp01(volumeScale);
            if (gain > 0.001f) _sfxSrc.PlayOneShot(clip, gain);
        }

        public void PlayUi(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _uiSrc == null) return;
            float gain = _busGain[(int)AudioBusChannel.Master] * _busGain[(int)AudioBusChannel.Ui] * Mathf.Clamp01(volumeScale);
            if (gain > 0.001f) _uiSrc.PlayOneShot(clip, gain);
        }

        void StartVerticalStems()
        {
            double syncStart = AudioSettings.dspTime + 0.05;
            StartStem(_exploreSrc, _exploreStem, syncStart);
            StartStem(_combatSrc, _combatStem, syncStart);
            StartStem(_bossSrc, _bossStem, syncStart);
            StartStem(_ambienceSrc, _ambienceStem, syncStart);
        }

        static void StartStem(AudioSource src, AudioClip clip, double dspStart)
        {
            if (src == null || clip == null) return;
            src.clip = clip;
            src.volume = 0f;
            src.PlayScheduled(dspStart);
        }

        AudioSource MakeSource(string childName, AudioMixerGroup group, bool loop)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = group;
            return src;
        }

        void HandleMoodChanged(AudioMood previous, AudioMood next)
        {
            CurrentMood = next;
            _targetWeights = AudioMixMath.TargetStemWeights(next);
        }

        void HandleFootstep(Vector3 pos, bool sprinting) => PlayStinger(_footstepClip, sprinting ? 0.55f : 0.35f);
        void HandleBlink(Vector3 pos, Vector2 dir) => PlayStinger(_blinkClip, 0.80f);
        void HandleHitLanded(Vector3 pos, int targetId, float force, bool lethal) => PlayStinger(_hitClip, lethal ? 1f : 0.75f);
        void HandlePlayerHurt(Vector3 pos, float force) => PlayStinger(_hurtClip, 0.90f);
        void HandleSwallow(Vector3 pos, float intensity) => PlayStinger(_swallowClip, 0.85f);
        void HandleSpit(Vector3 pos, float intensity) => PlayStinger(_spitClip, 0.90f);
        void HandlePartBroken(string partName, Vector3 pos) => PlayStinger(_partBreakStinger, 1f);
    }
}
