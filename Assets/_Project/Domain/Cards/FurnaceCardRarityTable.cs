using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Reward odds per rarity, in percent. A table must total 100 and contain no negative weight. Selection picks a
    /// rarity first, then a card uniformly within that rarity. Higher rarities can be made likelier; nothing is guaranteed.
    /// </summary>
    public sealed class FurnaceCardRarityTable
    {
        private const double _tolerance = 1e-6;
        private readonly double[] _percent = new double[6];

        /// <summary>Creates a table.</summary>
        /// <param name="percentByRarity">Six percentages, Common to Mythic.</param>
        /// <exception cref="ArgumentException">There are not six values, one is negative or not finite, or they do not total 100.</exception>
        public FurnaceCardRarityTable(IReadOnlyList<double> percentByRarity)
        {
            if (percentByRarity == null || percentByRarity.Count != _percent.Length)
                throw new ArgumentException("A rarity table needs six values, Common to Mythic.", nameof(percentByRarity));
            double total = 0d;
            for (int index = 0; index < _percent.Length; index++)
            {
                double value = percentByRarity[index];
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
                    throw new ArgumentException("Rarity weights must be finite and not negative.", nameof(percentByRarity));
                _percent[index] = value;
                total += value;
            }

            if (Math.Abs(total - 100d) > _tolerance)
                throw new ArgumentException("Rarity weights must total 100% (found " + total + ").", nameof(percentByRarity));
        }

        /// <summary>Gets the chance of a rarity in percent.</summary>
        /// <param name="rarity">Rarity.</param>
        /// <returns>The percentage.</returns>
        public double PercentOf(FurnaceCardRarity rarity) => _percent[(int)rarity];

        /// <summary>Checks that every rarity with a chance has at least one card.</summary>
        /// <param name="catalog">Catalog.</param>
        /// <returns>True when usable with the catalog.</returns>
        public bool IsUsableWith(FurnaceCardCatalog catalog)
        {
            if (catalog == null)
                return false;
            for (int index = 0; index < _percent.Length; index++)
            {
                if (_percent[index] > 0d && catalog.OfRarity((FurnaceCardRarity)index).Count == 0)
                    return false;
            }

            return true;
        }

        /// <summary>Picks a rarity from one random value.</summary>
        /// <param name="roll">A value in [0, 1); out-of-range values are clamped.</param>
        /// <returns>The rarity whose cumulative band contains roll × 100. Zero-weight rarities are never chosen.</returns>
        public FurnaceCardRarity PickRarity(double roll)
        {
            if (double.IsNaN(roll) || roll < 0d)
                roll = 0d;
            double target = Math.Min(roll, 1d - 1e-12) * 100d;
            double cumulative = 0d;
            int last = 0;
            for (int index = 0; index < _percent.Length; index++)
            {
                if (_percent[index] <= 0d)
                    continue;
                last = index;
                cumulative += _percent[index];
                if (target < cumulative)
                    return (FurnaceCardRarity)index;
            }

            return (FurnaceCardRarity)last;
        }

        /// <summary>Picks a card: rarity first, then uniformly within the rarity.</summary>
        /// <param name="catalog">Catalog.</param>
        /// <param name="random">Random source; called twice.</param>
        /// <returns>The card.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="InvalidOperationException">The chosen rarity has no cards.</exception>
        public FurnaceCardDefinition Pick(FurnaceCardCatalog catalog, IFurnaceRandom random)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            FurnaceCardRarity rarity = PickRarity(random.NextDouble());
            IReadOnlyList<FurnaceCardDefinition> pool = catalog.OfRarity(rarity);
            if (pool.Count == 0)
                throw new InvalidOperationException("No " + rarity + " cards exist for this table.");
            double second = random.NextDouble();
            if (double.IsNaN(second) || second < 0d)
                second = 0d;
            int pick = (int)Math.Floor(Math.Min(second, 1d - 1e-12) * pool.Count);
            return pool[Math.Min(pick, pool.Count - 1)];
        }
    }
}
