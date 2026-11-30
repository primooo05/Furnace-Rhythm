namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Stats a race asset can modify. Mirrors <c>FurnaceRhythm.Domain.FurnaceModifierType</c> by name (Config may not
    /// reference Domain); the composition root maps them and rejects names it does not know.
    /// </summary>
    public enum FurnaceRaceStat
    {
        /// <summary>Percent change to Perfect strike points.</summary>
        PerfectStrikePoints = 0,
        /// <summary>Percent change to Good strike points.</summary>
        GoodStrikePoints = 1,
        /// <summary>Percent change to Heat phase points.</summary>
        HeatPhasePoints = 2,
        /// <summary>Percent change to Hammer phase points.</summary>
        HammerPhasePoints = 3,
        /// <summary>Percent change to Quench phase points.</summary>
        QuenchPhasePoints = 4,
        /// <summary>Percent change to the combo bonus.</summary>
        ComboBonus = 5,
        /// <summary>Extra combo steps.</summary>
        ComboCap = 6,
        /// <summary>Misses per shift that keep the combo.</summary>
        ComboShield = 7,
        /// <summary>Points still awarded for a Miss.</summary>
        MissPoints = 8,
        /// <summary>Bonus points per all-Perfect workpiece.</summary>
        MasterworkPoints = 9,
        /// <summary>Percent change to ore discovery (planned).</summary>
        OreDiscovery = 20,
        /// <summary>Percent change to rare ore chance (planned).</summary>
        RareOreChance = 21,
        /// <summary>Percent change to mining power (planned).</summary>
        MiningPower = 22,
        /// <summary>Percent change to material yield (planned).</summary>
        MaterialYield = 23,
        /// <summary>Percent change to weapon quality (planned).</summary>
        WeaponQuality = 24,
        /// <summary>Percent change to weapon sell value (planned).</summary>
        WeaponSellValue = 25,
        /// <summary>Percent change to Forge Coins earned (planned).</summary>
        ForgeCoinGain = 26
    }
}
