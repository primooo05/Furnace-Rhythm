using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Built-in workshop data, used when the workshop config asset is missing or invalid and as the source of that asset's
    /// first values. All names are original to this project.
    /// </summary>
    public static class FurnaceDefaultWorkshop
    {
        /// <summary>Default quality weights: accuracy, phrases, combo, Fever, completion.</summary>
        public static readonly double[] QualityWeights = { 45d, 25d, 15d, 5d, 10d };

        /// <summary>Default minimum quality for Common, Uncommon, Rare, Epic, Legendary and Mythic.</summary>
        public static readonly int[] RarityThresholds = { 0, 35, 55, 70, 85, 95 };

        /// <summary>Default sell multipliers for Common to Mythic.</summary>
        public static readonly double[] SellMultipliers = { 1d, 1.25d, 1.6d, 2.2d, 3d, 4.5d };

        /// <summary>Creates the default sell prices: material value × rarity multiplier × 0.5–1.5 by quality, at least 1 coin.</summary>
        /// <returns>The rules.</returns>
        public static FurnaceSellRules CreateSellRules()
        {
            return new FurnaceSellRules(SellMultipliers, 0.5d, 1.5d, 1);
        }

        /// <summary>Default coins per workpiece: Masterwork, Fine, needs rework; then the bonus for finishing the shift.</summary>
        public static readonly long[] CoinRewards = { 14L, 9L, 3L, 25L };

        /// <summary>Creates the default hammer skins. Names and looks are original to this project.</summary>
        /// <returns>Ten hammers, the free starter first; Wvlf's Crimson Fang is the top Mythic.</returns>
        public static FurnaceHammerCatalog CreateHammers()
        {
            return new FurnaceHammerCatalog(new[]
            {
                new FurnaceHammerDefinition(FurnaceCharacter.StarterHammerId, "Apprentice Hammer", FurnaceRarity.Common, 0, 1, "Warm orange sparks",
                    "#FFCC7A", "#526B70", 1d, 0),
                new FurnaceHammerDefinition("hammer_cinderbite", "Cinderbite Hammer", FurnaceRarity.Uncommon, 450, 2, "Ember-red sparks",
                    "#FF6A3D", "#B5523A", 0.94d, 0),
                new FurnaceHammerDefinition("hammer_frostline", "Frostline Hammer", FurnaceRarity.Rare, 1200, 3, "Icy blue sparks",
                    "#8FE3F0", "#6FA8C0", 1.08d, 3),
                new FurnaceHammerDefinition("hammer_verdigris", "Verdigris Maul", FurnaceRarity.Epic, 3000, 5, "Green copper sparks",
                    "#7CF0A8", "#4E9C7A", 0.88d, 5),
                new FurnaceHammerDefinition("hammer_starfall", "Starfall Hammer", FurnaceRarity.Legendary, 7000, 8, "Golden starfall sparks",
                    "#F2C14E", "#E8D9A0", 1.14d, 8),
                // Mythic hammers honoring the team (code-only, price 0: see CreateRedeemCodes) and Charm (sold). Still cosmetic plus a capped coin bonus.
                new FurnaceHammerDefinition("hammer_primmer", "Primmer's Tidebreaker", FurnaceRarity.Mythic, 0, 1, "Deep ocean-blue sparks",
                    "#3D8BFF", "#1F4FA8", 1.04d, 9),
                new FurnaceHammerDefinition("hammer_aela", "Aela's Blossom Hammer", FurnaceRarity.Mythic, 0, 1, "Soft petal-pink sparks",
                    "#FF8FC8", "#E0609E", 1.18d, 9),
                new FurnaceHammerDefinition("hammer_lowis", "Lowis's Emerald Warden", FurnaceRarity.Mythic, 0, 1, "Bright emerald-green sparks",
                    "#3DFF7A", "#178A3E", 0.96d, 9),
                new FurnaceHammerDefinition("hammer_charm", "Charm", FurnaceRarity.Mythic, 12000, 12, "Dusky plum and rose sparks",
                    "#DFB6B2", "#522B5B", 1.22d, 9),
                new FurnaceHammerDefinition("hammer_wvlf", "Wvlf's Crimson Fang", FurnaceRarity.Mythic, 0, 1, "Blazing crimson sparks",
                    "#FF1F3D", "#9E0B1F", 0.82d, 10),
            });
        }

        /// <summary>
        /// Creates the default redeem codes. Only salted hashes are stored (see <see cref="FurnaceRedeem.HashOf"/>); the plain codes are
        /// kept by the team. Each developer code gives that developer's Mythic hammer, one gives every hammer, and one gives 50,000 Forge Coins.
        /// </summary>
        /// <param name="hammers">Hammer catalog the codes grant from.</param>
        /// <returns>The codes.</returns>
        public static FurnaceRedeemCatalog CreateRedeemCodes(FurnaceHammerCatalog hammers)
        {
            return new FurnaceRedeemCatalog(new[]
            {
                new FurnaceRedeemCode("5a05888bb123a089ebe1967afeb507d52d2135ee9e12b070fab04ade0fb65489", FurnaceRedeemRewardKind.Hammer, "hammer_wvlf"),
                new FurnaceRedeemCode("bc6ea19b8060fccfd8df6e6c4d14a3c86b192c87ab71af8af1826ad5d945adde", FurnaceRedeemRewardKind.Hammer, "hammer_primmer"),
                new FurnaceRedeemCode("6156160328b41a582c1835af6f5e4fa5c813ce47c14dc30a4b99f5caa564632d", FurnaceRedeemRewardKind.Hammer, "hammer_aela"),
                new FurnaceRedeemCode("8d05e3310d36ee981970640997da6ab3f82770fcb3349b510038fa2b452e935e", FurnaceRedeemRewardKind.Hammer, "hammer_lowis"),
                new FurnaceRedeemCode("a84efd90552c7dae3e246c284cb6416cd27a39236e7cb0e7f361dcb2d7716782", FurnaceRedeemRewardKind.AllHammers),
                new FurnaceRedeemCode("f705f2af140f88e28ab86d62836812606863b44f589fd00586e2847ec41ff693", FurnaceRedeemRewardKind.Coins, coins: 50000),
            }, hammers);
        }

        /// <summary>Creates the default economy: coin rewards, hammers, and Coal, Iron and Copper for sale at three to four times their value, so buying never beats mining.</summary>
        /// <param name="materials">Material catalog the offers use.</param>
        /// <returns>The economy.</returns>
        public static FurnaceEconomyRules CreateEconomy(FurnaceMaterialCatalog materials)
        {
            return new FurnaceEconomyRules(new FurnaceCoinRules(CoinRewards[0], CoinRewards[1], CoinRewards[2], CoinRewards[3]), CreateHammers(),
                new[] { new FurnaceMaterialOffer("mat_coal", 6), new FurnaceMaterialOffer("mat_iron", 15), new FurnaceMaterialOffer("mat_copper", 33) },
                materials);
        }

        /// <summary>Creates the default materials.</summary>
        /// <returns>Iron, Copper, Coal, Silver, Gold and Diamond.</returns>
        public static FurnaceMaterialCatalog CreateMaterials()
        {
            return new FurnaceMaterialCatalog(new[]
            {
                new FurnaceMaterialDefinition("mat_iron", "Iron", FurnaceRarity.Common, 5, new FurnaceWeaponStats(4, 6, 4), "", "#9AA3AD"),
                new FurnaceMaterialDefinition("mat_copper", "Copper", FurnaceRarity.Uncommon, 8, new FurnaceWeaponStats(3, 4, 3), "Static", "#C8743A"),
                new FurnaceMaterialDefinition("mat_coal", "Coal", FurnaceRarity.Common, 2, new FurnaceWeaponStats(1, 2, 0), "Ember", "#8C8F9C"),
                new FurnaceMaterialDefinition("mat_silver", "Silver", FurnaceRarity.Rare, 20, new FurnaceWeaponStats(5, 5, 3), "Moonlit", "#D8DEE6"),
                new FurnaceMaterialDefinition("mat_gold", "Gold", FurnaceRarity.Epic, 45, new FurnaceWeaponStats(6, 3, 6), "Radiant", "#F2C14E"),
                new FurnaceMaterialDefinition("mat_diamond", "Diamond", FurnaceRarity.Legendary, 120, new FurnaceWeaponStats(14, 10, 1), "Prismatic", "#8FE3F0"),
            });
        }

        /// <summary>Creates the default rocks.</summary>
        /// <param name="materials">Material catalog.</param>
        /// <returns>Rusty, Crystal and Ancient rocks.</returns>
        public static FurnaceRockCatalog CreateRocks(FurnaceMaterialCatalog materials)
        {
            return new FurnaceRockCatalog(new[]
            {
                new FurnaceRockDefinition("rock_rusty", "Rusty Rock", 10, 2, 3, new[]
                {
                    new FurnaceDropEntry("mat_coal", 45, 1, 2),
                    new FurnaceDropEntry("mat_iron", 40, 1, 2),
                    new FurnaceDropEntry("mat_copper", 15, 1, 1),
                }, "#8A5A3C"),
                new FurnaceRockDefinition("rock_crystal", "Crystal Rock", 40, 2, 5, new[]
                {
                    new FurnaceDropEntry("mat_iron", 30, 1, 2),
                    new FurnaceDropEntry("mat_copper", 30, 1, 2),
                    new FurnaceDropEntry("mat_silver", 28, 1, 1),
                    new FurnaceDropEntry("mat_gold", 10, 1, 1),
                    new FurnaceDropEntry("mat_diamond", 2, 1, 1),
                }, "#7FB8D6"),
                new FurnaceRockDefinition("rock_ancient", "Ancient Rock", 120, 3, 7, new[]
                {
                    new FurnaceDropEntry("mat_iron", 20, 1, 3),
                    new FurnaceDropEntry("mat_silver", 30, 1, 2),
                    new FurnaceDropEntry("mat_gold", 30, 1, 1),
                    new FurnaceDropEntry("mat_diamond", 20, 1, 1),
                }, "#7A63A8"),
            }, materials);
        }

        /// <summary>Creates the default weapon recipes.</summary>
        /// <returns>Six recipes, cheapest first.</returns>
        public static List<FurnaceWeaponRecipe> CreateRecipes()
        {
            return new List<FurnaceWeaponRecipe>
            {
                Recipe("rcp_iron_dagger", "Iron Dagger", "Dagger", new FurnaceWeaponStats(6, 20, 2), ("mat_iron", 2)),
                Recipe("rcp_copper_hatchet", "Copper Hatchet", "Axe", new FurnaceWeaponStats(10, 24, 6), ("mat_iron", 1), ("mat_copper", 2), ("mat_coal", 1)),
                Recipe("rcp_iron_longsword", "Iron Longsword", "Sword", new FurnaceWeaponStats(12, 30, 6), ("mat_iron", 3), ("mat_coal", 1)),
                Recipe("rcp_silver_rapier", "Silver Rapier", "Sword", new FurnaceWeaponStats(12, 26, 3), ("mat_iron", 1), ("mat_silver", 2)),
                Recipe("rcp_gilded_mace", "Gilded Mace", "Mace", new FurnaceWeaponStats(16, 34, 9), ("mat_iron", 2), ("mat_gold", 1), ("mat_coal", 1)),
                Recipe("rcp_diamond_edge", "Diamond Edge Sword", "Sword", new FurnaceWeaponStats(14, 30, 5), ("mat_iron", 1), ("mat_diamond", 1)),
            };
        }

        /// <summary>Creates the default quality rules.</summary>
        /// <returns>The rules.</returns>
        public static FurnaceQualityRules CreateQuality()
        {
            return new FurnaceQualityRules(QualityWeights[0], QualityWeights[1], QualityWeights[2], QualityWeights[3], QualityWeights[4], 0.6d, 30d, 10, 1,
                RarityThresholds, 2, 0.6d, 1.4d);
        }

        /// <summary>Creates the complete default workshop rules.</summary>
        /// <returns>The rules.</returns>
        public static FurnaceWorkshopRules CreateRules()
        {
            FurnaceMaterialCatalog materials = CreateMaterials();
            return new FurnaceWorkshopRules(CreateRocks(materials), CreateRecipes(), CreateQuality(),
                new[]
                {
                    new FurnaceItemCount("rock_rusty", 3), new FurnaceItemCount("rock_crystal", 1), new FurnaceItemCount("rock_ancient", 1),
                    new FurnaceItemCount("mat_iron", 2),
                },
                new[] { new FurnaceItemCount("rock_rusty", 1), new FurnaceItemCount("rock_crystal", 1) },
                true, false, 0);
        }

        private static FurnaceWeaponRecipe Recipe(string id, string name, string type, FurnaceWeaponStats stats, params (string id, int count)[] needs)
        {
            List<FurnaceItemCount> requirements = new List<FurnaceItemCount>();
            foreach ((string itemId, int count) in needs)
                requirements.Add(new FurnaceItemCount(itemId, count));
            return new FurnaceWeaponRecipe(id, name, type, requirements, stats, 1);
        }
    }
}
