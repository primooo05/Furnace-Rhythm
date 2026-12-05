using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// A character's long-term growth: forge experience and the forge rank it earns. Experience only comes from
    /// completed shifts today; later systems (orders, crafting) add to it through <see cref="AddExperience"/>.
    /// It holds no currency and unlocks nothing yet.
    /// </summary>
    public sealed class FurnaceCharacterProgression
    {
        /// <summary>Highest forge rank.</summary>
        public const int MaxRank = 50;
        /// <summary>Experience between rank 1 and rank 2; each later rank costs this much more than the one before.</summary>
        public const long ExperienceStep = 250L;
        /// <summary>Score points per experience point earned from a shift.</summary>
        public const int ScorePerExperience = 10;
        /// <summary>Experience for finishing any shift, however it went.</summary>
        public const long ShiftCompletionExperience = 10L;

        /// <summary>Gets the total forge experience.</summary>
        public long Experience { get; private set; }

        /// <summary>Gets the forge rank, from 1 to <see cref="MaxRank"/>.</summary>
        public int Rank => RankFor(Experience);

        /// <summary>Gets the experience gained since the current rank was reached.</summary>
        public long ExperienceIntoRank => Experience - ExperienceForRank(Rank);

        /// <summary>Gets the experience needed to go from the current rank to the next; zero at the top rank.</summary>
        public long ExperienceToNextRank => Rank >= MaxRank ? 0L : ExperienceForRank(Rank + 1) - ExperienceForRank(Rank);

        /// <summary>Adds experience.</summary>
        /// <param name="amount">Experience to add; not negative.</param>
        /// <returns>The number of ranks gained.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The amount is negative.</exception>
        public int AddExperience(long amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            int before = Rank;
            Experience = amount > long.MaxValue - Experience ? long.MaxValue : Experience + amount;
            return Rank - before;
        }

        /// <summary>Gets the experience a completed shift is worth.</summary>
        /// <param name="score">Final shift score; negative counts as zero.</param>
        /// <returns>A completion bonus plus one point per <see cref="ScorePerExperience"/> score.</returns>
        public static long ExperienceForShift(int score)
        {
            return ShiftCompletionExperience + Math.Max(0, score) / ScorePerExperience;
        }

        /// <summary>Gets the total experience at which a rank is reached.</summary>
        /// <param name="rank">Rank; clamped to 1..<see cref="MaxRank"/>.</param>
        /// <returns>Step × (rank − 1) × rank / 2, so rank 2 needs 250, rank 3 needs 750, rank 4 needs 1,500.</returns>
        public static long ExperienceForRank(int rank)
        {
            long r = Math.Max(1, Math.Min(MaxRank, rank));
            return ExperienceStep * (r - 1) * r / 2;
        }

        /// <summary>Gets the rank reached with an amount of experience.</summary>
        /// <param name="experience">Total experience.</param>
        /// <returns>The rank.</returns>
        public static int RankFor(long experience)
        {
            int rank = 1;
            while (rank < MaxRank && experience >= ExperienceForRank(rank + 1))
                rank++;
            return rank;
        }

        /// <summary>Rebuilds progression from a saved value.</summary>
        /// <param name="experience">Saved experience; negative becomes zero.</param>
        /// <returns>The progression.</returns>
        public static FurnaceCharacterProgression Restore(long experience)
        {
            return new FurnaceCharacterProgression { Experience = Math.Max(0L, experience) };
        }
    }
}
