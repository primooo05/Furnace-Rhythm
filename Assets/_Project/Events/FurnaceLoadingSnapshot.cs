namespace FurnaceRhythm.Events
{
    /// <summary>Loading progress published by the loading controller.</summary>
    public readonly struct FurnaceLoadingSnapshot
    {
        /// <summary>Creates a loading snapshot.</summary>
        /// <param name="state">Current loading phase.</param>
        /// <param name="progress">Real load progress from 0 to 1, clamped.</param>
        /// <param name="failureReason">Player-facing reason when <paramref name="state"/> is Failed.</param>
        /// <param name="canReturnToMenu">Whether a failure can fall back to the main menu instead of quitting.</param>
        /// <param name="isLoadingGameplay">Whether the target is a gameplay shift rather than the menu.</param>
        public FurnaceLoadingSnapshot(
            FurnaceLoadingState state,
            float progress,
            string failureReason,
            bool canReturnToMenu,
            bool isLoadingGameplay)
        {
            State = state;
            Progress = progress < 0f || float.IsNaN(progress) ? 0f : progress > 1f ? 1f : progress;
            FailureReason = failureReason ?? string.Empty;
            CanReturnToMenu = canReturnToMenu;
            IsLoadingGameplay = isLoadingGameplay;
        }

        /// <summary>Gets the current loading phase.</summary>
        public FurnaceLoadingState State { get; }
        /// <summary>Gets real load progress from 0 to 1.</summary>
        public float Progress { get; }
        /// <summary>Gets the reason shown when loading fails.</summary>
        public string FailureReason { get; }
        /// <summary>Gets whether a failure can fall back to the main menu.</summary>
        public bool CanReturnToMenu { get; }
        /// <summary>Gets whether a gameplay shift is loading.</summary>
        public bool IsLoadingGameplay { get; }
    }
}
