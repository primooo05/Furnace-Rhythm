using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>The validated set of races that can be rolled and looked up by ID.</summary>
    public sealed class FurnaceRaceRoster
    {
        private readonly FurnaceRaceDefinition[] _races;
        private readonly Dictionary<string, FurnaceRaceDefinition> _byId = new Dictionary<string, FurnaceRaceDefinition>(StringComparer.Ordinal);

        /// <summary>Creates a roster.</summary>
        /// <param name="races">Race definitions with unique IDs.</param>
        /// <exception cref="ArgumentNullException">The list or an entry is null.</exception>
        /// <exception cref="ArgumentException">The list is empty, an ID repeats, or no race can be rolled.</exception>
        public FurnaceRaceRoster(IEnumerable<FurnaceRaceDefinition> races)
        {
            if (races == null)
                throw new ArgumentNullException(nameof(races));

            List<FurnaceRaceDefinition> list = new List<FurnaceRaceDefinition>();
            double total = 0d;
            foreach (FurnaceRaceDefinition race in races)
            {
                if (race == null)
                    throw new ArgumentNullException(nameof(races), "A roster entry is null.");
                if (_byId.ContainsKey(race.Id))
                    throw new ArgumentException("Race ID '" + race.Id + "' appears more than once.", nameof(races));

                _byId.Add(race.Id, race);
                list.Add(race);
                total += race.Weight;
            }

            if (list.Count == 0)
                throw new ArgumentException("A roster needs at least one race.", nameof(races));
            if (total <= 0d)
                throw new ArgumentException("At least one race needs a roll weight above zero.", nameof(races));

            _races = list.ToArray();
            TotalWeight = total;
        }

        /// <summary>Gets the races in configured order.</summary>
        public IReadOnlyList<FurnaceRaceDefinition> Races => _races;

        /// <summary>Gets the sum of all roll weights.</summary>
        public double TotalWeight { get; }

        /// <summary>Looks up a race.</summary>
        /// <param name="id">Race ID.</param>
        /// <param name="race">The race, or null.</param>
        /// <returns>True when the ID is in the roster.</returns>
        public bool TryGet(string id, out FurnaceRaceDefinition race)
        {
            race = null;
            return id != null && _byId.TryGetValue(id, out race);
        }

        /// <summary>Gets the probability of rolling a race.</summary>
        /// <param name="id">Race ID.</param>
        /// <returns>A value from zero to one; zero for unknown IDs.</returns>
        public double ChanceOf(string id)
        {
            return TryGet(id, out FurnaceRaceDefinition race) ? race.Weight / TotalWeight : 0d;
        }

        /// <summary>Gets the combined probability of every race in a rarity tier.</summary>
        /// <param name="rarity">The tier.</param>
        /// <returns>A value from zero to one.</returns>
        public double ChanceOf(FurnaceRarity rarity)
        {
            double sum = 0d;
            foreach (FurnaceRaceDefinition race in _races)
            {
                if (race.Rarity == rarity)
                    sum += race.Weight;
            }

            return sum / TotalWeight;
        }
    }
}
