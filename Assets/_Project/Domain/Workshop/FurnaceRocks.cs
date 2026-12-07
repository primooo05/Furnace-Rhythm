using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>A rock that can be broken open for materials. Unbroken rocks are stacked in the character inventory under their ID.</summary>
    public sealed class FurnaceRockDefinition
    {
        private readonly List<FurnaceDropEntry> _drops;

        /// <summary>Creates a rock.</summary>
        /// <param name="id">Stable item ID (1–32 lowercase letters, digits, '_' or '-').</param>
        /// <param name="displayName">Name shown to the player.</param>
        /// <param name="price">Shop price in Forge Coins for one rock, 0 or more; 0 means the shop does not sell it.</param>
        /// <param name="rolls">Number of drop-table rolls when broken, 1–10.</param>
        /// <param name="hitsToBreak">Strikes needed to break it, 1–20. Presentation only: it never changes the drops.</param>
        /// <param name="drops">Drop table; at least one entry.</param>
        /// <param name="tint">Display color, #RRGGBB.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceRockDefinition(string id, string displayName, int price, int rolls, int hitsToBreak, IEnumerable<FurnaceDropEntry> drops, string tint)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A rock ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A rock needs a name.", nameof(displayName));
            if (price < 0)
                throw new ArgumentException("A rock price cannot be negative.", nameof(price));
            if (rolls < 1 || rolls > 10)
                throw new ArgumentException("A rock rolls its drop table 1-10 times.", nameof(rolls));
            if (hitsToBreak < 1 || hitsToBreak > 20)
                throw new ArgumentException("A rock breaks after 1-20 strikes.", nameof(hitsToBreak));
            if (drops == null)
                throw new ArgumentNullException(nameof(drops));
            _drops = new List<FurnaceDropEntry>();
            foreach (FurnaceDropEntry drop in drops)
            {
                if (drop == null)
                    throw new ArgumentException("A drop entry is missing.", nameof(drops));
                _drops.Add(drop);
            }

            if (_drops.Count == 0)
                throw new ArgumentException("A rock needs at least one drop.", nameof(drops));
            Id = id;
            DisplayName = displayName.Trim();
            Price = price;
            Rolls = rolls;
            HitsToBreak = hitsToBreak;
            Tint = FurnaceTint.Sanitize(tint);
        }

        /// <summary>Gets the stable ID.</summary>
        public string Id { get; }

        /// <summary>Gets the display name.</summary>
        public string DisplayName { get; }

        /// <summary>Gets the shop price in Forge Coins.</summary>
        public int Price { get; }

        /// <summary>Gets how many times the drop table is rolled.</summary>
        public int Rolls { get; }

        /// <summary>Gets the strikes needed to break it.</summary>
        public int HitsToBreak { get; }

        /// <summary>Gets the drop table.</summary>
        public IReadOnlyList<FurnaceDropEntry> Drops => _drops;

        /// <summary>Gets the display color, #RRGGBB.</summary>
        public string Tint { get; }

        /// <summary>Gets the chance, 0–1, that one roll picks the entry.</summary>
        /// <param name="index">Entry index.</param>
        /// <returns>The chance.</returns>
        public double ChanceOf(int index)
        {
            double total = 0d;
            foreach (FurnaceDropEntry drop in _drops)
                total += drop.Weight;
            return _drops[index].Weight / total;
        }

        /// <summary>Rolls the drop table once.</summary>
        /// <param name="random">Random source.</param>
        /// <param name="materialId">Material dropped.</param>
        /// <param name="quantity">Quantity dropped.</param>
        public void Roll(IFurnaceRandom random, out string materialId, out int quantity) => Roll(random, null, 1d, out materialId, out quantity);

        /// <summary>Rolls the drop table once, with Rare-or-better materials weighted up (a race's Rare Ore Chance).</summary>
        /// <param name="random">Random source.</param>
        /// <param name="materials">Material catalog for rarities, or null for no weighting.</param>
        /// <param name="rareWeight">Multiplier for the weight of Rare-or-better materials; 1 keeps the table as written.</param>
        /// <param name="materialId">Material dropped.</param>
        /// <param name="quantity">Quantity dropped.</param>
        public void Roll(IFurnaceRandom random, FurnaceMaterialCatalog materials, double rareWeight, out string materialId, out int quantity)
        {
            double total = 0d;
            foreach (FurnaceDropEntry drop in _drops)
                total += WeightOf(drop, materials, rareWeight);
            double sample = Clamp01(random.NextDouble()) * total;
            FurnaceDropEntry picked = _drops[_drops.Count - 1];
            double cumulative = 0d;
            foreach (FurnaceDropEntry drop in _drops)
            {
                cumulative += WeightOf(drop, materials, rareWeight);
                if (sample < cumulative)
                {
                    picked = drop;
                    break;
                }
            }

            int span = picked.MaxQuantity - picked.MinQuantity + 1;
            int offset = (int)(Clamp01(random.NextDouble()) * span);
            materialId = picked.MaterialId;
            quantity = picked.MinQuantity + Math.Min(span - 1, offset);
        }

        private static double WeightOf(FurnaceDropEntry drop, FurnaceMaterialCatalog materials, double rareWeight)
        {
            if (materials == null || rareWeight == 1d || !materials.TryGet(drop.MaterialId, out FurnaceMaterialDefinition material) ||
                material.Rarity < FurnaceRarity.Rare)
                return drop.Weight;
            return drop.Weight * Math.Max(0d, rareWeight);
        }

        private static double Clamp01(double value) => double.IsNaN(value) ? 0d : Math.Max(0d, Math.Min(0.999999999d, value));
    }

    /// <summary>The rock catalog. New rocks are added as data.</summary>
    public sealed class FurnaceRockCatalog
    {
        private readonly List<FurnaceRockDefinition> _rocks = new List<FurnaceRockDefinition>();
        private readonly Dictionary<string, FurnaceRockDefinition> _byId = new Dictionary<string, FurnaceRockDefinition>(StringComparer.Ordinal);

        /// <summary>Creates a catalog and checks every drop against the material catalog.</summary>
        /// <param name="rocks">Rocks with unique IDs.</param>
        /// <param name="materials">Materials the drops refer to.</param>
        /// <exception cref="ArgumentException">The list is empty, has a duplicate ID, shares an ID with a material, or drops an unknown material.</exception>
        public FurnaceRockCatalog(IEnumerable<FurnaceRockDefinition> rocks, FurnaceMaterialCatalog materials)
        {
            if (rocks == null)
                throw new ArgumentNullException(nameof(rocks));
            if (materials == null)
                throw new ArgumentNullException(nameof(materials));
            foreach (FurnaceRockDefinition rock in rocks)
            {
                if (rock == null)
                    throw new ArgumentException("A rock is missing.", nameof(rocks));
                if (_byId.ContainsKey(rock.Id) || materials.TryGet(rock.Id, out _))
                    throw new ArgumentException("Duplicate item ID '" + rock.Id + "'.", nameof(rocks));
                foreach (FurnaceDropEntry drop in rock.Drops)
                {
                    if (!materials.TryGet(drop.MaterialId, out _))
                        throw new ArgumentException("Rock '" + rock.Id + "' drops unknown material '" + drop.MaterialId + "'.", nameof(rocks));
                }

                _byId.Add(rock.Id, rock);
                _rocks.Add(rock);
            }

            if (_rocks.Count == 0)
                throw new ArgumentException("The rock catalog is empty.", nameof(rocks));
            Materials = materials;
        }

        /// <summary>Gets the rocks in catalog order.</summary>
        public IReadOnlyList<FurnaceRockDefinition> Rocks => _rocks;

        /// <summary>Gets the material catalog the drops refer to.</summary>
        public FurnaceMaterialCatalog Materials { get; }

        /// <summary>Finds a rock.</summary>
        /// <param name="id">Rock ID.</param>
        /// <param name="rock">The rock, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out FurnaceRockDefinition rock)
        {
            rock = null;
            return id != null && _byId.TryGetValue(id, out rock);
        }
    }

    /// <summary>Why mining did or did not happen.</summary>
    public enum FurnaceMiningStatus
    {
        /// <summary>The rock was broken and its materials added.</summary>
        Mined = 0,
        /// <summary>No such rock in the catalog.</summary>
        UnknownRock = 1,
        /// <summary>The character owns none of this rock.</summary>
        NoRock = 2,
        /// <summary>The inventory cannot take the materials; nothing changed.</summary>
        InventoryFull = 3,
    }

    /// <summary>The outcome of breaking one rock.</summary>
    public sealed class FurnaceMiningResult
    {
        internal FurnaceMiningResult(FurnaceMiningStatus status, string rockId, IReadOnlyList<FurnaceItemCount> drops)
        {
            Status = status;
            RockId = rockId ?? string.Empty;
            Drops = drops ?? Array.Empty<FurnaceItemCount>();
        }

        /// <summary>Gets the status.</summary>
        public FurnaceMiningStatus Status { get; }

        /// <summary>Gets the rock ID.</summary>
        public string RockId { get; }

        /// <summary>Gets the materials gained, merged by material in first-drop order. Empty unless mined.</summary>
        public IReadOnlyList<FurnaceItemCount> Drops { get; }
    }

    /// <summary>An item ID and a quantity.</summary>
    public readonly struct FurnaceItemCount
    {
        /// <summary>Creates a pair.</summary>
        /// <param name="itemId">Item ID.</param>
        /// <param name="count">Quantity.</param>
        public FurnaceItemCount(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>Gets the item ID.</summary>
        public string ItemId { get; }

        /// <summary>Gets the quantity.</summary>
        public int Count { get; }
    }

    /// <summary>Breaks owned rocks into materials. Each call is all or nothing: the rock is only used up when every material is added.</summary>
    public static class FurnaceMining
    {
        /// <summary>Breaks one rock the character owns.</summary>
        /// <param name="inventory">The character's inventory.</param>
        /// <param name="rocks">Rock catalog.</param>
        /// <param name="rockId">Rock to break.</param>
        /// <param name="random">Random source for the drops.</param>
        /// <returns>The result; the inventory changed only when the status is <see cref="FurnaceMiningStatus.Mined"/>.</returns>
        public static FurnaceMiningResult Mine(FurnaceInventory inventory, FurnaceRockCatalog rocks, string rockId, IFurnaceRandom random) =>
            Mine(inventory, rocks, rockId, random, null);

        /// <summary>
        /// Breaks one rock with the smith's race applied: Ore Discovery is the chance of one bonus draw, Rare Ore Chance weights up
        /// Rare-or-better materials, and Material Yield scales each drop (a fraction becomes one more unit by chance). Random numbers
        /// are only drawn for modifiers the race has, so a race without them mines exactly as before.
        /// </summary>
        /// <param name="inventory">The character's inventory.</param>
        /// <param name="rocks">Rock catalog.</param>
        /// <param name="rockId">Rock to break.</param>
        /// <param name="random">Random source for the drops.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <returns>The result; the inventory changed only when the status is <see cref="FurnaceMiningStatus.Mined"/>.</returns>
        public static FurnaceMiningResult Mine(FurnaceInventory inventory, FurnaceRockCatalog rocks, string rockId, IFurnaceRandom random,
            FurnaceRaceModifiers modifiers)
        {
            if (inventory == null)
                throw new ArgumentNullException(nameof(inventory));
            if (rocks == null)
                throw new ArgumentNullException(nameof(rocks));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (!rocks.TryGet(rockId, out FurnaceRockDefinition rock))
                return new FurnaceMiningResult(FurnaceMiningStatus.UnknownRock, rockId, null);
            if (inventory.CountOf(rock.Id) < 1)
                return new FurnaceMiningResult(FurnaceMiningStatus.NoRock, rockId, null);

            float discovery = modifiers != null ? modifiers.Value(FurnaceModifierType.OreDiscovery) : 0f;
            float rareChance = modifiers != null ? modifiers.Value(FurnaceModifierType.RareOreChance) : 0f;
            float yield = modifiers != null ? modifiers.Value(FurnaceModifierType.MaterialYield) : 0f;
            int rolls = rock.Rolls;
            if (discovery > 0f && random.NextDouble() < discovery / 100d)
                rolls++;

            List<FurnaceItemCount> drops = new List<FurnaceItemCount>();
            for (int roll = 0; roll < rolls; roll++)
            {
                rock.Roll(random, rocks.Materials, 1d + rareChance / 100d, out string materialId, out int quantity);
                int existing = drops.FindIndex(drop => drop.ItemId == materialId);
                if (existing >= 0)
                    drops[existing] = new FurnaceItemCount(materialId, drops[existing].Count + quantity);
                else
                    drops.Add(new FurnaceItemCount(materialId, quantity));
            }

            if (yield != 0f)
            {
                for (int i = 0; i < drops.Count; i++)
                {
                    double scaled = drops[i].Count * (1d + yield / 100d);
                    int whole = (int)Math.Floor(scaled);
                    if (random.NextDouble() < scaled - whole)
                        whole++;
                    drops[i] = new FurnaceItemCount(drops[i].ItemId, Math.Max(1, whole));
                }
            }

            if (!CanAdd(inventory, drops))
                return new FurnaceMiningResult(FurnaceMiningStatus.InventoryFull, rockId, null);

            inventory.TryRemove(rock.Id, 1);
            foreach (FurnaceItemCount drop in drops)
                inventory.Add(drop.ItemId, drop.Count);
            return new FurnaceMiningResult(FurnaceMiningStatus.Mined, rock.Id, drops);
        }

        /// <summary>Gets the strikes needed to break a rock for a smith: a race's Mining Power divides them, never below 1.</summary>
        /// <param name="rock">The rock.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <returns>Strikes needed.</returns>
        public static int HitsFor(FurnaceRockDefinition rock, FurnaceRaceModifiers modifiers)
        {
            if (rock == null)
                throw new ArgumentNullException(nameof(rock));
            float power = modifiers != null ? modifiers.Multiplier(FurnaceModifierType.MiningPower) : 1f;
            return Math.Max(1, (int)Math.Round(rock.HitsToBreak / Math.Max(0.1d, power), MidpointRounding.AwayFromZero));
        }

        /// <summary>Checks that items can be added without overflowing a stack or the distinct-item limit.</summary>
        /// <param name="inventory">Inventory.</param>
        /// <param name="items">Items to add.</param>
        /// <returns>True when every item fits.</returns>
        public static bool CanAdd(FurnaceInventory inventory, IEnumerable<FurnaceItemCount> items)
        {
            int newDistinct = 0;
            foreach (FurnaceItemCount item in items)
            {
                long current = inventory.CountOf(item.ItemId);
                if (current == 0)
                    newDistinct++;
                if (item.Count < 1 || current > long.MaxValue - item.Count)
                    return false;
            }

            return inventory.Items.Count + newDistinct <= FurnaceInventory.MaxDistinctItems;
        }
    }
}
