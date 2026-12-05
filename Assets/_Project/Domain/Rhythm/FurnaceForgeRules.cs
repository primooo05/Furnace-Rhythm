using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// One workpiece stage of a run. Tempo and cue speed are separate: <see cref="Bpm"/> is the musical tempo the
    /// judgment uses, while <see cref="CueSpeed"/> only changes how fast the visual cues travel toward their beat.
    /// </summary>
    public sealed class FurnaceForgeStageRules
    {
        /// <summary>Creates a stage.</summary>
        /// <param name="bpm">Tempo.</param>
        /// <param name="cueSpeed">Visual cue speed multiplier, 0.25 to 5.</param>
        /// <param name="recipe">Rhythm recipe.</param>
        /// <param name="cardTable">Reward rarity odds.</param>
        /// <exception cref="ArgumentOutOfRangeException">The tempo or cue speed is out of range.</exception>
        /// <exception cref="ArgumentNullException">The recipe or table is null.</exception>
        public FurnaceForgeStageRules(double bpm, double cueSpeed, FurnaceRhythmRecipe recipe, FurnaceCardRarityTable cardTable)
        {
            if (double.IsNaN(bpm) || bpm < FurnaceBeatClock.MinBpm || bpm > FurnaceBeatClock.MaxBpm)
                throw new ArgumentOutOfRangeException(nameof(bpm));
            if (double.IsNaN(cueSpeed) || cueSpeed < 0.25d || cueSpeed > 5d)
                throw new ArgumentOutOfRangeException(nameof(cueSpeed));
            Bpm = bpm;
            CueSpeed = cueSpeed;
            Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            CardTable = cardTable ?? throw new ArgumentNullException(nameof(cardTable));
        }

        /// <summary>Gets the tempo.</summary>
        public double Bpm { get; }
        /// <summary>Gets the visual cue speed multiplier.</summary>
        public double CueSpeed { get; }
        /// <summary>Gets the rhythm recipe.</summary>
        public FurnaceRhythmRecipe Recipe { get; }
        /// <summary>Gets the reward rarity odds.</summary>
        public FurnaceCardRarityTable CardTable { get; }
    }

    /// <summary>Validated rules for a forging run. All balance values live here, not in views.</summary>
    public sealed class FurnaceForgeRules
    {
        private readonly FurnaceForgeStageRules[] _stages;

        /// <summary>Creates rules.</summary>
        /// <param name="stages">One entry per workpiece, 1 to 10.</param>
        /// <param name="windows">Timing windows.</param>
        /// <param name="captureWindowSeconds">How far from a beat a press is still assigned to it, 0.05 to 0.5 s (capped at half a beat).</param>
        /// <param name="baseProgress">Progress per successful phrase, 1 to 10,000.</param>
        /// <param name="failurePenalty">Progress removed by a failed phrase, 0 or more (0 by default).</param>
        /// <param name="feverThreshold">Consecutive successful phrases that start Forge Fever.</param>
        /// <param name="feverMultiplier">Progress multiplier during Forge Fever.</param>
        /// <param name="leadInSeconds">Delay between starting a segment and its first count-in beat, so audio can be scheduled ahead, 0.1 to 3 s.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceForgeRules(IReadOnlyList<FurnaceForgeStageRules> stages, FurnaceTimingWindows windows, double captureWindowSeconds, int baseProgress,
            int failurePenalty, int feverThreshold, double feverMultiplier, double leadInSeconds)
        {
            if (stages == null || stages.Count < 1 || stages.Count > 10)
                throw new ArgumentException("A run needs 1 to 10 stages.", nameof(stages));
            _stages = new FurnaceForgeStageRules[stages.Count];
            for (int index = 0; index < stages.Count; index++)
                _stages[index] = stages[index] ?? throw new ArgumentException("A stage is missing.", nameof(stages));
            if (double.IsNaN(captureWindowSeconds) || captureWindowSeconds < 0.05d || captureWindowSeconds > 0.5d ||
                captureWindowSeconds < windows.GoodSeconds)
                throw new ArgumentException("The capture window must be 0.05-0.5 s and at least the Good window.", nameof(captureWindowSeconds));
            if (baseProgress < 1 || baseProgress > 10000)
                throw new ArgumentException("Base progress must be 1-10,000.", nameof(baseProgress));
            if (failurePenalty < 0 || failurePenalty > 10000)
                throw new ArgumentException("The failure penalty must be 0-10,000.", nameof(failurePenalty));
            if (double.IsNaN(leadInSeconds) || leadInSeconds < 0.1d || leadInSeconds > 3d)
                throw new ArgumentException("The lead-in must be 0.1-3 s.", nameof(leadInSeconds));
            // Validates the Fever values.
            new FurnaceComboTracker(feverThreshold, feverMultiplier);

            Windows = windows;
            CaptureWindowSeconds = captureWindowSeconds;
            BaseProgress = baseProgress;
            FailurePenalty = failurePenalty;
            FeverThreshold = feverThreshold;
            FeverMultiplier = feverMultiplier;
            LeadInSeconds = leadInSeconds;
        }

        /// <summary>Gets the stages in order.</summary>
        public IReadOnlyList<FurnaceForgeStageRules> Stages => _stages;
        /// <summary>Gets the timing windows.</summary>
        public FurnaceTimingWindows Windows { get; }
        /// <summary>Gets the capture window.</summary>
        public double CaptureWindowSeconds { get; }
        /// <summary>Gets progress per successful phrase.</summary>
        public int BaseProgress { get; }
        /// <summary>Gets progress removed by a failed phrase.</summary>
        public int FailurePenalty { get; }
        /// <summary>Gets the Fever threshold.</summary>
        public int FeverThreshold { get; }
        /// <summary>Gets the Fever multiplier.</summary>
        public double FeverMultiplier { get; }
        /// <summary>Gets the lead-in before a count-in.</summary>
        public double LeadInSeconds { get; }

        /// <summary>Gets progress for a successful phrase with a multiplier, rounded half away from zero.</summary>
        /// <param name="multiplier">Combo step multiplier.</param>
        /// <returns>The progress.</returns>
        public int ProgressFor(double multiplier)
        {
            return (int)Math.Round(BaseProgress * multiplier, MidpointRounding.AwayFromZero);
        }
    }
}
