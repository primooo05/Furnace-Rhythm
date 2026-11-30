using System;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>Forwards player input and frame time to the pure shift rules.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRhythmController : MonoBehaviour
    {
        [Tooltip("Seconds the results screen ignores input, so a player still pressing the beat cannot skip it.")]
        [SerializeField, Min(0f)] private float resultInputLockSeconds = 1.2f;

        private FurnaceShift _shift;
        private float _resultShownAt = float.NegativeInfinity;
        private bool _replayRequested;

        /// <summary>Initializes this controller with validated timing rules.</summary>
        /// <param name="settings">Rules used for the current shift.</param>
        /// <exception cref="InvalidOperationException">The controller was already initialized.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The settings contain invalid values.</exception>
        public void Initialize(FurnaceShiftSettings settings)
        {
            if (_shift != null)
                throw new InvalidOperationException("The Furnace Rhythm controller is already initialized.");

            _shift = new FurnaceShift(settings);
            PublishSnapshot();
        }

        /// <summary>Initializes this controller with a target that moves to a new spot each beat.</summary>
        /// <param name="settings">Rules used for the current shift.</param>
        /// <param name="targetRange">Span the target center may land in.</param>
        /// <param name="seed">Seed for the target sequence.</param>
        /// <exception cref="InvalidOperationException">The controller was already initialized.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The settings or range contain invalid values.</exception>
        public void Initialize(FurnaceShiftSettings settings, FurnaceTargetRange targetRange, int seed)
        {
            if (_shift != null)
                throw new InvalidOperationException("The Furnace Rhythm controller is already initialized.");

            _shift = new FurnaceShift(settings, targetRange, seed);
            PublishSnapshot();
        }

        /// <summary>Initializes this controller with a moving target and difficulty that adapts after each workpiece.</summary>
        /// <param name="settings">Base rules for the shift.</param>
        /// <param name="targetRange">Span the target center may land in.</param>
        /// <param name="difficulty">Adaptation limits.</param>
        /// <param name="seed">Seed for the target sequence.</param>
        /// <exception cref="InvalidOperationException">The controller was already initialized.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The settings, range, or limits contain invalid values.</exception>
        public void Initialize(FurnaceShiftSettings settings, FurnaceTargetRange targetRange, FurnaceAdaptiveDifficulty difficulty, int seed)
        {
            if (_shift != null)
                throw new InvalidOperationException("The Furnace Rhythm controller is already initialized.");

            _shift = new FurnaceShift(settings, targetRange, difficulty, seed);
            PublishSnapshot();
        }

        /// <summary>Applies points rules, such as the active character's race passive, before the first shift starts.</summary>
        /// <param name="scoring">Points rules.</param>
        /// <exception cref="InvalidOperationException">The controller is not initialized, or the shift already started.</exception>
        public void UseScoring(FurnaceShiftScoring scoring)
        {
            if (_shift == null)
                throw new InvalidOperationException("Initialize the controller before applying scoring.");

            _shift.UseScoring(scoring);
        }

        private void OnEnable()
        {
            FurnaceRhythmEventBus.CommandRequested += OnCommandRequested;
        }

        private void OnDisable()
        {
            FurnaceRhythmEventBus.CommandRequested -= OnCommandRequested;
        }

        private void Update()
        {
            if (_shift == null)
                return;

            // Frozen while the leave dialog is open, and for the frame it closes, so the key or click that
            // closed it is never read as a strike.
            if (_paused || Time.frameCount == _resumedFrame)
                return;

            bool actionPressed = ActionPressedThisFrame();
            FurnaceShiftState state = _shift.Snapshot.State;
            if (state == FurnaceShiftState.Ready)
            {
                if (actionPressed)
                    _shift.PressAction();
            }
            else if (state == FurnaceShiftState.ShiftResult)
            {
                // Clicks belong to the results buttons here; the keyboard replays once the reveal has had time to land.
                bool unlocked = Time.unscaledTime - _resultShownAt >= resultInputLockSeconds;
                if (unlocked && (_replayRequested || ReplayKeyPressedThisFrame()))
                    _shift.PressAction();
            }
            else
            {
                _shift.Advance(Time.unscaledDeltaTime);
                if (state == FurnaceShiftState.Playing && actionPressed)
                    _shift.PressAction();
                if (_shift.Snapshot.State == FurnaceShiftState.ShiftResult)
                    _resultShownAt = Time.unscaledTime;
            }

            _replayRequested = false;
            PublishSnapshot();
        }

        private bool _paused;
        private int _resumedFrame = -1;

        private void OnCommandRequested(FurnaceRhythmCommand command)
        {
            if (command == FurnaceRhythmCommand.RequestLeave)
                _paused = true;
            else if (command == FurnaceRhythmCommand.CancelLeave && _paused)
            {
                _paused = false;
                _resumedFrame = Time.frameCount;
            }

            if (command == FurnaceRhythmCommand.Replay && _shift != null && _shift.Snapshot.State == FurnaceShiftState.ShiftResult)
                _replayRequested = true;
        }

        private void PublishSnapshot()
        {
            FurnaceShiftSnapshot model = _shift.Snapshot;
            FurnaceRhythmEventBus.Publish(new FurnaceRhythmSnapshot(
                MapState(model.State),
                model.PhaseIndex,
                model.OrderIndex,
                model.Progress,
                model.Score,
                model.OrderScore,
                model.CurrentStreak,
                model.BestStreak,
                model.TotalPerfect,
                model.TotalGood,
                model.TotalMiss,
                MapGrade(model.PhaseGrade0),
                MapGrade(model.PhaseGrade1),
                MapGrade(model.PhaseGrade2),
                MapGrade(model.LastGrade),
                model.AwardedPoints,
                model.LastMessage,
                model.OrderPerfect,
                model.OrderGood,
                model.OrderMiss,
                model.OrderQuality,
                model.ShiftRank,
                model.TargetCenter,
                model.PerfectWindow,
                model.GoodWindow,
                model.SkillLevel,
                model.MarkerReversed,
                model.MarkerReturning,
                model.Bounces));
        }

        private static FurnaceRhythmRunState MapState(FurnaceShiftState state)
        {
            switch (state)
            {
                case FurnaceShiftState.Playing: return FurnaceRhythmRunState.Playing;
                case FurnaceShiftState.Resolving: return FurnaceRhythmRunState.Resolving;
                case FurnaceShiftState.OrderResult: return FurnaceRhythmRunState.OrderResult;
                case FurnaceShiftState.ShiftResult: return FurnaceRhythmRunState.ShiftResult;
                default: return FurnaceRhythmRunState.Ready;
            }
        }

        private static FurnaceRhythmGrade MapGrade(FurnaceTimingGrade grade)
        {
            switch (grade)
            {
                case FurnaceTimingGrade.Perfect: return FurnaceRhythmGrade.Perfect;
                case FurnaceTimingGrade.Good: return FurnaceRhythmGrade.Good;
                case FurnaceTimingGrade.Miss: return FurnaceRhythmGrade.Miss;
                default: return FurnaceRhythmGrade.None;
            }
        }

        private static bool ReplayKeyPressedThisFrame()
        {
            // Enter and the gamepad's south button submit the focused results button instead.
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        }

        private static bool ActionPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                   (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }
    }
}
