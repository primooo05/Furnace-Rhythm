using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>A saved crafted weapon (save version 4).</summary>
    [Serializable]
    public sealed class FurnaceWeaponRecord
    {
        /// <summary>Unique weapon ID.</summary>
        public string Id;
        /// <summary>Recipe it was crafted from.</summary>
        public string RecipeId;
        /// <summary>Name.</summary>
        public string Name;
        /// <summary>Weapon type.</summary>
        public string WeaponType;
        /// <summary>Rarity, as <see cref="FurnaceRarity"/>.</summary>
        public int Rarity;
        /// <summary>Craft quality, 0–100.</summary>
        public int Quality;
        /// <summary>Damage.</summary>
        public int Damage;
        /// <summary>Durability.</summary>
        public int Durability;
        /// <summary>Weight.</summary>
        public int Weight;
        /// <summary>Elemental trait, or empty.</summary>
        public string Element;
        /// <summary>Display color, #RRGGBB.</summary>
        public string Tint;
        /// <summary>Materials it was made from.</summary>
        public FurnaceCountRecord[] Materials;
        /// <summary>Creation time, UTC ticks.</summary>
        public long CreatedUtcTicks;
    }

    /// <summary>A saved craft whose materials were used up before its run finished (save version 4).</summary>
    [Serializable]
    public sealed class FurnacePendingCraftRecord
    {
        /// <summary>Craft ID, which becomes the weapon ID.</summary>
        public string CraftId;
        /// <summary>Recipe ID.</summary>
        public string RecipeId;
        /// <summary>Materials used up.</summary>
        public FurnaceCountRecord[] Consumed;
        /// <summary>Start time, UTC ticks.</summary>
        public long StartedUtcTicks;
    }
}
