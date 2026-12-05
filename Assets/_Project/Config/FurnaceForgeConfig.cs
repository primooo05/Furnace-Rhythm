using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Data for the command-and-response forge: one entry per workpiece (tempo, cue speed, rhythm recipe and card odds)
    /// plus timing, progress and Forge Fever rules. Rhythm recipes here are action phrases, not material recipes.
    /// Values are validated when mapped to domain rules; an invalid asset is reported and the built-in rules are used.
    /// </summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Forge Config", fileName = "FurnaceForgeConfig")]
    public sealed class FurnaceForgeConfig : ScriptableObject
    {
        /// <summary>One workpiece of the run.</summary>
        [Serializable]
        public sealed class Stage
        {
            [Tooltip("Tempo in beats per minute (40–240).")]
            public float bpm = 100f;
            [Tooltip("How fast cue markers travel. Visual only: it never changes the beat or the timing windows.")]
            public float cueSpeed = 1f;
            [Tooltip("Stable recipe ID, lowercase letters, digits and '_'.")]
            public string recipeId = "recipe";
            public string recipeName = "Recipe";
            [Tooltip("Exactly four actions: Heat, Strike, Turn or Quench.")]
            public string[] phrase = { "Heat", "Strike", "Turn", "Quench" };
            [Tooltip("Progress needed to finish the workpiece.")]
            public int requiredProgress = 300;
            [Tooltip("Card odds in percent for Common, Uncommon, Rare, Epic, Legend, Mythic. Must total 100.")]
            public float[] cardOdds = { 55f, 30f, 10f, 4f, 1f, 0f };
        }

        [Header("Workpieces")]
        [SerializeField] private Stage[] stages = Array.Empty<Stage>();
        [SerializeField] private Stage tutorial = new Stage();

        [Header("Timing")]
        [SerializeField] private float perfectWindowMs = 80f;
        [SerializeField] private float goodWindowMs = 160f;
        [Tooltip("How far from a beat a press can still be credited to it, in seconds.")]
        [SerializeField] private float captureWindowSeconds = 0.25f;
        [SerializeField] private float leadInSeconds = 0.6f;
        [SerializeField] private float tutorialLeadInSeconds = 0.8f;

        [Header("Progress and Forge Fever")]
        [SerializeField] private int baseProgress = 100;
        [SerializeField] private int failurePenalty;
        [SerializeField] private int feverThreshold = 5;
        [SerializeField] private float feverMultiplier = 1.5f;

        /// <summary>Gets the workpieces in order.</summary>
        public Stage[] Stages => stages;

        /// <summary>Gets the tutorial workpiece.</summary>
        public Stage Tutorial => tutorial;

        /// <summary>Gets the Perfect window, in milliseconds either side of the beat.</summary>
        public float PerfectWindowMs => perfectWindowMs;

        /// <summary>Gets the Good window, in milliseconds either side of the beat.</summary>
        public float GoodWindowMs => goodWindowMs;

        /// <summary>Gets the capture window in seconds.</summary>
        public float CaptureWindowSeconds => captureWindowSeconds;

        /// <summary>Gets the silence before the count-in, in seconds.</summary>
        public float LeadInSeconds => leadInSeconds;

        /// <summary>Gets the tutorial's silence before the count-in, in seconds.</summary>
        public float TutorialLeadInSeconds => tutorialLeadInSeconds;

        /// <summary>Gets the progress of a successful phrase.</summary>
        public int BaseProgress => baseProgress;

        /// <summary>Gets the progress removed by a failed phrase.</summary>
        public int FailurePenalty => failurePenalty;

        /// <summary>Gets the consecutive successes that start Forge Fever.</summary>
        public int FeverThreshold => feverThreshold;

        /// <summary>Gets the progress multiplier during Forge Fever.</summary>
        public float FeverMultiplier => feverMultiplier;

        /// <summary>Replaces every value; used by the editor builder to write the shipped defaults.</summary>
        /// <param name="workpieces">Workpieces in order.</param>
        /// <param name="tutorialStage">Tutorial workpiece.</param>
        /// <param name="perfectMs">Perfect window.</param>
        /// <param name="goodMs">Good window.</param>
        /// <param name="capture">Capture window.</param>
        /// <param name="leadIn">Lead-in.</param>
        /// <param name="tutorialLeadIn">Tutorial lead-in.</param>
        /// <param name="progress">Base progress.</param>
        /// <param name="penalty">Failure penalty.</param>
        /// <param name="threshold">Fever threshold.</param>
        /// <param name="multiplier">Fever multiplier.</param>
        public void Set(Stage[] workpieces, Stage tutorialStage, float perfectMs, float goodMs, float capture, float leadIn, float tutorialLeadIn,
            int progress, int penalty, int threshold, float multiplier)
        {
            stages = workpieces ?? Array.Empty<Stage>();
            tutorial = tutorialStage ?? new Stage();
            perfectWindowMs = perfectMs;
            goodWindowMs = goodMs;
            captureWindowSeconds = capture;
            leadInSeconds = leadIn;
            tutorialLeadInSeconds = tutorialLeadIn;
            baseProgress = progress;
            failurePenalty = penalty;
            feverThreshold = threshold;
            feverMultiplier = multiplier;
        }
    }
}
