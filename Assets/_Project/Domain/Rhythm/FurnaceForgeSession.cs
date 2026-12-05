using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>Explicit states of a forging session.</summary>
    public enum FurnaceForgeState
    {
        /// <summary>Created, not started.</summary>
        Idle = 0,
        /// <summary>Four-beat count-in before play; input ignored.</summary>
        CountIn = 1,
        /// <summary>Tutorial only: the forge demonstrates the phrase; input ignored.</summary>
        Demonstration = 2,
        /// <summary>The player's four-beat command turn; input credited.</summary>
        Command = 3,
        /// <summary>The forge's four-beat response; input acknowledged but never credited.</summary>
        Response = 4,
        /// <summary>Paused; nothing advances.</summary>
        Paused = 5,
        /// <summary>A workpiece finished; waiting for the reward to be acknowledged.</summary>
        WorkpieceComplete = 6,
        /// <summary>Every workpiece is finished.</summary>
        Finished = 7
    }

    /// <summary>Kinds of <see cref="FurnaceForgeEvent"/>.</summary>
    public enum FurnaceForgeEventKind
    {
        /// <summary>The state changed.</summary>
        StateChanged = 0,
        /// <summary>A press was credited to a position (final timing and action outcome known).</summary>
        PositionPressed = 1,
        /// <summary>A position's window closed with no press.</summary>
        PositionMissed = 2,
        /// <summary>A phrase was finalized.</summary>
        PhraseResolved = 3,
        /// <summary>A phrase's progress was applied at the response boundary.</summary>
        ProgressApplied = 4,
        /// <summary>Forge Fever started.</summary>
        FeverActivated = 5,
        /// <summary>Forge Fever ended.</summary>
        FeverEnded = 6,
        /// <summary>A workpiece completed (exactly once per workpiece).</summary>
        WorkpieceCompleted = 7,
        /// <summary>The run finished.</summary>
        RunFinished = 8
    }

    /// <summary>Something that happened inside the session, in order. Each event is produced exactly once.</summary>
    public sealed class FurnaceForgeEvent
    {
        internal FurnaceForgeEvent(FurnaceForgeEventKind kind, int segment, int position = -1, FurnacePositionOutcome outcome = FurnacePositionOutcome.Miss,
            FurnaceForgeAction action = FurnaceForgeAction.Heat, FurnacePhraseResult phrase = null, int amount = 0)
        {
            Kind = kind;
            Segment = segment;
            Position = position;
            Outcome = outcome;
            Action = action;
            Phrase = phrase;
            Amount = amount;
        }

        /// <summary>Gets the kind.</summary>
        public FurnaceForgeEventKind Kind { get; }
        /// <summary>Gets the timeline segment it belongs to.</summary>
        public int Segment { get; }
        /// <summary>Gets the phrase position, or −1.</summary>
        public int Position { get; }
        /// <summary>Gets the position outcome for press and miss events.</summary>
        public FurnacePositionOutcome Outcome { get; }
        /// <summary>Gets the pressed action for press events.</summary>
        public FurnaceForgeAction Action { get; }
        /// <summary>Gets the phrase for phrase and progress events.</summary>
        public FurnacePhraseResult Phrase { get; }
        /// <summary>Gets the progress applied, or the workpiece index for completion events.</summary>
        public int Amount { get; }
    }

    /// <summary>
    /// The authoritative four-beat command-and-response loop for one run. It is driven only by clock time passed in by
    /// the caller (the audio DSP clock in the game, any number in tests), never by frame deltas.
    /// <para>
    /// Timeline of a segment: measure 0 is the count-in; then command and response measures alternate (in the tutorial,
    /// measure 1 is a demonstration first). A phrase is finalized when its last capture window closes, early in the
    /// response; its progress is applied at the end of that response, the deterministic boundary. Measures are
    /// processed one at a time, so a long frame stall still runs every boundary in order, exactly once.
    /// </para>
    /// <para>
    /// A segment starts at <c>Start</c>, <c>Resume</c> and each new workpiece. Each gets a new <see cref="Segment"/> ID;
    /// anything scheduled for an older segment (audio, effects) is stale and must be dropped.
    /// </para>
    /// </summary>
    public sealed class FurnaceForgeSession
    {
        private readonly FurnaceForgeRules _rules;
        private FurnaceTimingJudge _judge;
        private readonly FurnaceShiftScoring _scoring;
        private readonly bool _demonstrate;
        private readonly FurnaceComboTracker _combo;
        private readonly List<FurnaceForgeEvent> _events = new List<FurnaceForgeEvent>();
        private readonly List<FurnaceWorkpiece> _completed = new List<FurnaceWorkpiece>();
        private readonly bool[] _missReported = new bool[FurnaceRhythmRecipe.PhraseLength];

        private FurnaceBeatClock _clock;
        private long _processedMeasure;
        private long _commandMeasure;
        private long _firstCommandMeasure = 1;
        private FurnacePhraseCapture _capture;
        private FurnacePhraseCapture _nextCapture;
        private long _nextCaptureMeasure;
        private FurnacePhraseResult _pending;
        private double _pendingMultiplier = 1d;
        private long _nextPhraseId = 1;
        private int _positionStreak;
        private int _shieldsLeft;
        private bool _demonstrated;

        /// <summary>Creates a session. Nothing runs until <see cref="Start"/>.</summary>
        /// <param name="rules">Run rules.</param>
        /// <param name="judge">Calibration and timing windows.</param>
        /// <param name="scoring">Point rules, including the character's race passive. Race never changes timing or progress.</param>
        /// <param name="runId">Unique run ID, 8 to 64 letters, digits or '-'.</param>
        /// <param name="demonstrateFirst">True for the tutorial: the forge demonstrates the phrase before the first command.</param>
        /// <exception cref="ArgumentNullException">The rules or judge are null.</exception>
        /// <exception cref="ArgumentException">The run ID is invalid.</exception>
        public FurnaceForgeSession(FurnaceForgeRules rules, FurnaceTimingJudge judge, FurnaceShiftScoring scoring, string runId, bool demonstrateFirst = false)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _judge = judge ?? throw new ArgumentNullException(nameof(judge));
            if (!FurnaceCharacter.IsValidCharacterId(runId))
                throw new ArgumentException("A run ID must be 8-64 letters, digits or '-'.", nameof(runId));
            _scoring = scoring;
            _demonstrate = demonstrateFirst;
            _combo = new FurnaceComboTracker(rules.FeverThreshold, rules.FeverMultiplier);
            RunId = runId;
        }

        /// <summary>Gets the run ID used for reward keys.</summary>
        public string RunId { get; private set; }
        /// <summary>Gets the rules.</summary>
        public FurnaceForgeRules Rules => _rules;
        /// <summary>Gets the judge.</summary>
        public FurnaceTimingJudge Judge => _judge;
        /// <summary>Gets the current state.</summary>
        public FurnaceForgeState State { get; private set; } = FurnaceForgeState.Idle;
        /// <summary>Gets the state before a pause.</summary>
        public FurnaceForgeState StateBeforePause { get; private set; }
        /// <summary>Gets the current timeline segment ID; increases whenever the timeline is re-anchored.</summary>
        public int Segment { get; private set; }
        /// <summary>Gets the clock of the current segment, or null before start.</summary>
        public FurnaceBeatClock Clock => _clock;
        /// <summary>Gets the current stage index.</summary>
        public int StageIndex { get; private set; }
        /// <summary>Gets the current stage rules.</summary>
        public FurnaceForgeStageRules Stage => _rules.Stages[StageIndex];
        /// <summary>Gets the current workpiece.</summary>
        public FurnaceWorkpiece Workpiece { get; private set; }
        /// <summary>Gets finished workpieces, in order.</summary>
        public IReadOnlyList<FurnaceWorkpiece> CompletedWorkpieces => _completed;
        /// <summary>Gets the capture of the current or last command phrase, or null.</summary>
        public FurnacePhraseCapture Capture => _capture;
        /// <summary>Gets the first measure of the current command phrase.</summary>
        public long CommandMeasure => _commandMeasure;
        /// <summary>Gets the last finalized phrase, or null.</summary>
        public FurnacePhraseResult LastPhrase { get; private set; }
        /// <summary>Gets the combo and Fever tracker.</summary>
        public FurnaceComboTracker Combo => _combo;
        /// <summary>Gets the run score.</summary>
        public int Score { get; private set; }
        /// <summary>Gets phrases finalized this run.</summary>
        public int PhraseCount { get; private set; }
        /// <summary>Gets successful phrases this run.</summary>
        public int SuccessfulPhrases { get; private set; }
        /// <summary>Gets Perfect positions this run.</summary>
        public int PerfectCount { get; private set; }
        /// <summary>Gets Good positions this run.</summary>
        public int GoodCount { get; private set; }
        /// <summary>Gets Miss positions this run.</summary>
        public int MissCount { get; private set; }
        /// <summary>Gets Wrong Action positions this run.</summary>
        public int WrongActionCount { get; private set; }

        /// <summary>Starts the run: the first workpiece's count-in begins after the lead-in.</summary>
        /// <param name="now">Current clock time.</param>
        /// <exception cref="InvalidOperationException">Already started.</exception>
        public void Start(double now)
        {
            if (State != FurnaceForgeState.Idle)
                throw new InvalidOperationException("The session has already started.");
            StageIndex = 0;
            Workpiece = new FurnaceWorkpiece(0, Stage.Recipe);
            _shieldsLeft = _scoring.ComboShields;
            BeginSegment(now);
        }

        /// <summary>Restarts the run from the first workpiece with a new run ID, clearing every run statistic and pending callback.</summary>
        /// <param name="now">Current clock time.</param>
        /// <param name="newRunId">Run ID for the new run.</param>
        /// <exception cref="ArgumentException">The run ID is invalid or the same as the current one.</exception>
        public void Restart(double now, string newRunId)
        {
            if (!FurnaceCharacter.IsValidCharacterId(newRunId) || newRunId == RunId)
                throw new ArgumentException("A restart needs a new, valid run ID.", nameof(newRunId));
            RunId = newRunId;
            _combo.Reset();
            _completed.Clear();
            Score = PhraseCount = SuccessfulPhrases = PerfectCount = GoodCount = MissCount = WrongActionCount = 0;
            _positionStreak = 0;
            LastPhrase = null;
            _pending = null;
            _capture = null;
            _nextCapture = null;
            _demonstrated = false;
            State = FurnaceForgeState.Idle;
            Start(now);
        }

        /// <summary>Advances to a time. Safe to call with any time; processes each boundary once, in order.</summary>
        /// <param name="now">Current clock time.</param>
        public void Update(double now)
        {
            if (!IsRunning)
                return;

            long target = _clock.Query(now).MeasureIndex;
            while (_processedMeasure < target && IsRunning)
            {
                // Close the phrase if its window had closed by this boundary, even when the frame that should have done it never came.
                FinalizeIfDue(_judge.Calibrate(_clock.TimeOfMeasure(_processedMeasure + 1)));
                _processedMeasure++;
                EnterMeasure(_processedMeasure);
            }

            if (IsRunning)
            {
                ReportMisses(now);
                FinalizeIfDue(_judge.Calibrate(now));
            }
        }

        /// <summary>Offers a press. Credited only during a command turn and inside a capture window.</summary>
        /// <param name="action">Pressed action.</param>
        /// <param name="pressTime">Press time on the same clock as <see cref="Update"/>.</param>
        /// <param name="position">The credited position, or −1.</param>
        /// <returns>What happened. Anything outside a command turn is <see cref="FurnaceCaptureStatus.OutOfWindow"/> or Closed.</returns>
        public FurnaceCaptureStatus Press(FurnaceForgeAction action, double pressTime, out int position)
        {
            position = -1;
            if (!IsRunning)
                return FurnaceCaptureStatus.Closed;
            // Run any boundary up to the press first, so it is judged against the right phrase.
            Update(pressTime);
            if (!IsRunning)
                return FurnaceCaptureStatus.Closed;

            FurnacePhraseCapture target;
            if ((State == FurnaceForgeState.Command || State == FurnaceForgeState.Response) && _capture != null && !_capture.IsFinalized)
            {
                target = _capture;
            }
            else
            {
                // An early press for the first beat of the coming command can land at the end of the count-in or response.
                // It belongs to that command (inside its capture window), never to the phrase that just ended.
                long upcoming = State == FurnaceForgeState.Response ? _processedMeasure + 1 : _firstCommandMeasure;
                if (_nextCapture == null || _nextCaptureMeasure != upcoming)
                {
                    _nextCapture = NewCapture(upcoming);
                    _nextCaptureMeasure = upcoming;
                }

                target = _nextCapture;
            }

            FurnaceCaptureStatus status = target.TryRecord(action, pressTime, out position);
            if (status == FurnaceCaptureStatus.Credited)
                _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.PositionPressed, Segment, position, target.PressedOutcome(position), action));
            return status;
        }

        /// <summary>
        /// Pauses. The unfinished command phrase is discarded and will be retried; a finalized phrase still waiting for
        /// its boundary is applied now, since pausing is itself a boundary. Combo and Fever are kept.
        /// </summary>
        /// <param name="now">Current clock time.</param>
        /// <returns>True when the session paused.</returns>
        public bool Pause(double now)
        {
            if (!IsRunning)
                return false;
            Update(now);
            if (!IsRunning)
                return false;

            if (_capture != null && !_capture.IsFinalized)
                _capture = null;
            _nextCapture = null;
            if (ApplyPending())
                return false;

            StateBeforePause = State;
            SetState(FurnaceForgeState.Paused);
            return true;
        }

        /// <summary>Resumes with a fresh count-in on a new segment.</summary>
        /// <param name="now">Current clock time.</param>
        /// <returns>True when resumed.</returns>
        public bool Resume(double now)
        {
            if (State != FurnaceForgeState.Paused)
                return false;
            BeginSegment(now);
            return true;
        }

        /// <summary>Moves on after a completed workpiece: the next workpiece's count-in, or the end of the run.</summary>
        /// <param name="now">Current clock time.</param>
        /// <returns>True when the state changed.</returns>
        public bool Continue(double now)
        {
            if (State != FurnaceForgeState.WorkpieceComplete)
                return false;
            if (StageIndex + 1 >= _rules.Stages.Count)
            {
                SetState(FurnaceForgeState.Finished);
                _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.RunFinished, Segment));
                return true;
            }

            StageIndex++;
            Workpiece = new FurnaceWorkpiece(StageIndex, Stage.Recipe);
            BeginSegment(now);
            return true;
        }

        /// <summary>
        /// Replaces the judge, for example after recalibrating from the pause menu. Allowed only while nothing is being
        /// judged (idle, paused, between workpieces or finished), so one phrase can never mix two calibrations.
        /// </summary>
        /// <param name="judge">The new judge.</param>
        /// <returns>True when replaced.</returns>
        /// <exception cref="ArgumentNullException">The judge is null.</exception>
        public bool UseJudge(FurnaceTimingJudge judge)
        {
            if (judge == null)
                throw new ArgumentNullException(nameof(judge));
            if (IsRunning)
                return false;
            _judge = judge;
            return true;
        }

        /// <summary>Gets the first command measure of the current segment: 2 when the forge demonstrates first, otherwise 1.</summary>
        public long FirstCommandMeasure => _firstCommandMeasure;

        /// <summary>Returns and clears the events produced since the last call.</summary>
        /// <returns>The events in order.</returns>
        public List<FurnaceForgeEvent> DrainEvents()
        {
            List<FurnaceForgeEvent> drained = new List<FurnaceForgeEvent>(_events);
            _events.Clear();
            return drained;
        }

        /// <summary>Gets the first beat time of the current phrase window (command) or the upcoming one.</summary>
        /// <returns>The time, or NaN before start.</returns>
        public double PhraseStartTime() => _clock == null ? double.NaN : _clock.TimeOfMeasure(_commandMeasure);

        private bool IsRunning => State == FurnaceForgeState.CountIn || State == FurnaceForgeState.Demonstration ||
                                  State == FurnaceForgeState.Command || State == FurnaceForgeState.Response;

        private void BeginSegment(double now)
        {
            Segment++;
            _clock = new FurnaceBeatClock(Stage.Bpm, now + _rules.LeadInSeconds);
            _processedMeasure = 0;
            _capture = null;
            _nextCapture = null;
            _firstCommandMeasure = _demonstrate && !_demonstrated ? 2 : 1;
            _commandMeasure = _firstCommandMeasure;
            SetState(FurnaceForgeState.CountIn);
        }

        private void EnterMeasure(long measure)
        {
            long first = _firstCommandMeasure;
            if (measure < first)
            {
                SetState(FurnaceForgeState.Demonstration);
                return;
            }

            if ((measure - first) % 2 == 0)
            {
                if (_demonstrate)
                    _demonstrated = true;
                if (ApplyPending())
                    return;
                _commandMeasure = measure;
                _capture = _nextCapture != null && _nextCaptureMeasure == measure ? _nextCapture : NewCapture(measure);
                _nextCapture = null;
                Array.Clear(_missReported, 0, _missReported.Length);
                SetState(FurnaceForgeState.Command);
            }
            else
            {
                SetState(FurnaceForgeState.Response);
            }
        }

        private FurnacePhraseCapture NewCapture(long measure)
        {
            return new FurnacePhraseCapture(Workpiece.Recipe, _judge, _clock.TimeOfMeasure(measure), _clock.SecondsPerBeat, _rules.CaptureWindowSeconds);
        }

        private void ReportMisses(double now)
        {
            if (_capture == null || _capture.IsFinalized)
                return;
            for (int index = 0; index < _missReported.Length; index++)
            {
                if (!_missReported[index] && _capture.IsMissed(index, now))
                {
                    _missReported[index] = true;
                    _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.PositionMissed, Segment, index, FurnacePositionOutcome.Miss,
                        Workpiece.Recipe.Phrase[index]));
                }
            }
        }

        private void FinalizeIfDue(double calibratedNow)
        {
            if (_capture == null || _capture.IsFinalized || calibratedNow <= _capture.ClosesAt)
                return;

            for (int index = 0; index < _missReported.Length; index++)
            {
                if (!_missReported[index] && !_capture.HasPress(index))
                {
                    _missReported[index] = true;
                    _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.PositionMissed, Segment, index, FurnacePositionOutcome.Miss,
                        Workpiece.Recipe.Phrase[index]));
                }
            }

            FurnacePhraseResult result = _capture.Finalize(_nextPhraseId++, Workpiece.Index, Workpiece.PhrasesApplied + 1);
            LastPhrase = result;
            PhraseCount++;
            PerfectCount += result.PerfectCount;
            GoodCount += result.GoodCount;
            MissCount += result.MissCount;
            WrongActionCount += result.WrongActionCount;
            if (result.Success)
                SuccessfulPhrases++;
            Score = checked(Score + ScorePhrase(result));

            FurnaceComboStep step = _combo.Apply(result.Success);
            _pending = result;
            _pendingMultiplier = step.ProgressMultiplier;
            _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.PhraseResolved, Segment, phrase: result));
            if (step.FeverActivated)
                _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.FeverActivated, Segment, phrase: result));
            if (step.FeverEnded)
                _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.FeverEnded, Segment, phrase: result));
        }

        // Returns true when applying completed the workpiece.
        private bool ApplyPending()
        {
            if (_pending == null)
                return false;
            FurnacePhraseResult result = _pending;
            _pending = null;
            int amount = result.Success ? _rules.ProgressFor(_pendingMultiplier) : 0;
            int before = Workpiece.Progress;
            if (!Workpiece.Apply(result, amount, _rules.FailurePenalty, out bool completedNow))
                return false;

            _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.ProgressApplied, Segment, phrase: result, amount: Workpiece.Progress - before));
            if (!completedNow)
                return false;

            _completed.Add(Workpiece);
            _capture = null;
            SetState(FurnaceForgeState.WorkpieceComplete);
            _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.WorkpieceCompleted, Segment, amount: Workpiece.Index));
            return true;
        }

        private int ScorePhrase(FurnacePhraseResult result)
        {
            int points = 0;
            foreach (FurnacePositionResult position in result.Positions)
            {
                if (position.IsSuccess)
                {
                    _positionStreak = _positionStreak == int.MaxValue ? _positionStreak : _positionStreak + 1;
                    points += _scoring.HitPoints(position.Outcome == FurnacePositionOutcome.Perfect, PhaseOf(position.Required), _positionStreak);
                }
                else
                {
                    points += _scoring.MissPoints;
                    // A race's combo shield keeps the point streak through a miss; it never changes phrase success or progress.
                    if (_shieldsLeft > 0)
                        _shieldsLeft--;
                    else
                        _positionStreak = 0;
                }
            }

            if (result.PerfectCount == FurnaceRhythmRecipe.PhraseLength)
                points += _scoring.MasterworkPoints;
            return points;
        }

        // Maps actions onto the race passive's three forging phases: Heat, working the metal (Strike and Turn), Quench.
        private static int PhaseOf(FurnaceForgeAction action)
        {
            switch (action)
            {
                case FurnaceForgeAction.Heat: return 0;
                case FurnaceForgeAction.Quench: return 2;
                default: return 1;
            }
        }

        private void SetState(FurnaceForgeState state)
        {
            if (State == state)
                return;
            State = state;
            _events.Add(new FurnaceForgeEvent(FurnaceForgeEventKind.StateChanged, Segment));
        }
    }
}
