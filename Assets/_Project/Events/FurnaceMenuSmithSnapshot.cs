namespace FurnaceRhythm.Events
{
    /// <summary>The active smith as the main menu shows it: name, rank and Forge Coins.</summary>
    public sealed class FurnaceMenuSmithSnapshot
    {
        /// <summary>Gets or sets whether there is an active smith.</summary>
        public bool HasSmith { get; set; }
        /// <summary>Gets or sets the smith's name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets the forge rank.</summary>
        public int Rank { get; set; } = 1;
        /// <summary>Gets or sets the Forge Coins.</summary>
        public long ForgeCoins { get; set; }
        /// <summary>Gets or sets the equipped hammer's spark color, #RRGGBB, or empty.</summary>
        public string HammerColor { get; set; } = string.Empty;
    }
}
