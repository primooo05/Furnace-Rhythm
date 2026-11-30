using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Player-facing options for audio and display. Values are validated on construction so
    /// settings read from an untrusted save can never carry out-of-range volumes.
    /// </summary>
    public readonly struct FurnaceSettings : IEquatable<FurnaceSettings>
    {
        /// <summary>Gets the volume used when a stored value is missing or corrupt.</summary>
        public const float DefaultVolume = 0.8f;

        /// <summary>Creates validated settings.</summary>
        /// <param name="masterVolume">Overall volume from 0 to 1. Invalid values become the default.</param>
        /// <param name="musicVolume">Music and ambience volume from 0 to 1. Invalid values become the default.</param>
        /// <param name="effectsVolume">Sound effects volume from 0 to 1. Invalid values become the default.</param>
        /// <param name="fullscreen">True for fullscreen display, false for a window.</param>
        /// <param name="resolutionWidth">Preferred width in pixels, or 0 to keep the current resolution.</param>
        /// <param name="resolutionHeight">Preferred height in pixels, or 0 to keep the current resolution.</param>
        public FurnaceSettings(
            float masterVolume,
            float musicVolume,
            float effectsVolume,
            bool fullscreen,
            int resolutionWidth,
            int resolutionHeight)
        {
            MasterVolume = SanitizeVolume(masterVolume);
            MusicVolume = SanitizeVolume(musicVolume);
            EffectsVolume = SanitizeVolume(effectsVolume);
            Fullscreen = fullscreen;

            // A half-specified or negative resolution is treated as "no preference" rather than guessed.
            bool validResolution = resolutionWidth > 0 && resolutionHeight > 0;
            ResolutionWidth = validResolution ? resolutionWidth : 0;
            ResolutionHeight = validResolution ? resolutionHeight : 0;
        }

        /// <summary>Gets the settings used on first launch.</summary>
        public static FurnaceSettings Default => new FurnaceSettings(DefaultVolume, DefaultVolume, DefaultVolume, true, 0, 0);

        /// <summary>Gets the overall volume from 0 to 1.</summary>
        public float MasterVolume { get; }
        /// <summary>Gets the music and ambience volume from 0 to 1.</summary>
        public float MusicVolume { get; }
        /// <summary>Gets the sound effects volume from 0 to 1.</summary>
        public float EffectsVolume { get; }
        /// <summary>Gets whether the game should run fullscreen.</summary>
        public bool Fullscreen { get; }
        /// <summary>Gets the preferred width in pixels, or 0 when no preference is stored.</summary>
        public int ResolutionWidth { get; }
        /// <summary>Gets the preferred height in pixels, or 0 when no preference is stored.</summary>
        public int ResolutionHeight { get; }
        /// <summary>Gets whether a preferred resolution is stored.</summary>
        public bool HasResolution => ResolutionWidth > 0 && ResolutionHeight > 0;

        /// <summary>Returns a copy with a new master volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        /// <returns>The updated settings.</returns>
        public FurnaceSettings WithMasterVolume(float volume) =>
            new FurnaceSettings(volume, MusicVolume, EffectsVolume, Fullscreen, ResolutionWidth, ResolutionHeight);

        /// <summary>Returns a copy with a new music volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        /// <returns>The updated settings.</returns>
        public FurnaceSettings WithMusicVolume(float volume) =>
            new FurnaceSettings(MasterVolume, volume, EffectsVolume, Fullscreen, ResolutionWidth, ResolutionHeight);

        /// <summary>Returns a copy with a new sound effects volume.</summary>
        /// <param name="volume">Volume from 0 to 1; out-of-range values are clamped.</param>
        /// <returns>The updated settings.</returns>
        public FurnaceSettings WithEffectsVolume(float volume) =>
            new FurnaceSettings(MasterVolume, MusicVolume, volume, Fullscreen, ResolutionWidth, ResolutionHeight);

        /// <summary>Returns a copy with a new display mode.</summary>
        /// <param name="fullscreen">True for fullscreen, false for windowed.</param>
        /// <returns>The updated settings.</returns>
        public FurnaceSettings WithFullscreen(bool fullscreen) =>
            new FurnaceSettings(MasterVolume, MusicVolume, EffectsVolume, fullscreen, ResolutionWidth, ResolutionHeight);

        /// <summary>Returns a copy with a new preferred resolution.</summary>
        /// <param name="width">Width in pixels; non-positive values clear the preference.</param>
        /// <param name="height">Height in pixels; non-positive values clear the preference.</param>
        /// <returns>The updated settings.</returns>
        public FurnaceSettings WithResolution(int width, int height) =>
            new FurnaceSettings(MasterVolume, MusicVolume, EffectsVolume, Fullscreen, width, height);

        /// <summary>Clamps a volume to 0..1 and replaces non-finite values with the default.</summary>
        /// <param name="volume">Raw volume.</param>
        /// <returns>A volume from 0 to 1.</returns>
        public static float SanitizeVolume(float volume)
        {
            if (float.IsNaN(volume) || float.IsInfinity(volume))
                return DefaultVolume;
            if (volume < 0f)
                return 0f;
            return volume > 1f ? 1f : volume;
        }

        /// <inheritdoc />
        public bool Equals(FurnaceSettings other) =>
            MasterVolume.Equals(other.MasterVolume) &&
            MusicVolume.Equals(other.MusicVolume) &&
            EffectsVolume.Equals(other.EffectsVolume) &&
            Fullscreen == other.Fullscreen &&
            ResolutionWidth == other.ResolutionWidth &&
            ResolutionHeight == other.ResolutionHeight;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is FurnaceSettings other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = MasterVolume.GetHashCode();
                hash = (hash * 397) ^ MusicVolume.GetHashCode();
                hash = (hash * 397) ^ EffectsVolume.GetHashCode();
                hash = (hash * 397) ^ Fullscreen.GetHashCode();
                hash = (hash * 397) ^ ResolutionWidth;
                return (hash * 397) ^ ResolutionHeight;
            }
        }
    }
}
