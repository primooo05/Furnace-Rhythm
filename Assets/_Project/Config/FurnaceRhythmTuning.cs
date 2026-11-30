using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>Editable timing and result durations for a Furnace Rhythm shift.</summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Shift Tuning", fileName = "FurnaceRhythmTuning")]
    public sealed class FurnaceRhythmTuning : ScriptableObject
    {
        [SerializeField, Min(0.6f)] private float beatDurationSeconds = 1.7f;
        [SerializeField, Range(0.4f, 0.9f)] private float targetCenter = 0.68f;
        [SerializeField, Range(0.01f, 0.12f)] private float perfectWindow = 0.045f;
        [SerializeField, Range(0.06f, 0.24f)] private float goodWindow = 0.12f;
        [SerializeField, Min(0.1f)] private float judgmentHoldSeconds = 0.5f;
        [SerializeField, Min(0.2f)] private float orderResultHoldSeconds = 1.1f;
        [Header("Moving target")]
        [Tooltip("When on, each beat places the target band at a new spot in the range below.")]
        [SerializeField] private bool moveTargetEachBeat = true;
        [Tooltip("Earliest target center. Keep it far enough in that the player sees the band before the marker arrives.")]
        [SerializeField, Range(0.2f, 0.9f)] private float minimumTargetCenter = 0.4f;
        [SerializeField, Range(0.2f, 0.9f)] private float maximumTargetCenter = 0.84f;
        [Tooltip("Smallest move between two beats in a row, so the band visibly jumps.")]
        [SerializeField, Range(0f, 0.4f)] private float minimumTargetShift = 0.14f;
        [Tooltip("Chance that a beat sweeps right to left instead of left to right. The range above is measured from where the marker starts.")]
        [SerializeField, Range(0f, 1f)] private float reverseChance = 0.5f;
        [Tooltip("How far the target wanders while the marker sweeps, as a fraction of the track. Zero keeps it still within a beat.")]
        [SerializeField, Range(0f, 0.2f)] private float targetDriftAmplitude = 0.07f;
        [Tooltip("How fast the target wanders, in radians per second. Keep the wander slower than the marker.")]
        [SerializeField, Range(0f, 6f)] private float targetDriftSpeed = 2.4f;
        [Tooltip("Chance that the marker bounces off the far end and sweeps back for a second pass. Struggling players see fewer bounces.")]
        [SerializeField, Range(0f, 1f)] private float bounceChance = 0.35f;
        [Header("Adaptive difficulty")]
        [Tooltip("When on, each workpiece's accuracy tightens or eases the windows and sweep speed for the next one.")]
        [SerializeField] private bool adaptDifficulty = true;
        [Tooltip("How far one flawless (or failed) workpiece moves the skill level, out of 1.")]
        [SerializeField, Range(0.05f, 1f)] private float adaptStep = 0.34f;
        [Tooltip("Window size at the hardest level, as a fraction of the base windows.")]
        [SerializeField, Range(0.3f, 1f)] private float hardestWindowScale = 0.6f;
        [Tooltip("Window size at the easiest level, as a multiple of the base windows.")]
        [SerializeField, Range(1f, 1.8f)] private float easiestWindowScale = 1.35f;
        [Tooltip("Sweep duration at the hardest level, as a fraction of the base duration.")]
        [SerializeField, Range(0.4f, 1f)] private float fastestBeatScale = 0.72f;
        [Tooltip("Sweep duration at the easiest level, as a multiple of the base duration.")]
        [SerializeField, Range(1f, 1.8f)] private float slowestBeatScale = 1.25f;
        [SerializeField] private Sprite hotBilletSprite;

        /// <summary>Gets the duration of each timing sweep in seconds.</summary>
        public float BeatDurationSeconds => beatDurationSeconds;
        /// <summary>Gets the normalized center of the target window.</summary>
        public float TargetCenter => targetCenter;
        /// <summary>Gets the half-width of the Perfect region.</summary>
        public float PerfectWindow => perfectWindow;
        /// <summary>Gets the half-width of the Good region.</summary>
        public float GoodWindow => goodWindow;
        /// <summary>Gets the delay before the next beat begins.</summary>
        public float JudgmentHoldSeconds => judgmentHoldSeconds;
        /// <summary>Gets the delay before the next workpiece begins.</summary>
        public float OrderResultHoldSeconds => orderResultHoldSeconds;
        /// <summary>Gets whether the target band moves to a new spot each beat.</summary>
        public bool MoveTargetEachBeat => moveTargetEachBeat;
        /// <summary>Gets the earliest allowed target center for a moving target.</summary>
        public float MinimumTargetCenter => minimumTargetCenter;
        /// <summary>Gets the latest allowed target center for a moving target.</summary>
        public float MaximumTargetCenter => maximumTargetCenter;
        /// <summary>Gets the smallest move between two beats in a row.</summary>
        public float MinimumTargetShift => minimumTargetShift;
        /// <summary>Gets the chance that a beat sweeps right to left.</summary>
        public float ReverseChance => reverseChance;
        /// <summary>Gets how far the target wanders during a beat.</summary>
        public float TargetDriftAmplitude => targetDriftAmplitude;
        /// <summary>Gets how fast the target wanders, in radians per second.</summary>
        public float TargetDriftSpeed => targetDriftSpeed;
        /// <summary>Gets the chance that the marker bounces and sweeps back.</summary>
        public float BounceChance => bounceChance;
        /// <summary>Gets whether windows and speed adapt to the player after each workpiece.</summary>
        public bool AdaptDifficulty => adaptDifficulty;
        /// <summary>Gets how far one workpiece moves the skill level.</summary>
        public float AdaptStep => adaptStep;
        /// <summary>Gets the window size multiplier at the hardest level.</summary>
        public float HardestWindowScale => hardestWindowScale;
        /// <summary>Gets the window size multiplier at the easiest level.</summary>
        public float EasiestWindowScale => easiestWindowScale;
        /// <summary>Gets the sweep duration multiplier at the hardest level.</summary>
        public float FastestBeatScale => fastestBeatScale;
        /// <summary>Gets the sweep duration multiplier at the easiest level.</summary>
        public float SlowestBeatScale => slowestBeatScale;
        /// <summary>Gets the billet art shown by the presentation layer.</summary>
        public Sprite HotBilletSprite => hotBilletSprite;

        /// <summary>Assigns the billet art to this configuration asset.</summary>
        /// <param name="sprite">Imported sprite displayed by the presentation layer.</param>
        /// <exception cref="ArgumentNullException">The sprite is null.</exception>
        public void SetHotBilletSprite(Sprite sprite)
        {
            if (sprite == null)
                throw new ArgumentNullException(nameof(sprite));

            hotBilletSprite = sprite;
        }
    }
}
