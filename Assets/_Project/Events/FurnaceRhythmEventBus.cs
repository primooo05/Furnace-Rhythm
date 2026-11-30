using System;

namespace FurnaceRhythm.Events
{
    /// <summary>Provides the event boundary between game behavior and presentation.</summary>
    public static class FurnaceRhythmEventBus
    {
        /// <summary>Raised when the behavior layer publishes a shift snapshot.</summary>
        public static event Action<FurnaceRhythmSnapshot> SnapshotChanged;

        /// <summary>Raised when a view asks the behavior layer to act, for example a results-screen button.</summary>
        public static event Action<FurnaceRhythmCommand> CommandRequested;

        /// <summary>Publishes the current shift snapshot to active listeners.</summary>
        /// <param name="snapshot">Values to display.</param>
        /// <exception cref="ArgumentOutOfRangeException">The snapshot is uninitialized.</exception>
        public static void Publish(FurnaceRhythmSnapshot snapshot)
        {
            if (snapshot.TargetCenter <= 0f)
                throw new ArgumentOutOfRangeException(nameof(snapshot), "The snapshot must be initialized before publication.");

            SnapshotChanged?.Invoke(snapshot);
        }

        /// <summary>Asks the behavior layer to carry out a command. Views never act on shift state themselves.</summary>
        /// <param name="command">The requested action.</param>
        /// <exception cref="ArgumentOutOfRangeException">The command is not a defined value.</exception>
        public static void RequestCommand(FurnaceRhythmCommand command)
        {
            if (!Enum.IsDefined(typeof(FurnaceRhythmCommand), command))
                throw new ArgumentOutOfRangeException(nameof(command));

            CommandRequested?.Invoke(command);
        }
    }
}
