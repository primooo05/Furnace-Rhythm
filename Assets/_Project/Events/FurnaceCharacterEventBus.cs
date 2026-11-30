using System;

namespace FurnaceRhythm.Events
{
    /// <summary>Carries character-screen messages between the character controller and its views so neither references the other.</summary>
    public static class FurnaceCharacterEventBus
    {
        /// <summary>Raised when the screen moves to another step.</summary>
        public static event Action<FurnaceCharacterStageSnapshot> StageChanged;

        /// <summary>Raised when the active character's profile data changes.</summary>
        public static event Action<FurnaceProfileSnapshot> ProfileChanged;

        /// <summary>Raised when a view asks the controller to act.</summary>
        public static event Action<FurnaceCharacterCommand> CommandRequested;

        /// <summary>Raised when the player claims the revealed race under a name.</summary>
        public static event Action<string> ClaimRequested;

        /// <summary>Raised when the player picks an occupied slot to make its character active.</summary>
        public static event Action<int> SlotSelected;

        /// <summary>Raised when the player skips a reveal they have already seen. The result is unchanged; only the animation shortens.</summary>
        public static event Action RevealSkipRequested;

        /// <summary>Asks the reveal animation to jump to its result.</summary>
        public static void RequestRevealSkip()
        {
            RevealSkipRequested?.Invoke();
        }

        /// <summary>Gets the last published step, so late listeners can initialize.</summary>
        public static FurnaceCharacterStageSnapshot? CurrentStage { get; private set; }

        /// <summary>Gets the last published profile, or null.</summary>
        public static FurnaceProfileSnapshot CurrentProfile { get; private set; }

        /// <summary>Publishes a new step.</summary>
        /// <param name="snapshot">What to show.</param>
        /// <exception cref="ArgumentOutOfRangeException">The stage is undefined or None.</exception>
        public static void PublishStage(FurnaceCharacterStageSnapshot snapshot)
        {
            if (!Enum.IsDefined(typeof(FurnaceCharacterStage), snapshot.Stage) || snapshot.Stage == FurnaceCharacterStage.None)
                throw new ArgumentOutOfRangeException(nameof(snapshot));

            CurrentStage = snapshot;
            StageChanged?.Invoke(snapshot);
        }

        /// <summary>Publishes profile data.</summary>
        /// <param name="snapshot">The active character's data.</param>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public static void PublishProfile(FurnaceProfileSnapshot snapshot)
        {
            CurrentProfile = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            ProfileChanged?.Invoke(snapshot);
        }

        /// <summary>Asks the controller to act.</summary>
        /// <param name="command">The request.</param>
        /// <exception cref="ArgumentOutOfRangeException">The command is undefined.</exception>
        public static void RequestCommand(FurnaceCharacterCommand command)
        {
            if (!Enum.IsDefined(typeof(FurnaceCharacterCommand), command))
                throw new ArgumentOutOfRangeException(nameof(command));
            CommandRequested?.Invoke(command);
        }

        /// <summary>Asks the controller to create the character from the revealed race.</summary>
        /// <param name="name">Name as typed; the controller cleans it.</param>
        public static void RequestClaim(string name)
        {
            ClaimRequested?.Invoke(name ?? string.Empty);
        }

        /// <summary>Asks the controller to make a slot's character active.</summary>
        /// <param name="slotIndex">Slot index; not negative.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is negative.</exception>
        public static void RequestSlot(int slotIndex)
        {
            if (slotIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            SlotSelected?.Invoke(slotIndex);
        }

        /// <summary>Forgets cached values when the character scene closes, so a later visit never shows stale data.</summary>
        public static void ClearCache()
        {
            CurrentStage = null;
            CurrentProfile = null;
        }
    }
}
