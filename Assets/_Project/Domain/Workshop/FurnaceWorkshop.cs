using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>Validated workshop data: materials, rocks, weapon recipes, quality rules and the crafting rules.</summary>
    public sealed class FurnaceWorkshopRules
    {
        private readonly List<FurnaceWeaponRecipe> _recipes = new List<FurnaceWeaponRecipe>();
        private readonly List<FurnaceItemCount> _starterKit;
        private readonly List<FurnaceItemCount> _runReward;

        /// <summary>Creates rules and checks that every ID they mention exists.</summary>
        /// <param name="rocks">Rock catalog, which carries the material catalog.</param>
        /// <param name="recipes">Weapon recipes with unique IDs, using only catalog materials.</param>
        /// <param name="quality">Quality rules.</param>
        /// <param name="starterKit">Rocks or materials each character receives once.</param>
        /// <param name="runReward">Rocks or materials granted for every completed forge run.</param>
        /// <param name="refundOnCancel">Whether materials come back when a craft is cancelled or interrupted before it finishes.</param>
        /// <param name="refundOnFailure">Whether materials come back when a finished craft is below the minimum quality.</param>
        /// <param name="minimumQuality">Quality (0–100) a finished craft needs to produce a weapon.</param>
        /// <param name="sell">How weapons are priced when sold, or null for the built-in prices.</param>
        /// <param name="economy">Coin rewards, hammers and shop offers, or null for the built-in economy.</param>
        /// <exception cref="ArgumentException">A value is invalid or refers to an unknown item.</exception>
        public FurnaceWorkshopRules(FurnaceRockCatalog rocks, IEnumerable<FurnaceWeaponRecipe> recipes, FurnaceQualityRules quality,
            IEnumerable<FurnaceItemCount> starterKit, IEnumerable<FurnaceItemCount> runReward, bool refundOnCancel, bool refundOnFailure, int minimumQuality,
            FurnaceSellRules sell = null, FurnaceEconomyRules economy = null)
        {
            Sell = sell ?? FurnaceDefaultWorkshop.CreateSellRules();
            Rocks = rocks ?? throw new ArgumentNullException(nameof(rocks));
            Economy = economy ?? FurnaceDefaultWorkshop.CreateEconomy(rocks.Materials);
            Quality = quality ?? throw new ArgumentNullException(nameof(quality));
            if (recipes == null)
                throw new ArgumentNullException(nameof(recipes));
            foreach (FurnaceWeaponRecipe recipe in recipes)
            {
                if (recipe == null)
                    throw new ArgumentException("A recipe is missing.", nameof(recipes));
                if (_recipes.Exists(existing => existing.Id == recipe.Id))
                    throw new ArgumentException("Duplicate recipe ID '" + recipe.Id + "'.", nameof(recipes));
                foreach (FurnaceItemCount requirement in recipe.Requirements)
                {
                    if (!Materials.TryGet(requirement.ItemId, out _))
                        throw new ArgumentException("Recipe '" + recipe.Id + "' needs unknown material '" + requirement.ItemId + "'.", nameof(recipes));
                }

                _recipes.Add(recipe);
            }

            if (_recipes.Count == 0)
                throw new ArgumentException("There are no weapon recipes.", nameof(recipes));
            _starterKit = Items(starterKit, nameof(starterKit));
            _runReward = Items(runReward, nameof(runReward));
            if (minimumQuality < 0 || minimumQuality > 100)
                throw new ArgumentException("The minimum quality must be 0-100.", nameof(minimumQuality));
            RefundOnCancel = refundOnCancel;
            RefundOnFailure = refundOnFailure;
            MinimumQuality = minimumQuality;
        }

        /// <summary>Gets how weapons are priced when sold.</summary>
        public FurnaceSellRules Sell { get; }

        /// <summary>Gets the coin rewards, hammer skins and shop offers.</summary>
        public FurnaceEconomyRules Economy { get; }

        /// <summary>Gets the material catalog.</summary>
        public FurnaceMaterialCatalog Materials => Rocks.Materials;

        /// <summary>Gets the rock catalog.</summary>
        public FurnaceRockCatalog Rocks { get; }

        /// <summary>Gets the weapon recipes in display order.</summary>
        public IReadOnlyList<FurnaceWeaponRecipe> Recipes => _recipes;

        /// <summary>Gets the quality rules.</summary>
        public FurnaceQualityRules Quality { get; }

        /// <summary>Gets the one-time starter kit.</summary>
        public IReadOnlyList<FurnaceItemCount> StarterKit => _starterKit;

        /// <summary>Gets the reward for each completed run.</summary>
        public IReadOnlyList<FurnaceItemCount> RunReward => _runReward;

        /// <summary>Gets whether a cancelled or interrupted craft refunds its materials.</summary>
        public bool RefundOnCancel { get; }

        /// <summary>Gets whether a craft below the minimum quality refunds its materials.</summary>
        public bool RefundOnFailure { get; }

        /// <summary>Gets the quality a craft needs to produce a weapon.</summary>
        public int MinimumQuality { get; }

        /// <summary>Finds a recipe.</summary>
        /// <param name="id">Recipe ID.</param>
        /// <param name="recipe">The recipe, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGetRecipe(string id, out FurnaceWeaponRecipe recipe)
        {
            recipe = id == null ? null : _recipes.Find(candidate => candidate.Id == id);
            return recipe != null;
        }

        /// <summary>Gets an item's display name: a material, a rock, or the ID itself.</summary>
        /// <param name="itemId">Item ID.</param>
        /// <returns>The name.</returns>
        public string NameOf(string itemId)
        {
            if (Materials.TryGet(itemId, out FurnaceMaterialDefinition material))
                return material.DisplayName;
            if (Rocks.TryGet(itemId, out FurnaceRockDefinition rock))
                return rock.DisplayName;
            return itemId ?? string.Empty;
        }

        private List<FurnaceItemCount> Items(IEnumerable<FurnaceItemCount> items, string parameter)
        {
            List<FurnaceItemCount> list = new List<FurnaceItemCount>();
            if (items == null)
                return list;
            foreach (FurnaceItemCount item in items)
            {
                if (item.Count < 1 || item.Count > 999 || (!Materials.TryGet(item.ItemId, out _) && !Rocks.TryGet(item.ItemId, out _)))
                    throw new ArgumentException("Unknown item or bad quantity in a workshop grant.", parameter);
                list.Add(item);
            }

            return list;
        }
    }

    /// <summary>Whether a craft can start.</summary>
    public enum FurnaceCraftCheck
    {
        /// <summary>Everything needed is present.</summary>
        Ready = 0,
        /// <summary>No such recipe.</summary>
        UnknownRecipe = 1,
        /// <summary>Some material is short.</summary>
        MissingMaterials = 2,
        /// <summary>The character's forge rank is too low.</summary>
        RankTooLow = 3,
        /// <summary>Another craft is already in progress.</summary>
        CraftInProgress = 4,
        /// <summary>The weapon collection is full.</summary>
        CollectionFull = 5,
    }

    /// <summary>What finishing a craft did.</summary>
    public enum FurnaceCraftStatus
    {
        /// <summary>A weapon was created.</summary>
        Created = 0,
        /// <summary>This craft already created its weapon; nothing changed.</summary>
        AlreadyCreated = 1,
        /// <summary>Quality was below the minimum; no weapon. Materials refunded if the rules say so.</summary>
        Failed = 2,
        /// <summary>No craft with this ID is pending; nothing changed.</summary>
        NotPending = 3,
        /// <summary>The weapon collection is full; the craft stays pending.</summary>
        CollectionFull = 4,
    }

    /// <summary>The outcome of finishing a craft.</summary>
    public sealed class FurnaceCraftResult
    {
        internal FurnaceCraftResult(FurnaceCraftStatus status, FurnaceWeapon weapon, int quality, bool refunded)
        {
            Status = status;
            Weapon = weapon;
            Quality = quality;
            Refunded = refunded;
        }

        /// <summary>Gets the status.</summary>
        public FurnaceCraftStatus Status { get; }

        /// <summary>Gets the weapon (created now or earlier), or null.</summary>
        public FurnaceWeapon Weapon { get; }

        /// <summary>Gets the quality calculated for this result.</summary>
        public int Quality { get; }

        /// <summary>Gets whether materials were returned.</summary>
        public bool Refunded { get; }
    }

    /// <summary>
    /// Crafting rules on a character. Materials are used up when a craft starts and recorded as pending, so a saved game
    /// always either holds the materials or the pending craft that used them, never both and never neither.
    /// </summary>
    public static class FurnaceCrafting
    {
        /// <summary>Stats counter of weapons created through crafting.</summary>
        public const string CraftedCounter = "weapons_crafted";

        /// <summary>Checks whether a craft can start.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="recipeId">Recipe.</param>
        /// <returns>The first problem, or <see cref="FurnaceCraftCheck.Ready"/>.</returns>
        public static FurnaceCraftCheck Check(FurnaceCharacter character, FurnaceWorkshopRules rules, string recipeId)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            if (!rules.TryGetRecipe(recipeId, out FurnaceWeaponRecipe recipe))
                return FurnaceCraftCheck.UnknownRecipe;
            if (character.PendingCraft != null)
                return FurnaceCraftCheck.CraftInProgress;
            if (character.Weapons.IsFull)
                return FurnaceCraftCheck.CollectionFull;
            if (character.Progression.Rank < recipe.RequiredRank)
                return FurnaceCraftCheck.RankTooLow;
            foreach (FurnaceItemCount requirement in recipe.Requirements)
            {
                if (character.Inventory.CountOf(requirement.ItemId) < requirement.Count)
                    return FurnaceCraftCheck.MissingMaterials;
            }

            return FurnaceCraftCheck.Ready;
        }

        /// <summary>Starts a craft: validates first, then uses up the materials and records the pending craft.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="recipeId">Recipe.</param>
        /// <param name="craftId">New unique craft ID; also the weapon's ID.</param>
        /// <param name="nowUtcTicks">Current time, UTC ticks.</param>
        /// <returns>The check result; nothing changed unless it is Ready.</returns>
        public static FurnaceCraftCheck Begin(FurnaceCharacter character, FurnaceWorkshopRules rules, string recipeId, string craftId, long nowUtcTicks)
        {
            FurnaceCraftCheck check = Check(character, rules, recipeId);
            if (check != FurnaceCraftCheck.Ready)
                return check;
            if (!FurnaceRaceDefinition.IsValidId(craftId) || character.Weapons.TryGet(craftId, out _))
                throw new ArgumentException("The craft ID must be a new valid item ID.", nameof(craftId));
            rules.TryGetRecipe(recipeId, out FurnaceWeaponRecipe recipe);
            FurnacePendingCraft pending = new FurnacePendingCraft(craftId, recipe.Id, recipe.Requirements, nowUtcTicks);
            foreach (FurnaceItemCount requirement in recipe.Requirements)
                character.Inventory.TryRemove(requirement.ItemId, requirement.Count);
            character.SetPendingCraft(pending);
            return FurnaceCraftCheck.Ready;
        }

        /// <summary>Cancels the pending craft. Materials come back when the rules refund cancellations.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <returns>True when a craft was pending.</returns>
        public static bool Cancel(FurnaceCharacter character, FurnaceWorkshopRules rules)
        {
            if (character?.PendingCraft == null)
                return false;
            if (rules == null || rules.RefundOnCancel)
                Refund(character, character.PendingCraft);
            character.SetPendingCraft(null);
            return true;
        }

        /// <summary>Finishes the pending craft from its rhythm result. Safe to call twice: the second call changes nothing.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="craftId">The craft being finished.</param>
        /// <param name="performance">The run's rhythm result.</param>
        /// <param name="nowUtcTicks">Current time, UTC ticks.</param>
        /// <returns>The result.</returns>
        public static FurnaceCraftResult Complete(FurnaceCharacter character, FurnaceWorkshopRules rules, string craftId, FurnaceRunPerformance performance,
            long nowUtcTicks) => Complete(character, rules, craftId, performance, nowUtcTicks, null);

        /// <summary>Finishes the pending craft, with the smith's race Weapon Quality applied to the rhythm quality (kept within 0–100).</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="craftId">The craft being finished.</param>
        /// <param name="performance">The run's rhythm result.</param>
        /// <param name="nowUtcTicks">Current time, UTC ticks.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <returns>The result.</returns>
        public static FurnaceCraftResult Complete(FurnaceCharacter character, FurnaceWorkshopRules rules, string craftId, FurnaceRunPerformance performance,
            long nowUtcTicks, FurnaceRaceModifiers modifiers)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            if (character.Weapons.TryGet(craftId, out FurnaceWeapon existing))
                return new FurnaceCraftResult(FurnaceCraftStatus.AlreadyCreated, existing, existing.Quality, false);
            FurnacePendingCraft pending = character.PendingCraft;
            if (pending == null || pending.CraftId != craftId)
                return new FurnaceCraftResult(FurnaceCraftStatus.NotPending, null, 0, false);

            int quality = QualityFor(rules.Quality.Quality(performance), modifiers);
            if (quality < rules.MinimumQuality || !rules.TryGetRecipe(pending.RecipeId, out FurnaceWeaponRecipe recipe))
            {
                bool refund = rules.RefundOnFailure;
                if (refund)
                    Refund(character, pending);
                character.SetPendingCraft(null);
                return new FurnaceCraftResult(FurnaceCraftStatus.Failed, null, quality, refund);
            }

            if (character.Weapons.IsFull)
                return new FurnaceCraftResult(FurnaceCraftStatus.CollectionFull, null, quality, false);

            FurnaceWeapon weapon = Forge(rules, recipe, pending.CraftId, pending.Consumed, quality, nowUtcTicks);
            character.Weapons.TryAdd(weapon);
            character.SetPendingCraft(null);
            character.Stats.AddToCounter(CraftedCounter, 1);
            return new FurnaceCraftResult(FurnaceCraftStatus.Created, weapon, quality, false);
        }

        /// <summary>Applies a race's Weapon Quality to a rhythm quality.</summary>
        /// <param name="quality">Rhythm quality, 0–100.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <returns>The adjusted quality, 0–100.</returns>
        public static int QualityFor(int quality, FurnaceRaceModifiers modifiers)
        {
            float multiplier = modifiers != null ? modifiers.Multiplier(FurnaceModifierType.WeaponQuality) : 1f;
            return Math.Max(0, Math.Min(100, (int)Math.Round(quality * multiplier, MidpointRounding.AwayFromZero)));
        }

        /// <summary>Builds a weapon. Materials decide properties, element and look; quality scales damage and durability and sets the rarity.</summary>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="recipe">Recipe.</param>
        /// <param name="weaponId">Weapon ID.</param>
        /// <param name="materials">Materials used.</param>
        /// <param name="quality">Quality, 0–100.</param>
        /// <param name="nowUtcTicks">Creation time.</param>
        /// <returns>The weapon.</returns>
        public static FurnaceWeapon Forge(FurnaceWorkshopRules rules, FurnaceWeaponRecipe recipe, string weaponId, IEnumerable<FurnaceItemCount> materials,
            int quality, long nowUtcTicks)
        {
            long damage = recipe.BaseStats.Damage;
            long durability = recipe.BaseStats.Durability;
            long weight = recipe.BaseStats.Weight;
            FurnaceRarity rarest = FurnaceRarity.Common;
            FurnaceMaterialDefinition signature = null;
            foreach (FurnaceItemCount item in materials)
            {
                if (!rules.Materials.TryGet(item.ItemId, out FurnaceMaterialDefinition material))
                    continue;
                damage += (long)material.Contribution.Damage * item.Count;
                durability += (long)material.Contribution.Durability * item.Count;
                weight += (long)material.Contribution.Weight * item.Count;
                if (signature == null || material.Rarity > signature.Rarity)
                    signature = material;
                if (material.Rarity > rarest)
                    rarest = material.Rarity;
            }

            double scale = rules.Quality.StatScale(quality);
            FurnaceWeaponStats stats = FurnaceWeaponStats.Clamped((long)Math.Round(damage * scale), (long)Math.Round(durability * scale), weight);
            FurnaceRarity rarity = rules.Quality.RarityFor(quality, rarest);
            return new FurnaceWeapon(weaponId, recipe.Id, recipe.DisplayName, recipe.WeaponType, rarity, quality, stats, signature?.Element,
                signature?.Tint, materials, Math.Max(0L, nowUtcTicks));
        }

        /// <summary>Gives the starter kit once per character.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <returns>True when it was given now.</returns>
        public static bool GrantStarterKit(FurnaceCharacter character, FurnaceWorkshopRules rules)
        {
            if (character == null || rules == null || character.StarterKitGranted)
                return false;
            if (!FurnaceMining.CanAdd(character.Inventory, rules.StarterKit))
                return false;
            foreach (FurnaceItemCount item in rules.StarterKit)
                character.Inventory.Add(item.ItemId, item.Count);
            character.MarkStarterKitGranted();
            return true;
        }

        /// <summary>Gives the completed-run reward.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="rules">Workshop rules.</param>
        /// <returns>The items given; empty when nothing fit or the reward is empty.</returns>
        public static IReadOnlyList<FurnaceItemCount> GrantRunReward(FurnaceCharacter character, FurnaceWorkshopRules rules)
        {
            if (character == null || rules == null || rules.RunReward.Count == 0 || !FurnaceMining.CanAdd(character.Inventory, rules.RunReward))
                return Array.Empty<FurnaceItemCount>();
            foreach (FurnaceItemCount item in rules.RunReward)
                character.Inventory.Add(item.ItemId, item.Count);
            return rules.RunReward;
        }

        private static void Refund(FurnaceCharacter character, FurnacePendingCraft pending)
        {
            foreach (FurnaceItemCount item in pending.Consumed)
                character.Inventory.Add(item.ItemId, item.Count);
        }
    }
}
