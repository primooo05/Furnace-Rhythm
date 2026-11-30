namespace FurnaceRhythm.Domain
{
    /// <summary>Quality of a finished workpiece, ordered from worst to best so values can be compared.</summary>
    public enum FurnaceWorkQuality
    {
        /// <summary>Nothing forged yet.</summary>
        None = 0,
        /// <summary>At least one phase was missed.</summary>
        NeedsRework = 1,
        /// <summary>Every phase hit, not all Perfect.</summary>
        Fine = 2,
        /// <summary>Every phase Perfect.</summary>
        Masterwork = 3
    }
}
