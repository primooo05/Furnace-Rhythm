namespace FurnaceRhythm.Events
{
    /// <summary>Requests the gameplay views can make without referencing the behavior layer (R-3.9).</summary>
    public enum FurnaceRhythmCommand
    {
        /// <summary>Start a new shift from the results screen.</summary>
        Replay,
        /// <summary>Leave the shift for the main menu (confirmed, or from the results screen).</summary>
        ReturnToMenu,
        /// <summary>Pause the shift and ask whether to leave it.</summary>
        RequestLeave,
        /// <summary>Close the leave dialog and resume the shift.</summary>
        CancelLeave
    }
}
