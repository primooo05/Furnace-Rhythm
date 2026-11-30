namespace FurnaceRhythm.Events
{
    /// <summary>The step of the character screen the player is on.</summary>
    public enum FurnaceCharacterStage
    {
        /// <summary>Nothing published yet.</summary>
        None,
        /// <summary>New player: explains that a race sets your forging traits.</summary>
        Intro,
        /// <summary>The race has been rolled and saved; the reveal animation is playing.</summary>
        Awakening,
        /// <summary>The revealed race's details, waiting for the player to claim it.</summary>
        Result,
        /// <summary>The character profile.</summary>
        Profile
    }
}
