using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>How a press compares with its beat, by timing alone. Action correctness is judged separately.</summary>
    public enum FurnaceTimingJudgment
    {
        /// <summary>Within the Perfect window.</summary>
        Perfect = 0,
        /// <summary>Within the Good window.</summary>
        Good = 1,
        /// <summary>Outside the Good window, or no press.</summary>
        Miss = 2
    }

    /// <summary>
    /// Timing thresholds, applied to the absolute calibrated error. Boundaries are inclusive: an error of exactly
    /// 80 ms is Perfect and exactly 160 ms is Good. A tolerance of one nanosecond absorbs floating-point noise from
    /// subtracting clock times, so a press written as "beat + 0.080" lands on the boundary it was meant to.
    /// </summary>
    public readonly struct FurnaceTimingWindows
    {
        private const double _tolerance = 1e-9;

        /// <summary>Creates windows.</summary>
        /// <param name="perfectSeconds">Largest Perfect error, above 0.</param>
        /// <param name="goodSeconds">Largest Good error, at least the Perfect window and at most 0.4 s.</param>
        /// <exception cref="ArgumentOutOfRangeException">The windows are invalid.</exception>
        public FurnaceTimingWindows(double perfectSeconds, double goodSeconds)
        {
            if (double.IsNaN(perfectSeconds) || perfectSeconds <= 0d)
                throw new ArgumentOutOfRangeException(nameof(perfectSeconds));
            if (double.IsNaN(goodSeconds) || goodSeconds < perfectSeconds || goodSeconds > 0.4d)
                throw new ArgumentOutOfRangeException(nameof(goodSeconds));
            PerfectSeconds = perfectSeconds;
            GoodSeconds = goodSeconds;
        }

        /// <summary>Gets the roadmap defaults: Perfect ≤ 80 ms, Good ≤ 160 ms.</summary>
        public static FurnaceTimingWindows Default => new FurnaceTimingWindows(0.080d, 0.160d);

        /// <summary>Gets the largest Perfect error in seconds.</summary>
        public double PerfectSeconds { get; }
        /// <summary>Gets the largest Good error in seconds.</summary>
        public double GoodSeconds { get; }

        /// <summary>Judges a signed, calibrated error.</summary>
        /// <param name="signedErrorSeconds">Calibrated press time minus beat time; NaN means no press.</param>
        /// <returns>The judgment, using full precision.</returns>
        public FurnaceTimingJudgment Judge(double signedErrorSeconds)
        {
            if (double.IsNaN(signedErrorSeconds) || double.IsInfinity(signedErrorSeconds))
                return FurnaceTimingJudgment.Miss;
            double error = Math.Abs(signedErrorSeconds);
            if (error <= PerfectSeconds + _tolerance)
                return FurnaceTimingJudgment.Perfect;
            return error <= GoodSeconds + _tolerance ? FurnaceTimingJudgment.Good : FurnaceTimingJudgment.Miss;
        }
    }
}
