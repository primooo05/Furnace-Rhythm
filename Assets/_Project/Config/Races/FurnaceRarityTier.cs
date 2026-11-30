namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Rarity tiers as configured on race assets. Config may not reference Domain (RULES section 1), so this mirrors
    /// <c>FurnaceRhythm.Domain.FurnaceRarity</c>; the composition root maps the two by name and reports any mismatch.
    /// </summary>
    public enum FurnaceRarityTier
    {
        /// <summary>The most frequent tier.</summary>
        Common = 0,
        /// <summary>Second tier.</summary>
        Uncommon = 1,
        /// <summary>Third tier.</summary>
        Rare = 2,
        /// <summary>Fourth tier.</summary>
        Epic = 3,
        /// <summary>Fifth tier.</summary>
        Legendary = 4,
        /// <summary>The rarest tier.</summary>
        Mythic = 5
    }
}
