using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>What happened to one press offered to a <see cref="FurnacePhraseCapture"/>.</summary>
    public enum FurnaceCaptureStatus
    {
        /// <summary>Credited to a position.</summary>
        Credited = 0,
        /// <summary>Its nearest position already holds a press; ignored for credit.</summary>
        Extra = 1,
        /// <summary>Outside every position's capture window (for example during the response); ignored.</summary>
        OutOfWindow = 2,
        /// <summary>The phrase is already finalized; ignored.</summary>
        Closed = 3
    }

    /// <summary>
    /// Records the presses of one command phrase against its four scheduled beats.
    /// <para>
    /// Assignment rules (deterministic): a press goes to the position whose beat is nearest to its calibrated time, ties
    /// going to the earlier beat. It is credited only if within that position's capture window (the smaller of
    /// <see cref="CaptureWindowSeconds"/> and half a beat, so windows never overlap and no press can reach two beats).
    /// The first press credited to a position is final; later presses for it are extras. Presses are processed in the
    /// order offered, so two presses with the same timestamp resolve by arrival order.
    /// </para>
    /// </summary>
    public sealed class FurnacePhraseCapture
    {
        private readonly double[] _beatTimes = new double[FurnaceRhythmRecipe.PhraseLength];
        private readonly bool[] _has = new bool[FurnaceRhythmRecipe.PhraseLength];
        private readonly FurnaceForgeAction[] _actions = new FurnaceForgeAction[FurnaceRhythmRecipe.PhraseLength];
        private readonly double[] _pressTimes = new double[FurnaceRhythmRecipe.PhraseLength];
        private readonly FurnaceTimingJudge _judge;
        private readonly FurnaceRhythmRecipe _recipe;
        private FurnacePhraseResult _result;

        /// <summary>Starts capturing a phrase.</summary>
        /// <param name="recipe">Recipe whose phrase is required.</param>
        /// <param name="judge">Calibration and windows.</param>
        /// <param name="firstBeatTime">Time of the phrase's first beat.</param>
        /// <param name="secondsPerBeat">Beat length.</param>
        /// <param name="captureWindowSeconds">Largest distance from a beat at which a press is still assigned to it (judged Miss beyond the Good window).</param>
        /// <exception cref="ArgumentNullException">The recipe or judge is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A time value is invalid.</exception>
        public FurnacePhraseCapture(FurnaceRhythmRecipe recipe, FurnaceTimingJudge judge, double firstBeatTime, double secondsPerBeat,
            double captureWindowSeconds)
        {
            _recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            _judge = judge ?? throw new ArgumentNullException(nameof(judge));
            if (double.IsNaN(secondsPerBeat) || secondsPerBeat <= 0d)
                throw new ArgumentOutOfRangeException(nameof(secondsPerBeat));
            if (double.IsNaN(captureWindowSeconds) || captureWindowSeconds <= 0d)
                throw new ArgumentOutOfRangeException(nameof(captureWindowSeconds));

            for (int index = 0; index < _beatTimes.Length; index++)
            {
                _beatTimes[index] = firstBeatTime + index * secondsPerBeat;
                _pressTimes[index] = double.NaN;
            }

            // Just under half a beat, so adjacent windows can never both contain the same instant.
            CaptureWindowSeconds = Math.Min(captureWindowSeconds, secondsPerBeat * 0.5d - 1e-6);
        }

        /// <summary>Gets the effective capture window.</summary>
        public double CaptureWindowSeconds { get; }
        /// <summary>Gets the beat time of a position.</summary>
        /// <param name="index">Position.</param>
        /// <returns>The time.</returns>
        public double BeatTime(int index) => _beatTimes[index];
        /// <summary>Gets presses ignored because their position was already filled.</summary>
        public int ExtraPresses { get; private set; }
        /// <summary>Gets whether the phrase is finalized.</summary>
        public bool IsFinalized => _result != null;
        /// <summary>Gets the calibrated time after which no press can be credited.</summary>
        public double ClosesAt => _beatTimes[_beatTimes.Length - 1] + CaptureWindowSeconds;

        /// <summary>Gets whether a position holds a press.</summary>
        /// <param name="index">Position.</param>
        /// <returns>True when pressed.</returns>
        public bool HasPress(int index) => _has[index];

        /// <summary>Gets the pressed action at a position.</summary>
        /// <param name="index">Position.</param>
        /// <returns>The action; meaningful only when pressed.</returns>
        public FurnaceForgeAction PressedAction(int index) => _actions[index];

        /// <summary>Gets the provisional outcome of a pressed position (final once pressed: a credited press never changes).</summary>
        /// <param name="index">Position.</param>
        /// <returns>The outcome.</returns>
        public FurnacePositionOutcome PressedOutcome(int index)
        {
            return MakePosition(index).Outcome;
        }

        /// <summary>Gets the provisional result of one position, including its signed timing error once pressed.</summary>
        /// <param name="index">Position, 0 to 3.</param>
        /// <returns>The position result.</returns>
        public FurnacePositionResult PositionResult(int index)
        {
            return MakePosition(index);
        }

        /// <summary>Gets whether a position's window has closed without a press, which makes it a final Miss.</summary>
        /// <param name="index">Position.</param>
        /// <param name="now">Raw clock time.</param>
        /// <returns>True when missed.</returns>
        public bool IsMissed(int index, double now)
        {
            return !_has[index] && _judge.Calibrate(now) > _beatTimes[index] + CaptureWindowSeconds;
        }

        /// <summary>Offers a press.</summary>
        /// <param name="action">Pressed action.</param>
        /// <param name="pressTime">Raw press time on the audio clock.</param>
        /// <param name="position">The credited position, or −1.</param>
        /// <returns>What happened to the press.</returns>
        public FurnaceCaptureStatus TryRecord(FurnaceForgeAction action, double pressTime, out int position)
        {
            position = -1;
            if (_result != null)
                return FurnaceCaptureStatus.Closed;
            if (!FurnaceForgeActions.IsDefined(action) || double.IsNaN(pressTime) || double.IsInfinity(pressTime))
                return FurnaceCaptureStatus.OutOfWindow;

            double calibrated = _judge.Calibrate(pressTime);
            int nearest = 0;
            double best = double.MaxValue;
            for (int index = 0; index < _beatTimes.Length; index++)
            {
                double distance = Math.Abs(calibrated - _beatTimes[index]);
                if (distance < best)
                {
                    best = distance;
                    nearest = index;
                }
            }

            if (best > CaptureWindowSeconds)
                return FurnaceCaptureStatus.OutOfWindow;
            if (_has[nearest])
            {
                ExtraPresses++;
                return FurnaceCaptureStatus.Extra;
            }

            _has[nearest] = true;
            _actions[nearest] = action;
            _pressTimes[nearest] = pressTime;
            position = nearest;
            return FurnaceCaptureStatus.Credited;
        }

        /// <summary>Finalizes the phrase. Further calls return the same result.</summary>
        /// <param name="phraseId">Unique phrase ID.</param>
        /// <param name="workpieceIndex">Workpiece index.</param>
        /// <param name="attempt">Attempt within the workpiece.</param>
        /// <returns>The result.</returns>
        public FurnacePhraseResult Finalize(long phraseId, int workpieceIndex, int attempt)
        {
            if (_result != null)
                return _result;

            FurnacePositionResult[] positions = new FurnacePositionResult[_beatTimes.Length];
            for (int index = 0; index < positions.Length; index++)
                positions[index] = MakePosition(index);
            _result = new FurnacePhraseResult(phraseId, workpieceIndex, attempt, _recipe.Id, positions, ExtraPresses);
            return _result;
        }

        private FurnacePositionResult MakePosition(int index)
        {
            double error = _has[index] ? _judge.SignedError(_pressTimes[index], _beatTimes[index]) : double.NaN;
            FurnaceTimingJudgment timing = _judge.Windows.Judge(error);
            return new FurnacePositionResult(index, _recipe.Phrase[index], _has[index], _actions[index], _beatTimes[index], _pressTimes[index], error,
                timing);
        }
    }
}
