using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Input latency calibration.
    /// <para>
    /// Sign convention: the offset is how late, in milliseconds, the player's presses arrive compared with the beat they
    /// intend. A positive offset means presses register late (typical of audio output and input latency), so the
    /// judge subtracts it: <c>calibratedPressTime = pressTime − offset</c>. A negative offset means the player habitually
    /// presses early. The offset is applied in exactly one place, <see cref="FurnaceTimingJudge.SignedError"/>.
    /// </para>
    /// </summary>
    public static class FurnaceCalibration
    {
        /// <summary>Largest offset in either direction, in milliseconds.</summary>
        public const int MaxOffsetMs = 250;
        /// <summary>Fewest accepted taps needed to estimate an offset.</summary>
        public const int MinimumSamples = 4;
        /// <summary>Taps further than this from the median are treated as accidental and ignored.</summary>
        public const double OutlierMs = 120d;

        /// <summary>Clamps an offset into the supported range.</summary>
        /// <param name="offsetMs">Raw offset.</param>
        /// <returns>The offset limited to ±<see cref="MaxOffsetMs"/>.</returns>
        public static int Clamp(int offsetMs)
        {
            return Math.Max(-MaxOffsetMs, Math.Min(MaxOffsetMs, offsetMs));
        }

        /// <summary>
        /// Estimates the offset from calibration taps. The median resists accidental taps; taps more than
        /// <see cref="OutlierMs"/> from it are dropped and the median of the rest is the result.
        /// </summary>
        /// <param name="signedErrorsMs">Each tap's raw (uncalibrated) press time minus its nearest reference beat, in milliseconds.</param>
        /// <param name="offsetMs">The rounded, clamped offset.</param>
        /// <param name="acceptedSamples">How many taps were used.</param>
        /// <returns>True when enough consistent taps were found.</returns>
        /// <exception cref="ArgumentNullException">The list is null.</exception>
        public static bool TryEstimate(IReadOnlyList<double> signedErrorsMs, out int offsetMs, out int acceptedSamples)
        {
            if (signedErrorsMs == null)
                throw new ArgumentNullException(nameof(signedErrorsMs));

            offsetMs = 0;
            acceptedSamples = 0;
            List<double> finite = new List<double>();
            foreach (double value in signedErrorsMs)
            {
                if (!double.IsNaN(value) && !double.IsInfinity(value))
                    finite.Add(value);
            }

            if (finite.Count < MinimumSamples)
                return false;

            double median = Median(finite);
            List<double> kept = finite.FindAll(value => Math.Abs(value - median) <= OutlierMs);
            if (kept.Count < MinimumSamples)
                return false;

            acceptedSamples = kept.Count;
            offsetMs = Clamp((int)Math.Round(Median(kept), MidpointRounding.AwayFromZero));
            return true;
        }

        private static double Median(List<double> values)
        {
            List<double> sorted = new List<double>(values);
            sorted.Sort();
            int middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2d;
        }
    }

    /// <summary>Applies calibration and timing windows. The only place a press time is compared with a beat time.</summary>
    public sealed class FurnaceTimingJudge
    {
        /// <summary>Creates a judge.</summary>
        /// <param name="windows">Timing windows.</param>
        /// <param name="inputOffsetMs">Calibration offset; see <see cref="FurnaceCalibration"/> for the sign. Clamped.</param>
        public FurnaceTimingJudge(FurnaceTimingWindows windows, int inputOffsetMs)
        {
            Windows = windows;
            InputOffsetMs = FurnaceCalibration.Clamp(inputOffsetMs);
            OffsetSeconds = InputOffsetMs / 1000d;
        }

        /// <summary>Gets the timing windows.</summary>
        public FurnaceTimingWindows Windows { get; }
        /// <summary>Gets the calibration offset in milliseconds.</summary>
        public int InputOffsetMs { get; }
        /// <summary>Gets the calibration offset in seconds.</summary>
        public double OffsetSeconds { get; }

        /// <summary>Converts a raw press time into calibrated time. Calibration is applied here and nowhere else.</summary>
        /// <param name="pressTime">Raw press time on the audio clock.</param>
        /// <returns>The calibrated time.</returns>
        public double Calibrate(double pressTime)
        {
            return pressTime - OffsetSeconds;
        }

        /// <summary>Gets the signed, calibrated error of a press against a beat.</summary>
        /// <param name="pressTime">Raw press time.</param>
        /// <param name="beatTime">Scheduled beat time.</param>
        /// <returns>Negative when early, positive when late.</returns>
        public double SignedError(double pressTime, double beatTime)
        {
            return Calibrate(pressTime) - beatTime;
        }
    }
}
