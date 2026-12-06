using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>Weapon properties: base values of a recipe, a material's contribution per unit, or a finished weapon's values.</summary>
    public readonly struct FurnaceWeaponStats : IEquatable<FurnaceWeaponStats>
    {
        /// <summary>Largest value of any property.</summary>
        public const int MaxValue = 100000;

        /// <summary>Creates properties.</summary>
        /// <param name="damage">Damage, 0 or more.</param>
        /// <param name="durability">Durability, 0 or more.</param>
        /// <param name="weight">Weight, 0 or more.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>
        public FurnaceWeaponStats(int damage, int durability, int weight)
        {
            if (damage < 0 || damage > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(damage));
            if (durability < 0 || durability > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(durability));
            if (weight < 0 || weight > MaxValue)
                throw new ArgumentOutOfRangeException(nameof(weight));
            Damage = damage;
            Durability = durability;
            Weight = weight;
        }

        /// <summary>Gets the damage.</summary>
        public int Damage { get; }

        /// <summary>Gets the durability.</summary>
        public int Durability { get; }

        /// <summary>Gets the weight.</summary>
        public int Weight { get; }

        /// <summary>Clamps raw values into range.</summary>
        /// <param name="damage">Damage.</param>
        /// <param name="durability">Durability.</param>
        /// <param name="weight">Weight.</param>
        /// <returns>Valid properties.</returns>
        public static FurnaceWeaponStats Clamped(long damage, long durability, long weight)
        {
            return new FurnaceWeaponStats(Clamp(damage), Clamp(durability), Clamp(weight));
        }

        private static int Clamp(long value) => (int)Math.Max(0L, Math.Min(MaxValue, value));

        /// <inheritdoc />
        public bool Equals(FurnaceWeaponStats other) => Damage == other.Damage && Durability == other.Durability && Weight == other.Weight;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is FurnaceWeaponStats other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => (Damage * 397 ^ Durability) * 397 ^ Weight;
    }

    /// <summary>A craftable material such as Iron or Diamond. Materials are stacked in the character inventory under their ID.</summary>
    public sealed class FurnaceMaterialDefinition
    {
        /// <summary>Creates a material.</summary>
        /// <param name="id">Stable item ID (1–32 lowercase letters, digits, '_' or '-').</param>
        /// <param name="displayName">Name shown to the player.</param>
        /// <param name="rarity">Rarity.</param>
        /// <param name="baseValue">Value in Forge Coins (for the later economy), 0 or more.</param>
        /// <param name="contribution">What one unit adds to a weapon.</param>
        /// <param name="element">Elemental trait it can give a weapon, or empty.</param>
        /// <param name="tint">Display color as #RRGGBB.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceMaterialDefinition(string id, string displayName, FurnaceRarity rarity, int baseValue, FurnaceWeaponStats contribution,
            string element, string tint)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A material ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A material needs a name.", nameof(displayName));
            if (!Enum.IsDefined(typeof(FurnaceRarity), rarity))
                throw new ArgumentException("Unknown rarity.", nameof(rarity));
            if (baseValue < 0)
                throw new ArgumentException("A material value cannot be negative.", nameof(baseValue));
            Id = id;
            DisplayName = displayName.Trim();
            Rarity = rarity;
            BaseValue = baseValue;
            Contribution = contribution;
            Element = element?.Trim() ?? string.Empty;
            Tint = FurnaceTint.Sanitize(tint);
        }

        /// <summary>Gets the stable ID.</summary>
        public string Id { get; }

        /// <summary>Gets the display name.</summary>
        public string DisplayName { get; }

        /// <summary>Gets the rarity.</summary>
        public FurnaceRarity Rarity { get; }

        /// <summary>Gets the value in Forge Coins.</summary>
        public int BaseValue { get; }

        /// <summary>Gets what one unit adds to a weapon.</summary>
        public FurnaceWeaponStats Contribution { get; }

        /// <summary>Gets the elemental trait, or empty.</summary>
        public string Element { get; }

        /// <summary>Gets the display color, #RRGGBB.</summary>
        public string Tint { get; }
    }

    /// <summary>Display colors are plain data: #RRGGBB strings.</summary>
    public static class FurnaceTint
    {
        /// <summary>Fallback color.</summary>
        public const string Default = "#C6C8B5";

        /// <summary>Returns the color when it is a valid #RRGGBB string, otherwise the fallback.</summary>
        /// <param name="tint">Candidate.</param>
        /// <returns>A valid color.</returns>
        public static string Sanitize(string tint)
        {
            if (string.IsNullOrEmpty(tint) || tint.Length != 7 || tint[0] != '#')
                return Default;
            for (int index = 1; index < 7; index++)
            {
                if (!Uri.IsHexDigit(tint[index]))
                    return Default;
            }

            return tint.ToUpperInvariant();
        }
    }

    /// <summary>The material catalog. New materials are added as data; nothing else changes.</summary>
    public sealed class FurnaceMaterialCatalog
    {
        private readonly List<FurnaceMaterialDefinition> _materials = new List<FurnaceMaterialDefinition>();
        private readonly Dictionary<string, FurnaceMaterialDefinition> _byId = new Dictionary<string, FurnaceMaterialDefinition>(StringComparer.Ordinal);

        /// <summary>Creates a catalog.</summary>
        /// <param name="materials">Materials with unique IDs.</param>
        /// <exception cref="ArgumentException">The list is empty or has a duplicate ID.</exception>
        public FurnaceMaterialCatalog(IEnumerable<FurnaceMaterialDefinition> materials)
        {
            if (materials == null)
                throw new ArgumentNullException(nameof(materials));
            foreach (FurnaceMaterialDefinition material in materials)
            {
                if (material == null)
                    throw new ArgumentException("A material is missing.", nameof(materials));
                if (_byId.ContainsKey(material.Id))
                    throw new ArgumentException("Duplicate material ID '" + material.Id + "'.", nameof(materials));
                _byId.Add(material.Id, material);
                _materials.Add(material);
            }

            if (_materials.Count == 0)
                throw new ArgumentException("The material catalog is empty.", nameof(materials));
        }

        /// <summary>Gets the materials in catalog order.</summary>
        public IReadOnlyList<FurnaceMaterialDefinition> Materials => _materials;

        /// <summary>Finds a material.</summary>
        /// <param name="id">Material ID.</param>
        /// <param name="material">The material, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out FurnaceMaterialDefinition material)
        {
            material = null;
            return id != null && _byId.TryGetValue(id, out material);
        }
    }

    /// <summary>One entry of a rock's drop table.</summary>
    public sealed class FurnaceDropEntry
    {
        /// <summary>Creates a drop entry.</summary>
        /// <param name="materialId">Material dropped.</param>
        /// <param name="weight">Relative chance of this entry on each roll, more than 0.</param>
        /// <param name="minQuantity">Smallest quantity, 1 or more.</param>
        /// <param name="maxQuantity">Largest quantity, at least the smallest.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceDropEntry(string materialId, double weight, int minQuantity, int maxQuantity)
        {
            if (!FurnaceRaceDefinition.IsValidId(materialId))
                throw new ArgumentException("Invalid material ID in a drop table.", nameof(materialId));
            if (double.IsNaN(weight) || double.IsInfinity(weight) || weight <= 0d)
                throw new ArgumentException("A drop weight must be a positive number.", nameof(weight));
            if (minQuantity < 1 || maxQuantity < minQuantity || maxQuantity > 99)
                throw new ArgumentException("Drop quantities must be 1-99 with min ≤ max.", nameof(minQuantity));
            MaterialId = materialId;
            Weight = weight;
            MinQuantity = minQuantity;
            MaxQuantity = maxQuantity;
        }

        /// <summary>Gets the material ID.</summary>
        public string MaterialId { get; }

        /// <summary>Gets the relative weight.</summary>
        public double Weight { get; }

        /// <summary>Gets the smallest quantity.</summary>
        public int MinQuantity { get; }

        /// <summary>Gets the largest quantity.</summary>
        public int MaxQuantity { get; }
    }
}
