using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>One collectible card. Cards are a collection type of their own and are never weapons.</summary>
    public sealed class FurnaceCardDefinition
    {
        /// <summary>Number of emblem motifs the presentation can draw.</summary>
        public const int MotifCount = 12;

        /// <summary>Creates a card.</summary>
        /// <param name="id">Stable ID: 1 to 32 lowercase letters, digits, '_' or '-'.</param>
        /// <param name="displayName">Name; not empty.</param>
        /// <param name="rarity">Rarity.</param>
        /// <param name="motif">Emblem motif, 0 to <see cref="MotifCount"/> − 1.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceCardDefinition(string id, string displayName, FurnaceCardRarity rarity, int motif)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A card ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A card needs a name.", nameof(displayName));
            if (rarity < FurnaceCardRarity.Common || rarity > FurnaceCardRarity.Mythic)
                throw new ArgumentException("Unknown card rarity.", nameof(rarity));
            if (motif < 0 || motif >= MotifCount)
                throw new ArgumentException("Unknown card motif.", nameof(motif));
            Id = id;
            DisplayName = displayName.Trim();
            Rarity = rarity;
            Motif = motif;
        }

        /// <summary>Gets the stable ID.</summary>
        public string Id { get; }
        /// <summary>Gets the name.</summary>
        public string DisplayName { get; }
        /// <summary>Gets the rarity.</summary>
        public FurnaceCardRarity Rarity { get; }
        /// <summary>Gets the emblem motif.</summary>
        public int Motif { get; }
    }
}
