using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Saved character.</summary>
    [Serializable]
    public sealed class FurnaceCharacterRecord
    {
        /// <summary>Stable unique ID.</summary>
        public string Id;
        /// <summary>Display name.</summary>
        public string Name;
        /// <summary>Race ID.</summary>
        public string RaceId;
        /// <summary>Creation time as UTC ticks.</summary>
        public long CreatedUtcTicks;
        /// <summary>Equipped weapon item ID, or empty.</summary>
        public string WeaponId;
        /// <summary>Equipped hammer item ID, or empty.</summary>
        public string HammerId;
        /// <summary>Forge experience (save version 2; zero in version 1 saves).</summary>
        public long Experience;
        /// <summary>Lifetime stats.</summary>
        public FurnaceStatsRecord Stats;
        /// <summary>Owned items.</summary>
        public FurnaceCountRecord[] Inventory;
        /// <summary>Collectible cards and counts (save version 3).</summary>
        public FurnaceCountRecord[] Cards;
        /// <summary>Workpiece completions that granted a card (save version 3).</summary>
        public FurnaceRewardRecord[] Rewards;
        /// <summary>Named counters for future stats.</summary>
        public FurnaceCountRecord[] Counters;
    }
}
