namespace FurnaceRhythm.Events
{
    /// <summary>Phases of a loading-screen transition.</summary>
    public enum FurnaceLoadingState
    {
        /// <summary>The target scene is loading.</summary>
        Loading,
        /// <summary>The target scene has finished loading and is about to activate.</summary>
        Ready,
        /// <summary>The target scene could not be loaded.</summary>
        Failed
    }
}
