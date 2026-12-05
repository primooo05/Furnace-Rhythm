using FurnaceRhythm.Domain;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Stores player settings in PlayerPrefs. Stored values are untrusted: the domain type clamps
    /// every value on load, so a hand-edited or corrupt entry falls back to safe defaults.
    /// </summary>
    public sealed class FurnacePlayerPrefsSettingsRepository : IFurnaceSettingsRepository
    {
        private const string _prefix = "FurnaceRhythm.Settings.";
        private const string _masterKey = _prefix + "MasterVolume";
        private const string _musicKey = _prefix + "MusicVolume";
        private const string _effectsKey = _prefix + "EffectsVolume";
        private const string _fullscreenKey = _prefix + "Fullscreen";
        private const string _widthKey = _prefix + "ResolutionWidth";
        private const string _heightKey = _prefix + "ResolutionHeight";
        private const string _offsetKey = _prefix + "InputOffsetMs";
        private const string _reducedKey = _prefix + "ReducedEffects";

        /// <inheritdoc />
        public FurnaceSettings Load()
        {
            FurnaceSettings defaults = FurnaceSettings.Default;
            return new FurnaceSettings(
                PlayerPrefs.GetFloat(_masterKey, defaults.MasterVolume),
                PlayerPrefs.GetFloat(_musicKey, defaults.MusicVolume),
                PlayerPrefs.GetFloat(_effectsKey, defaults.EffectsVolume),
                PlayerPrefs.GetInt(_fullscreenKey, defaults.Fullscreen ? 1 : 0) != 0,
                PlayerPrefs.GetInt(_widthKey, 0),
                PlayerPrefs.GetInt(_heightKey, 0),
                PlayerPrefs.GetInt(_offsetKey, 0),
                PlayerPrefs.GetInt(_reducedKey, 0) != 0);
        }

        /// <inheritdoc />
        public void Save(FurnaceSettings settings)
        {
            PlayerPrefs.SetFloat(_masterKey, settings.MasterVolume);
            PlayerPrefs.SetFloat(_musicKey, settings.MusicVolume);
            PlayerPrefs.SetFloat(_effectsKey, settings.EffectsVolume);
            PlayerPrefs.SetInt(_fullscreenKey, settings.Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(_widthKey, settings.ResolutionWidth);
            PlayerPrefs.SetInt(_heightKey, settings.ResolutionHeight);
            PlayerPrefs.SetInt(_offsetKey, settings.InputOffsetMs);
            PlayerPrefs.SetInt(_reducedKey, settings.ReducedEffects ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
