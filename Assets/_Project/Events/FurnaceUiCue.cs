namespace FurnaceRhythm.Events
{
    /// <summary>Interface sounds that menus can request without knowing how audio is produced.</summary>
    public enum FurnaceUiCue
    {
        /// <summary>A control gained pointer hover or keyboard focus.</summary>
        Hover,
        /// <summary>A control was activated.</summary>
        Confirm,
        /// <summary>A panel was closed or the player navigated back.</summary>
        Back,
        /// <summary>The player started a shift.</summary>
        Ignite
    }
}
