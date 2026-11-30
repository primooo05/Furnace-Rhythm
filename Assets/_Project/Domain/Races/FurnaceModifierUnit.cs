namespace FurnaceRhythm.Domain
{
    /// <summary>How a modifier value is read, which also decides its safe range.</summary>
    public enum FurnaceModifierUnit
    {
        /// <summary>A signed percentage: +10 means 10% more.</summary>
        Percent,
        /// <summary>Flat points added to a score.</summary>
        Points,
        /// <summary>A small whole number of uses per shift.</summary>
        Charges,
        /// <summary>A small whole number of extra steps.</summary>
        Steps
    }
}
