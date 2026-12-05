namespace FurnaceRhythm.Domain
{
    /// <summary>Collectible card rarity. Stored by name in configuration; never rename or renumber.</summary>
    public enum FurnaceCardRarity
    {
        /// <summary>Common.</summary>
        Common = 0,
        /// <summary>Uncommon.</summary>
        Uncommon = 1,
        /// <summary>Rare.</summary>
        Rare = 2,
        /// <summary>Epic.</summary>
        Epic = 3,
        /// <summary>Legend.</summary>
        Legend = 4,
        /// <summary>Mythic.</summary>
        Mythic = 5
    }
}
