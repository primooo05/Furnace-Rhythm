using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>The outcome of one phrase position, combining timing and action correctness.</summary>
    public enum FurnacePositionOutcome
    {
        /// <summary>Correct action, Perfect timing.</summary>
        Perfect = 0,
        /// <summary>Correct action, Good timing.</summary>
        Good = 1,
        /// <summary>No press, or a press outside the Good window.</summary>
        Miss = 2,
        /// <summary>A press within the Good window but with the wrong action. Never counts as a success.</summary>
        WrongAction = 3
    }

    /// <summary>One finalized position of a phrase. Immutable once created.</summary>
    public sealed class FurnacePositionResult
    {
        internal FurnacePositionResult(int index, FurnaceForgeAction required, bool hasPress, FurnaceForgeAction pressed, double beatTime,
            double pressTime, double signedErrorSeconds, FurnaceTimingJudgment timing)
        {
            Index = index;
            Required = required;
            HasPress = hasPress;
            Pressed = pressed;
            BeatTime = beatTime;
            PressTime = pressTime;
            SignedErrorSeconds = signedErrorSeconds;
            Timing = timing;
            ActionCorrect = hasPress && pressed == required;
            if (!hasPress || timing == FurnaceTimingJudgment.Miss)
                Outcome = FurnacePositionOutcome.Miss;
            else if (!ActionCorrect)
                Outcome = FurnacePositionOutcome.WrongAction;
            else
                Outcome = timing == FurnaceTimingJudgment.Perfect ? FurnacePositionOutcome.Perfect : FurnacePositionOutcome.Good;
        }

        /// <summary>Gets the position, 0 to 3.</summary>
        public int Index { get; }
        /// <summary>Gets the required action.</summary>
        public FurnaceForgeAction Required { get; }
        /// <summary>Gets whether a press was credited to this position.</summary>
        public bool HasPress { get; }
        /// <summary>Gets the pressed action; meaningful only when <see cref="HasPress"/>.</summary>
        public FurnaceForgeAction Pressed { get; }
        /// <summary>Gets the scheduled beat time.</summary>
        public double BeatTime { get; }
        /// <summary>Gets the raw press time, or NaN.</summary>
        public double PressTime { get; }
        /// <summary>Gets the calibrated signed error in seconds (negative = early), or NaN without a press. Kept for diagnostics.</summary>
        public double SignedErrorSeconds { get; }
        /// <summary>Gets the timing judgment alone.</summary>
        public FurnaceTimingJudgment Timing { get; }
        /// <summary>Gets whether the pressed action matched.</summary>
        public bool ActionCorrect { get; }
        /// <summary>Gets the combined outcome.</summary>
        public FurnacePositionOutcome Outcome { get; }
        /// <summary>Gets whether this position succeeded: correct action, Perfect or Good.</summary>
        public bool IsSuccess => Outcome == FurnacePositionOutcome.Perfect || Outcome == FurnacePositionOutcome.Good;
    }

    /// <summary>Why a phrase failed, for player feedback. Several may apply.</summary>
    [Flags]
    public enum FurnacePhraseFailure
    {
        /// <summary>The phrase succeeded.</summary>
        None = 0,
        /// <summary>At least one well-timed press used the wrong action.</summary>
        WrongAction = 1,
        /// <summary>At least one press was outside the Good window.</summary>
        Timing = 2,
        /// <summary>At least one position had no press.</summary>
        MissedBeat = 4
    }

    /// <summary>A finalized four-position phrase. Immutable; identified by <see cref="PhraseId"/> so it is applied once.</summary>
    public sealed class FurnacePhraseResult
    {
        private readonly FurnacePositionResult[] _positions;

        internal FurnacePhraseResult(long phraseId, int workpieceIndex, int attempt, string recipeId, FurnacePositionResult[] positions,
            int extraPresses)
        {
            PhraseId = phraseId;
            WorkpieceIndex = workpieceIndex;
            Attempt = attempt;
            RecipeId = recipeId;
            _positions = positions;
            ExtraPresses = extraPresses;

            double errorSum = 0d;
            int timed = 0;
            foreach (FurnacePositionResult position in positions)
            {
                switch (position.Outcome)
                {
                    case FurnacePositionOutcome.Perfect: PerfectCount++; break;
                    case FurnacePositionOutcome.Good: GoodCount++; break;
                    case FurnacePositionOutcome.WrongAction: WrongActionCount++; Failure |= FurnacePhraseFailure.WrongAction; break;
                    default:
                        MissCount++;
                        Failure |= position.HasPress ? FurnacePhraseFailure.Timing : FurnacePhraseFailure.MissedBeat;
                        break;
                }

                if (position.HasPress)
                {
                    errorSum += Math.Abs(position.SignedErrorSeconds);
                    timed++;
                }
            }

            Success = Failure == FurnacePhraseFailure.None;
            MeanAbsoluteErrorSeconds = timed > 0 ? errorSum / timed : double.NaN;
        }

        /// <summary>Gets the unique phrase ID within the session.</summary>
        public long PhraseId { get; }
        /// <summary>Gets the workpiece index, from 0.</summary>
        public int WorkpieceIndex { get; }
        /// <summary>Gets the attempt number within the workpiece, from 1.</summary>
        public int Attempt { get; }
        /// <summary>Gets the rhythm recipe ID.</summary>
        public string RecipeId { get; }
        /// <summary>Gets the four positions.</summary>
        public IReadOnlyList<FurnacePositionResult> Positions => _positions;
        /// <summary>Gets presses that could not be credited (a second press on a filled position).</summary>
        public int ExtraPresses { get; }
        /// <summary>Gets whether every position succeeded.</summary>
        public bool Success { get; }
        /// <summary>Gets why the phrase failed.</summary>
        public FurnacePhraseFailure Failure { get; }
        /// <summary>Gets Perfect positions.</summary>
        public int PerfectCount { get; }
        /// <summary>Gets Good positions.</summary>
        public int GoodCount { get; }
        /// <summary>Gets Miss positions.</summary>
        public int MissCount { get; }
        /// <summary>Gets Wrong Action positions.</summary>
        public int WrongActionCount { get; }
        /// <summary>Gets the mean absolute timing error of credited presses, or NaN without any.</summary>
        public double MeanAbsoluteErrorSeconds { get; }
    }
}
