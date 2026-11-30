namespace FurnaceRhythm.Events
{
    /// <summary>Display data for one character slot.</summary>
    public readonly struct FurnaceSlotSnapshot
    {
        /// <summary>Creates a slot snapshot.</summary>
        /// <param name="index">Slot index from zero.</param>
        /// <param name="unlocked">Whether the slot is unlocked.</param>
        /// <param name="characterName">Occupant's name, or empty.</param>
        /// <param name="raceId">Occupant's race, or empty.</param>
        /// <param name="isActive">Whether the occupant is the active character.</param>
        /// <param name="unlockCost">Future price, shown as information only.</param>
        public FurnaceSlotSnapshot(int index, bool unlocked, string characterName, string raceId, bool isActive, long unlockCost)
        {
            Index = index;
            Unlocked = unlocked;
            CharacterName = characterName ?? string.Empty;
            RaceId = raceId ?? string.Empty;
            IsActive = isActive;
            UnlockCost = unlockCost;
        }

        /// <summary>Gets the slot index.</summary>
        public int Index { get; }
        /// <summary>Gets whether the slot is unlocked.</summary>
        public bool Unlocked { get; }
        /// <summary>Gets the occupant's name.</summary>
        public string CharacterName { get; }
        /// <summary>Gets the occupant's race.</summary>
        public string RaceId { get; }
        /// <summary>Gets whether the occupant is active.</summary>
        public bool IsActive { get; }
        /// <summary>Gets the future unlock price.</summary>
        public long UnlockCost { get; }
        /// <summary>Gets whether a character occupies the slot.</summary>
        public bool Occupied => CharacterName.Length > 0;
    }
}
