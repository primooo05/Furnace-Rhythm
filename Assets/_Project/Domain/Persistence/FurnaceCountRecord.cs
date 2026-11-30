using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>A saved key and count.</summary>
    [Serializable]
    public sealed class FurnaceCountRecord
    {
        /// <summary>Item or counter ID.</summary>
        public string Key;
        /// <summary>Amount.</summary>
        public long Count;
    }
}
