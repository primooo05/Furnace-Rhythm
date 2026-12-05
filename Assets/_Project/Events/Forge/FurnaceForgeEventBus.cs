using System;

namespace FurnaceRhythm.Events
{
    /// <summary>
    /// Connects the forge controller with its views and audio. Snapshots and cues flow out of the controller; commands
    /// flow in from buttons. Static C# events, as R-3.7 allows; listeners unsubscribe in OnDisable.
    /// </summary>
    public static class FurnaceForgeEventBus
    {
        /// <summary>Raised after every controller update.</summary>
        public static event Action<FurnaceForgeSnapshot> SnapshotChanged;
        /// <summary>Raised for one-shot feedback.</summary>
        public static event Action<FurnaceForgeCue> CueRaised;
        /// <summary>Raised by UI to ask the controller to act.</summary>
        public static event Action<FurnaceForgeCommand> CommandRequested;
        /// <summary>Raised by on-screen action buttons (touch and mouse), with the action index 0-3.</summary>
        public static event Action<int> ActionButtonPressed;

        /// <summary>Publishes a snapshot.</summary>
        /// <param name="snapshot">The snapshot.</param>
        public static void Publish(FurnaceForgeSnapshot snapshot)
        {
            if (snapshot != null)
                SnapshotChanged?.Invoke(snapshot);
        }

        /// <summary>Raises a cue.</summary>
        /// <param name="cue">The cue.</param>
        public static void Raise(FurnaceForgeCue cue)
        {
            CueRaised?.Invoke(cue);
        }

        /// <summary>Requests a command.</summary>
        /// <param name="command">The command.</param>
        public static void Request(FurnaceForgeCommand command)
        {
            CommandRequested?.Invoke(command);
        }

        /// <summary>Reports an on-screen action button press.</summary>
        /// <param name="action">Action index 0-3.</param>
        public static void PressActionButton(int action)
        {
            if (action >= 0 && action < 4)
                ActionButtonPressed?.Invoke(action);
        }
    }
}
