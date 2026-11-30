namespace FurnaceRhythm.Events
{
    /// <summary>What the character screen should show. The race is decided before this is published; views only display it.</summary>
    public readonly struct FurnaceCharacterStageSnapshot
    {
        /// <summary>Creates a snapshot.</summary>
        /// <param name="stage">Current step.</param>
        /// <param name="raceId">The rolled or owned race, or empty during the intro.</param>
        /// <param name="canSkipReveal">Whether the reveal may be skipped (it was already seen once).</param>
        /// <param name="isNewPlayer">Whether this visit is the first-time onboarding.</param>
        /// <param name="suggestedName">Name to prefill on the result screen.</param>
        public FurnaceCharacterStageSnapshot(FurnaceCharacterStage stage, string raceId, bool canSkipReveal, bool isNewPlayer, string suggestedName)
        {
            Stage = stage;
            RaceId = raceId ?? string.Empty;
            CanSkipReveal = canSkipReveal;
            IsNewPlayer = isNewPlayer;
            SuggestedName = suggestedName ?? string.Empty;
        }

        /// <summary>Gets the current step.</summary>
        public FurnaceCharacterStage Stage { get; }
        /// <summary>Gets the race to reveal or show.</summary>
        public string RaceId { get; }
        /// <summary>Gets whether the reveal may be skipped.</summary>
        public bool CanSkipReveal { get; }
        /// <summary>Gets whether this is first-time onboarding.</summary>
        public bool IsNewPlayer { get; }
        /// <summary>Gets the name to prefill.</summary>
        public string SuggestedName { get; }
    }
}
