using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Picks a race by weight. It knows nothing about the reveal animation, which only displays the result.</summary>
    public static class FurnaceRaceRoller
    {
        /// <summary>Rolls one race.</summary>
        /// <param name="roster">Races to pick from.</param>
        /// <param name="random">Random source.</param>
        /// <returns>The rolled race. Races with zero weight are never returned.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static FurnaceRaceDefinition Roll(FurnaceRaceRoster roster, IFurnaceRandom random)
        {
            if (roster == null)
                throw new ArgumentNullException(nameof(roster));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            double sample = random.NextDouble();
            // A misbehaving source must not push the pick outside the table.
            if (double.IsNaN(sample) || sample < 0d)
                sample = 0d;
            if (sample >= 1d)
                sample = 0.999999999d;

            return Pick(roster, sample * roster.TotalWeight);
        }

        /// <summary>Maps a point on the cumulative weight line to a race. Public so the table can be tested exactly.</summary>
        /// <param name="roster">Races to pick from.</param>
        /// <param name="point">A value from zero up to the roster's total weight.</param>
        /// <returns>The race whose weight band contains the point.</returns>
        /// <exception cref="ArgumentNullException">The roster is null.</exception>
        public static FurnaceRaceDefinition Pick(FurnaceRaceRoster roster, double point)
        {
            if (roster == null)
                throw new ArgumentNullException(nameof(roster));

            double cumulative = 0d;
            FurnaceRaceDefinition last = null;
            foreach (FurnaceRaceDefinition race in roster.Races)
            {
                if (race.Weight <= 0f)
                    continue;

                cumulative += race.Weight;
                last = race;
                if (point < cumulative)
                    return race;
            }

            return last;
        }
    }
}
