namespace FurnaceRhythm.Domain
{
    /// <summary>How a character slot becomes available.</summary>
    public enum FurnaceSlotUnlock
    {
        /// <summary>Unlocked for every player from the start.</summary>
        Default = 0,
        /// <summary>Reserved for a future purchase with Forge Coins. Nothing in this build can buy it.</summary>
        Purchase = 1
    }
}
