namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Every stat a race (and later, equipment) can modify. Systems query these through
    /// <see cref="FurnaceRaceModifiers"/> instead of checking which race a character is.
    /// Configuration stores these by name, so append new members and never rename existing ones.
    /// </summary>
    public enum FurnaceModifierType
    {
        /// <summary>Percent change to points from Perfect strikes (active in the rhythm shift).</summary>
        PerfectStrikePoints = 0,
        /// <summary>Percent change to points from Good strikes (active).</summary>
        GoodStrikePoints = 1,
        /// <summary>Percent change to points earned in the Heat phase (active).</summary>
        HeatPhasePoints = 2,
        /// <summary>Percent change to points earned in the Hammer phase (active).</summary>
        HammerPhasePoints = 3,
        /// <summary>Percent change to points earned in the Quench phase (active).</summary>
        QuenchPhasePoints = 4,
        /// <summary>Percent change to the combo bonus part of each hit (active).</summary>
        ComboBonus = 5,
        /// <summary>Extra combo steps before the combo bonus stops growing (active).</summary>
        ComboCap = 6,
        /// <summary>Misses per shift that do not break the combo (active).</summary>
        ComboShield = 7,
        /// <summary>Flat points still awarded for a Miss (active).</summary>
        MissPoints = 8,
        /// <summary>Flat bonus points for a workpiece struck Perfect in every phase (active).</summary>
        MasterworkPoints = 9,
        /// <summary>Percent change to the chance of finding an ore rock (mining: chance of one bonus draw per rock).</summary>
        OreDiscovery = 20,
        /// <summary>Percent change to the chance that a found ore is rare (mining: weight of Rare-or-better drops).</summary>
        RareOreChance = 21,
        /// <summary>Percent change to mining power (mining: divides the strikes per rock).</summary>
        MiningPower = 22,
        /// <summary>Percent change to materials gained (mining: scales each drop).</summary>
        MaterialYield = 23,
        /// <summary>Percent change to generated weapon quality (crafting).</summary>
        WeaponQuality = 24,
        /// <summary>Percent change to weapon sell value (armory).</summary>
        WeaponSellValue = 25,
        /// <summary>Percent change to Forge Coins earned (forge shifts, added to the hammer bonus).</summary>
        ForgeCoinGain = 26
    }
}
