using System;
using System.Collections.Generic;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using UnityEngine;

namespace FurnaceRhythm
{
    /// <summary>Maps <see cref="FurnaceWorkshopConfig"/> to validated workshop rules, reporting any problem and falling back to the built-in workshop.</summary>
    public static class FurnaceWorkshopConfigMapper
    {
        /// <summary>Maps the config, or returns the built-in workshop when it is missing or invalid.</summary>
        /// <param name="config">The config asset, or null.</param>
        /// <returns>Validated rules.</returns>
        public static FurnaceWorkshopRules Map(FurnaceWorkshopConfig config)
        {
            string error = string.Empty;
            if (config != null && TryMap(config, out FurnaceWorkshopRules rules, out error))
                return rules;
            if (config != null)
                Debug.LogError("The workshop config '" + config.name + "' is invalid and the built-in workshop is used instead: " + error, config);
            return FurnaceDefaultWorkshop.CreateRules();
        }

        /// <summary>Validates and maps the config.</summary>
        /// <param name="config">The config asset.</param>
        /// <param name="rules">The rules, or null.</param>
        /// <param name="error">The first problem found, or empty.</param>
        /// <returns>True when valid.</returns>
        public static bool TryMap(FurnaceWorkshopConfig config, out FurnaceWorkshopRules rules, out string error)
        {
            rules = null;
            error = string.Empty;
            try
            {
                List<FurnaceMaterialDefinition> materials = new List<FurnaceMaterialDefinition>();
                foreach (FurnaceWorkshopConfig.Material source in config.Materials ?? Array.Empty<FurnaceWorkshopConfig.Material>())
                {
                    if (source == null)
                        throw new ArgumentException("a material entry is empty.");
                    if (source.rarity < 0 || source.rarity > 5)
                        throw new ArgumentException("material '" + source.id + "' has an unknown rarity.");
                    materials.Add(new FurnaceMaterialDefinition(source.id, source.displayName, (FurnaceRarity)source.rarity, source.baseValue,
                        new FurnaceWeaponStats(source.damage, source.durability, source.weight), source.element, source.tint));
                }

                FurnaceMaterialCatalog materialCatalog = new FurnaceMaterialCatalog(materials);
                List<FurnaceRockDefinition> rocks = new List<FurnaceRockDefinition>();
                foreach (FurnaceWorkshopConfig.Rock source in config.Rocks ?? Array.Empty<FurnaceWorkshopConfig.Rock>())
                {
                    if (source == null)
                        throw new ArgumentException("a rock entry is empty.");
                    List<FurnaceDropEntry> drops = new List<FurnaceDropEntry>();
                    foreach (FurnaceWorkshopConfig.Drop drop in source.drops ?? Array.Empty<FurnaceWorkshopConfig.Drop>())
                    {
                        if (drop == null)
                            throw new ArgumentException("rock '" + source.id + "' has an empty drop.");
                        drops.Add(new FurnaceDropEntry(drop.materialId, drop.weight, drop.minQuantity, drop.maxQuantity));
                    }

                    rocks.Add(new FurnaceRockDefinition(source.id, source.displayName, source.price, source.rolls, source.hitsToBreak, drops, source.tint));
                }

                FurnaceRockCatalog rockCatalog = new FurnaceRockCatalog(rocks, materialCatalog);
                List<FurnaceWeaponRecipe> recipes = new List<FurnaceWeaponRecipe>();
                foreach (FurnaceWorkshopConfig.Recipe source in config.Recipes ?? Array.Empty<FurnaceWorkshopConfig.Recipe>())
                {
                    if (source == null)
                        throw new ArgumentException("a recipe entry is empty.");
                    recipes.Add(new FurnaceWeaponRecipe(source.id, source.displayName, source.weaponType, Amounts(source.materials),
                        new FurnaceWeaponStats(source.baseDamage, source.baseDurability, source.baseWeight), source.requiredRank));
                }

                FurnaceQualityRules quality = new FurnaceQualityRules(config.AccuracyWeight, config.PhraseWeight, config.ComboWeight, config.FeverWeight,
                    config.CompletionWeight, config.GoodCredit, config.WrongActionPenalty, config.ComboTarget, config.FeverTarget, config.RarityThresholds,
                    config.MaterialRarityHeadroom, config.MinStatScale, config.MaxStatScale);
                rules = new FurnaceWorkshopRules(rockCatalog, recipes, quality, Amounts(config.StarterKit), Amounts(config.ShiftReward), config.RefundOnCancel,
                    config.RefundOnFailure, config.MinimumQuality);
                return true;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static List<FurnaceItemCount> Amounts(FurnaceWorkshopConfig.Amount[] amounts)
        {
            List<FurnaceItemCount> list = new List<FurnaceItemCount>();
            foreach (FurnaceWorkshopConfig.Amount amount in amounts ?? Array.Empty<FurnaceWorkshopConfig.Amount>())
            {
                if (amount == null)
                    throw new ArgumentException("an item amount is empty.");
                list.Add(new FurnaceItemCount(amount.itemId, amount.count));
            }

            return list;
        }
    }
}
