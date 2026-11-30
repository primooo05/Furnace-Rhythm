namespace FurnaceRhythm.Domain
{
    /// <summary>How rare a race is. Rarity is a category for presentation and future rules; the odds come from each race's weight.</summary>
    public enum FurnaceRarity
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
