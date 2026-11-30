namespace FurnaceRhythm.Events
{
    /// <summary>Display-ready settings values published by the settings controller.</summary>
    public readonly struct FurnaceSettingsSnapshot
    {
        /// <summary>Creates a settings snapshot.</summary>
        /// <param name="masterVolume">Overall volume from 0 to 1.</param>
        /// <param name="musicVolume">Music and ambience volume from 0 to 1.</param>
        /// <param name="effectsVolume">Sound effects volume from 0 to 1.</param>
        /// <param name="fullscreen">Whether the game is fullscreen.</param>
        /// <param name="displayModeSupported">Whether the platform allows changing the display mode.</param>
        /// <param name="resolutionLabel">Human-readable current resolution.</param>
        /// <param name="resolutionSupported">Whether the platform offers more than one resolution.</param>
        public FurnaceSettingsSnapshot(
            float masterVolume,
            float musicVolume,
            float effectsVolume,
            bool fullscreen,
            bool displayModeSupported,
            string resolutionLabel,
            bool resolutionSupported)
        {
            MasterVolume = masterVolume;
            MusicVolume = musicVolume;
            EffectsVolume = effectsVolume;
            Fullscreen = fullscreen;
            DisplayModeSupported = displayModeSupported;
            ResolutionLabel = resolutionLabel ?? string.Empty;
            ResolutionSupported = resolutionSupported;
        }

        /// <summary>Gets the overall volume from 0 to 1.</summary>
        public float MasterVolume { get; }
        /// <summary>Gets the music and ambience volume from 0 to 1.</summary>
        public float MusicVolume { get; }
        /// <summary>Gets the sound effects volume from 0 to 1.</summary>
        public float EffectsVolume { get; }
        /// <summary>Gets whether the game is fullscreen.</summary>
        public bool Fullscreen { get; }
        /// <summary>Gets whether the display mode can be changed on this platform.</summary>
        public bool DisplayModeSupported { get; }
        /// <summary>Gets the current resolution as display text.</summary>
        public string ResolutionLabel { get; }
        /// <summary>Gets whether the resolution can be changed on this platform.</summary>
        public bool ResolutionSupported { get; }
    }
}
