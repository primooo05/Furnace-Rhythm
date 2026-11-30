using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Read-only values describing the current shift state.</summary>
    public readonly struct FurnaceShiftSnapshot
    {
        internal FurnaceShiftSnapshot(
            FurnaceShiftState state,
            int phaseIndex,
            int orderIndex,
            float progress,
            int score,
            int orderScore,
            int currentStreak,
            int bestStreak,
            int totalPerfect,
            int totalGood,
            int totalMiss,
            FurnaceTimingGrade phaseGrade0,
            FurnaceTimingGrade phaseGrade1,
            FurnaceTimingGrade phaseGrade2,
            FurnaceTimingGrade lastGrade,
            int awardedPoints,
            string lastMessage,
            int orderPerfect,
            int orderGood,
            int orderMiss,
            string orderQuality,
            string shiftRank,
            FurnaceShiftSettings settings,
            float targetCenter,
            float beatDurationSeconds,
            float perfectWindow,
            float goodWindow,
            float skillLevel,
            bool markerReversed,
            bool markerReturning,
            int bounces)
        {
            State = state;
            PhaseIndex = phaseIndex;
            OrderIndex = orderIndex;
            Progress = progress;
            Score = score;
            OrderScore = orderScore;
            CurrentStreak = currentStreak;
            BestStreak = bestStreak;
            TotalPerfect = totalPerfect;
            TotalGood = totalGood;
            TotalMiss = totalMiss;
            PhaseGrade0 = phaseGrade0;
            PhaseGrade1 = phaseGrade1;
            PhaseGrade2 = phaseGrade2;
            LastGrade = lastGrade;
            AwardedPoints = awardedPoints;
            LastMessage = lastMessage;
            OrderPerfect = orderPerfect;
            OrderGood = orderGood;
            OrderMiss = orderMiss;
            OrderQuality = orderQuality;
            ShiftRank = shiftRank;
            Settings = settings;
            TargetCenter = targetCenter;
            BeatDurationSeconds = beatDurationSeconds;
            PerfectWindow = perfectWindow;
            GoodWindow = goodWindow;
            SkillLevel = skillLevel;
            MarkerReversed = markerReversed;
            MarkerReturning = markerReturning;
            Bounces = bounces;
        }

        /// <summary>Gets the current shift state.</summary>
        public FurnaceShiftState State { get; }
        /// <summary>Gets the zero-based Heat, Hammer, or Quench phase index.</summary>
        public int PhaseIndex { get; }
        /// <summary>Gets the zero-based workpiece index.</summary>
        public int OrderIndex { get; }
        /// <summary>Gets the on-screen target center for the current beat (0 is the left end); it equals the settings value unless the target moves.</summary>
        public float TargetCenter { get; }
        /// <summary>Gets whether the current beat sweeps right to left.</summary>
        public bool MarkerReversed { get; }
        /// <summary>Gets whether the marker has bounced and is sweeping back toward where it started.</summary>
        public bool MarkerReturning { get; }
        /// <summary>Gets how many times the marker bounces this beat (0 or 1); each bounce is another pass at the target.</summary>
        public int Bounces { get; }
        /// <summary>Gets the target measured along the sweep, the value <see cref="Progress"/> must reach for a Perfect.</summary>
        public float TravelTarget => MarkerReversed ? 1f - TargetCenter : TargetCenter;
        /// <summary>Gets the marker's on-screen position (0 is the left end).</summary>
        public float MarkerPosition => MarkerReversed ? 1f - Progress : Progress;
        /// <summary>Gets the current sweep duration; it differs from the settings only when difficulty adapts.</summary>
        public float BeatDurationSeconds { get; }
        /// <summary>Gets the current Perfect half-width.</summary>
        public float PerfectWindow { get; }
        /// <summary>Gets the current Good half-width.</summary>
        public float GoodWindow { get; }
        /// <summary>Gets the adaptive skill level from -1 (eased) to 1 (hardest); zero when difficulty does not adapt.</summary>
        public float SkillLevel { get; }
        /// <summary>Gets the marker's position along the sweep from zero (where it started) to one; it runs back down after a bounce.</summary>
        public float Progress { get; }
        /// <summary>Gets the total score for the shift.</summary>
        public int Score { get; }
        /// <summary>Gets the score earned on the current workpiece.</summary>
        public int OrderScore { get; }
        /// <summary>Gets the current consecutive-hit streak.</summary>
        public int CurrentStreak { get; }
        /// <summary>Gets the longest streak in the shift.</summary>
        public int BestStreak { get; }
        /// <summary>Gets the number of Perfect judgments in the shift.</summary>
        public int TotalPerfect { get; }
        /// <summary>Gets the number of Good judgments in the shift.</summary>
        public int TotalGood { get; }
        /// <summary>Gets the number of Miss judgments in the shift.</summary>
        public int TotalMiss { get; }
        /// <summary>Gets the grade recorded for Heat.</summary>
        public FurnaceTimingGrade PhaseGrade0 { get; }
        /// <summary>Gets the grade recorded for Hammer.</summary>
        public FurnaceTimingGrade PhaseGrade1 { get; }
        /// <summary>Gets the grade recorded for Quench.</summary>
        public FurnaceTimingGrade PhaseGrade2 { get; }
        /// <summary>Gets the most recent beat grade.</summary>
        public FurnaceTimingGrade LastGrade { get; }
        /// <summary>Gets the points awarded by the most recent beat.</summary>
        public int AwardedPoints { get; }
        /// <summary>Gets the most recent judgment message.</summary>
        public string LastMessage { get; }
        /// <summary>Gets the Perfect count for the current workpiece.</summary>
        public int OrderPerfect { get; }
        /// <summary>Gets the Good count for the current workpiece.</summary>
        public int OrderGood { get; }
        /// <summary>Gets the Miss count for the current workpiece.</summary>
        public int OrderMiss { get; }
        /// <summary>Gets the quality label for the current workpiece result.</summary>
        public string OrderQuality { get; }
        /// <summary>Gets the rank label for the completed shift.</summary>
        public string ShiftRank { get; }
        /// <summary>Gets the timing settings used to calculate this snapshot.</summary>
        public FurnaceShiftSettings Settings { get; }
    }

}
