using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The rules-relevant part of a race: identity, rarity, roll weight, and stat modifiers.
    /// Display text and art live in configuration assets keyed by <see cref="Id"/>.
    /// </summary>
    public sealed class FurnaceRaceDefinition
    {
        private readonly FurnaceRaceModifier[] _modifiers;

        /// <summary>Creates a validated race definition.</summary>
        /// <param name="id">Stable lowercase ID stored in saves: 1 to 32 letters, digits, '_' or '-'.</param>
        /// <param name="displayName">Name shown to players.</param>
        /// <param name="rarity">Rarity tier.</param>
        /// <param name="weight">Relative roll weight; zero keeps the race out of rolls.</param>
        /// <param name="passiveName">Short name of the race's passive.</param>
        /// <param name="modifiers">Stat changes. Each type may appear once.</param>
        /// <exception cref="ArgumentException">The ID or name is invalid, or a modifier type repeats.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The rarity is undefined or the weight is negative or not finite.</exception>
        /// <exception cref="ArgumentNullException">The modifier list is null.</exception>
        public FurnaceRaceDefinition(string id, string displayName, FurnaceRarity rarity, float weight, string passiveName,
            IEnumerable<FurnaceRaceModifier> modifiers)
        {
            if (!IsValidId(id))
                throw new ArgumentException("A race ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A race needs a display name.", nameof(displayName));
            if (!Enum.IsDefined(typeof(FurnaceRarity), rarity))
                throw new ArgumentOutOfRangeException(nameof(rarity));
            if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f)
                throw new ArgumentOutOfRangeException(nameof(weight), "A roll weight must be finite and not negative.");
            if (modifiers == null)
                throw new ArgumentNullException(nameof(modifiers));

            List<FurnaceRaceModifier> list = new List<FurnaceRaceModifier>();
            HashSet<FurnaceModifierType> seen = new HashSet<FurnaceModifierType>();
            foreach (FurnaceRaceModifier modifier in modifiers)
            {
                if (!seen.Add(modifier.Type))
                    throw new ArgumentException("Race '" + id + "' lists " + modifier.Type + " more than once.", nameof(modifiers));
                list.Add(modifier);
            }

            Id = id;
            DisplayName = displayName.Trim();
            Rarity = rarity;
            Weight = weight;
            PassiveName = passiveName == null ? string.Empty : passiveName.Trim();
            _modifiers = list.ToArray();
        }

        /// <summary>Gets the stable ID stored in saves.</summary>
        public string Id { get; }
        /// <summary>Gets the player-facing name.</summary>
        public string DisplayName { get; }
        /// <summary>Gets the rarity tier.</summary>
        public FurnaceRarity Rarity { get; }
        /// <summary>Gets the relative roll weight.</summary>
        public float Weight { get; }
        /// <summary>Gets the passive's short name.</summary>
        public string PassiveName { get; }
        /// <summary>Gets the stat changes as configured (before clamping).</summary>
        public IReadOnlyList<FurnaceRaceModifier> Modifiers => _modifiers;

        /// <summary>Checks whether a string is a valid race ID.</summary>
        /// <param name="id">Candidate ID.</param>
        /// <returns>True for 1 to 32 lowercase letters, digits, '_' or '-'.</returns>
        public static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 32)
                return false;

            foreach (char character in id)
            {
                bool ok = (character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') || character == '_' || character == '-';
                if (!ok)
                    return false;
            }

            return true;
        }
    }
}
