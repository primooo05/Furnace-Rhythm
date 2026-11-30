using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Item counts owned by one character, keyed by item ID (materials, weapons, hammers later).
    /// It is intentionally a plain container: the planned Material Inventory system adds rules on top.
    /// </summary>
    public sealed class FurnaceInventory
    {
        /// <summary>Largest number of distinct item IDs one character can hold.</summary>
        public const int MaxDistinctItems = 512;

        private readonly Dictionary<string, long> _items = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>Gets the owned items and counts.</summary>
        public IReadOnlyDictionary<string, long> Items => _items;

        /// <summary>Gets how many of an item are owned.</summary>
        /// <param name="itemId">Item ID.</param>
        /// <returns>The count, or zero.</returns>
        public long CountOf(string itemId)
        {
            return itemId != null && _items.TryGetValue(itemId, out long count) ? count : 0L;
        }

        /// <summary>Adds items.</summary>
        /// <param name="itemId">Item ID: 1 to 32 lowercase letters, digits, '_' or '-'.</param>
        /// <param name="amount">Positive amount.</param>
        /// <exception cref="ArgumentException">The ID is invalid.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The amount is not positive.</exception>
        /// <exception cref="InvalidOperationException">The inventory already holds the maximum number of distinct items.</exception>
        public void Add(string itemId, long amount)
        {
            if (!FurnaceRaceDefinition.IsValidId(itemId))
                throw new ArgumentException("An item ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(itemId));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            if (_items.TryGetValue(itemId, out long current))
            {
                _items[itemId] = checked(current + amount);
                return;
            }

            if (_items.Count >= MaxDistinctItems)
                throw new InvalidOperationException("The inventory is full.");
            _items.Add(itemId, amount);
        }

        /// <summary>Removes items if enough are owned.</summary>
        /// <param name="itemId">Item ID.</param>
        /// <param name="amount">Positive amount.</param>
        /// <returns>True when the items were removed; false when too few are owned.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The amount is not positive.</exception>
        public bool TryRemove(string itemId, long amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            long current = CountOf(itemId);
            if (current < amount)
                return false;

            if (current == amount)
                _items.Remove(itemId);
            else
                _items[itemId] = current - amount;
            return true;
        }
    }
}
