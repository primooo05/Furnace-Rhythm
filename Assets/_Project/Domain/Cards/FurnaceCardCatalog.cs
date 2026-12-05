using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>The validated set of collectible cards, grouped by rarity.</summary>
    public sealed class FurnaceCardCatalog
    {
        private readonly List<FurnaceCardDefinition> _cards = new List<FurnaceCardDefinition>();
        private readonly Dictionary<string, FurnaceCardDefinition> _byId = new Dictionary<string, FurnaceCardDefinition>(StringComparer.Ordinal);
        private readonly List<FurnaceCardDefinition>[] _byRarity = new List<FurnaceCardDefinition>[6];

        /// <summary>Creates a catalog.</summary>
        /// <param name="cards">Cards; IDs must be unique.</param>
        /// <exception cref="ArgumentException">The list is null, empty, or has a missing or duplicate card.</exception>
        public FurnaceCardCatalog(IEnumerable<FurnaceCardDefinition> cards)
        {
            if (cards == null)
                throw new ArgumentException("No cards.", nameof(cards));
            for (int index = 0; index < _byRarity.Length; index++)
                _byRarity[index] = new List<FurnaceCardDefinition>();
            foreach (FurnaceCardDefinition card in cards)
            {
                if (card == null)
                    throw new ArgumentException("A card is missing.", nameof(cards));
                if (_byId.ContainsKey(card.Id))
                    throw new ArgumentException("Card ID '" + card.Id + "' is used twice.", nameof(cards));
                _byId.Add(card.Id, card);
                _cards.Add(card);
                _byRarity[(int)card.Rarity].Add(card);
            }

            if (_cards.Count == 0)
                throw new ArgumentException("A card catalog needs at least one card.", nameof(cards));
        }

        /// <summary>Gets every card.</summary>
        public IReadOnlyList<FurnaceCardDefinition> Cards => _cards;

        /// <summary>Gets the cards of one rarity.</summary>
        /// <param name="rarity">Rarity.</param>
        /// <returns>The cards, possibly empty.</returns>
        public IReadOnlyList<FurnaceCardDefinition> OfRarity(FurnaceCardRarity rarity) => _byRarity[(int)rarity];

        /// <summary>Finds a card.</summary>
        /// <param name="id">Card ID.</param>
        /// <param name="card">The card, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out FurnaceCardDefinition card)
        {
            card = null;
            return id != null && _byId.TryGetValue(id, out card);
        }
    }
}
