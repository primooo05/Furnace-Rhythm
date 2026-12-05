using System;
using System.Collections.Generic;
using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using UnityEngine;

namespace FurnaceRhythm
{
    /// <summary>
    /// Copies designer configuration into the Unity-free rules types. This is the only place that knows both the
    /// Config enums and their Domain twins; they are matched by name so reordering either cannot silently swap stats.
    /// </summary>
    public static class FurnaceRaceCatalogMapper
    {
        /// <summary>Builds the rollable roster from a catalog. Invalid races are skipped with an error; an unusable catalog falls back to the shipped roster.</summary>
        /// <param name="catalog">Race catalog, or null.</param>
        /// <returns>A valid roster.</returns>
        public static FurnaceRaceRoster ToRoster(FurnaceRaceCatalog catalog)
        {
            if (catalog == null)
            {
                Debug.LogWarning("No race catalog is assigned; using the built-in race roster.");
                return FurnaceDefaultRaces.CreateRoster();
            }

            List<FurnaceRaceDefinition> races = new List<FurnaceRaceDefinition>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (FurnaceRaceAsset asset in catalog.Races)
            {
                if (asset == null)
                    continue;

                try
                {
                    FurnaceRaceDefinition race = ToDefinition(asset);
                    if (ids.Add(race.Id))
                        races.Add(race);
                    else
                        Debug.LogError("Race ID '" + race.Id + "' is used by more than one race asset; '" + asset.name + "' was skipped.", asset);
                }
                catch (Exception exception) when (exception is ArgumentException)
                {
                    Debug.LogError("Race asset '" + asset.name + "' is invalid and was skipped: " + exception.Message, asset);
                }
            }

            try
            {
                return new FurnaceRaceRoster(races);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError("The race catalog cannot be rolled (" + exception.Message + "); using the built-in race roster.", catalog);
                return FurnaceDefaultRaces.CreateRoster();
            }
        }

        /// <summary>Converts one race asset.</summary>
        /// <param name="asset">The asset.</param>
        /// <returns>The rules definition.</returns>
        /// <exception cref="ArgumentNullException">The asset is null.</exception>
        /// <exception cref="ArgumentException">A field is invalid or a Config enum has no Domain twin.</exception>
        public static FurnaceRaceDefinition ToDefinition(FurnaceRaceAsset asset)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            List<FurnaceRaceModifier> modifiers = new List<FurnaceRaceModifier>();
            foreach (FurnaceRaceStatModifier entry in asset.Modifiers)
                modifiers.Add(new FurnaceRaceModifier(Map<FurnaceRaceStat, FurnaceModifierType>(entry.Stat), entry.Value));

            return new FurnaceRaceDefinition(asset.RaceId, asset.DisplayName, Map<FurnaceRarityTier, FurnaceRarity>(asset.Rarity),
                asset.RollWeight, asset.PassiveName, modifiers);
        }

        /// <summary>Builds slot rules from configuration, falling back to the shipped rules when it is missing or invalid.</summary>
        /// <param name="config">Slot configuration, or null.</param>
        /// <returns>Valid slot rules.</returns>
        public static FurnaceSlotRules ToSlotRules(FurnaceCharacterSlotConfig config)
        {
            if (config == null || config.Slots.Length == 0)
                return FurnaceSlotRules.Default;

            List<FurnaceSlotDefinition> definitions = new List<FurnaceSlotDefinition>();
            for (int index = 0; index < config.Slots.Length && index < FurnaceSlotRules.MaxCapacity; index++)
            {
                FurnaceCharacterSlotConfig.Entry entry = config.Slots[index];
                // The first slot always opens by default so onboarding has a slot to fill.
                bool purchase = index > 0 && entry.RequiresPurchase;
                definitions.Add(new FurnaceSlotDefinition(purchase ? FurnaceSlotUnlock.Purchase : FurnaceSlotUnlock.Default, entry.ForgeCoinCost));
            }

            return new FurnaceSlotRules(definitions);
        }

        /// <summary>Gets the modifiers of the active character's race, or none when there is no character.</summary>
        /// <param name="roster">Race roster.</param>
        /// <returns>The modifiers to apply.</returns>
        public static FurnaceRaceModifiers ActiveCharacterModifiers(FurnaceRaceRoster roster)
        {
            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            FurnaceCharacter character = account != null ? account.ActiveCharacter : null;
            if (character != null && roster != null && !roster.TryGet(character.RaceId, out _))
                Debug.LogWarning("The active character's race '" + character.RaceId + "' is not in the race catalog; no race passive is applied.");
            return FurnaceRaceModifiers.ForCharacter(character, roster);
        }

        private static TTarget Map<TSource, TTarget>(TSource value) where TSource : struct where TTarget : struct
        {
            if (Enum.TryParse(value.ToString(), false, out TTarget mapped) && Enum.IsDefined(typeof(TTarget), mapped))
                return mapped;
            throw new ArgumentException(typeof(TSource).Name + "." + value + " has no matching " + typeof(TTarget).Name + ".");
        }
    }
}
