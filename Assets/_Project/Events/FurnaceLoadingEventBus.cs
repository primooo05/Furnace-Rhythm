using System;

namespace FurnaceRhythm.Events
{
    /// <summary>Carries loading progress from the loading controller to its view.</summary>
    public static class FurnaceLoadingEventBus
    {
        /// <summary>Raised whenever loading progress or state changes.</summary>
        public static event Action<FurnaceLoadingSnapshot> LoadingChanged;

        /// <summary>Publishes a loading snapshot to active listeners.</summary>
        /// <param name="snapshot">Progress and state to display.</param>
        public static void Publish(FurnaceLoadingSnapshot snapshot)
        {
            LoadingChanged?.Invoke(snapshot);
        }
    }
}
