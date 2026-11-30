using System;

namespace FurnaceRhythm.Events
{
    /// <summary>
    /// Carries front-end messages between menu behaviors, views, and audio so none of them
    /// reference each other directly.
    /// </summary>
    public static class FurnaceMenuEventBus
    {
        /// <summary>Raised when settings change or are first loaded.</summary>
        public static event Action<FurnaceSettingsSnapshot> SettingsChanged;

        /// <summary>Raised when a control requests an interface sound.</summary>
        public static event Action<FurnaceUiCue> CueRequested;

        /// <summary>Gets the most recently published settings, so late listeners can initialize.</summary>
        public static FurnaceSettingsSnapshot? CurrentSettings { get; private set; }

        /// <summary>Publishes new settings values to active listeners.</summary>
        /// <param name="snapshot">Values to display and apply.</param>
        public static void PublishSettings(FurnaceSettingsSnapshot snapshot)
        {
            CurrentSettings = snapshot;
            SettingsChanged?.Invoke(snapshot);
        }

        /// <summary>Requests an interface sound.</summary>
        /// <param name="cue">The sound to play.</param>
        /// <exception cref="ArgumentOutOfRangeException">The cue is not a defined value.</exception>
        public static void RequestCue(FurnaceUiCue cue)
        {
            if (!Enum.IsDefined(typeof(FurnaceUiCue), cue))
                throw new ArgumentOutOfRangeException(nameof(cue));

            CueRequested?.Invoke(cue);
        }
    }
}
