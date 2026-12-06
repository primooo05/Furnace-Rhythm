using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Saved reward ledger entry.</summary>
    [Serializable]
    public sealed class FurnaceRewardRecord
    {
        /// <summary>Completion key (run ID and workpiece index).</summary>
        public string Key;
        /// <summary>Granted card ID.</summary>
        public string CardId;
        /// <summary>Whether the card was new when granted.</summary>
        public bool IsNew;
        /// <summary>Whether the reveal was acknowledged.</summary>
        public bool Revealed;
        /// <summary>Forge Coins paid with it (version 6; 0 before).</summary>
        public long Coins;
    }
}
