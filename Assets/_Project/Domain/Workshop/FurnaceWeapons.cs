using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// A material recipe: what a weapon is made from. Not a rhythm recipe; the rhythm phrases played while crafting come
    /// from the forge rules and decide the weapon's quality.
    /// </summary>
    public sealed class FurnaceWeaponRecipe
    {
        private readonly List<FurnaceItemCount> _requirements;

        /// <summary>Creates a recipe.</summary>
        /// <param name="id">Stable ID (1–32 lowercase letters, digits, '_' or '-').</param>
        /// <param name="displayName">Weapon name.</param>
        /// <param name="weaponType">Weapon type, such as Sword or Axe.</param>
        /// <param name="requirements">Materials and quantities used up; at least one, each material once, quantities 1–99.</param>
        /// <param name="baseStats">Properties before materials and quality.</param>
        /// <param name="requiredRank">Forge rank needed, 1 or more.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceWeaponRecipe(string id, string displayName, string weaponType, IEnumerable<FurnaceItemCount> requirements, FurnaceWeaponStats baseStats,
            int requiredRank)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A recipe ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A recipe needs a name.", nameof(displayName));
            if (string.IsNullOrWhiteSpace(weaponType))
                throw new ArgumentException("A recipe needs a weapon type.", nameof(weaponType));
            if (requirements == null)
                throw new ArgumentNullException(nameof(requirements));
            if (requiredRank < 1 || requiredRank > FurnaceCharacterProgression.MaxRank)
                throw new ArgumentException("The required rank is out of range.", nameof(requiredRank));
            _requirements = new List<FurnaceItemCount>();
            foreach (FurnaceItemCount requirement in requirements)
            {
                if (!FurnaceRaceDefinition.IsValidId(requirement.ItemId) || requirement.Count < 1 || requirement.Count > 99)
                    throw new ArgumentException("Recipe '" + id + "' has an invalid requirement.", nameof(requirements));
                if (_requirements.Exists(existing => existing.ItemId == requirement.ItemId))
                    throw new ArgumentException("Recipe '" + id + "' lists '" + requirement.ItemId + "' twice.", nameof(requirements));
                _requirements.Add(requirement);
            }

            if (_requirements.Count == 0)
                throw new ArgumentException("A recipe needs at least one material.", nameof(requirements));
            Id = id;
            DisplayName = displayName.Trim();
            WeaponType = weaponType.Trim();
            BaseStats = baseStats;
            RequiredRank = requiredRank;
        }

        /// <summary>Gets the stable ID.</summary>
        public string Id { get; }

        /// <summary>Gets the weapon name.</summary>
        public string DisplayName { get; }

        /// <summary>Gets the weapon type.</summary>
        public string WeaponType { get; }

        /// <summary>Gets the materials used up.</summary>
        public IReadOnlyList<FurnaceItemCount> Requirements => _requirements;

        /// <summary>Gets the properties before materials and quality.</summary>
        public FurnaceWeaponStats BaseStats { get; }

        /// <summary>Gets the forge rank needed.</summary>
        public int RequiredRank { get; }
    }

    /// <summary>A crafted weapon. Each one is unique and keeps the materials and quality it was made with.</summary>
    public sealed class FurnaceWeapon
    {
        private readonly List<FurnaceItemCount> _materials;

        /// <summary>Creates a weapon.</summary>
        /// <param name="id">Unique ID (an item ID, 1–32 lowercase letters, digits, '_' or '-').</param>
        /// <param name="recipeId">Recipe it was crafted from.</param>
        /// <param name="displayName">Name.</param>
        /// <param name="weaponType">Weapon type.</param>
        /// <param name="rarity">Rarity.</param>
        /// <param name="quality">Craft quality, 0–100.</param>
        /// <param name="stats">Final properties.</param>
        /// <param name="element">Elemental trait, or empty.</param>
        /// <param name="tint">Display color, #RRGGBB.</param>
        /// <param name="materials">Materials it was made from.</param>
        /// <param name="createdUtcTicks">Creation time, UTC ticks.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceWeapon(string id, string recipeId, string displayName, string weaponType, FurnaceRarity rarity, int quality, FurnaceWeaponStats stats,
            string element, string tint, IEnumerable<FurnaceItemCount> materials, long createdUtcTicks)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A weapon ID must be a valid item ID.", nameof(id));
            if (!FurnaceRaceDefinition.IsValidId(recipeId))
                throw new ArgumentException("A weapon needs a valid recipe ID.", nameof(recipeId));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A weapon needs a name.", nameof(displayName));
            if (!Enum.IsDefined(typeof(FurnaceRarity), rarity))
                throw new ArgumentException("Unknown rarity.", nameof(rarity));
            if (quality < 0 || quality > 100)
                throw new ArgumentException("Quality must be 0-100.", nameof(quality));
            if (createdUtcTicks < 0)
                throw new ArgumentException("The creation time cannot be negative.", nameof(createdUtcTicks));
            _materials = new List<FurnaceItemCount>();
            if (materials != null)
            {
                foreach (FurnaceItemCount material in materials)
                {
                    if (!FurnaceRaceDefinition.IsValidId(material.ItemId) || material.Count < 1)
                        throw new ArgumentException("A weapon material is invalid.", nameof(materials));
                    _materials.Add(material);
                }
            }

            Id = id;
            RecipeId = recipeId;
            DisplayName = displayName.Trim();
            WeaponType = string.IsNullOrWhiteSpace(weaponType) ? "Weapon" : weaponType.Trim();
            Rarity = rarity;
            Quality = quality;
            Stats = stats;
            Element = element?.Trim() ?? string.Empty;
            Tint = FurnaceTint.Sanitize(tint);
            CreatedUtcTicks = createdUtcTicks;
        }

        /// <summary>Gets the unique ID.</summary>
        public string Id { get; }

        /// <summary>Gets the recipe ID.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the name.</summary>
        public string DisplayName { get; }

        /// <summary>Gets the weapon type.</summary>
        public string WeaponType { get; }

        /// <summary>Gets the rarity.</summary>
        public FurnaceRarity Rarity { get; }

        /// <summary>Gets the craft quality, 0–100.</summary>
        public int Quality { get; }

        /// <summary>Gets the final properties.</summary>
        public FurnaceWeaponStats Stats { get; }

        /// <summary>Gets the elemental trait, or empty.</summary>
        public string Element { get; }

        /// <summary>Gets the display color.</summary>
        public string Tint { get; }

        /// <summary>Gets the materials it was made from.</summary>
        public IReadOnlyList<FurnaceItemCount> Materials => _materials;

        /// <summary>Gets the creation time, UTC ticks.</summary>
        public long CreatedUtcTicks { get; }
    }

    /// <summary>A character's crafted weapons, in the order they were made. Separate from cards and from stacked items.</summary>
    public sealed class FurnaceWeaponCollection
    {
        /// <summary>Most weapons a character can keep.</summary>
        public const int MaxWeapons = 500;

        private readonly List<FurnaceWeapon> _weapons = new List<FurnaceWeapon>();

        /// <summary>Gets the weapons, oldest first.</summary>
        public IReadOnlyList<FurnaceWeapon> Weapons => _weapons;

        /// <summary>Gets whether the collection is full.</summary>
        public bool IsFull => _weapons.Count >= MaxWeapons;

        /// <summary>Finds a weapon.</summary>
        /// <param name="id">Weapon ID.</param>
        /// <param name="weapon">The weapon, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out FurnaceWeapon weapon)
        {
            weapon = id == null ? null : _weapons.Find(candidate => candidate.Id == id);
            return weapon != null;
        }

        /// <summary>Adds a weapon.</summary>
        /// <param name="weapon">The weapon.</param>
        /// <returns>False when the ID is already present or the collection is full; nothing changes then.</returns>
        public bool TryAdd(FurnaceWeapon weapon)
        {
            if (weapon == null)
                throw new ArgumentNullException(nameof(weapon));
            if (IsFull || TryGet(weapon.Id, out _))
                return false;
            _weapons.Add(weapon);
            return true;
        }

        /// <summary>Removes a weapon.</summary>
        /// <param name="id">Weapon ID.</param>
        /// <returns>True when it was removed.</returns>
        public bool Remove(string id)
        {
            int index = _weapons.FindIndex(candidate => candidate.Id == id);
            if (index < 0)
                return false;
            _weapons.RemoveAt(index);
            return true;
        }
    }

    /// <summary>A craft that has used up its materials and is waiting for its rhythm run to finish.</summary>
    public sealed class FurnacePendingCraft
    {
        private readonly List<FurnaceItemCount> _consumed;

        /// <summary>Creates a pending craft.</summary>
        /// <param name="craftId">Unique craft ID; also the ID of the weapon it creates.</param>
        /// <param name="recipeId">Recipe being crafted.</param>
        /// <param name="consumed">Materials already taken from the inventory.</param>
        /// <param name="startedUtcTicks">Start time, UTC ticks.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnacePendingCraft(string craftId, string recipeId, IEnumerable<FurnaceItemCount> consumed, long startedUtcTicks)
        {
            if (!FurnaceRaceDefinition.IsValidId(craftId))
                throw new ArgumentException("A craft ID must be a valid item ID.", nameof(craftId));
            if (!FurnaceRaceDefinition.IsValidId(recipeId))
                throw new ArgumentException("Invalid recipe ID.", nameof(recipeId));
            if (consumed == null)
                throw new ArgumentNullException(nameof(consumed));
            _consumed = new List<FurnaceItemCount>();
            foreach (FurnaceItemCount item in consumed)
            {
                if (!FurnaceRaceDefinition.IsValidId(item.ItemId) || item.Count < 1)
                    throw new ArgumentException("A consumed material is invalid.", nameof(consumed));
                _consumed.Add(item);
            }

            CraftId = craftId;
            RecipeId = recipeId;
            StartedUtcTicks = Math.Max(0L, startedUtcTicks);
        }

        /// <summary>Gets the craft ID.</summary>
        public string CraftId { get; }

        /// <summary>Gets the recipe ID.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the materials already used up.</summary>
        public IReadOnlyList<FurnaceItemCount> Consumed => _consumed;

        /// <summary>Gets the start time, UTC ticks.</summary>
        public long StartedUtcTicks { get; }
    }
}
