namespace FurnaceRhythm.Domain
{
    /// <summary>What happened when the player's progress was loaded.</summary>
    public enum FurnacePlayerLoadStatus
    {
        /// <summary>No save exists yet: a new player.</summary>
        NoSave,
        /// <summary>The save loaded cleanly.</summary>
        Loaded,
        /// <summary>The save loaded after repairing some fields.</summary>
        Repaired,
        /// <summary>The save could not be read. It was set aside, not deleted, and a new account was started.</summary>
        Unreadable
    }
}
