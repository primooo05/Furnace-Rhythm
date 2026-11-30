using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Saved slot.</summary>
    [Serializable]
    public sealed class FurnaceSlotRecord
    {
        /// <summary>Slot index.</summary>
        public int Index;
        /// <summary>Whether the slot is unlocked.</summary>
        public bool Unlocked;
        /// <summary>ID of the character in the slot, or empty.</summary>
        public string CharacterId;
    }
}
