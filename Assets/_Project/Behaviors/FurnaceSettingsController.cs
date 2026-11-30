using System.Collections.Generic;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Receives settings changes from menu controls, applies display changes, persists the values,
    /// and publishes them so the settings view and the audio layer stay in sync.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceSettingsController : MonoBehaviour
    {
        // Slider drags change values every frame; saving is deferred so prefs are not rewritten each frame.
        private const float _saveDelaySeconds = 0.5f;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private IFurnaceSettingsRepository _repository;
        private FurnaceSettings _settings;
        private int _resolutionIndex;
        private float _saveAt = -1f;

        private static bool DisplayModeSupported
        {
            get
            {
                // The Editor's Game view ignores Screen.SetResolution, so the controls are disabled there.
#if UNITY_EDITOR
                return false;
#else
                return Application.platform == RuntimePlatform.WindowsPlayer ||
                       Application.platform == RuntimePlatform.OSXPlayer ||
                       Application.platform == RuntimePlatform.LinuxPlayer;
#endif
            }
        }

        private bool ResolutionSupported => DisplayModeSupported && _resolutions.Count > 1;

        private void Awake()
        {
            _repository = new FurnacePlayerPrefsSettingsRepository();
            _settings = _repository.Load();
            BuildResolutionList();

            // Unity restores the window mode itself, so mirror what is on screen instead of re-applying.
            _settings = _settings.WithFullscreen(Screen.fullScreen);
        }

        private void Start()
        {
            Publish();
        }

        private void Update()
        {
            if (_saveAt >= 0f && Time.unscaledTime >= _saveAt)
                SaveNow();
        }

        private void OnDisable()
        {
            if (_saveAt >= 0f)
                SaveNow();
        }

        /// <summary>Sets the overall volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        public void SetMasterVolume(float volume) => Change(_settings.WithMasterVolume(volume));

        /// <summary>Sets the music and ambience volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        public void SetMusicVolume(float volume) => Change(_settings.WithMusicVolume(volume));

        /// <summary>Sets the sound effects volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        public void SetEffectsVolume(float volume) => Change(_settings.WithEffectsVolume(volume));

        /// <summary>Switches between fullscreen and windowed display where supported.</summary>
        public void ToggleDisplayMode()
        {
            if (!DisplayModeSupported)
                return;

            Change(_settings.WithFullscreen(!_settings.Fullscreen));
            ApplyDisplay();
        }

        /// <summary>Selects the next larger supported resolution.</summary>
        public void NextResolution() => StepResolution(1);

        /// <summary>Selects the next smaller supported resolution.</summary>
        public void PreviousResolution() => StepResolution(-1);

        private void StepResolution(int direction)
        {
            if (!ResolutionSupported)
                return;

            _resolutionIndex = Mathf.Clamp(_resolutionIndex + direction, 0, _resolutions.Count - 1);
            Vector2Int size = _resolutions[_resolutionIndex];
            Change(_settings.WithResolution(size.x, size.y));
            ApplyDisplay();
        }

        private void Change(FurnaceSettings settings)
        {
            if (settings.Equals(_settings))
                return;

            _settings = settings;
            _saveAt = Time.unscaledTime + _saveDelaySeconds;
            Publish();
        }

        private void ApplyDisplay()
        {
            Vector2Int size = _resolutions.Count > 0 ? _resolutions[_resolutionIndex] : new Vector2Int(Screen.width, Screen.height);
            FullScreenMode mode = _settings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(size.x, size.y, mode);
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            foreach (Resolution resolution in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(resolution.width, resolution.height);
                // The same size is listed once per refresh rate; show each size once.
                if (size.x >= 800 && size.y >= 600 && !_resolutions.Contains(size))
                    _resolutions.Add(size);
            }

            Vector2Int current = _settings.HasResolution
                ? new Vector2Int(_settings.ResolutionWidth, _settings.ResolutionHeight)
                : new Vector2Int(Screen.width, Screen.height);
            if (!_resolutions.Contains(current))
                _resolutions.Add(current);

            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            _resolutionIndex = _resolutions.IndexOf(current);
        }

        private void SaveNow()
        {
            _saveAt = -1f;
            _repository.Save(_settings);
        }

        private void Publish()
        {
            Vector2Int size = _resolutions[_resolutionIndex];
            FurnaceMenuEventBus.PublishSettings(new FurnaceSettingsSnapshot(
                _settings.MasterVolume,
                _settings.MusicVolume,
                _settings.EffectsVolume,
                _settings.Fullscreen,
                DisplayModeSupported,
                size.x + " × " + size.y,
                ResolutionSupported));
        }
    }
}
