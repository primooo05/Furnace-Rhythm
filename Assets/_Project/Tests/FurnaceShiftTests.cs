using System;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Checks shift rules at timing and scoring boundaries without loading Unity.</summary>
    public sealed class FurnaceShiftTests
    {
        /// <summary>Checks that a new shift waits for the first action.</summary>
        [Test]
        public void NewShift_IsReadyWithNoScore()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Ready));
            Assert.That(shift.Snapshot.Score, Is.Zero);
            Assert.That(shift.Snapshot.OrderIndex, Is.Zero);
        }

        /// <summary>Checks that zero elapsed time leaves a ready shift unchanged.</summary>
        [Test]
        public void Advance_WithZeroTime_DoesNotChangeState()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());

            shift.Advance(0f);

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Ready));
            Assert.That(shift.Snapshot.Progress, Is.Zero);
        }

        /// <summary>Checks that negative or non-finite elapsed time is rejected.</summary>
        /// <param name="deltaSeconds">Elapsed time supplied to the domain service.</param>
        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Advance_WithInvalidTime_Throws(float deltaSeconds)
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());

            Assert.Throws<ArgumentOutOfRangeException>(() => shift.Advance(deltaSeconds));
        }

        /// <summary>Checks that a hit at the target center receives a Perfect judgment.</summary>
        [Test]
        public void PressAction_AtTargetCenter_AwardsPerfectPoints()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            shift.PressAction();

            shift.Advance(0.5f);
            shift.PressAction();

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Resolving));
            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Perfect));
            Assert.That(shift.Snapshot.AwardedPoints, Is.EqualTo(100));
        }

        /// <summary>Checks that a hit inside the wider timing band receives a Good judgment.</summary>
        [Test]
        public void PressAction_InsideGoodWindow_AwardsGoodPoints()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            shift.PressAction();

            shift.Advance(0.7f);
            shift.PressAction();

            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Good));
            Assert.That(shift.Snapshot.AwardedPoints, Is.EqualTo(60));
            Assert.That(shift.Snapshot.TotalGood, Is.EqualTo(1));
        }

        /// <summary>Checks that a miss resets the streak and lowers the workpiece quality.</summary>
        [Test]
        public void MissedBeat_ResetsStreakAndRequiresRework()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            shift.PressAction();
            shift.Advance(0.5f);
            shift.PressAction();
            shift.Advance(0.2f);
            shift.Advance(0.8f);
            Assert.That(shift.Snapshot.CurrentStreak, Is.Zero);
            shift.Advance(0.2f);
            shift.Advance(0.5f);
            shift.PressAction();
            shift.Advance(0.2f);

            FurnaceShiftSnapshot result = shift.Snapshot;
            Assert.That(result.State, Is.EqualTo(FurnaceShiftState.OrderResult));
            Assert.That(result.PhaseGrade1, Is.EqualTo(FurnaceTimingGrade.Miss));
            Assert.That(result.OrderMiss, Is.EqualTo(1));
            Assert.That(result.OrderQuality, Is.EqualTo("NEEDS REWORK"));
        }

        /// <summary>Checks that the largest finite frame step resolves safely and cannot exceed the sweep.</summary>
        [Test]
        public void Advance_WithLargestFiniteTime_ResolvesAsOneMiss()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            shift.PressAction();

            shift.Advance(float.MaxValue);

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Resolving));
            Assert.That(shift.Snapshot.TotalMiss, Is.EqualTo(1));
            Assert.That(shift.Snapshot.Progress, Is.EqualTo(1f));
        }

        /// <summary>Checks the maximum score and capped combo bonus across a complete shift.</summary>
        [Test]
        public void PerfectShift_AwardsMaximumCappedComboScore()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            CompletePerfectShift(shift);

            FurnaceShiftSnapshot completed = shift.Snapshot;
            Assert.That(completed.State, Is.EqualTo(FurnaceShiftState.ShiftResult));
            Assert.That(completed.TotalPerfect, Is.EqualTo(15));
            Assert.That(completed.Score, Is.EqualTo(2100));
            Assert.That(completed.BestStreak, Is.EqualTo(15));
        }

        /// <summary>Checks that starting again after results clears the previous run.</summary>
        [Test]
        public void PressAction_AfterShiftResult_StartsFreshShift()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            CompletePerfectShift(shift);

            shift.PressAction();

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Playing));
            Assert.That(shift.Snapshot.Score, Is.Zero);
            Assert.That(shift.Snapshot.BestStreak, Is.Zero);
            Assert.That(shift.Snapshot.OrderIndex, Is.Zero);
        }

        /// <summary>Checks that invalid timing windows are rejected when settings are constructed.</summary>
        /// <param name="beatDuration">Duration of the timing sweep.</param>
        /// <param name="center">Normalized target center.</param>
        /// <param name="perfectWindow">Perfect window half-width.</param>
        /// <param name="goodWindow">Good window half-width.</param>
        [TestCase(0f, 0.5f, 0.1f, 0.25f)]
        [TestCase(1f, 0f, 0.1f, 0.25f)]
        [TestCase(1f, 0.5f, 0.3f, 0.25f)]
        [TestCase(1f, 0.5f, 0.1f, 0.6f)]
        public void Settings_WithInvalidTiming_Throw(float beatDuration, float center, float perfectWindow, float goodWindow)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceShiftSettings(
                beatDuration, center, perfectWindow, goodWindow, 0.2f, 0.3f));
        }

        /// <summary>Checks that a moving target stays in range and moves at least the minimum between beats.</summary>
        [Test]
        public void MovingTarget_StaysInRangeAndMovesEachBeat()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.7f, 0.1f), 7);
            shift.PressAction();
            float previous = shift.Snapshot.TargetCenter;
            for (int beat = 0; beat < 14; beat++)
            {
                Assert.That(previous, Is.InRange(0.3f, 0.7f));
                shift.Advance(1f);
                shift.Advance(0.2f);
                if (shift.Snapshot.State == FurnaceShiftState.OrderResult)
                    shift.Advance(0.3f);

                float next = shift.Snapshot.TargetCenter;
                Assert.That(Math.Abs(next - previous), Is.GreaterThanOrEqualTo(0.1f));
                previous = next;
            }
        }

        /// <summary>Checks that a moving target judges hits against the current beat's target, not the settings center.</summary>
        [Test]
        public void MovingTarget_JudgesAgainstBeatTarget()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.7f, 0f), 3);
            shift.PressAction();
            float target = shift.Snapshot.TargetCenter;

            shift.Advance(target);
            shift.PressAction();

            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Perfect));
            Assert.That(shift.Snapshot.AwardedPoints, Is.EqualTo(100));
        }

        /// <summary>Checks that the same seed produces the same target sequence.</summary>
        [Test]
        public void MovingTarget_SameSeed_RepeatsSequence()
        {
            FurnaceTargetRange range = new FurnaceTargetRange(0.3f, 0.7f, 0.1f);
            FurnaceShift first = new FurnaceShift(CreateSettings(), range, 11);
            FurnaceShift second = new FurnaceShift(CreateSettings(), range, 11);
            first.PressAction();
            second.PressAction();
            for (int beat = 0; beat < 3; beat++)
            {
                Assert.That(second.Snapshot.TargetCenter, Is.EqualTo(first.Snapshot.TargetCenter));
                first.Advance(1f);
                first.Advance(0.2f);
                second.Advance(1f);
                second.Advance(0.2f);
            }
        }

        /// <summary>Checks that the fixed-target shift keeps the settings center.</summary>
        [Test]
        public void FixedTarget_UsesSettingsCenter()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings());
            shift.PressAction();

            Assert.That(shift.Snapshot.TargetCenter, Is.EqualTo(0.5f));
        }

        /// <summary>Checks that a range the Good window cannot fit in, or an invalid range, is rejected.</summary>
        [Test]
        public void MovingTarget_InvalidRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.1f, 0.7f, 0f), 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.8f, 0f), 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceTargetRange(0.6f, 0.4f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceTargetRange(0.3f, 0.5f, 0.3f));
        }

        /// <summary>Checks that a flawless workpiece raises skill, shrinks both windows, and speeds up the sweep.</summary>
        [Test]
        public void Adaptive_FlawlessWorkpiece_TightensAndSpeedsUp()
        {
            FurnaceShift shift = CreateAdaptiveShift();
            shift.PressAction();
            for (int phase = 0; phase < 3; phase++)
                HitTarget(shift);

            FurnaceShiftSnapshot result = shift.Snapshot;
            Assert.That(result.State, Is.EqualTo(FurnaceShiftState.OrderResult));
            Assert.That(result.SkillLevel, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(result.GoodWindow, Is.EqualTo(0.25f * 0.8f).Within(1e-5f));
            Assert.That(result.PerfectWindow, Is.EqualTo(0.1f * 0.8f).Within(1e-5f));
            Assert.That(result.BeatDurationSeconds, Is.EqualTo(0.85f).Within(1e-5f));
        }

        /// <summary>Checks that a failed workpiece lowers skill, widens the windows, and slows the sweep.</summary>
        [Test]
        public void Adaptive_FailedWorkpiece_EasesOff()
        {
            FurnaceShift shift = CreateAdaptiveShift();
            shift.PressAction();
            for (int phase = 0; phase < 3; phase++)
            {
                shift.Advance(1f);
                shift.Advance(0.2f);
            }

            FurnaceShiftSnapshot result = shift.Snapshot;
            Assert.That(result.SkillLevel, Is.EqualTo(-0.5f).Within(1e-5f));
            Assert.That(result.GoodWindow, Is.EqualTo(0.25f * 1.1f).Within(1e-5f));
            Assert.That(result.BeatDurationSeconds, Is.EqualTo(1.1f).Within(1e-5f));
        }

        /// <summary>Checks that an all-Good workpiece leaves the difficulty unchanged and that points stay the same.</summary>
        [Test]
        public void Adaptive_AllGoodWorkpiece_HoldsSteady()
        {
            FurnaceShift shift = CreateAdaptiveShift();
            shift.PressAction();
            for (int phase = 0; phase < 3; phase++)
            {
                shift.Advance(shift.Snapshot.TargetCenter + 0.2f);
                shift.PressAction();
                Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Good));
                shift.Advance(0.2f);
            }

            Assert.That(shift.Snapshot.SkillLevel, Is.Zero);
            Assert.That(shift.Snapshot.Score, Is.EqualTo(60 + 70 + 80));
        }

        /// <summary>Checks that skill is capped and that a new shift starts from the base difficulty.</summary>
        [Test]
        public void Adaptive_SkillIsCappedAndResetsOnRestart()
        {
            FurnaceShift shift = CreateAdaptiveShift();
            shift.PressAction();
            for (int order = 0; order < 5; order++)
            {
                for (int phase = 0; phase < 3; phase++)
                    HitTarget(shift);
                Assert.That(shift.Snapshot.SkillLevel, Is.LessThanOrEqualTo(1f));
                shift.Advance(0.3f);
            }

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.ShiftResult));
            Assert.That(shift.Snapshot.SkillLevel, Is.EqualTo(1f));
            Assert.That(shift.Snapshot.Score, Is.EqualTo(2100));

            shift.PressAction();
            Assert.That(shift.Snapshot.SkillLevel, Is.Zero);
            Assert.That(shift.Snapshot.GoodWindow, Is.EqualTo(0.25f));
            Assert.That(shift.Snapshot.BeatDurationSeconds, Is.EqualTo(1f));
        }

        /// <summary>Checks that a workpiece with one miss never raises the difficulty, even with two Perfects.</summary>
        [Test]
        public void Adaptive_WorkpieceWithMiss_DoesNotTighten()
        {
            FurnaceShift shift = CreateAdaptiveShift();
            shift.PressAction();
            HitTarget(shift);
            shift.Advance(1f);
            shift.Advance(0.2f);
            HitTarget(shift);

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.OrderResult));
            Assert.That(shift.Snapshot.SkillLevel, Is.Zero);
        }

        /// <summary>Checks that reversed beats mirror the band on screen and are judged along the sweep.</summary>
        [Test]
        public void ReversedSweep_MirrorsTargetAndJudgesAlongTravel()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 1f), 9);
            shift.PressAction();
            FurnaceShiftSnapshot beat = shift.Snapshot;
            Assert.That(beat.MarkerReversed, Is.True);
            Assert.That(beat.TargetCenter, Is.EqualTo(1f - beat.TravelTarget).Within(1e-6f));
            Assert.That(beat.TravelTarget, Is.InRange(0.3f, 0.6f));
            Assert.That(beat.MarkerPosition, Is.EqualTo(1f));

            shift.Advance(beat.TravelTarget);
            shift.PressAction();

            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Perfect));
        }

        /// <summary>Checks that a half reverse chance produces both directions over a shift.</summary>
        [Test]
        public void ReversedSweep_HalfChance_UsesBothDirections()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 0.5f), 21);
            shift.PressAction();
            int reversed = 0;
            for (int beat = 0; beat < 15; beat++)
            {
                if (shift.Snapshot.MarkerReversed)
                    reversed++;
                HitTarget(shift);
                if (shift.Snapshot.State == FurnaceShiftState.OrderResult)
                    shift.Advance(0.3f);
            }

            Assert.That(reversed, Is.InRange(1, 14));
        }

        /// <summary>Checks that a drifting target moves during a beat, stays inside the sweep, and is judged where it is.</summary>
        [Test]
        public void DriftingTarget_MovesWithinBeatAndJudgesCurrentSpot()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 0f, 0.05f, 3f), 4);
            shift.PressAction();
            float start = shift.Snapshot.TravelTarget;
            float moved = 0f;
            for (int step = 0; step < 3; step++)
            {
                shift.Advance(0.05f);
                float now = shift.Snapshot.TravelTarget;
                moved = Math.Max(moved, Math.Abs(now - start));
                Assert.That(now - shift.Snapshot.GoodWindow, Is.GreaterThanOrEqualTo(0f));
                Assert.That(now + shift.Snapshot.GoodWindow, Is.LessThan(1f));
            }

            Assert.That(moved, Is.GreaterThan(0.001f));

            // Step until the marker sits on the drifting target, then press.
            float travelled = 0.15f;
            while (travelled < 1f && shift.Snapshot.Progress < shift.Snapshot.TravelTarget - 0.002f)
            {
                shift.Advance(0.001f);
                travelled += 0.001f;
            }

            shift.PressAction();
            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Perfect));
        }

        /// <summary>Checks that a bouncing marker folds back after the far end and can still score on the return pass.</summary>
        [Test]
        public void Bounce_MissedOutboundPass_CanScoreOnReturn()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 0f, 0f, 0f, 1f), 2);
            shift.PressAction();
            float target = shift.Snapshot.TravelTarget;
            Assert.That(shift.Snapshot.Bounces, Is.EqualTo(1));

            // Past the window on the way out: still playing, because the marker comes back.
            shift.Advance(target + 0.3f);
            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Playing));
            Assert.That(shift.Snapshot.MarkerReturning, Is.False);

            // Bounce off the far end and come back to the target.
            shift.Advance(1f - (target + 0.3f) + (1f - target));
            Assert.That(shift.Snapshot.MarkerReturning, Is.True);
            Assert.That(shift.Snapshot.Progress, Is.EqualTo(target).Within(1e-4f));
            shift.PressAction();

            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Perfect));
        }

        /// <summary>Checks that a bouncing beat auto-misses only after the return pass leaves the window.</summary>
        [Test]
        public void Bounce_NoPress_MissesAfterReturnPass()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 0f, 0f, 0f, 1f), 2);
            shift.PressAction();
            float target = shift.Snapshot.TravelTarget;
            float returnEdge = 2f - (target - 0.25f);

            shift.Advance(returnEdge - 0.01f);
            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Playing));
            shift.Advance(0.02f);

            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.Resolving));
            Assert.That(shift.Snapshot.LastGrade, Is.EqualTo(FurnaceTimingGrade.Miss));
        }

        /// <summary>Checks that a struggling player gets no bounces even at full bounce chance.</summary>
        [Test]
        public void Bounce_LowestSkill_DisablesBounces()
        {
            FurnaceShift shift = new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.6f, 0f, 0f, 0f, 0f, 1f),
                new FurnaceAdaptiveDifficulty(1f, 0.6f, 1.2f, 0.7f, 1.2f), 2);
            shift.PressAction();
            for (int phase = 0; phase < 3; phase++)
            {
                shift.Advance(5f);
                shift.Advance(0.2f);
            }

            shift.Advance(0.3f);
            Assert.That(shift.Snapshot.SkillLevel, Is.EqualTo(-1f));
            Assert.That(shift.Snapshot.Bounces, Is.Zero);
        }

        /// <summary>Checks that invalid adaptation limits are rejected.</summary>
        [Test]
        public void Adaptive_InvalidLimits_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceAdaptiveDifficulty(0f, 0.6f, 1.2f, 0.7f, 1.2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceAdaptiveDifficulty(0.5f, 1.2f, 1.2f, 0.7f, 1.2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceAdaptiveDifficulty(0.5f, 0.6f, 0.9f, 0.7f, 1.2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceAdaptiveDifficulty(0.5f, 0.6f, 1.2f, 0f, 1.2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.7f, 0f),
                new FurnaceAdaptiveDifficulty(0.5f, 0.6f, 1.8f, 0.7f, 1.2f), 1));
        }

        private static FurnaceShift CreateAdaptiveShift()
        {
            return new FurnaceShift(CreateSettings(), new FurnaceTargetRange(0.3f, 0.7f, 0f), new FurnaceAdaptiveDifficulty(0.5f, 0.6f, 1.2f, 0.7f, 1.2f), 5);
        }

        private static void HitTarget(FurnaceShift shift)
        {
            shift.Advance(shift.Snapshot.TravelTarget * shift.Snapshot.BeatDurationSeconds);
            shift.PressAction();
            shift.Advance(0.2f);
        }

        private static FurnaceShiftSettings CreateSettings()
        {
            return new FurnaceShiftSettings(1f, 0.5f, 0.1f, 0.25f, 0.2f, 0.3f);
        }

        private static void CompletePerfectShift(FurnaceShift shift)
        {
            shift.PressAction();
            for (int order = 0; order < 5; order++)
            {
                for (int phase = 0; phase < 3; phase++)
                {
                    shift.Advance(0.5f);
                    shift.PressAction();
                    shift.Advance(0.2f);
                }

                shift.Advance(0.3f);
            }
        }
    }
}
