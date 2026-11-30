using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The shipped roster's rules data. The editor seeds the race assets from this, and the balance tests check it.
    /// At runtime the assets are the source of truth, so designers can retune without code.
    /// </summary>
    public static class FurnaceDefaultRaces
    {
        /// <summary>Creates the default roster.</summary>
        /// <returns>A new roster of the ten shipped races.</returns>
        public static FurnaceRaceRoster CreateRoster()
        {
            return new FurnaceRaceRoster(CreateDefinitions());
        }

        /// <summary>Creates the default race definitions in display order.</summary>
        /// <returns>New definitions.</returns>
        public static IReadOnlyList<FurnaceRaceDefinition> CreateDefinitions()
        {
            return new[]
            {
                Race("hearthkin", "Hearthkin", FurnaceRarity.Common, 4600f, "Hearth Patience",
                    M(FurnaceModifierType.GoodStrikePoints, 10f), M(FurnaceModifierType.PerfectStrikePoints, -4f)),
                Race("cinderborn", "Cinderborn", FurnaceRarity.Uncommon, 1300f, "Ember Blood",
                    M(FurnaceModifierType.HeatPhasePoints, 15f), M(FurnaceModifierType.QuenchPhasePoints, -10f),
                    M(FurnaceModifierType.MaterialYield, 5f)),
                Race("gearwright", "Gearwright", FurnaceRarity.Uncommon, 1300f, "Fine Gauge",
                    M(FurnaceModifierType.PerfectStrikePoints, 8f), M(FurnaceModifierType.GoodStrikePoints, -12f),
                    M(FurnaceModifierType.WeaponQuality, 5f), M(FurnaceModifierType.MiningPower, -5f)),
                Race("hammerjaw", "Hammerjaw", FurnaceRarity.Rare, 600f, "Anvil Shoulders",
                    M(FurnaceModifierType.HammerPhasePoints, 18f), M(FurnaceModifierType.HeatPhasePoints, -6f),
                    M(FurnaceModifierType.QuenchPhasePoints, -6f), M(FurnaceModifierType.MiningPower, 15f),
                    M(FurnaceModifierType.WeaponSellValue, -5f)),
                Race("deepdelver", "Deepdelver", FurnaceRarity.Rare, 600f, "Lamp of the Deep",
                    M(FurnaceModifierType.ComboShield, 1f), M(FurnaceModifierType.ComboBonus, -12f),
                    M(FurnaceModifierType.OreDiscovery, 12f), M(FurnaceModifierType.RareOreChance, 8f),
                    M(FurnaceModifierType.WeaponQuality, -5f)),
                Race("gildhand", "Gildhand", FurnaceRarity.Rare, 600f, "Gilded Eye",
                    M(FurnaceModifierType.MasterworkPoints, 30f), M(FurnaceModifierType.GoodStrikePoints, -8f),
                    M(FurnaceModifierType.WeaponSellValue, 12f), M(FurnaceModifierType.ForgeCoinGain, 8f),
                    M(FurnaceModifierType.MaterialYield, -5f)),
                Race("rimeborn", "Rimeborn", FurnaceRarity.Epic, 400f, "Rime Touch",
                    M(FurnaceModifierType.QuenchPhasePoints, 18f), M(FurnaceModifierType.MasterworkPoints, 15f),
                    M(FurnaceModifierType.HeatPhasePoints, -12f), M(FurnaceModifierType.WeaponQuality, 4f)),
                Race("bellowsong", "Bellowsong", FurnaceRarity.Epic, 400f, "Bellows Chorus",
                    M(FurnaceModifierType.ComboBonus, 15f), M(FurnaceModifierType.ComboCap, 1f),
                    M(FurnaceModifierType.PerfectStrikePoints, -6f), M(FurnaceModifierType.GoodStrikePoints, -6f),
                    M(FurnaceModifierType.ForgeCoinGain, 5f)),
                Race("starforged", "Starforged", FurnaceRarity.Legendary, 150f, "Star-Metal Pulse",
                    M(FurnaceModifierType.PerfectStrikePoints, 6f), M(FurnaceModifierType.MasterworkPoints, 30f),
                    M(FurnaceModifierType.GoodStrikePoints, -18f), M(FurnaceModifierType.RareOreChance, 6f),
                    M(FurnaceModifierType.WeaponQuality, 6f), M(FurnaceModifierType.MaterialYield, -10f)),
                Race("kilnspirit", "Kilnspirit", FurnaceRarity.Mythic, 50f, "Rekindle",
                    M(FurnaceModifierType.MissPoints, 30f), M(FurnaceModifierType.MasterworkPoints, 20f),
                    M(FurnaceModifierType.PerfectStrikePoints, -8f), M(FurnaceModifierType.ComboBonus, -10f),
                    M(FurnaceModifierType.MaterialYield, 8f), M(FurnaceModifierType.WeaponSellValue, -8f)),
            };
        }

        private static FurnaceRaceDefinition Race(string id, string name, FurnaceRarity rarity, float weight, string passive,
            params FurnaceRaceModifier[] modifiers)
        {
            return new FurnaceRaceDefinition(id, name, rarity, weight, passive, modifiers);
        }

        private static FurnaceRaceModifier M(FurnaceModifierType type, float value)
        {
            return new FurnaceRaceModifier(type, value);
        }
    }
}
