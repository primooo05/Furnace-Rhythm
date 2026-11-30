using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The span a moving target may land in. When a shift uses one, each beat places the target center
    /// somewhere in this span, measured along the sweep from where the marker starts, and may reverse the
    /// sweep so the marker runs right to left. The player has to read the track every time. The window sizes and
    /// scoring stay the same.
    /// </summary>
    public readonly struct FurnaceTargetRange
    {
        /// <summary>Creates a validated target range.</summary>
        /// <param name="minimumCenter">Earliest allowed target center, between zero and one.</param>
        /// <param name="maximumCenter">Latest allowed target center, at least the minimum.</param>
        /// <param name="minimumShift">Smallest move between two beats in a row; zero allows repeats.</param>
        /// <param name="reverseChance">Chance, from 0 to 1, that a beat sweeps right to left instead of left to right.</param>
        /// <param name="driftAmplitude">How far, as a fraction of the sweep (0 to 0.3), the target wanders while the marker moves.</param>
        /// <param name="driftSpeed">Angular speed of that wander in radians per second (0 to 20).</param>
        /// <param name="bounceChance">Chance, from 0 to 1, that the marker bounces off the far end and sweeps back, giving a second pass at the target.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is non-finite or outside its valid range.</exception>
        public FurnaceTargetRange(float minimumCenter, float maximumCenter, float minimumShift, float reverseChance = 0f,
            float driftAmplitude = 0f, float driftSpeed = 0f, float bounceChance = 0f)
        {
            if (!IsFinite(bounceChance) || bounceChance < 0f || bounceChance > 1f)
                throw new ArgumentOutOfRangeException(nameof(bounceChance), "The bounce chance must be between zero and one.");
            if (!IsFinite(driftAmplitude) || driftAmplitude < 0f || driftAmplitude > 0.3f)
                throw new ArgumentOutOfRangeException(nameof(driftAmplitude), "The drift amplitude must be between 0 and 0.3.");
            if (!IsFinite(driftSpeed) || driftSpeed < 0f || driftSpeed > 20f)
                throw new ArgumentOutOfRangeException(nameof(driftSpeed), "The drift speed must be between 0 and 20.");
            if (!IsFinite(reverseChance) || reverseChance < 0f || reverseChance > 1f)
                throw new ArgumentOutOfRangeException(nameof(reverseChance), "The reverse chance must be between zero and one.");
            if (!IsFinite(minimumCenter) || minimumCenter <= 0f || minimumCenter >= 1f)
                throw new ArgumentOutOfRangeException(nameof(minimumCenter), "The minimum center must be between zero and one.");
            if (!IsFinite(maximumCenter) || maximumCenter < minimumCenter || maximumCenter >= 1f)
                throw new ArgumentOutOfRangeException(nameof(maximumCenter), "The maximum center must be at least the minimum and below one.");
            if (!IsFinite(minimumShift) || minimumShift < 0f || minimumShift > maximumCenter - minimumCenter)
                throw new ArgumentOutOfRangeException(nameof(minimumShift), "The minimum shift must fit within the range.");

            MinimumCenter = minimumCenter;
            MaximumCenter = maximumCenter;
            MinimumShift = minimumShift;
            ReverseChance = reverseChance;
            DriftAmplitude = driftAmplitude;
            DriftSpeed = driftSpeed;
            BounceChance = bounceChance;
        }

        /// <summary>Gets the chance that the marker bounces off the far end and sweeps back.</summary>
        public float BounceChance { get; }

        /// <summary>Gets how far the target wanders during a beat, as a fraction of the sweep.</summary>
        public float DriftAmplitude { get; }
        /// <summary>Gets the angular speed of the target's wander in radians per second.</summary>
        public float DriftSpeed { get; }

        /// <summary>Gets the chance that a beat sweeps right to left.</summary>
        public float ReverseChance { get; }
        /// <summary>Gets the earliest allowed target center, measured along the sweep from where the marker starts.</summary>
        public float MinimumCenter { get; }
        /// <summary>Gets the latest allowed target center.</summary>
        public float MaximumCenter { get; }
        /// <summary>Gets the smallest move between two beats in a row.</summary>
        public float MinimumShift { get; }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
