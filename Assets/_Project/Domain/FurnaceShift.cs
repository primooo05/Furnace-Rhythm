using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Owns the rules and progress for one five-workpiece forging shift.</summary>
    public sealed class FurnaceShift
    {
        private const int _phaseCount = 3;
        private const int _orderCount = 5;
        private readonly FurnaceShiftSettings _settings;
        private readonly FurnaceTimingGrade[] _phaseGrades = new FurnaceTimingGrade[_phaseCount];
        private FurnaceShiftState _state = FurnaceShiftState.Ready;
        private int _phaseIndex;
        private int _orderIndex;
        private int _score;
        private int _orderScore;
        private int _currentStreak;
        private int _bestStreak;
        private int _totalPerfect;
        private int _totalGood;
        private int _totalMiss;
        private float _phaseElapsed;
        private float _resolveElapsed;
        private float _orderResultElapsed;
        private FurnaceTimingGrade _lastGrade;
        private int _awardedPoints;
        private string _lastMessage = string.Empty;
        private int _orderPerfect;
        private int _orderGood;
        private int _orderMiss;
        private string _orderQuality = string.Empty;
        private string _shiftRank = string.Empty;
        private FurnaceShiftScoring _scoring = FurnaceShiftScoring.Default;
        private int _shieldsLeft;
        private readonly bool _movingTarget;
        private readonly FurnaceTargetRange _targetRange;
        private readonly Random _targetRandom;
        private float _beatTarget;
        private float _travelTarget;
        private float _driftPhaseA;
        private float _driftPhaseB;
        private float _driftAmplitude;
        private int _bounces;
        private bool _reversed;
        private bool _adaptive;
        private FurnaceAdaptiveDifficulty _difficulty;
        private float _skill;
        private float _beatDuration;
        private float _perfectWindow;
        private float _goodWindow;

        /// <summary>Creates a shift with validated timing settings.</summary>
        /// <param name="settings">Timing and hold durations used by the shift.</param>
        /// <exception cref="ArgumentOutOfRangeException">The settings contain invalid values.</exception>
        public FurnaceShift(FurnaceShiftSettings settings)
        {
            this._settings = new FurnaceShiftSettings(
                settings.BeatDurationSeconds,
                settings.TargetCenter,
                settings.PerfectWindow,
                settings.GoodWindow,
                settings.JudgmentHoldSeconds,
                settings.OrderResultHoldSeconds);
            _beatTarget = _settings.TargetCenter;
            _travelTarget = _settings.TargetCenter;
            ApplySkill(0f);
            ResetPhaseGrades();
        }

        /// <summary>Creates a shift with a moving target whose window size and speed adapt to the player after each workpiece.</summary>
        /// <param name="settings">Base timing and hold durations; the adapted values start here.</param>
        /// <param name="targetRange">Span the target center may land in.</param>
        /// <param name="difficulty">Adaptation limits.</param>
        /// <param name="seed">Seed for the target sequence.</param>
        /// <exception cref="ArgumentOutOfRangeException">The settings or range are invalid, or the widest Good window cannot fit the sweep.</exception>
        public FurnaceShift(FurnaceShiftSettings settings, FurnaceTargetRange targetRange, FurnaceAdaptiveDifficulty difficulty, int seed)
            : this(settings, targetRange, seed)
        {
            if (_settings.GoodWindow * difficulty.EasiestWindowScale >= 0.45f)
                throw new ArgumentOutOfRangeException(nameof(difficulty), "The widest Good window must stay well inside the sweep.");

            _adaptive = true;
            _difficulty = difficulty;
        }

        /// <summary>Creates a shift whose target moves to a new spot in the given range each beat.</summary>
        /// <param name="settings">Timing and hold durations used by the shift.</param>
        /// <param name="targetRange">Span the target center may land in; the Good window must fit at both ends.</param>
        /// <param name="seed">Seed for the target sequence, so a run can be reproduced.</param>
        /// <exception cref="ArgumentOutOfRangeException">The settings are invalid, or the Good window does not fit the range.</exception>
        public FurnaceShift(FurnaceShiftSettings settings, FurnaceTargetRange targetRange, int seed)
            : this(settings)
        {
            if (targetRange.MinimumCenter - _settings.GoodWindow < 0f || targetRange.MaximumCenter + _settings.GoodWindow >= 1f)
                throw new System.ArgumentOutOfRangeException(nameof(targetRange), "The Good window must fit within the sweep at both ends of the range.");

            _movingTarget = true;
            _targetRange = targetRange;
            _targetRandom = new Random(seed);
        }

        /// <summary>Gets the points rules in use, including any race passive.</summary>
        public FurnaceShiftScoring Scoring => _scoring;

        /// <summary>
        /// Replaces the points rules, for example with the active character's race passive.
        /// Allowed only before the first shift starts, so a score is never made of two rule sets.
        /// </summary>
        /// <param name="scoring">Points rules built by <see cref="FurnaceShiftScoring.FromModifiers"/>.</param>
        /// <exception cref="InvalidOperationException">The shift has already started.</exception>
        public void UseScoring(FurnaceShiftScoring scoring)
        {
            if (_state != FurnaceShiftState.Ready)
                throw new InvalidOperationException("Scoring can only change before the shift starts.");
            if (scoring.ComboCap <= 0)
                throw new ArgumentOutOfRangeException(nameof(scoring), "Build scoring with FurnaceShiftScoring.FromModifiers.");

            _scoring = scoring;
        }

        /// <summary>Gets an immutable view of the current shift state.</summary>
        public FurnaceShiftSnapshot Snapshot
        {
            get
            {
                bool active = _state == FurnaceShiftState.Playing || _state == FurnaceShiftState.Resolving;
                float progress = active ? _progress : 0f;
                return new FurnaceShiftSnapshot(
                    _state, _phaseIndex, _orderIndex, progress, _score, _orderScore, _currentStreak, _bestStreak,
                    _totalPerfect, _totalGood, _totalMiss,
                    _phaseGrades[0], _phaseGrades[1], _phaseGrades[2], _lastGrade, _awardedPoints, _lastMessage,
                    _orderPerfect, _orderGood, _orderMiss, _orderQuality, _shiftRank, _settings, OnScreen(CurrentTravelTarget),
                    _beatDuration, _perfectWindow, _goodWindow, _skill, _reversed, active && Returning, _bounces);
            }
        }

        /// <summary>Advances timing and result holds by a frame duration.</summary>
        /// <param name="deltaSeconds">Elapsed time; must be finite and non-negative.</param>
        /// <exception cref="ArgumentOutOfRangeException">The elapsed time is negative or non-finite.</exception>
        public void Advance(float deltaSeconds)
        {
            if (!IsFinite(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Elapsed time must be finite and non-negative.");

            switch (_state)
            {
                case FurnaceShiftState.Playing:
                    _phaseElapsed += deltaSeconds;
                    if (PassedLastChance(CurrentTravelTarget))
                        ResolveBeat(FurnaceTimingGrade.Miss, "LATE · MISS");
                    break;
                case FurnaceShiftState.Resolving:
                    _resolveElapsed += deltaSeconds;
                    if (_resolveElapsed >= _settings.JudgmentHoldSeconds)
                        AdvanceAfterJudgment();
                    break;
                case FurnaceShiftState.OrderResult:
                    _orderResultElapsed += deltaSeconds;
                    if (_orderResultElapsed >= _settings.OrderResultHoldSeconds)
                        AdvanceAfterOrderResult();
                    break;
            }
        }

        /// <summary>Starts a shift, restarts a completed shift, or judges the active timing beat.</summary>
        public void PressAction()
        {
            if (_state == FurnaceShiftState.Ready || _state == FurnaceShiftState.ShiftResult)
            {
                StartShift();
                return;
            }

            if (_state != FurnaceShiftState.Playing)
                return;

            float progress = _progress;
            float target = CurrentTravelTarget;
            if (PassedLastChance(target))
            {
                ResolveBeat(FurnaceTimingGrade.Miss, "LATE · MISS");
                return;
            }

            float distance = Math.Abs(progress - target);
            if (distance <= _perfectWindow)
                ResolveBeat(FurnaceTimingGrade.Perfect, "PERFECT");
            else if (distance <= _goodWindow)
                ResolveBeat(FurnaceTimingGrade.Good, "GOOD");
            else
                ResolveBeat(FurnaceTimingGrade.Miss, HeadingToward(progress, target) ? "EARLY · MISS" : "LATE · MISS");
        }

        // Distance the marker has covered, in sweeps: 0 to 1 on the way out, 1 to 2 on the way back after a bounce.
        private float _travelled
        {
            get
            {
                float covered = _phaseElapsed / _beatDuration;
                float end = 1 + _bounces;
                return float.IsNaN(covered) || covered < 0f ? 0f : covered > end ? end : covered;
            }
        }

        private int _leg => Math.Min(_bounces, (int)Math.Floor(_travelled));

        private bool Returning => _leg % 2 == 1;

        // The marker's position along the sweep (0 to 1 from where it started), folding back after a bounce.
        private float _progress
        {
            get
            {
                float local = _travelled - _leg;
                return Returning ? Clamp01(1f - local) : Clamp01(local);
            }
        }

        private bool HeadingToward(float progress, float target)
        {
            return Returning ? progress > target : progress < target;
        }

        // A beat is lost once the marker is past the Good window on its final leg, or has run out of track.
        private bool PassedLastChance(float target)
        {
            if (_travelled >= 1 + _bounces)
                return true;
            if (_leg < _bounces)
                return false;
            return Returning ? _progress <= target - _goodWindow : _progress >= target + _goodWindow;
        }

        // The judged target, measured along the sweep. It wanders around the beat's base spot while the beat
        // runs (two out-of-step sines, so the motion never looks like a plain pendulum) and freezes when the
        // beat is judged, because elapsed time only advances while playing.
        private float CurrentTravelTarget
        {
            get
            {
                if (_driftAmplitude <= 0f)
                    return _travelTarget;
                float t = _phaseElapsed * _targetRange.DriftSpeed;
                double wander = 0.65 * Math.Sin(t + _driftPhaseA) + 0.35 * Math.Sin(t * 2.3 + _driftPhaseB);
                return _travelTarget + _driftAmplitude * (float)wander;
            }
        }

        private float OnScreen(float travel)
        {
            return _reversed ? 1f - travel : travel;
        }

        private void StartShift()
        {
            _score = 0;
            _orderScore = 0;
            _currentStreak = 0;
            _bestStreak = 0;
            _totalPerfect = 0;
            _totalGood = 0;
            _totalMiss = 0;
            _orderIndex = 0;
            _shiftRank = string.Empty;
            _shieldsLeft = _scoring.ComboShields;
            ApplySkill(0f);
            BeginOrder();
        }

        private void BeginOrder()
        {
            _orderScore = 0;
            ResetPhaseGrades();
            _phaseIndex = 0;
            _orderPerfect = 0;
            _orderGood = 0;
            _orderMiss = 0;
            _orderQuality = string.Empty;
            BeginBeat();
        }

        private void BeginBeat()
        {
            _state = FurnaceShiftState.Playing;
            _phaseElapsed = 0f;
            _resolveElapsed = 0f;
            _lastGrade = FurnaceTimingGrade.None;
            _awardedPoints = 0;
            _lastMessage = string.Empty;
            if (_movingTarget)
                NextTarget();
        }

        private void ApplySkill(float skill)
        {
            _skill = skill < -1f ? -1f : skill > 1f ? 1f : skill;
            float window = _adaptive ? _difficulty.WindowScaleFor(_skill) : 1f;
            float beat = _adaptive ? _difficulty.BeatScaleFor(_skill) : 1f;
            _beatDuration = _settings.BeatDurationSeconds * beat;
            _perfectWindow = _settings.PerfectWindow * window;
            _goodWindow = _settings.GoodWindow * window;
        }

        private void NextTarget()
        {
            // Judging works along the sweep (progress runs 0 to 1 from where the marker starts), so a reversed
            // beat only mirrors where the band is drawn; timing and windows are the same in both directions.
            _reversed = _targetRange.ReverseChance > 0f && _targetRandom.NextDouble() < _targetRange.ReverseChance;
            // Struggling players see fewer bounces: the chance fades out as skill falls to -1.
            float bounceChance = _targetRange.BounceChance * Math.Min(1f, 1f + _skill);
            _bounces = bounceChance > 0f && _targetRandom.NextDouble() < bounceChance ? 1 : 0;
            // Beginners get half the wander and the hardest level one and a half times it.
            _driftAmplitude = _targetRange.DriftSpeed > 0f ? _targetRange.DriftAmplitude * (1f + 0.5f * _skill) : 0f;
            _driftPhaseA = (float)(_targetRandom.NextDouble() * Math.PI * 2.0);
            _driftPhaseB = (float)(_targetRandom.NextDouble() * Math.PI * 2.0);

            // A wider Good window or a wandering target can push past the ends of the sweep, so the range narrows to keep it inside.
            float minimum = Math.Max(_targetRange.MinimumCenter, _goodWindow + _driftAmplitude + 0.01f);
            float maximum = Math.Min(_targetRange.MaximumCenter, 0.99f - _goodWindow - _driftAmplitude);
            if (maximum < minimum)
                maximum = minimum;
            float span = maximum - minimum;
            float candidate = _travelTarget;
            // A few draws are enough to land away from the last spot on screen; the final draw is kept either way.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                candidate = minimum + (float)_targetRandom.NextDouble() * span;
                float onScreen = _reversed ? 1f - candidate : candidate;
                if (Math.Abs(onScreen - _beatTarget) >= _targetRange.MinimumShift)
                    break;
            }

            _travelTarget = candidate;
            _beatTarget = _reversed ? 1f - candidate : candidate;
        }

        private void ResolveBeat(FurnaceTimingGrade grade, string message)
        {
            if (_state != FurnaceShiftState.Playing)
                return;

            _phaseGrades[_phaseIndex] = grade;
            _awardedPoints = AwardPoints(grade);
            _lastGrade = grade;
            _lastMessage = message;
            _state = FurnaceShiftState.Resolving;
            _resolveElapsed = 0f;
        }

        private int AwardPoints(FurnaceTimingGrade grade)
        {
            if (grade == FurnaceTimingGrade.Miss)
            {
                _totalMiss = checked(_totalMiss + 1);
                // A race's combo shield absorbs the miss: the combo holds but does not grow.
                if (_shieldsLeft > 0)
                    _shieldsLeft--;
                else
                    _currentStreak = 0;

                int missPoints = _scoring.MissPoints;
                _score = checked(_score + missPoints);
                _orderScore = checked(_orderScore + missPoints);
                return missPoints;
            }

            if (grade == FurnaceTimingGrade.Perfect)
                _totalPerfect = checked(_totalPerfect + 1);
            else
                _totalGood = checked(_totalGood + 1);

            _currentStreak = checked(_currentStreak + 1);
            _bestStreak = Math.Max(_bestStreak, _currentStreak);
            int points = _scoring.HitPoints(grade == FurnaceTimingGrade.Perfect, _phaseIndex, _currentStreak);
            _score = checked(_score + points);
            _orderScore = checked(_orderScore + points);
            return points;
        }

        private void AdvanceAfterJudgment()
        {
            if (_phaseIndex + 1 < _phaseCount)
            {
                _phaseIndex = checked(_phaseIndex + 1);
                BeginBeat();
                return;
            }

            _orderPerfect = 0;
            _orderGood = 0;
            _orderMiss = 0;
            for (int index = 0; index < _phaseGrades.Length; index++)
            {
                switch (_phaseGrades[index])
                {
                    case FurnaceTimingGrade.Perfect: _orderPerfect = checked(_orderPerfect + 1); break;
                    case FurnaceTimingGrade.Good: _orderGood = checked(_orderGood + 1); break;
                    default: _orderMiss = checked(_orderMiss + 1); break;
                }
            }

            _orderQuality = _orderMiss > 0 ? "NEEDS REWORK" : _orderPerfect == _phaseCount ? "MASTERWORK" : "FINE WORK";
            if (_orderPerfect == _phaseCount && _scoring.MasterworkPoints > 0)
            {
                _score = checked(_score + _scoring.MasterworkPoints);
                _orderScore = checked(_orderScore + _scoring.MasterworkPoints);
            }
            if (_adaptive)
                ApplySkill(_skill + _difficulty.Step * Math.Max(-1f, (_orderPerfect - 2f * _orderMiss) / _phaseCount));
            _state = FurnaceShiftState.OrderResult;
            _orderResultElapsed = 0f;
        }

        private void AdvanceAfterOrderResult()
        {
            if (_orderIndex + 1 < _orderCount)
            {
                _orderIndex = checked(_orderIndex + 1);
                BeginOrder();
                return;
            }

            _shiftRank = _totalMiss == 0 && _totalPerfect == _phaseCount * _orderCount
                ? "MASTER FORGER"
                : _totalMiss <= 2
                    ? "SKILLED SMITH"
                    : _totalPerfect + _totalGood >= 10
                        ? "STEADY HAND"
                        : "KEEP PRACTICING";
            _state = FurnaceShiftState.ShiftResult;
        }

        private void ResetPhaseGrades()
        {
            for (int index = 0; index < _phaseGrades.Length; index++)
                _phaseGrades[index] = FurnaceTimingGrade.Miss;
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
