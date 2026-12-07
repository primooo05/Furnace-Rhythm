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

        /// <summary>Raised when the player submits a redeem code.</summary>
        public static event Action<string> RedeemRequested;

        /// <summary>Raised when a redeem code was checked, or the receiving smith is first known.</summary>
        public static event Action<FurnaceRedeemSnapshot> RedeemChanged;

        /// <summary>Gets the latest redeem panel state, so a panel shown later can initialize.</summary>
        public static FurnaceRedeemSnapshot CurrentRedeem { get; private set; }

        /// <summary>Raised when the main menu's active-smith summary changes.</summary>
        public static event Action<FurnaceMenuSmithSnapshot> SmithChanged;

        /// <summary>Gets the latest active-smith summary.</summary>
        public static FurnaceMenuSmithSnapshot CurrentSmith { get; private set; }

        /// <summary>Publishes the active-smith summary.</summary>
        /// <param name="snapshot">Summary to show.</param>
        public static void PublishSmith(FurnaceMenuSmithSnapshot snapshot)
        {
            CurrentSmith = snapshot;
            SmithChanged?.Invoke(snapshot);
        }

        /// <summary>Asks the redeem controller to check a code. The view never grants anything itself.</summary>
        /// <param name="code">Typed code.</param>
        public static void RequestRedeem(string code)
        {
            RedeemRequested?.Invoke(code ?? string.Empty);
        }

        /// <summary>Publishes the redeem panel state.</summary>
        /// <param name="snapshot">State to show.</param>
        public static void PublishRedeem(FurnaceRedeemSnapshot snapshot)
        {
            CurrentRedeem = snapshot;
            RedeemChanged?.Invoke(snapshot);
        }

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
