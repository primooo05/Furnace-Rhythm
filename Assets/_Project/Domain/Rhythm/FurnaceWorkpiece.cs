using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Progress on one workpiece. Each phrase result is applied at most once (keyed by phrase ID), progress never
    /// exceeds the requirement, and completion happens exactly once; nothing changes a completed workpiece.
    /// </summary>
    public sealed class FurnaceWorkpiece
    {
        private readonly HashSet<long> _applied = new HashSet<long>();

        /// <summary>Starts a workpiece.</summary>
        /// <param name="index">Index in the run, from 0.</param>
        /// <param name="recipe">Rhythm recipe.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is negative.</exception>
        /// <exception cref="ArgumentNullException">The recipe is null.</exception>
        public FurnaceWorkpiece(int index, FurnaceRhythmRecipe recipe)
        {
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index));
            Index = index;
            Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
        }

        /// <summary>Gets the index in the run.</summary>
        public int Index { get; }
        /// <summary>Gets the rhythm recipe.</summary>
        public FurnaceRhythmRecipe Recipe { get; }
        /// <summary>Gets accumulated progress.</summary>
        public int Progress { get; private set; }
        /// <summary>Gets the progress that completes it.</summary>
        public int Required => Recipe.RequiredProgress;
        /// <summary>Gets whether it is complete.</summary>
        public bool IsComplete { get; private set; }
        /// <summary>Gets phrases applied, successful or not.</summary>
        public int PhrasesApplied { get; private set; }
        /// <summary>Gets failed phrases applied.</summary>
        public int FailedPhrases { get; private set; }
        /// <summary>Gets positions judged Perfect across applied phrases.</summary>
        public int PerfectPositions { get; private set; }
        /// <summary>Gets successful positions (Perfect or Good) across applied phrases.</summary>
        public int SuccessfulPositions { get; private set; }

        /// <summary>Applies a finalized phrase.</summary>
        /// <param name="result">The phrase.</param>
        /// <param name="progressOnSuccess">Progress a success adds (already multiplied), not negative.</param>
        /// <param name="penaltyOnFailure">Progress a failure removes, not negative; 0 by default so failures never undo work.</param>
        /// <param name="completedNow">True only on the call that completed the workpiece.</param>
        /// <returns>True when applied; false when this phrase was already applied or the workpiece is complete.</returns>
        /// <exception cref="ArgumentNullException">The result is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An amount is negative.</exception>
        public bool Apply(FurnacePhraseResult result, int progressOnSuccess, int penaltyOnFailure, out bool completedNow)
        {
            completedNow = false;
            if (result == null)
                throw new ArgumentNullException(nameof(result));
            if (progressOnSuccess < 0)
                throw new ArgumentOutOfRangeException(nameof(progressOnSuccess));
            if (penaltyOnFailure < 0)
                throw new ArgumentOutOfRangeException(nameof(penaltyOnFailure));
            if (IsComplete || !_applied.Add(result.PhraseId))
                return false;

            PhrasesApplied++;
            PerfectPositions += result.PerfectCount;
            SuccessfulPositions += result.PerfectCount + result.GoodCount;
            if (result.Success)
            {
                Progress = (int)Math.Min(Required, (long)Progress + progressOnSuccess);
                if (Progress >= Required)
                {
                    IsComplete = true;
                    completedNow = true;
                }
            }
            else
            {
                FailedPhrases++;
                Progress = Math.Max(0, Progress - penaltyOnFailure);
            }

            return true;
        }

        /// <summary>Grades the finished workpiece for the character's record.</summary>
        /// <returns>Masterwork with no failed phrase and every position Perfect; Fine with no failed phrase; otherwise Needs Rework.</returns>
        public FurnaceWorkQuality Quality()
        {
            if (!IsComplete)
                return FurnaceWorkQuality.None;
            if (FailedPhrases > 0)
                return FurnaceWorkQuality.NeedsRework;
            return PerfectPositions == PhrasesApplied * FurnaceRhythmRecipe.PhraseLength ? FurnaceWorkQuality.Masterwork : FurnaceWorkQuality.Fine;
        }
    }
}
