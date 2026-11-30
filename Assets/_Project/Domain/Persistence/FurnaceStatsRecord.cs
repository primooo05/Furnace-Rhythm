using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Saved stats.</summary>
    [Serializable]
    public sealed class FurnaceStatsRecord
    {
        /// <summary>Completed shifts.</summary>
        public int Sessions;
        /// <summary>Forged weapons.</summary>
        public int WeaponsForged;
        /// <summary>Finished workpieces.</summary>
        public int Workpieces;
        /// <summary>Best <see cref="FurnaceWorkQuality"/> as a number.</summary>
        public int HighestQuality;
        /// <summary>Best shift score.</summary>
        public int BestScore;
        /// <summary>Longest combo.</summary>
        public int HighestCombo;
    }
}
