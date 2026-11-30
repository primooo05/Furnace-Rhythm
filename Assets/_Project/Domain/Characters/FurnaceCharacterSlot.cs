namespace FurnaceRhythm.Domain
{
    /// <summary>One character slot. It only records ownership; the character's data lives on <see cref="FurnaceCharacter"/>.</summary>
    public sealed class FurnaceCharacterSlot
    {
        internal FurnaceCharacterSlot(int index, bool unlocked, string characterId, FurnaceSlotDefinition definition)
        {
            Index = index;
            IsUnlocked = unlocked;
            CharacterId = characterId ?? string.Empty;
            Definition = definition;
        }

        /// <summary>Gets the slot's position, from zero.</summary>
        public int Index { get; }
        /// <summary>Gets whether the slot can hold a character.</summary>
        public bool IsUnlocked { get; internal set; }
        /// <summary>Gets the ID of the character in this slot, or empty.</summary>
        public string CharacterId { get; internal set; }
        /// <summary>Gets how this slot unlocks and its future price.</summary>
        public FurnaceSlotDefinition Definition { get; internal set; }
        /// <summary>Gets whether a character occupies the slot.</summary>
        public bool IsOccupied => CharacterId.Length > 0;
    }
}
