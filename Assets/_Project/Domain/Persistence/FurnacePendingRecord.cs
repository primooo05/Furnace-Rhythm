using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>A saved pending awakening.</summary>
    [Serializable]
    public sealed class FurnacePendingRecord
    {
        /// <summary>Rolled race ID.</summary>
        public string RaceId;
        /// <summary>Roll time as UTC ticks.</summary>
        public long RolledUtcTicks;
        /// <summary>Times the reveal played to the end.</summary>
        public int RevealCount;
    }
}
