using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// How the forge adapts to the player. After each workpiece the shift moves a skill level between -1
    /// (struggling) and 1 (flawless) by <see cref="Step"/> times the workpiece accuracy, where accuracy is
    /// (Perfect - 2 x Miss) / 3, capped at -1. An all-Good workpiece holds steady, and a workpiece with a
    /// miss never makes the forge harder. A positive level shrinks both timing
    /// windows and speeds the sweep up; a negative one widens and slows them. Points per hit do not change.
    /// </summary>
    public readonly struct FurnaceAdaptiveDifficulty
    {
        /// <summary>Creates validated adaptation limits.</summary>
        /// <param name="step">How far one flawless or failed workpiece moves the skill level, in (0, 1].</param>
        /// <param name="hardestWindowScale">Window size multiplier at skill 1, in (0, 1].</param>
        /// <param name="easiestWindowScale">Window size multiplier at skill -1, at least 1.</param>
        /// <param name="fastestBeatScale">Sweep duration multiplier at skill 1, in (0, 1].</param>
        /// <param name="slowestBeatScale">Sweep duration multiplier at skill -1, at least 1.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is non-finite or outside its valid range.</exception>
        public FurnaceAdaptiveDifficulty(float step, float hardestWindowScale, float easiestWindowScale, float fastestBeatScale, float slowestBeatScale)
        {
            if (!IsFinite(step) || step <= 0f || step > 1f)
                throw new ArgumentOutOfRangeException(nameof(step), "The step must be in (0, 1].");
            if (!IsFinite(hardestWindowScale) || hardestWindowScale <= 0f || hardestWindowScale > 1f)
                throw new ArgumentOutOfRangeException(nameof(hardestWindowScale), "The hardest window scale must be in (0, 1].");
            if (!IsFinite(easiestWindowScale) || easiestWindowScale < 1f)
                throw new ArgumentOutOfRangeException(nameof(easiestWindowScale), "The easiest window scale must be at least 1.");
            if (!IsFinite(fastestBeatScale) || fastestBeatScale <= 0f || fastestBeatScale > 1f)
                throw new ArgumentOutOfRangeException(nameof(fastestBeatScale), "The fastest beat scale must be in (0, 1].");
            if (!IsFinite(slowestBeatScale) || slowestBeatScale < 1f)
                throw new ArgumentOutOfRangeException(nameof(slowestBeatScale), "The slowest beat scale must be at least 1.");

            Step = step;
            HardestWindowScale = hardestWindowScale;
            EasiestWindowScale = easiestWindowScale;
            FastestBeatScale = fastestBeatScale;
            SlowestBeatScale = slowestBeatScale;
        }

        /// <summary>Gets how far one flawless or failed workpiece moves the skill level.</summary>
        public float Step { get; }
        /// <summary>Gets the window size multiplier at skill 1.</summary>
        public float HardestWindowScale { get; }
        /// <summary>Gets the window size multiplier at skill -1.</summary>
        public float EasiestWindowScale { get; }
        /// <summary>Gets the sweep duration multiplier at skill 1.</summary>
        public float FastestBeatScale { get; }
        /// <summary>Gets the sweep duration multiplier at skill -1.</summary>
        public float SlowestBeatScale { get; }

        /// <summary>Gets the window size multiplier for a skill level.</summary>
        /// <param name="skill">Skill level; clamped to [-1, 1].</param>
        /// <returns>The multiplier applied to both timing windows.</returns>
        public float WindowScaleFor(float skill)
        {
            skill = Clamp(skill);
            return skill >= 0f ? Lerp(1f, HardestWindowScale, skill) : Lerp(1f, EasiestWindowScale, -skill);
        }

        /// <summary>Gets the sweep duration multiplier for a skill level.</summary>
        /// <param name="skill">Skill level; clamped to [-1, 1].</param>
        /// <returns>The multiplier applied to the beat duration.</returns>
        public float BeatScaleFor(float skill)
        {
            skill = Clamp(skill);
            return skill >= 0f ? Lerp(1f, FastestBeatScale, skill) : Lerp(1f, SlowestBeatScale, -skill);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        private static float Clamp(float value)
        {
            return float.IsNaN(value) ? 0f : value < -1f ? -1f : value > 1f ? 1f : value;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
