namespace FurnaceRhythm.Events
{
    /// <summary>Requests the character screen's views can make without referencing the behavior layer (R-3.9).</summary>
    public enum FurnaceCharacterCommand
    {
        /// <summary>Leave the intro and awaken (the race is rolled before the reveal starts).</summary>
        BeginAwakening,
        /// <summary>The reveal animation reached the result (played in full or skipped).</summary>
        RevealFinished,
        /// <summary>Leave for a forging shift.</summary>
        ContinueToForge,
        /// <summary>Return to the main menu.</summary>
        BackToMenu
    }
}
