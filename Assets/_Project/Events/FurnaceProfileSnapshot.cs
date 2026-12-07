using System;

namespace FurnaceRhythm.Events
{
    /// <summary>The active character's saved data, copied for display. Views never read the save directly.</summary>
    public sealed class FurnaceProfileSnapshot
    {
        /// <summary>Gets or sets the character's name.</summary>
        public string CharacterName { get; set; } = string.Empty;
        /// <summary>Gets or sets the race ID.</summary>
        public string RaceId { get; set; } = string.Empty;
        /// <summary>Gets or sets the creation time as UTC ticks.</summary>
        public long CreatedUtcTicks { get; set; }
        /// <summary>Gets or sets the equipped weapon item ID, or empty.</summary>
        public string WeaponId { get; set; } = string.Empty;
        /// <summary>Gets or sets the equipped hammer item ID, or empty.</summary>
        public string HammerId { get; set; } = string.Empty;
        /// <summary>Gets or sets the equipped weapon's name, or empty when none is equipped.</summary>
        public string WeaponName { get; set; } = string.Empty;
        /// <summary>Gets or sets the equipped hammer's name, or empty to derive one from its ID.</summary>
        public string HammerName { get; set; } = string.Empty;
        /// <summary>Gets or sets the smith's Forge Coins.</summary>
        public long ForgeCoins { get; set; }
        /// <summary>Gets or sets how many weapons the smith owns.</summary>
        public int WeaponCount { get; set; }
        /// <summary>Gets or sets completed shifts.</summary>
        public int Sessions { get; set; }
        /// <summary>Gets or sets forged weapons.</summary>
        public int WeaponsForged { get; set; }
        /// <summary>Gets or sets finished workpieces.</summary>
        public int Workpieces { get; set; }
        /// <summary>Gets or sets the best quality: 0 none, 1 needs rework, 2 fine, 3 masterwork.</summary>
        public int HighestQuality { get; set; }
        /// <summary>Gets or sets the best shift score.</summary>
        public int BestScore { get; set; }
        /// <summary>Gets or sets the longest combo.</summary>
        public int HighestCombo { get; set; }
        /// <summary>Gets or sets the forge rank.</summary>
        public int Rank { get; set; } = 1;
        /// <summary>Gets or sets total forge experience.</summary>
        public long Experience { get; set; }
        /// <summary>Gets or sets experience gained since the current rank was reached.</summary>
        public long ExperienceIntoRank { get; set; }
        /// <summary>Gets or sets experience from the current rank to the next; zero at the top rank.</summary>
        public long ExperienceToNextRank { get; set; }
        /// <summary>Gets or sets the slots.</summary>
        public FurnaceSlotSnapshot[] Slots { get; set; } = Array.Empty<FurnaceSlotSnapshot>();
        /// <summary>Gets or sets whether the profile is being shown at the end of onboarding.</summary>
        public bool JustCreated { get; set; }
    }
}
