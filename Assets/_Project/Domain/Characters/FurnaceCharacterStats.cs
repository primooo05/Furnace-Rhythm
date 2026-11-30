using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Lifetime progress for one character. Fixed fields cover today's shift; <see cref="Counters"/> holds
    /// named totals for systems that do not exist yet, so adding a stat does not change the save layout.
    /// </summary>
    public sealed class FurnaceCharacterStats
    {
        private readonly Dictionary<string, long> _counters = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>Gets the number of completed shifts.</summary>
        public int TotalSessions { get; private set; }
        /// <summary>Gets the number of workpieces finished without a miss (they count as forged weapons).</summary>
        public int TotalWeaponsForged { get; private set; }
        /// <summary>Gets the number of workpieces finished, including ones that need rework.</summary>
        public int TotalWorkpieces { get; private set; }
        /// <summary>Gets the best workpiece quality ever reached.</summary>
        public FurnaceWorkQuality HighestQuality { get; private set; }
        /// <summary>Gets the best completed shift score.</summary>
        public int BestShiftScore { get; private set; }
        /// <summary>Gets the longest combo reached in a shift.</summary>
        public int HighestCombo { get; private set; }
        /// <summary>Gets named totals reserved for future systems (for example ore mined).</summary>
        public IReadOnlyDictionary<string, long> Counters => _counters;

        /// <summary>Records one finished workpiece.</summary>
        /// <param name="quality">Its quality; <see cref="FurnaceWorkQuality.None"/> is ignored.</param>
        /// <exception cref="ArgumentOutOfRangeException">The quality is undefined.</exception>
        public void RecordWorkpiece(FurnaceWorkQuality quality)
        {
            if (!Enum.IsDefined(typeof(FurnaceWorkQuality), quality))
                throw new ArgumentOutOfRangeException(nameof(quality));
            if (quality == FurnaceWorkQuality.None)
                return;

            TotalWorkpieces = checked(TotalWorkpieces + 1);
            if (quality >= FurnaceWorkQuality.Fine)
                TotalWeaponsForged = checked(TotalWeaponsForged + 1);
            if (quality > HighestQuality)
                HighestQuality = quality;
        }

        /// <summary>Records a completed shift.</summary>
        /// <param name="score">Final score; not negative.</param>
        /// <param name="bestCombo">Longest combo in the shift; not negative.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is negative.</exception>
        public void RecordShift(int score, int bestCombo)
        {
            if (score < 0)
                throw new ArgumentOutOfRangeException(nameof(score));
            if (bestCombo < 0)
                throw new ArgumentOutOfRangeException(nameof(bestCombo));

            TotalSessions = checked(TotalSessions + 1);
            BestShiftScore = Math.Max(BestShiftScore, score);
            HighestCombo = Math.Max(HighestCombo, bestCombo);
        }

        /// <summary>Adds to a named counter.</summary>
        /// <param name="key">Counter name: 1 to 32 lowercase letters, digits, '_' or '-'.</param>
        /// <param name="amount">Positive amount.</param>
        /// <exception cref="ArgumentException">The key is invalid.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The amount is not positive.</exception>
        public void AddToCounter(string key, long amount)
        {
            if (!FurnaceRaceDefinition.IsValidId(key))
                throw new ArgumentException("A counter key must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(key));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            _counters.TryGetValue(key, out long current);
            _counters[key] = checked(current + amount);
        }

        /// <summary>Rebuilds stats from validated save values.</summary>
        /// <param name="sessions">Completed shifts.</param>
        /// <param name="weaponsForged">Forged weapons.</param>
        /// <param name="workpieces">Finished workpieces.</param>
        /// <param name="highestQuality">Best quality.</param>
        /// <param name="bestScore">Best score.</param>
        /// <param name="highestCombo">Longest combo.</param>
        /// <param name="counters">Named counters; invalid entries are skipped.</param>
        /// <returns>Stats with negative values raised to zero and an undefined quality treated as none.</returns>
        public static FurnaceCharacterStats Restore(int sessions, int weaponsForged, int workpieces, int highestQuality, int bestScore,
            int highestCombo, IEnumerable<KeyValuePair<string, long>> counters)
        {
            FurnaceCharacterStats stats = new FurnaceCharacterStats
            {
                TotalSessions = Math.Max(0, sessions),
                TotalWorkpieces = Math.Max(0, workpieces),
                BestShiftScore = Math.Max(0, bestScore),
                HighestCombo = Math.Max(0, highestCombo),
                HighestQuality = Enum.IsDefined(typeof(FurnaceWorkQuality), highestQuality) ? (FurnaceWorkQuality)highestQuality : FurnaceWorkQuality.None,
            };
            stats.TotalWeaponsForged = Math.Min(Math.Max(0, weaponsForged), stats.TotalWorkpieces);

            if (counters != null)
            {
                foreach (KeyValuePair<string, long> counter in counters)
                {
                    if (FurnaceRaceDefinition.IsValidId(counter.Key) && counter.Value > 0 && !stats._counters.ContainsKey(counter.Key))
                        stats._counters.Add(counter.Key, counter.Value);
                }
            }

            return stats;
        }

        /// <summary>Grades a finished workpiece from its phase results.</summary>
        /// <param name="perfect">Perfect phases.</param>
        /// <param name="miss">Missed phases.</param>
        /// <param name="phases">Phases per workpiece.</param>
        /// <returns>The quality.</returns>
        public static FurnaceWorkQuality GradeWorkpiece(int perfect, int miss, int phases)
        {
            if (phases <= 0 || perfect < 0 || miss < 0 || perfect + miss > phases)
                return FurnaceWorkQuality.None;
            if (miss > 0)
                return FurnaceWorkQuality.NeedsRework;
            return perfect == phases ? FurnaceWorkQuality.Masterwork : FurnaceWorkQuality.Fine;
        }
    }
}
