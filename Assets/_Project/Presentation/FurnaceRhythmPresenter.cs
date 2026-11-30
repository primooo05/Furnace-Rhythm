using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Builds the gameplay HUD and stage at runtime and turns shift snapshots into view changes. It only
    /// reads snapshots: timing, judging and scoring stay in the domain, and buttons raise commands on the bus.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRhythmPresenter : MonoBehaviour
    {
        private const int _orderCount = 5;
        private const int _phaseCount = 3;
        private const int _canvasSortingOrder = 10;
        private static readonly Vector2 _stagePosition = new Vector2(0f, 20f);
        private static readonly Vector2 _judgmentPosition = new Vector2(0f, 345f);

        private FurnaceRhythmTuning _tuning;
        private FurnaceRhythmArt _art;
        private float _targetCenter = 0.68f;
        private float _travelTarget = 0.68f;
        private bool _reversed;
        private float _perfectWindow = 0.045f;
        private float _goodWindow = 0.12f;

        private FurnaceHudBar _hud;
        private FurnacePhaseRail _rail;
        private FurnaceTimingTrack _track;
        private FurnaceForgeStage _stage;
        private FurnaceJudgmentPopup _popup;
        private FurnaceShiftResultsPanel _results;
        private FurnaceLeaveConfirmPanel _leave;
        private CanvasGroup _hintGroup;
        private readonly FurnaceShiftResultsPanel.WorkpieceResult[] _history = new FurnaceShiftResultsPanel.WorkpieceResult[_orderCount];

        private FurnaceRhythmRunState _state;
        private int _phase;
        private int _order;
        private bool _hasSnapshot;
        private float _lastSkill;
        private bool _built;

        /// <summary>Sets the art and timing windows before the view is enabled.</summary>
        /// <param name="tuning">Timing configuration (also supplies the legacy billet sprite), or null.</param>
        /// <param name="art">Gameplay art definition, or null to fall back to the legacy sprite and procedural shapes.</param>
        /// <param name="center">Normalized center of the target band.</param>
        /// <param name="perfect">Half-width of the Perfect band.</param>
        /// <param name="good">Half-width of the Good band.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">A timing window is invalid.</exception>
        public void Configure(FurnaceRhythmTuning tuning, FurnaceRhythmArt art, float center, float perfect, float good)
        {
            if (float.IsNaN(center) || float.IsInfinity(center) || center <= 0f || center >= 1f)
                throw new System.ArgumentOutOfRangeException(nameof(center));
            if (float.IsNaN(perfect) || float.IsInfinity(perfect) || perfect <= 0f)
                throw new System.ArgumentOutOfRangeException(nameof(perfect));
            if (float.IsNaN(good) || float.IsInfinity(good) || good <= 0f || perfect > good || center - good < 0f || center + good >= 1f)
                throw new System.ArgumentOutOfRangeException(nameof(good));

            _tuning = tuning;
            _art = art;
            _targetCenter = center;
            _perfectWindow = perfect;
            _goodWindow = good;
        }

        private void Awake()
        {
            BuildInterface();
        }

        private void OnEnable()
        {
            FurnaceRhythmEventBus.SnapshotChanged += OnSnapshotChanged;
            FurnaceRhythmEventBus.CommandRequested += OnCommandRequested;
        }

        private void OnDisable()
        {
            FurnaceRhythmEventBus.SnapshotChanged -= OnSnapshotChanged;
            FurnaceRhythmEventBus.CommandRequested -= OnCommandRequested;
        }

        private void Update()
        {
            if (!_built)
                return;

            float deltaTime = Time.unscaledDeltaTime;
            _track.Tick(deltaTime);
            if (_state == FurnaceRhythmRunState.Playing)
            {
                _stage.SetBeatProgress(CurrentProgress, _travelTarget, _track.Anticipation);
                _rail.SetEmphasis(_track.Anticipation);
            }

            _stage.Tick(deltaTime);
            _rail.Tick(deltaTime);
            _hud.Tick(deltaTime);
            _popup.Tick(deltaTime);
            _results.Tick(deltaTime);
            _leave.Tick(deltaTime);
            float hint = _state == FurnaceRhythmRunState.ShiftResult ? 0f : 1f;
            _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, hint, deltaTime / 0.2f);
        }

        private float CurrentProgress { get; set; }

        private void OnCommandRequested(FurnaceRhythmCommand command)
        {
            if (!_built)
                return;

            switch (command)
            {
                case FurnaceRhythmCommand.RequestLeave:
                    _leave.Show();
                    FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Hover);
                    break;
                case FurnaceRhythmCommand.CancelLeave:
                    _leave.Hide();
                    break;
            }
        }

        private void OnSnapshotChanged(FurnaceRhythmSnapshot snapshot)
        {
            if (!_built)
                return;

            FurnaceRhythmRunState previous = _state;
            int previousPhase = _phase;
            int previousOrder = _order;
            bool first = !_hasSnapshot;
            _hasSnapshot = true;

            _state = snapshot.State;
            _phase = Mathf.Clamp(snapshot.PhaseIndex, 0, _phaseCount - 1);
            _order = Mathf.Clamp(snapshot.OrderIndex, 0, _orderCount - 1);
            CurrentProgress = snapshot.Progress;
            _track.SetWindows(snapshot.TargetCenter, snapshot.PerfectWindow, snapshot.GoodWindow);
            _targetCenter = snapshot.TargetCenter;
            _travelTarget = snapshot.TravelTarget;
            _reversed = snapshot.MarkerReversed;

            bool stateChanged = first || previous != _state;
            // Kept one snapshot behind on entering a workpiece result, so the banner can compare.
            if (_state != FurnaceRhythmRunState.OrderResult || !stateChanged)
                _lastSkill = snapshot.SkillLevel;
            switch (_state)
            {
                case FurnaceRhythmRunState.Ready:
                    if (stateChanged)
                        EnterReady();
                    break;
                case FurnaceRhythmRunState.Playing:
                    if (stateChanged || previousPhase != _phase || previousOrder != _order)
                        EnterBeat(previous, previousOrder);
                    _track.SetProgress(snapshot.MarkerPosition);
                    _track.SetHeading(snapshot.MarkerHeading);
                    break;
                case FurnaceRhythmRunState.Resolving:
                    _track.SetProgress(snapshot.MarkerPosition);
                    _track.SetHeading(snapshot.MarkerHeading);
                    if (stateChanged)
                        EnterResolve(snapshot);
                    break;
                case FurnaceRhythmRunState.OrderResult:
                    if (stateChanged)
                        EnterOrderResult(snapshot);
                    break;
                case FurnaceRhythmRunState.ShiftResult:
                    if (stateChanged)
                        EnterShiftResult(snapshot);
                    break;
            }

            bool forging = _state == FurnaceRhythmRunState.Playing || _state == FurnaceRhythmRunState.Resolving;
            _hud.SetWorkpiece(_order, forging);
            _hud.SetStreak(snapshot.CurrentStreak);
            if (_state != FurnaceRhythmRunState.Resolving)
                _hud.SetScore(snapshot.Score, 0, Color.white);
        }

        private void EnterReady()
        {
            _hud.ResetShift();
            _rail.ResetWorkpiece();
            _rail.SetPhase(0, false);
            _track.SetIdle(true);
            _stage.ResetVisuals();
            _stage.EndBeat();
            _popup.Clear();
            _popup.SetPromptVisible(true);
            _results.Hide();
            ClearHistory();
        }

        private void EnterBeat(FurnaceRhythmRunState previous, int previousOrder)
        {
            bool newShift = previous == FurnaceRhythmRunState.Ready || previous == FurnaceRhythmRunState.ShiftResult || !_hasSnapshot;
            if (newShift)
            {
                _hud.ResetShift();
                _results.Hide();
                _popup.SetPromptVisible(false);
                _popup.Clear();
                _stage.ResetVisuals();
                ClearHistory();
            }

            if (newShift || previousOrder != _order || previous == FurnaceRhythmRunState.OrderResult)
            {
                _rail.ResetWorkpiece();
                _stage.BeginWorkpiece();
            }

            _rail.SetPhase(_phase, true);
            _track.BeginBeat(_phase, _reversed);
            _stage.BeginBeat(_phase);
        }

        private void EnterResolve(FurnaceRhythmSnapshot snapshot)
        {
            FurnaceRhythmGrade grade = snapshot.LastGrade == FurnaceRhythmGrade.None ? FurnaceRhythmGrade.Miss : snapshot.LastGrade;
            _track.Resolve(grade);
            _stage.Resolve(_phase, grade);
            _rail.SetGrade(_phase, grade);
            _popup.ShowJudgment(grade, snapshot.AwardedPoints, snapshot.LastMessage);
            _hud.SetScore(snapshot.Score, snapshot.AwardedPoints, FurnaceUi.GradeColor(grade));
        }

        private void EnterOrderResult(FurnaceRhythmSnapshot snapshot)
        {
            FurnaceRhythmGrade[] grades = { snapshot.PhaseGrade0, snapshot.PhaseGrade1, snapshot.PhaseGrade2 };
            Color quality = FurnaceUi.QualityColor(snapshot.OrderMiss, snapshot.OrderPerfect);
            _history[_order] = new FurnaceShiftResultsPanel.WorkpieceResult
            {
                Done = true,
                Quality = snapshot.OrderQuality,
                QualityColor = quality,
                Points = snapshot.OrderScore,
                Grades = grades
            };

            float hold = _tuning != null ? _tuning.OrderResultHoldSeconds : 1.1f;
            _hud.CompleteWorkpiece(_order, quality);
            // The domain adapts difficulty as the workpiece closes; tell the player which way the forge went.
            float skillChange = snapshot.SkillLevel - _lastSkill;
            string adapt = string.Empty;
            Color adaptColor = FurnaceRhythmPalette.IndustrialCream;
            if (snapshot.OrderIndex < _orderCount - 1 && skillChange > 0.001f)
            {
                adapt = "FORGE HOTTER  ·  FASTER";
                adaptColor = FurnaceRhythmPalette.SafetyOrange;
            }
            else if (snapshot.OrderIndex < _orderCount - 1 && skillChange < -0.001f)
            {
                adapt = "FORGE EASED  ·  SLOWER";
                adaptColor = FurnaceRhythmPalette.ElectricCyan;
            }

            _popup.ShowBanner(_order, snapshot.OrderQuality, quality, snapshot.OrderScore, grades, hold, adapt, adaptColor);
            _rail.SetPhase(_phaseCount - 1, false);
            _track.SetIdle(true);
            _stage.EndBeat();
            _stage.FinishWorkpiece(Mathf.Max(0f, hold - 0.45f));
        }

        private void EnterShiftResult(FurnaceRhythmSnapshot snapshot)
        {
            _track.SetIdle(true);
            _stage.EndBeat();
            _popup.Clear();
            Color rankColor = snapshot.TotalMiss == 0
                ? FurnaceRhythmPalette.ElectricCyan
                : snapshot.TotalMiss <= 2 ? FurnaceRhythmPalette.SafetyOrange : FurnaceRhythmPalette.FactoryCoral;
            _results.Show(snapshot.ShiftRank, rankColor, snapshot.Score, snapshot.TotalPerfect, snapshot.TotalGood, snapshot.TotalMiss,
                snapshot.BestStreak, _history);
        }

        private void ClearHistory()
        {
            for (int i = 0; i < _history.Length; i++)
                _history[i] = default;
        }

        private void BuildInterface()
        {
            FurnaceRhythmArtSource art = new FurnaceRhythmArtSource(_art, _tuning != null ? _tuning.HotBilletSprite : null);

            GameObject canvasObject = new GameObject("Furnace Rhythm HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Draws over the scene's workshop backdrop canvas.
            canvas.sortingOrder = _canvasSortingOrder;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Expand keeps the whole 1920×1080 layout visible on any aspect; edge-anchored HUD blocks use the extra space.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            RectTransform root = FurnaceUi.Stretch(FurnaceUi.Rect(canvasObject.transform, "HUD Root"));

            _stage = new FurnaceForgeStage();
            _stage.Build(FurnaceUi.Stretch(FurnaceUi.Rect(root, "Stage Layer")), art, _stagePosition);

            RectTransform controls = FurnaceUi.Stretch(FurnaceUi.Rect(root, "Timing Layer"));
            _rail = new FurnacePhaseRail();
            _rail.Build(controls, art, new Vector2(0.5f, 0f), new Vector2(0f, 250f));
            _track = new FurnaceTimingTrack();
            _track.Build(controls, art, new Vector2(0.5f, 0f), new Vector2(0f, 120f));
            _track.SetWindows(_targetCenter, _perfectWindow, _goodWindow);

            _popup = new FurnaceJudgmentPopup();
            _popup.Build(FurnaceUi.Stretch(FurnaceUi.Rect(root, "Judgment Layer")), art, _judgmentPosition);

            _hud = new FurnaceHudBar();
            _hud.Build(FurnaceUi.Stretch(FurnaceUi.Rect(root, "Top Bar")), art);

            RectTransform hint = FurnaceUi.Place(FurnaceUi.Rect(root, "Input Hint"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f),
                new Vector2(900f, 30f));
            _hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            TextMeshProUGUI hintText = FurnaceUi.Text(hint, "Hint", "SPACE / CLICK   STRIKE        ESC   MENU", 15f, FurnaceUi.Caption);
            hintText.characterSpacing = 6f;
            FurnaceUi.Stretch(hintText.rectTransform);

            _stage.BuildScreenEffects(FurnaceUi.Stretch(FurnaceUi.Rect(root, "Screen Effects")), art);

            _results = new FurnaceShiftResultsPanel();
            _results.Build(root, art);
            _leave = new FurnaceLeaveConfirmPanel();
            _leave.Build(root, art);
            _built = true;
        }
    }
}
