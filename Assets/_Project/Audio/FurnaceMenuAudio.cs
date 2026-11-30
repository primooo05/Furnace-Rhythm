using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Audio
{
    /// <summary>
    /// Plays front-end interface sounds and the furnace ambience in response to menu events, and
    /// applies the player's volume settings. Assigned clips take priority; missing ones are synthesized.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceMenuAudio : MonoBehaviour
    {
        [Header("Clips (optional; synthesized when empty)")]
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip backClip;
        [SerializeField] private AudioClip igniteClip;
        [SerializeField] private AudioClip ambienceClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float ambienceLevel = 0.45f;
        [SerializeField, Range(0f, 1f)] private float effectsLevel = 0.8f;
        [SerializeField, Min(0f)] private float ambienceFadeInSeconds = 1.5f;
        [Tooltip("Minimum seconds between hover ticks, so sweeping across buttons does not rattle.")]
        [SerializeField, Min(0f)] private float hoverCooldownSeconds = 0.05f;

        private AudioSource _ambienceSource;
        private AudioSource _effectsSource;
        private float _musicVolume = 0.8f;
        private float _effectsVolume = 0.8f;
        private float _ambienceFade;
        private float _lastHoverTime = -1f;

        private void Awake()
        {
            hoverClip = hoverClip != null ? hoverClip : FurnaceSynthesizedClips.CreateHoverTick();
            confirmClip = confirmClip != null ? confirmClip : FurnaceSynthesizedClips.CreateConfirmTing();
            backClip = backClip != null ? backClip : FurnaceSynthesizedClips.CreateBackClunk();
            igniteClip = igniteClip != null ? igniteClip : FurnaceSynthesizedClips.CreateIgniteWhoosh();
            ambienceClip = ambienceClip != null ? ambienceClip : FurnaceSynthesizedClips.CreateFurnaceAmbience();

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.clip = ambienceClip;
            _ambienceSource.loop = true;
            _ambienceSource.playOnAwake = false;
            _ambienceSource.volume = 0f;

            _effectsSource = gameObject.AddComponent<AudioSource>();
            _effectsSource.playOnAwake = false;
        }

        private void OnEnable()
        {
            FurnaceMenuEventBus.CueRequested += OnCueRequested;
            FurnaceMenuEventBus.SettingsChanged += OnSettingsChanged;
            if (FurnaceMenuEventBus.CurrentSettings.HasValue)
                OnSettingsChanged(FurnaceMenuEventBus.CurrentSettings.Value);
        }

        private void OnDisable()
        {
            FurnaceMenuEventBus.CueRequested -= OnCueRequested;
            FurnaceMenuEventBus.SettingsChanged -= OnSettingsChanged;
        }

        private void Start()
        {
            _ambienceSource.Play();
        }

        private void Update()
        {
            _ambienceFade = ambienceFadeInSeconds <= 0f
                ? 1f
                : Mathf.MoveTowards(_ambienceFade, 1f, Time.unscaledDeltaTime / ambienceFadeInSeconds);
            _ambienceSource.volume = ambienceLevel * _musicVolume * _ambienceFade;
        }

        private void OnSettingsChanged(FurnaceSettingsSnapshot snapshot)
        {
            // Master volume scales every source in the game, including future gameplay audio.
            AudioListener.volume = snapshot.MasterVolume;
            _musicVolume = snapshot.MusicVolume;
            _effectsVolume = snapshot.EffectsVolume;
        }

        private void OnCueRequested(FurnaceUiCue cue)
        {
            AudioClip clip;
            float level = 1f;
            switch (cue)
            {
                case FurnaceUiCue.Hover:
                    if (Time.unscaledTime - _lastHoverTime < hoverCooldownSeconds)
                        return;
                    _lastHoverTime = Time.unscaledTime;
                    clip = hoverClip;
                    level = 0.6f;
                    break;
                case FurnaceUiCue.Back:
                    clip = backClip;
                    break;
                case FurnaceUiCue.Ignite:
                    clip = igniteClip;
                    break;
                default:
                    clip = confirmClip;
                    break;
            }

            if (clip != null)
                _effectsSource.PlayOneShot(clip, effectsLevel * _effectsVolume * level);
        }
    }
}
