using System;
using System.Collections.Generic;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Phases 1-4: clock, calibration, judgment, capture, recipes, session loop, combo and Forge Fever.</summary>
    public sealed class FurnaceRhythmCoreTests
    {
        private const FurnaceForgeAction H = FurnaceForgeAction.Heat;
        private const FurnaceForgeAction S = FurnaceForgeAction.Strike;
        private const FurnaceForgeAction T = FurnaceForgeAction.Turn;
        private const FurnaceForgeAction Q = FurnaceForgeAction.Quench;

        // ------------------------------------------------------------------ Phase 1: clock

        [TestCase(60d)]
        [TestCase(92d)]
        [TestCase(120d)]
        [TestCase(180d)]
        public void BeatTimesComeFromElapsedTimeAtAnyTempo(double bpm)
        {
            FurnaceBeatClock clock = new FurnaceBeatClock(bpm, 10d);
            double spb = 60d / bpm;
            Assert.That(clock.TimeOfBeat(0), Is.EqualTo(10d));
            Assert.That(clock.TimeOfBeat(7), Is.EqualTo(10d + 7 * spb).Within(1e-12));
            FurnaceBeatInfo info = clock.Query(10d + 5.25 * spb);
            Assert.That(info.BeatIndex, Is.EqualTo(5));
            Assert.That(info.MeasureIndex, Is.EqualTo(1));
            Assert.That(info.BeatInMeasure, Is.EqualTo(1));
            Assert.That(info.Fraction, Is.EqualTo(0.25d).Within(1e-9));
        }

        [Test]
        public void FiveMinutesOfBeatsShowNoDriftAgainstAccumulatedFrames()
        {
            FurnaceBeatClock clock = new FurnaceBeatClock(116d, 0d);
            long beats = (long)(300d / clock.SecondsPerBeat);
            // The clock multiplies; it never sums. The 5-minute beat is exactly where arithmetic says.
            Assert.That(clock.TimeOfBeat(beats), Is.EqualTo(beats * 60d / 116d).Within(1e-9));
            // Querying with irregular "frames" (stalls included) never skips or repeats a beat index.
            long last = -1;
            double time = 0d;
            Random random = new Random(3);
            while (time < 300d)
            {
                time += random.NextDouble() < 0.02 ? 0.5 : 1d / 60d;
                long beat = clock.Query(time).BeatIndex;
                Assert.That(beat, Is.GreaterThanOrEqualTo(last));
                last = beat;
            }

            Assert.That(clock.Query(300d).BeatIndex, Is.EqualTo((long)Math.Floor(300d / clock.SecondsPerBeat)));
        }

        [Test]
        public void BeatsBeforeTheStartHaveNegativeIndices()
        {
            FurnaceBeatClock clock = new FurnaceBeatClock(120d, 5d);
            FurnaceBeatInfo info = clock.Query(4.9d);
            Assert.That(info.BeatIndex, Is.EqualTo(-1));
            Assert.That(info.MeasureIndex, Is.EqualTo(-1));
            Assert.That(info.BeatInMeasure, Is.EqualTo(3));
        }

        [Test]
        public void ClockRejectsInvalidTempo()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceBeatClock(10d, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceBeatClock(double.NaN, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceBeatClock(120d, double.PositiveInfinity));
        }

        // ------------------------------------------------------------------ Phase 1: calibration

        [Test]
        public void CalibrationUsesTheMedianAndIgnoresAccidentalTaps()
        {
            double[] taps = { 42, 38, 45, 40, 40, -400, 600, 39 };
            Assert.That(FurnaceCalibration.TryEstimate(taps, out int offset, out int used), Is.True);
            Assert.That(offset, Is.EqualTo(40));
            Assert.That(used, Is.EqualTo(6));
        }

        [Test]
        public void CalibrationNeedsEnoughConsistentTaps()
        {
            Assert.That(FurnaceCalibration.TryEstimate(new double[] { 10, 12 }, out _, out _), Is.False);
            Assert.That(FurnaceCalibration.TryEstimate(new double[] { 0, 300, -300, 600, 900 }, out _, out _), Is.False);
            Assert.That(FurnaceCalibration.Clamp(999), Is.EqualTo(FurnaceCalibration.MaxOffsetMs));
        }

        [Test]
        public void PositiveOffsetMeansLatePressesAndIsSubtractedOnce()
        {
            FurnaceTimingJudge judge = new FurnaceTimingJudge(FurnaceTimingWindows.Default, 50);
            // A press 50 ms after the beat is exactly on time for a player whose presses register 50 ms late.
            Assert.That(judge.SignedError(10.050d, 10d), Is.EqualTo(0d).Within(1e-9));
            // Early with a positive offset becomes earlier.
            Assert.That(judge.SignedError(9.97d, 10d), Is.EqualTo(-0.08d).Within(1e-9));
            FurnaceTimingJudge negative = new FurnaceTimingJudge(FurnaceTimingWindows.Default, -50);
            Assert.That(negative.SignedError(9.95d, 10d), Is.EqualTo(0d).Within(1e-9));
        }

        // ------------------------------------------------------------------ Phase 3: judgment boundaries

        [TestCase(0.000, FurnaceTimingJudgment.Perfect)]
        [TestCase(0.079, FurnaceTimingJudgment.Perfect)]
        [TestCase(0.080, FurnaceTimingJudgment.Perfect)]
        [TestCase(0.081, FurnaceTimingJudgment.Good)]
        [TestCase(0.159, FurnaceTimingJudgment.Good)]
        [TestCase(0.160, FurnaceTimingJudgment.Good)]
        [TestCase(0.161, FurnaceTimingJudgment.Miss)]
        public void WindowsAreInclusiveOnBothSides(double error, FurnaceTimingJudgment expected)
        {
            FurnaceTimingWindows windows = FurnaceTimingWindows.Default;
            Assert.That(windows.Judge(error), Is.EqualTo(expected));
            Assert.That(windows.Judge(-error), Is.EqualTo(expected));
        }

        [Test]
        public void BoundariesHoldWithRealClockSubtraction()
        {
            FurnaceTimingJudge judge = new FurnaceTimingJudge(FurnaceTimingWindows.Default, 0);
            double beat = 1234.567d;
            Assert.That(judge.Windows.Judge(judge.SignedError(beat + 0.080d, beat)), Is.EqualTo(FurnaceTimingJudgment.Perfect));
            Assert.That(judge.Windows.Judge(judge.SignedError(beat - 0.160d, beat)), Is.EqualTo(FurnaceTimingJudgment.Good));
            Assert.That(judge.Windows.Judge(judge.SignedError(beat + 0.1601d, beat)), Is.EqualTo(FurnaceTimingJudgment.Miss));
        }

        [TestCase(40, 0.120, FurnaceTimingJudgment.Perfect)]
        [TestCase(-40, 0.120, FurnaceTimingJudgment.Good)]
        [TestCase(40, -0.050, FurnaceTimingJudgment.Good)]
        [TestCase(-40, -0.050, FurnaceTimingJudgment.Perfect)]
        public void CalibrationShiftsEarlyAndLatePressesConsistently(int offsetMs, double rawError, FurnaceTimingJudgment expected)
        {
            FurnaceTimingJudge judge = new FurnaceTimingJudge(FurnaceTimingWindows.Default, offsetMs);
            Assert.That(judge.Windows.Judge(judge.SignedError(50d + rawError, 50d)), Is.EqualTo(expected));
        }

        // ------------------------------------------------------------------ Phase 3: recipes

        [Test]
        public void RecipesRejectBadData()
        {
            Assert.That(FurnaceRhythmRecipe.TryCreate("ok", "Ok", new[] { "Heat", "Strike", "Turn", "Quench" }, 100, out _, out _), Is.True);
            Assert.That(FurnaceRhythmRecipe.TryCreate("bad", "Bad", new[] { "Heat", "Polish", "Turn", "Quench" }, 100, out _, out string unknown), Is.False);
            StringAssert.Contains("Polish", unknown);
            Assert.That(FurnaceRhythmRecipe.TryCreate("short", "Short", new[] { "Heat", "Strike" }, 100, out _, out _), Is.False);
            Assert.That(FurnaceRhythmRecipe.TryCreate("empty", "Empty", new string[0], 100, out _, out _), Is.False);
            Assert.That(FurnaceRhythmRecipe.TryCreate("zero", "Zero", new[] { "Heat", "Strike", "Turn", "Quench" }, 0, out _, out _), Is.False);
            Assert.That(FurnaceRhythmRecipe.TryCreate("Bad Id", "X", new[] { "Heat", "Strike", "Turn", "Quench" }, 10, out _, out _), Is.False);
            Assert.That(FurnaceRhythmRecipe.TryCreate("num", "N", new[] { "0", "1", "2", "3" }, 10, out _, out _), Is.False);
        }

        [Test]
        public void ShippedRulesAreValid()
        {
            FurnaceForgeRules rules = FurnaceDefaultForge.CreateRules();
            Assert.That(rules.Stages.Count, Is.EqualTo(5));
            Assert.That(rules.Stages[4].CueSpeed, Is.EqualTo(3.0d));
            // Tempo is not multiplied by cue speed.
            Assert.That(rules.Stages[4].Bpm, Is.LessThan(rules.Stages[0].Bpm * 1.5d));
            Assert.That(FurnaceDefaultForge.CreateTutorialRules().Stages.Count, Is.EqualTo(1));
        }

        // ------------------------------------------------------------------ Phase 2-3: capture

        private static FurnacePhraseCapture Capture(FurnaceForgeAction[] phrase, int offsetMs = 0, double start = 100d, double spb = 0.5d)
        {
            return new FurnacePhraseCapture(new FurnaceRhythmRecipe("test", "Test", phrase, 100), new FurnaceTimingJudge(FurnaceTimingWindows.Default, offsetMs),
                start, spb, 0.25d);
        }

        [Test]
        public void CorrectTimedPhraseSucceeds()
        {
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q });
            Assert.That(capture.TryRecord(H, 100.00d, out _), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(capture.TryRecord(S, 100.59d, out _), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(capture.TryRecord(T, 100.93d, out _), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(capture.TryRecord(Q, 101.50d, out _), Is.EqualTo(FurnaceCaptureStatus.Credited));
            FurnacePhraseResult result = capture.Finalize(1, 0, 1);
            Assert.That(result.Success, Is.True);
            Assert.That(result.PerfectCount, Is.EqualTo(3));
            Assert.That(result.GoodCount, Is.EqualTo(1));
            Assert.That(result.Positions[1].SignedErrorSeconds, Is.EqualTo(0.09d).Within(1e-9));
        }

        [Test]
        public void PerfectlyTimedWrongActionFailsItsPosition()
        {
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q });
            capture.TryRecord(H, 100.0d, out _);
            capture.TryRecord(T, 100.5d, out _);
            capture.TryRecord(T, 101.0d, out _);
            capture.TryRecord(Q, 101.5d, out _);
            FurnacePhraseResult result = capture.Finalize(1, 0, 1);
            Assert.That(result.Success, Is.False);
            Assert.That(result.Positions[1].Timing, Is.EqualTo(FurnaceTimingJudgment.Perfect));
            Assert.That(result.Positions[1].Outcome, Is.EqualTo(FurnacePositionOutcome.WrongAction));
            Assert.That(result.Failure, Is.EqualTo(FurnacePhraseFailure.WrongAction));
        }

        [Test]
        public void MissingAndLatePositionsReportTheirCause()
        {
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q });
            capture.TryRecord(H, 100.0d, out _);
            capture.TryRecord(S, 100.70d, out _);
            capture.TryRecord(Q, 101.5d, out _);
            FurnacePhraseResult result = capture.Finalize(1, 0, 1);
            Assert.That(result.Positions[1].Outcome, Is.EqualTo(FurnacePositionOutcome.Miss));
            Assert.That(result.Positions[1].HasPress, Is.True);
            Assert.That(result.Positions[2].HasPress, Is.False);
            Assert.That(result.Failure, Is.EqualTo(FurnacePhraseFailure.Timing | FurnacePhraseFailure.MissedBeat));
        }

        [Test]
        public void ExtraAndHeldPressesNeverEarnDoubleCredit()
        {
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q });
            Assert.That(capture.TryRecord(H, 100.0d, out int first), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(capture.TryRecord(S, 100.01d, out _), Is.EqualTo(FurnaceCaptureStatus.Extra));
            Assert.That(capture.TryRecord(H, 100.0d, out _), Is.EqualTo(FurnaceCaptureStatus.Extra));
            Assert.That(first, Is.EqualTo(0));
            Assert.That(capture.PressedAction(0), Is.EqualTo(H));
            Assert.That(capture.ExtraPresses, Is.EqualTo(2));
        }

        [Test]
        public void APressCanReachOnlyOneBeatEvenAtFastTempo()
        {
            // 240 BPM: beats 0.25 s apart, so the 0.25 s capture window is cut to just under half a beat.
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q }, 0, 100d, 0.25d);
            Assert.That(capture.CaptureWindowSeconds, Is.LessThan(0.125d));
            Assert.That(capture.TryRecord(H, 100.125d, out _), Is.EqualTo(FurnaceCaptureStatus.OutOfWindow), "Exactly between two beats reaches neither.");
            Assert.That(capture.TryRecord(H, 100.20d, out int position), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(position, Is.EqualTo(1));
            Assert.That(capture.TryRecord(H, 99.70d, out _), Is.EqualTo(FurnaceCaptureStatus.OutOfWindow));
        }

        [Test]
        public void FinalizedPhrasesNeverChange()
        {
            FurnacePhraseCapture capture = Capture(new[] { H, S, T, Q });
            FurnacePhraseResult first = capture.Finalize(7, 0, 1);
            Assert.That(capture.TryRecord(H, 100d, out _), Is.EqualTo(FurnaceCaptureStatus.Closed));
            Assert.That(capture.Finalize(8, 0, 1), Is.SameAs(first));
            Assert.That(first.MissCount, Is.EqualTo(4));
        }

        // ------------------------------------------------------------------ Phase 2-4: session

        private const double Spb = 0.5d; // 120 BPM

        private static FurnaceForgeRules OneStageRules(FurnaceForgeAction[] phrase, int required, int feverThreshold = 5, int stages = 1)
        {
            List<FurnaceForgeStageRules> list = new List<FurnaceForgeStageRules>();
            for (int index = 0; index < stages; index++)
                list.Add(new FurnaceForgeStageRules(120d, 1d, new FurnaceRhythmRecipe("r" + index, "R", phrase, required),
                    new FurnaceCardRarityTable(new[] { 100d, 0, 0, 0, 0, 0 })));
            return new FurnaceForgeRules(list, FurnaceTimingWindows.Default, 0.25d, 100, 0, feverThreshold, 1.5d, 1d);
        }

        private static FurnaceForgeSession Session(FurnaceForgeRules rules, int offsetMs = 0)
        {
            FurnaceForgeSession session = new FurnaceForgeSession(rules, new FurnaceTimingJudge(rules.Windows, offsetMs), FurnaceShiftScoring.Default,
                "run-00000001");
            session.Start(0d);
            return session;
        }

        // Lead-in 1 s: count-in measure 0 = 1..3 s, command 1 = 3..5 s, response 2 = 5..7 s, command 3 = 7..9 s.
        private static double CommandStart(int phrase) => 1d + (1 + phrase * 2) * 4 * Spb;

        private static void PlayPhrase(FurnaceForgeSession session, int phrase, FurnaceForgeAction[] actions, double error = 0d)
        {
            double start = CommandStart(phrase);
            for (int index = 0; index < 4; index++)
            {
                double time = start + index * Spb + error;
                session.Update(time - 0.01d);
                session.Press(actions[index], time, out _);
            }
        }

        [Test]
        public void SessionWalksCountInCommandResponse()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.CountIn));
            session.Update(2.9d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.CountIn));
            Assert.That(session.Press(H, 2.0d, out _), Is.EqualTo(FurnaceCaptureStatus.OutOfWindow));
            session.Update(3.0d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
            session.Update(5.0d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Response));
            session.Update(7.0d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
        }

        [Test]
        public void EarlyPressOnTheFirstBeatCountsEvenDuringTheCountIn()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            session.Update(2.9d);
            Assert.That(session.Press(H, 2.95d, out int position), Is.EqualTo(FurnaceCaptureStatus.Credited));
            Assert.That(position, Is.EqualTo(0));
            session.Update(3.1d);
            Assert.That(session.Capture.HasPress(0), Is.True);
        }

        [Test]
        public void ResponseInputsAreNeverCarriedIntoTheNextCommand()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            session.Update(6.0d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Response));
            Assert.That(session.Press(H, 6.0d, out _), Is.EqualTo(FurnaceCaptureStatus.OutOfWindow));
            session.Update(7.1d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
            Assert.That(session.Capture.HasPress(0), Is.False);
        }

        [Test]
        public void ProgressIsAppliedOnceAtTheResponseBoundary()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            session.Update(5.3d);
            Assert.That(session.LastPhrase.Success, Is.True);
            Assert.That(session.Workpiece.Progress, Is.EqualTo(0), "Progress waits for the response boundary.");
            session.Update(7.0d);
            Assert.That(session.Workpiece.Progress, Is.EqualTo(100));
            session.Update(7.0d);
            session.Update(6.0d);
            Assert.That(session.Workpiece.Progress, Is.EqualTo(100));
            Assert.That(session.Workpiece.Apply(session.LastPhrase, 100, 0, out _), Is.False, "A phrase result can be applied only once.");
        }

        [Test]
        public void FailedPhraseRetriesWithoutLosingProgress()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            PlayPhrase(session, 1, new[] { H, S, S, Q });
            session.Update(CommandStart(2));
            Assert.That(session.LastPhrase.Success, Is.False);
            Assert.That(session.Workpiece.Progress, Is.EqualTo(100));
            Assert.That(session.Workpiece.FailedPhrases, Is.EqualTo(1));
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
        }

        [Test]
        public void FrameStallRunsEveryBoundaryOnceAndInOrder()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            session.DrainEvents();
            session.Update(19.2d);
            List<FurnaceForgeEvent> events = session.DrainEvents();
            Assert.That(events.FindAll(e => e.Kind == FurnaceForgeEventKind.PhraseResolved).Count, Is.EqualTo(4));
            Assert.That(events.FindAll(e => e.Kind == FurnaceForgeEventKind.PositionMissed).Count, Is.EqualTo(16));
            Assert.That(session.PhraseCount, Is.EqualTo(4));
            Assert.That(session.Workpiece.Progress, Is.Zero);
            session.Update(19.2d);
            Assert.That(session.DrainEvents(), Is.Empty);
        }

        [Test]
        public void WorkpieceCompletesExactlyOnceAndThenIgnoresInput()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 200, 5, 2));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            PlayPhrase(session, 1, new[] { H, S, T, Q });
            session.Update(CommandStart(2));
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.WorkpieceComplete));
            List<FurnaceForgeEvent> events = session.DrainEvents();
            Assert.That(events.FindAll(e => e.Kind == FurnaceForgeEventKind.WorkpieceCompleted).Count, Is.EqualTo(1));
            Assert.That(session.Press(H, CommandStart(2), out _), Is.EqualTo(FurnaceCaptureStatus.Closed));
            session.Update(100d);
            Assert.That(session.DrainEvents(), Is.Empty);
            Assert.That(session.Workpiece.Quality(), Is.EqualTo(FurnaceWorkQuality.Masterwork));

            Assert.That(session.Continue(100d), Is.True);
            Assert.That(session.StageIndex, Is.EqualTo(1));
            Assert.That(session.Workpiece.Progress, Is.Zero);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.CountIn));
            Assert.That(session.Clock.StartTime, Is.EqualTo(101d), "A new workpiece gets a fresh count-in.");
        }

        [Test]
        public void PauseDiscardsTheUnfinishedPhraseAndResumeCountsInAgain()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            session.Update(3.0d);
            session.Press(H, 3.0d, out _);
            int segment = session.Segment;
            Assert.That(session.Pause(3.2d), Is.True);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Paused));
            session.Update(50d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Paused));
            Assert.That(session.PhraseCount, Is.Zero, "The interrupted phrase is not judged.");
            Assert.That(session.Press(H, 50d, out _), Is.EqualTo(FurnaceCaptureStatus.Closed));

            Assert.That(session.Resume(60d), Is.True);
            Assert.That(session.Segment, Is.GreaterThan(segment));
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.CountIn));
            session.Update(61d + 4 * Spb);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
            Assert.That(session.Capture.HasPress(0), Is.False);
        }

        [Test]
        public void RestartClearsRunStateAndNeedsANewRunId()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 300));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            session.Update(8d);
            Assert.Throws<ArgumentException>(() => session.Restart(9d, "run-00000001"));
            session.Restart(9d, "run-00000002");
            Assert.That(session.Score, Is.Zero);
            Assert.That(session.Combo.Combo, Is.Zero);
            Assert.That(session.Workpiece.Progress, Is.Zero);
            Assert.That(session.PhraseCount, Is.Zero);
            Assert.That(session.RunId, Is.EqualTo("run-00000002"));
        }

        [Test]
        public void TutorialDemonstratesBeforeTheFirstCommand()
        {
            FurnaceForgeRules rules = OneStageRules(new[] { H, S, T, Q }, 100);
            FurnaceForgeSession session = new FurnaceForgeSession(rules, new FurnaceTimingJudge(rules.Windows, 0), FurnaceShiftScoring.Default,
                "tutorial-0001", true);
            session.Start(0d);
            session.Update(3.1d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Demonstration));
            Assert.That(session.Press(H, 3.5d, out _), Is.EqualTo(FurnaceCaptureStatus.OutOfWindow));
            session.Update(5.1d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
            session.Update(7.1d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Response), "Command and response keep alternating after the demonstration.");
            session.Update(9.1d);
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.Command));
        }

        // ------------------------------------------------------------------ Phase 4: combo and Fever

        [Test]
        public void FeverStartsAtTheThresholdAndBoostsFromTheNextPhrase()
        {
            FurnaceComboTracker combo = new FurnaceComboTracker(5, 1.5d);
            for (int index = 0; index < 4; index++)
                Assert.That(combo.Apply(true).ProgressMultiplier, Is.EqualTo(1d));
            FurnaceComboStep fifth = combo.Apply(true);
            Assert.That(fifth.FeverActivated, Is.True);
            Assert.That(fifth.ProgressMultiplier, Is.EqualTo(1d), "The threshold phrase earns normal progress.");
            FurnaceComboStep sixth = combo.Apply(true);
            Assert.That(sixth.ProgressMultiplier, Is.EqualTo(1.5d));
            Assert.That(sixth.FeverActivated, Is.False, "Fever activates once.");

            FurnaceComboStep fail = combo.Apply(false);
            Assert.That(fail.FeverEnded, Is.True);
            Assert.That(combo.Combo, Is.Zero);
            Assert.That(combo.BestCombo, Is.EqualTo(6));
            for (int index = 0; index < 4; index++)
                combo.Apply(true);
            Assert.That(combo.Apply(true).FeverActivated, Is.True, "Fever can be reactivated.");
            Assert.That(combo.FeverActivations, Is.EqualTo(2));
        }

        [Test]
        public void FeverProgressIsCappedAtTheRequirement()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 650, 2));
            for (int phrase = 0; phrase < 5; phrase++)
                PlayPhrase(session, phrase, new[] { H, S, T, Q });
            session.Update(CommandStart(5));
            // 100 + 100 (Fever on) + 150 + 150 = 500, then +150 is capped at 650.
            Assert.That(session.Workpiece.Progress, Is.EqualTo(650));
            Assert.That(session.State, Is.EqualTo(FurnaceForgeState.WorkpieceComplete));
        }

        [Test]
        public void FeverIsKeptThroughPauseAndClearedOnRestart()
        {
            FurnaceForgeSession session = Session(OneStageRules(new[] { H, S, T, Q }, 2000, 2));
            PlayPhrase(session, 0, new[] { H, S, T, Q });
            PlayPhrase(session, 1, new[] { H, S, T, Q });
            session.Update(CommandStart(2) - 1d);
            Assert.That(session.Combo.FeverActive, Is.True);
            session.Pause(CommandStart(2) - 0.5d);
            Assert.That(session.Combo.FeverActive, Is.True);
            Assert.That(session.Workpiece.Progress, Is.EqualTo(200), "Pausing applies the finalized phrase.");
            session.Restart(100d, "run-00000009");
            Assert.That(session.Combo.FeverActive, Is.False);
        }

        [Test]
        public void RaceScoringNeverChangesTimingOrProgress()
        {
            FurnaceForgeRules rules = OneStageRules(new[] { H, S, T, Q }, 300);
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            roster.TryGet("kilnspirit", out FurnaceRaceDefinition race);
            FurnaceForgeSession plain = Session(rules);
            FurnaceForgeSession raced = new FurnaceForgeSession(rules, new FurnaceTimingJudge(rules.Windows, 0),
                FurnaceShiftScoring.FromModifiers(FurnaceRaceModifiers.For(race)), "run-00000001");
            raced.Start(0d);
            foreach (FurnaceForgeSession session in new[] { plain, raced })
            {
                PlayPhrase(session, 0, new[] { H, S, T, Q });
                PlayPhrase(session, 1, new[] { H, S, S, Q });
                session.Update(CommandStart(2));
            }

            Assert.That(raced.Workpiece.Progress, Is.EqualTo(plain.Workpiece.Progress));
            Assert.That(raced.PerfectCount, Is.EqualTo(plain.PerfectCount));
            Assert.That(raced.Score, Is.Not.EqualTo(plain.Score), "The race passive changes points.");
        }
    }
}
