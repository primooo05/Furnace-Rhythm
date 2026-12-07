using System;
using System.Collections.Generic;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Drives the command-and-response forge (Milestone 02). It owns no rules: it maps the audio clock and timestamped
    /// input onto <see cref="FurnaceForgeSession"/>, grants and saves card rewards through the domain, and publishes a
    /// read-only snapshot and cues for the views and the audio layer (R-3.1, R-3.9, R-6.1).
    /// <para>
    /// Clock: session time is the audio DSP clock (<see cref="AudioSettings.dspTime"/>). Input events carry
    /// realtime-since-startup stamps; they are mapped to DSP time through a smoothed offset sampled every frame, so a
    /// press is judged at the moment it happened rather than the frame that read it. If the DSP clock stops advancing
    /// (audio disabled), realtime is used instead.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceForgeController : MonoBehaviour
    {
        private const int _actionCount = 4;
        private const double _offsetSmoothing = 0.02d;
        private const double _offsetResetSeconds = 0.05d;
        private const double _stalePressSeconds = 0.5d;
        private const float _saveRetrySeconds = 2f;
        private const int _saveAttemptsBeforeReveal = 3;

        [Header("Scenes")]
        [SerializeField] private string loadingScene = "FurnaceRhythmLoading";
        [SerializeField] private string menuScene = "FurnaceRhythmMainMenu";

        [Header("Calibration")]
        [SerializeField, Range(60f, 160f)] private float calibrationBpm = 100f;
        [SerializeField, Range(8, 32)] private int calibrationTaps = 16;

        [Header("Pacing")]
        [Tooltip("Seconds a reward stays on screen before it can be acknowledged, so a press meant for the beat cannot skip it.")]
        [SerializeField, Min(0f)] private float rewardInputLockSeconds = 0.8f;

        private readonly FurnaceForgeSnapshot _snapshot = new FurnaceForgeSnapshot();
        private readonly List<(int action, double time)> _presses = new List<(int, double)>();
        private readonly List<FurnaceForgeCardView> _earned = new List<FurnaceForgeCardView>();
        private FurnaceEconomyRules _economy;
        private int _raceCoinPercent;
        private long _runBaseCoins;
        private readonly Queue<FurnaceRewardEntry> _recovered = new Queue<FurnaceRewardEntry>();
        private readonly List<double> _calibrationErrors = new List<double>();
        private readonly IFurnaceRandom _random = new FurnaceSystemRandom(Environment.TickCount);

        private FurnaceForgeRules _runRules;
        private FurnaceForgeRules _tutorialRules;
        private FurnaceCardCatalog _catalog;
        private FurnaceShiftScoring _scoring = FurnaceShiftScoring.Default;
        private IFurnaceSettingsRepository _settingsRepository;
        private FurnaceSettings _settings = FurnaceSettings.Default;

        private FurnaceForgeSession _session;
        private bool _tutorial;
        private bool _tutorialIntro;
        private bool _tutorialDone;
        private bool _summary;
        private bool _menuOpen;
        private FurnaceForgeView _menuOver;
        private bool _calibrationOpen;
        private bool _collectionOpen;
        private bool _diagnosticsVisible;
        private bool _initialized;

        // Reward being shown, and whether it is safely on disk.
        private FurnaceRewardEntry _revealing;
        private bool _revealFromRecovery;
        private bool _revealSaved;
        private int _saveAttempts;
        private float _nextSaveAt;
        private float _revealShownAt;
        private string _rewardWarning = string.Empty;
        private bool _saveDirty;
        private long _experienceGained;

        // Phrase feedback.
        private string _lastMessage = string.Empty;
        private bool _hasLastPhrase;
        private bool _lastSuccess;
        private long _lastPhraseMeasure = long.MinValue;
        private int _lastGain;
        private double _lastErrorMs = double.NaN;

        // Calibration.
        private FurnaceBeatClock _calibrationClock;
        private bool _calibrationRunning;
        private int _calibrationCandidate;
        private string _calibrationMessage = string.Empty;
        private int _calibrationSerial;

        // Clock mapping.
        private double _dspOffset;
        private bool _offsetReady;
        private double _lastDsp = -1d;
        private double _lastDspChange;
        private bool _useRealtime;
        private double _now;

        // A segment key for the audio layer: changes whenever the beat grid it should follow changes.
        private object _segmentOwner;
        private int _segmentKey = int.MinValue;
        private int _segmentSerial;

        private FurnaceWorkshopController _workshop;
        private InputAction[] _actions;
        private InputAction _pauseAction;
        private InputAction _diagnosticsAction;

        /// <summary>Supplies the validated rules before the first frame.</summary>
        /// <param name="runRules">Rules for the five-workpiece run.</param>
        /// <param name="tutorialRules">Rules for the tutorial practice.</param>
        /// <param name="catalog">Card catalog.</param>
        /// <param name="scoring">Points rules (the active character's race passive); never timing or progress.</param>
        /// <exception cref="ArgumentNullException">A rule set or the catalog is null.</exception>
        /// <exception cref="InvalidOperationException">Already initialized.</exception>
        public void Initialize(FurnaceForgeRules runRules, FurnaceForgeRules tutorialRules, FurnaceCardCatalog catalog, FurnaceShiftScoring scoring)
        {
            if (_initialized)
                throw new InvalidOperationException("The forge controller is already initialized.");
            _runRules = runRules ?? throw new ArgumentNullException(nameof(runRules));
            _tutorialRules = tutorialRules ?? throw new ArgumentNullException(nameof(tutorialRules));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _scoring = scoring;
            _initialized = true;
        }

        /// <summary>Sets the economy, which decides the Forge Coins each workpiece pays and the equipped hammer's look.</summary>
        /// <param name="economy">Economy rules, or null for no coin rewards.</param>
        /// <param name="raceCoinPercent">The active smith's race Forge Coin Gain, in percent.</param>
        public void UseEconomy(FurnaceEconomyRules economy, int raceCoinPercent = 0)
        {
            _economy = economy;
            _raceCoinPercent = raceCoinPercent;
        }

        private static FurnaceCharacter ActiveCharacter
        {
            get
            {
                FurnacePlayerAccount account = FurnacePlayerStore.Account;
                return account != null ? account.ActiveCharacter : null;
            }
        }

        private bool SessionRunning
        {
            get
            {
                if (_session == null)
                    return false;
                FurnaceForgeState state = _session.State;
                return state == FurnaceForgeState.CountIn || state == FurnaceForgeState.Demonstration || state == FurnaceForgeState.Command ||
                       state == FurnaceForgeState.Response;
            }
        }

        private void Awake()
        {
            _settingsRepository = new FurnacePlayerPrefsSettingsRepository();
            _settings = _settingsRepository.Load();
            _calibrationCandidate = _settings.InputOffsetMs;
            CreateInput();
        }

        private void OnEnable()
        {
            foreach (InputAction action in _actions)
                action.Enable();
            _pauseAction.Enable();
            _diagnosticsAction.Enable();
            FurnaceForgeEventBus.CommandRequested += OnCommand;
            FurnaceForgeEventBus.ActionButtonPressed += OnActionButton;
            BindWorkshop();
        }

        private void OnDisable()
        {
            foreach (InputAction action in _actions)
                action.Disable();
            _pauseAction.Disable();
            _diagnosticsAction.Disable();
            FurnaceForgeEventBus.CommandRequested -= OnCommand;
            FurnaceForgeEventBus.ActionButtonPressed -= OnActionButton;
            if (_workshop != null)
                _workshop.CraftStarted -= OnCraftStarted;
            _workshop = null;
            SaveIfDirty();
        }

        private void OnDestroy()
        {
            foreach (InputAction action in _actions)
                action.Dispose();
            _pauseAction.Dispose();
            _diagnosticsAction.Dispose();
        }

        private void OnApplicationQuit()
        {
            SaveIfDirty();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                PauseForInterruption();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                PauseForInterruption();
        }

        private void Start()
        {
            if (!_initialized)
                Initialize(FurnaceDefaultForge.CreateRules(), FurnaceDefaultForge.CreateTutorialRules(), FurnaceDefaultCards.CreateCatalog(),
                    FurnaceShiftScoring.Default);

            BindWorkshop();
            _now = SampleClock();
            // Cards granted but never acknowledged (the game closed during a reveal) are shown first: they were saved before
            // their reveal, so nothing is lost and nothing is granted twice.
            FurnaceCharacter character = ActiveCharacter;
            if (character != null)
            {
                foreach (FurnaceRewardEntry entry in character.Rewards.Unrevealed())
                    _recovered.Enqueue(entry);
            }

            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            _tutorialIntro = account == null || !account.TutorialCompleted;
            ShowNextRecovered();
            // Arriving from the main menu's SHOP opens the shop, unless a recovered card reveal must be acknowledged first.
            if (FurnaceForgeEntry.Take() == FurnaceForgeEntryPage.Shop && _workshop != null && _revealing == null)
                _workshop.Open(FurnaceWorkshopPage.Shop);
            Publish();
        }

        private void Update()
        {
            _now = SampleClock();

            // Presses are processed before the session advances, so a press is judged against the phrase it was meant for.
            if (_presses.Count > 0)
            {
                foreach ((int action, double time) press in _presses)
                    HandlePress(press.action, press.time);
                _presses.Clear();
            }

            if (_session != null && !_menuOpen && !_calibrationOpen)
                _session.Update(_now);
            DrainSessionEvents();
            UpdateCalibration();

            if (_revealing != null && !_revealSaved && Time.unscaledTime >= _nextSaveAt)
                TrySaveReveal();
            else if (_saveDirty && Time.unscaledTime >= _nextSaveAt)
                SaveIfDirty();

            Publish();
        }

        // ---------------------------------------------------------------- Clock

        private double SampleClock()
        {
            double realtime = Time.realtimeSinceStartupAsDouble;
            double dsp = AudioSettings.dspTime;
            if (dsp != _lastDsp)
            {
                _lastDsp = dsp;
                _lastDspChange = realtime;
                _useRealtime = false;
            }
            else if (realtime - _lastDspChange > 0.5d)
            {
                _useRealtime = true;
            }

            if (!_useRealtime)
            {
                double sample = dsp - realtime;
                if (!_offsetReady || Math.Abs(sample - _dspOffset) > _offsetResetSeconds)
                    _dspOffset = sample;
                else
                    _dspOffset += (sample - _dspOffset) * _offsetSmoothing;
                _offsetReady = true;
            }

            double now = realtime + (_useRealtime ? 0d : _dspOffset);
            // Never let session time run backwards, whatever the clocks do.
            return Math.Max(now, _now);
        }

        private double ToSessionTime(double realtime)
        {
            return realtime + (_useRealtime ? 0d : _dspOffset);
        }

        // ---------------------------------------------------------------- Input

        private void CreateInput()
        {
            string[][] bindings =
            {
                new[] { "<Keyboard>/d", "<Keyboard>/leftArrow", "<Gamepad>/buttonWest" },
                new[] { "<Keyboard>/f", "<Keyboard>/upArrow", "<Gamepad>/buttonNorth" },
                new[] { "<Keyboard>/j", "<Keyboard>/downArrow", "<Gamepad>/buttonSouth" },
                new[] { "<Keyboard>/k", "<Keyboard>/rightArrow", "<Gamepad>/buttonEast" }
            };

            _actions = new InputAction[_actionCount];
            for (int index = 0; index < _actionCount; index++)
            {
                // A Button action performs once per press: holding a key never repeats.
                InputAction action = new InputAction(((FurnaceForgeAction)index).ToString(), InputActionType.Button);
                foreach (string binding in bindings[index])
                    action.AddBinding(binding);
                int captured = index;
                action.performed += context => QueuePress(captured, context.time);
                _actions[index] = action;
            }

            _pauseAction = new InputAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/escape");
            _pauseAction.AddBinding("<Gamepad>/start");
            _pauseAction.performed += _ => TogglePause();

            _diagnosticsAction = new InputAction("Diagnostics", InputActionType.Button, "<Keyboard>/f3");
            _diagnosticsAction.performed += _ => _diagnosticsVisible = DiagnosticsAllowed && !_diagnosticsVisible;
        }

        private static bool DiagnosticsAllowed => Application.isEditor || Debug.isDebugBuild;

        private void QueuePress(int action, double eventTime)
        {
            double realtime = Time.realtimeSinceStartupAsDouble;
            // Event stamps share realtimeSinceStartup's base; anything implausible is replaced with the read time.
            if (double.IsNaN(eventTime) || Math.Abs(realtime - eventTime) > _stalePressSeconds)
                eventTime = realtime;
            _presses.Add((action, ToSessionTime(eventTime)));
        }

        private void OnActionButton(int action)
        {
            QueuePress(action, Time.realtimeSinceStartupAsDouble);
        }

        private void HandlePress(int actionIndex, double time)
        {
            if (_menuOpen)
                return;
            FurnaceForgeAction action = (FurnaceForgeAction)actionIndex;
            if (_calibrationOpen)
            {
                RecordCalibrationTap(time);
                return;
            }

            if (_workshop != null && _workshop.IsShowing)
            {
                _workshop.OnActionPressed();
                return;
            }

            if (_tutorialIntro && _session == null)
            {
                _snapshot.TutorialTried[actionIndex] = true;
                Raise(FurnaceForgeCueKind.ActionPressed, actionIndex, FurnaceForgeMark.Pending, -1, true);
                return;
            }

            if (!SessionRunning)
                return;

            FurnaceCaptureStatus status = _session.Press(action, time, out int position);
            Raise(FurnaceForgeCueKind.ActionPressed, actionIndex, FurnaceForgeMark.Pending, position, status == FurnaceCaptureStatus.Credited);
        }

        // ---------------------------------------------------------------- Commands

        private void OnCommand(FurnaceForgeCommand command)
        {
            switch (command)
            {
                case FurnaceForgeCommand.Pause:
                    OpenMenu();
                    break;
                case FurnaceForgeCommand.Resume:
                    CloseMenu();
                    break;
                case FurnaceForgeCommand.Restart:
                    RestartCurrent();
                    break;
                case FurnaceForgeCommand.Continue:
                    Acknowledge();
                    break;
                case FurnaceForgeCommand.MainMenu:
                    LeaveToMenu();
                    break;
                case FurnaceForgeCommand.ReplayTutorial:
                    ReplayTutorial();
                    break;
                case FurnaceForgeCommand.OpenCalibration:
                    OpenCalibration();
                    break;
                case FurnaceForgeCommand.CloseCalibration:
                    _calibrationOpen = false;
                    _calibrationRunning = false;
                    break;
                case FurnaceForgeCommand.StartCalibration:
                    StartCalibration();
                    break;
                case FurnaceForgeCommand.SaveCalibration:
                    SaveCalibration();
                    break;
                case FurnaceForgeCommand.OffsetDown:
                    _calibrationCandidate = FurnaceCalibration.Clamp(_calibrationCandidate - 5);
                    break;
                case FurnaceForgeCommand.OffsetUp:
                    _calibrationCandidate = FurnaceCalibration.Clamp(_calibrationCandidate + 5);
                    break;
                case FurnaceForgeCommand.ToggleReducedEffects:
                    ChangeSettings(_settingsRepository.Load().WithReducedEffects(!_settings.ReducedEffects));
                    break;
                case FurnaceForgeCommand.StartRun:
                case FurnaceForgeCommand.ForgeAgain:
                    if (!_menuOpen && !_calibrationOpen && _revealing == null && !WorkshopShowing)
                    {
                        // A plain shift replaces any craft run; the craft is settled by the cancellation rule.
                        _workshop?.AbandonCraft();
                        StartRun();
                    }

                    break;
                case FurnaceForgeCommand.OpenMine:
                case FurnaceForgeCommand.OpenRecipes:
                case FurnaceForgeCommand.OpenArmory:
                case FurnaceForgeCommand.OpenShop:
                    if (_workshop != null && !SessionRunning && _revealing == null && !_calibrationOpen && !_menuOpen && !_collectionOpen)
                        _workshop.Open(command == FurnaceForgeCommand.OpenMine ? FurnaceWorkshopPage.Mine
                            : command == FurnaceForgeCommand.OpenRecipes ? FurnaceWorkshopPage.Recipes
                            : command == FurnaceForgeCommand.OpenArmory ? FurnaceWorkshopPage.Armory
                            : FurnaceWorkshopPage.Shop);
                    break;
                case FurnaceForgeCommand.OpenCollection:
                    // Browsing never interrupts a phrase: only from a menu or between runs.
                    if (!SessionRunning && _revealing == null && !_calibrationOpen)
                        _collectionOpen = true;
                    break;
                case FurnaceForgeCommand.CloseCollection:
                    _collectionOpen = false;
                    break;
                case FurnaceForgeCommand.BeginTutorialPractice:
                    if (_tutorialIntro && _session == null && !_menuOpen)
                        StartTutorial();
                    break;
            }
        }

        private bool WorkshopShowing => _workshop != null && _workshop.IsShowing;

        // The workshop may be added after this component wakes (the composition root adds it), so it is bound on enable and
        // again on the first frame.
        private void BindWorkshop()
        {
            if (_workshop != null)
                return;
            _workshop = GetComponent<FurnaceWorkshopController>();
            if (_workshop != null)
                _workshop.CraftStarted += OnCraftStarted;
        }

        private void OnCraftStarted(string weaponName)
        {
            // The craft has used up its materials and been saved; its rhythm run starts now.
            StartRun();
        }

        private void TogglePause()
        {
            if (WorkshopShowing && !_menuOpen && !_calibrationOpen && !_collectionOpen)
            {
                _workshop.Back();
            }
            else if (_collectionOpen)
            {
                _collectionOpen = false;
            }
            else if (_calibrationOpen)
            {
                _calibrationOpen = false;
                _calibrationRunning = false;
            }
            else if (_menuOpen)
            {
                CloseMenu();
            }
            else
            {
                OpenMenu();
            }
        }

        private void PauseForInterruption()
        {
            if (SessionRunning && !_menuOpen)
                OpenMenu();
        }

        private void OpenMenu()
        {
            if (_menuOpen)
                return;
            FurnaceForgeView current = CurrentView();
            if (SessionRunning && !_session.Pause(_now))
            {
                // Pausing was itself a boundary and completed the workpiece: show its reward instead.
                DrainSessionEvents();
                return;
            }

            _menuOver = current;
            _menuOpen = true;
        }

        private void CloseMenu()
        {
            if (!_menuOpen)
                return;
            _menuOpen = false;
            _calibrationOpen = false;
            _calibrationRunning = false;
            // Every resume starts over with a fresh count-in on a new beat grid.
            if (_session != null && _session.State == FurnaceForgeState.Paused)
                _session.Resume(_now);
        }

        private void StartRun()
        {
            _tutorial = false;
            _tutorialIntro = false;
            _tutorialDone = false;
            _summary = false;
            _earned.Clear();
            _runBaseCoins = 0L;
            _experienceGained = 0;
            ResetPhraseFeedback();
            _session = new FurnaceForgeSession(_runRules, CreateJudge(_runRules), _scoring, NewRunId());
            _session.Start(_now);
        }

        private void StartTutorial()
        {
            _tutorial = true;
            _tutorialDone = false;
            _summary = false;
            ResetPhraseFeedback();
            _session = new FurnaceForgeSession(_tutorialRules, CreateJudge(_tutorialRules), FurnaceShiftScoring.Default, NewRunId(), true);
            _session.Start(_now);
        }

        private void RestartCurrent()
        {
            _menuOpen = false;
            _calibrationOpen = false;
            if (_revealing != null)
                return;
            if (_tutorial && _session != null)
                StartTutorial();
            else if (_session != null || _summary)
                StartRun();
        }

        private void ReplayTutorial()
        {
            if (_revealing != null)
                return;
            _workshop?.AbandonCraft();
            _menuOpen = false;
            _calibrationOpen = false;
            _session = null;
            _tutorial = false;
            _tutorialDone = false;
            _summary = false;
            _tutorialIntro = true;
            Array.Clear(_snapshot.TutorialTried, 0, _snapshot.TutorialTried.Length);
            ResetPhraseFeedback();
        }

        private void LeaveToMenu()
        {
            _workshop?.AbandonCraft();
            SaveIfDirty();
            FurnaceSceneLoader.TryLoadThroughLoadingScreen(menuScene, loadingScene);
        }

        private FurnaceTimingJudge CreateJudge(FurnaceForgeRules rules)
        {
            return new FurnaceTimingJudge(rules.Windows, FurnaceCalibration.Clamp(_settings.InputOffsetMs));
        }

        private static string NewRunId()
        {
            return Guid.NewGuid().ToString("N");
        }

        // ---------------------------------------------------------------- Session events

        private void DrainSessionEvents()
        {
            if (_session == null)
                return;
            foreach (FurnaceForgeEvent forgeEvent in _session.DrainEvents())
            {
                switch (forgeEvent.Kind)
                {
                    case FurnaceForgeEventKind.PositionPressed:
                    {
                        FurnaceForgeMark mark = Mark(forgeEvent.Outcome);
                        FurnacePhraseCapture capture = _session.Capture;
                        if (capture != null && capture.HasPress(forgeEvent.Position))
                            _lastErrorMs = capture.PositionResult(forgeEvent.Position).SignedErrorSeconds * 1000d;
                        Raise(FurnaceForgeCueKind.Judged, (int)forgeEvent.Action, mark, forgeEvent.Position, true);
                        break;
                    }
                    case FurnaceForgeEventKind.PositionMissed:
                        Raise(FurnaceForgeCueKind.Judged, (int)forgeEvent.Action, FurnaceForgeMark.Miss, forgeEvent.Position, false);
                        break;
                    case FurnaceForgeEventKind.PhraseResolved:
                        _hasLastPhrase = true;
                        _lastSuccess = forgeEvent.Phrase.Success;
                        _lastPhraseMeasure = _session.CommandMeasure;
                        _lastGain = 0;
                        _lastMessage = DescribePhrase(forgeEvent.Phrase);
                        Raise(forgeEvent.Phrase.Success ? FurnaceForgeCueKind.PhraseSuccess : FurnaceForgeCueKind.PhraseFailed, -1,
                            FurnaceForgeMark.Pending, -1, forgeEvent.Phrase.Success);
                        break;
                    case FurnaceForgeEventKind.ProgressApplied:
                        _lastGain = forgeEvent.Amount;
                        break;
                    case FurnaceForgeEventKind.FeverActivated:
                        Raise(FurnaceForgeCueKind.FeverOn);
                        break;
                    case FurnaceForgeEventKind.FeverEnded:
                        Raise(FurnaceForgeCueKind.FeverOff);
                        break;
                    case FurnaceForgeEventKind.WorkpieceCompleted:
                        Raise(FurnaceForgeCueKind.WorkpieceComplete);
                        OnWorkpieceCompleted();
                        break;
                    case FurnaceForgeEventKind.RunFinished:
                        OnRunFinished();
                        break;
                }
            }
        }

        private static string DescribePhrase(FurnacePhraseResult phrase)
        {
            if (phrase.Success)
                return phrase.PerfectCount == FurnaceRhythmRecipe.PhraseLength ? "FLAWLESS PHRASE" : "CLEAN PHRASE";
            if ((phrase.Failure & FurnacePhraseFailure.WrongAction) != 0)
                return "WRONG ACTION";
            if ((phrase.Failure & FurnacePhraseFailure.MissedBeat) != 0)
                return "MISSED BEAT";
            return "OFF THE BEAT";
        }

        private void OnWorkpieceCompleted()
        {
            if (_tutorial)
            {
                FurnacePlayerAccount account = FurnacePlayerStore.Account;
                if (account != null && !account.TutorialCompleted)
                {
                    account.TutorialCompleted = true;
                    _saveDirty = true;
                    SaveIfDirty();
                }

                _tutorialDone = true;
                _tutorialIntro = false;
                return;
            }

            FurnaceWorkpiece workpiece = _session.Workpiece;
            FurnaceCharacter character = ActiveCharacter;
            _revealFromRecovery = false;
            _revealShownAt = Time.unscaledTime;
            _rewardWarning = string.Empty;
            if (character == null)
            {
                // Played without a smith (straight from the editor): nothing can be granted, and the reveal says so.
                _revealing = null;
                _rewardWarning = "NO SMITH SELECTED · START FROM THE MAIN MENU TO COLLECT CARDS";
                return;
            }

            character.Stats.RecordWorkpiece(workpiece.Quality());
            long coins = 0L;
            long baseCoins = 0L;
            if (_economy != null)
            {
                bool finishesRun = workpiece.Index + 1 >= _session.Rules.Stages.Count;
                baseCoins = _economy.Coins.ForWorkpiece(workpiece.Quality(), finishesRun, 0);
                coins = _economy.Coins.ForWorkpiece(workpiece.Quality(), finishesRun, _economy.Hammers.EquippedOf(character).CoinBonusPercent, _runBaseCoins,
                    _raceCoinPercent);
            }

            // The card and the coins are recorded in one ledger entry, so a repeated completion pays neither twice.
            FurnaceCardGrant grant = FurnaceCardRewards.GrantOnce(character, _session.RunId, workpiece.Index, _catalog, _session.Stage.CardTable,
                _random, coins);
            if (!grant.AlreadyGranted)
                _runBaseCoins += baseCoins;
            character.Rewards.TryGet(grant.Key, out FurnaceRewardEntry entry);
            _revealing = entry;
            _saveAttempts = 0;
            _revealSaved = false;
            // The grant is written to disk before the card is shown.
            TrySaveReveal();
        }

        private void TrySaveReveal()
        {
            _saveAttempts++;
            _revealSaved = FurnacePlayerStore.Save();
            if (!_revealSaved)
            {
                _nextSaveAt = Time.unscaledTime + _saveRetrySeconds;
                _rewardWarning = _saveAttempts >= _saveAttemptsBeforeReveal
                    ? "COULD NOT SAVE YET · THE CARD IS KEPT AND SAVING WILL RETRY"
                    : "SAVING…";
                _saveDirty = true;
                if (_saveAttempts == _saveAttemptsBeforeReveal)
                {
                    _revealShownAt = Time.unscaledTime;
                    Raise(FurnaceForgeCueKind.RewardRevealed);
                }
            }
            else
            {
                _rewardWarning = string.Empty;
                _saveDirty = false;
                if (_saveAttempts <= _saveAttemptsBeforeReveal)
                {
                    _revealShownAt = Time.unscaledTime;
                    Raise(FurnaceForgeCueKind.RewardRevealed);
                }
            }
        }

        private bool RevealVisible => _revealing != null && (_revealSaved || _saveAttempts >= _saveAttemptsBeforeReveal);

        private void Acknowledge()
        {
            if (_menuOpen || _calibrationOpen)
                return;
            if (_tutorialDone)
            {
                StartRun();
                return;
            }

            bool waitingOnWorkpiece = _session != null && _session.State == FurnaceForgeState.WorkpieceComplete;
            if (_revealing == null && !waitingOnWorkpiece)
                return;
            if ((_revealing != null && !RevealVisible) || Time.unscaledTime - _revealShownAt < rewardInputLockSeconds)
                return;

            if (_revealing != null)
            {
                FurnaceCharacter character = ActiveCharacter;
                if (character != null && character.Rewards.MarkRevealed(_revealing.Key))
                    _saveDirty = true;
                if (!_revealFromRecovery)
                    _earned.Add(ToCardView(_revealing, _earned.Count + 1));
                _revealing = null;
                SaveIfDirty();
            }

            _rewardWarning = string.Empty;
            if (_revealFromRecovery)
            {
                ShowNextRecovered();
                return;
            }

            if (_session != null && _session.State == FurnaceForgeState.WorkpieceComplete)
            {
                ResetPhraseFeedback();
                _session.Continue(_now);
                DrainSessionEvents();
            }
        }

        private void ShowNextRecovered()
        {
            _revealing = null;
            _revealFromRecovery = false;
            if (_recovered.Count == 0)
                return;
            _revealing = _recovered.Dequeue();
            _revealFromRecovery = true;
            _revealSaved = true;
            _saveAttempts = 0;
            _revealShownAt = Time.unscaledTime;
            _rewardWarning = "RECOVERED FROM YOUR LAST SHIFT";
            Raise(FurnaceForgeCueKind.RewardRevealed);
        }

        private void OnRunFinished()
        {
            _summary = true;
            FurnaceCharacter character = ActiveCharacter;
            if (character != null)
            {
                // The workshop settles first (run reward, craft result) so one save holds all of it.
                _workshop?.OnRunFinished(new FurnaceRunPerformance(_session.PerfectCount, _session.GoodCount, _session.MissCount,
                    _session.WrongActionCount, _session.PhraseCount, _session.SuccessfulPhrases, _session.Combo.BestCombo,
                    _session.Combo.FeverActivations, _session.CompletedWorkpieces.Count, _session.Rules.Stages.Count));
                long before = character.Progression.Experience;
                character.RecordCompletedShift(Math.Max(0, _session.Score), Math.Max(0, _session.Combo.BestCombo));
                _experienceGained = character.Progression.Experience - before;
                _saveDirty = true;
                SaveIfDirty();
            }

            Raise(FurnaceForgeCueKind.RunComplete);
        }

        private void SaveIfDirty()
        {
            if (!_saveDirty)
                return;
            _saveDirty = !FurnacePlayerStore.Save();
            if (_saveDirty)
                _nextSaveAt = Time.unscaledTime + _saveRetrySeconds;
        }

        private FurnaceForgeCardView ToCardView(FurnaceRewardEntry entry, int workpiece)
        {
            FurnaceCharacter character = ActiveCharacter;
            FurnaceForgeCardView view = new FurnaceForgeCardView
            {
                Id = entry.CardId,
                IsNew = entry.IsNew,
                Owned = character != null ? character.Cards.CountOf(entry.CardId) : 0,
                Workpiece = workpiece,
                Coins = entry.Coins
            };
            if (_catalog.TryGet(entry.CardId, out FurnaceCardDefinition card))
            {
                view.Name = card.DisplayName;
                view.Rarity = (int)card.Rarity;
                view.Motif = card.Motif;
            }
            else
            {
                view.Name = entry.CardId;
            }

            return view;
        }

        private void ResetPhraseFeedback()
        {
            _hasLastPhrase = false;
            _lastSuccess = false;
            _lastMessage = string.Empty;
            _lastGain = 0;
            _lastPhraseMeasure = long.MinValue;
            _lastErrorMs = double.NaN;
        }

        // ---------------------------------------------------------------- Calibration

        private void OpenCalibration()
        {
            if (SessionRunning && !_menuOpen)
                OpenMenu();
            _calibrationOpen = true;
            _calibrationRunning = false;
            _calibrationCandidate = _settings.InputOffsetMs;
            _calibrationMessage = "TAP ANY ACTION KEY ON EACH CLICK · OR NUDGE THE OFFSET BY HAND";
        }

        private void StartCalibration()
        {
            if (!_calibrationOpen)
                return;
            _calibrationErrors.Clear();
            _calibrationClock = new FurnaceBeatClock(calibrationBpm, _now + 1d);
            _calibrationRunning = true;
            _calibrationSerial++;
            _calibrationMessage = "TAP WITH THE CLICK";
        }

        private void RecordCalibrationTap(double time)
        {
            Raise(FurnaceForgeCueKind.CalibrationTap, -1, FurnaceForgeMark.Pending, -1, _calibrationRunning);
            if (!_calibrationRunning || _calibrationClock == null)
                return;
            double position = _calibrationClock.BeatPosition(time);
            long nearest = (long)Math.Round(position);
            if (nearest < 0)
                return;
            // Raw error: the offset being measured must not already be applied.
            _calibrationErrors.Add((time - _calibrationClock.TimeOfBeat(nearest)) * 1000d);
            if (_calibrationErrors.Count < calibrationTaps)
                return;

            _calibrationRunning = false;
            if (FurnaceCalibration.TryEstimate(_calibrationErrors, out int offset, out int accepted))
            {
                _calibrationCandidate = offset;
                _calibrationMessage = "MEASURED " + Signed(offset) + " MS FROM " + accepted + " TAPS · SAVE TO USE IT";
            }
            else
            {
                _calibrationMessage = "TAPS WERE TOO UNEVEN · TRY AGAIN";
            }
        }

        private void UpdateCalibration()
        {
            if (_calibrationRunning && _calibrationClock != null && _calibrationClock.BeatPosition(_now) > calibrationTaps + 8)
            {
                _calibrationRunning = false;
                _calibrationMessage = "TIMED OUT · TRY AGAIN";
            }
        }

        private void SaveCalibration()
        {
            if (!_calibrationOpen)
                return;
            ChangeSettings(_settingsRepository.Load().WithInputOffset(FurnaceCalibration.Clamp(_calibrationCandidate)));
            _calibrationMessage = "SAVED · " + Signed(_settings.InputOffsetMs) + " MS";
            if (_session != null)
                _session.UseJudge(CreateJudge(_session.Rules));
        }

        private void ChangeSettings(FurnaceSettings settings)
        {
            _settings = settings;
            _settingsRepository.Save(settings);
        }

        private static string Signed(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }

        // ---------------------------------------------------------------- Snapshot

        private FurnaceForgeView CurrentView()
        {
            if (_calibrationOpen)
                return FurnaceForgeView.Calibration;
            if (_collectionOpen)
                return FurnaceForgeView.Collection;
            if (_menuOpen)
                return FurnaceForgeView.Paused;
            if (WorkshopShowing)
                return FurnaceForgeView.Workshop;
            if (RevealVisible || (_session != null && _session.State == FurnaceForgeState.WorkpieceComplete && !_tutorial))
                return FurnaceForgeView.Reward;
            if (_revealing != null && _revealFromRecovery)
                return FurnaceForgeView.Reward;
            if (_tutorialDone)
                return FurnaceForgeView.TutorialDone;
            if (_summary)
                return FurnaceForgeView.Summary;
            if (_session == null)
                return _tutorialIntro ? FurnaceForgeView.TutorialIntro : FurnaceForgeView.Idle;

            switch (_session.State)
            {
                case FurnaceForgeState.CountIn: return FurnaceForgeView.CountIn;
                case FurnaceForgeState.Demonstration: return FurnaceForgeView.Demonstration;
                case FurnaceForgeState.Command: return FurnaceForgeView.Command;
                case FurnaceForgeState.Response: return FurnaceForgeView.Response;
                case FurnaceForgeState.Paused: return FurnaceForgeView.Paused;
                case FurnaceForgeState.Finished: return FurnaceForgeView.Summary;
                default: return FurnaceForgeView.Idle;
            }
        }

        private void Publish()
        {
            FurnaceForgeSnapshot s = _snapshot;
            s.View = CurrentView();
            s.ViewBeforePause = _menuOpen ? _menuOver : s.View;
            s.Tutorial = _tutorial || _tutorialIntro || _tutorialDone;
            s.Now = _now;
            s.ReducedEffects = _settings.ReducedEffects;
            s.MasterVolume = _settings.MasterVolume;
            s.MusicVolume = _settings.MusicVolume;
            s.EffectsVolume = _settings.EffectsVolume;
            s.InputOffsetMs = _settings.InputOffsetMs;
            s.LastErrorMs = _lastErrorMs;
            s.DiagnosticsAllowed = DiagnosticsAllowed && _diagnosticsVisible;
            s.RewardWarning = _rewardWarning;
            s.ExperienceGained = _experienceGained;
            s.EarnedCards = _earned.ToArray();
            s.Reward = RevealVisible ? ToCardView(_revealing, _earned.Count + 1) : null;
            long earnedCoins = 0L;
            foreach (FurnaceForgeCardView card in _earned)
                earnedCoins += card.Coins;
            s.CoinsEarned = earnedCoins;
            FurnaceCharacter owner = ActiveCharacter;
            s.ForgeCoins = owner != null ? owner.Wallet.ForgeCoins : 0L;
            if (_economy != null)
            {
                FurnaceHammerDefinition hammer = _economy.Hammers.EquippedOf(owner);
                s.HammerSparkColor = hammer.SparkColor;
                s.HammerTint = hammer.HeadTint;
                s.HammerPitch = (float)hammer.StrikePitch;
            }

            s.CalibrationTaps = _calibrationErrors.Count;
            s.CalibrationTapsNeeded = calibrationTaps;
            s.CalibrationRunning = _calibrationRunning;
            s.CalibrationCandidateMs = _calibrationCandidate;
            s.CalibrationMessage = _calibrationMessage;

            s.HasLastPhrase = _hasLastPhrase;
            s.LastPhraseSuccess = _lastSuccess;
            s.LastPhraseMeasure = _lastPhraseMeasure;
            s.LastPhraseMessage = _lastMessage;
            s.LastProgressGain = _lastGain;

            if (_calibrationOpen && _calibrationRunning && _calibrationClock != null)
            {
                UpdateSegment(_calibrationClock, _calibrationSerial);
                s.SegmentStart = _calibrationClock.StartTime;
                s.SecondsPerBeat = _calibrationClock.SecondsPerBeat;
                s.Bpm = _calibrationClock.Bpm;
                s.BeatPosition = _calibrationClock.BeatPosition(_now);
            }
            else if (_session != null && _session.Clock != null)
            {
                UpdateSegment(_session, _session.Segment);
                s.SegmentStart = _session.Clock.StartTime;
                s.SecondsPerBeat = _session.Clock.SecondsPerBeat;
                s.Bpm = _session.Clock.Bpm;
                s.BeatPosition = _session.Clock.BeatPosition(_now);
            }

            s.Segment = _segmentSerial;
            s.HasCharacter = ActiveCharacter != null;
            FillCollection(s);
            FillSession(s);
            s.TutorialText = TutorialText(s.View);
            FurnaceForgeEventBus.Publish(s);
        }

        private void FillCollection(FurnaceForgeSnapshot s)
        {
            FurnaceCharacter character = ActiveCharacter;
            s.CollectionOwned = character != null ? character.Cards.Distinct : 0;
            if (!_collectionOpen)
            {
                if (s.Collection.Length > 0)
                    s.Collection = Array.Empty<FurnaceForgeCardView>();
                return;
            }

            if (s.Collection.Length != _catalog.Cards.Count)
            {
                s.Collection = new FurnaceForgeCardView[_catalog.Cards.Count];
                for (int index = 0; index < s.Collection.Length; index++)
                {
                    FurnaceCardDefinition card = _catalog.Cards[index];
                    s.Collection[index] = new FurnaceForgeCardView
                    {
                        Id = card.Id, Name = card.DisplayName, Rarity = (int)card.Rarity, Motif = card.Motif, Workpiece = index + 1
                    };
                }
            }

            foreach (FurnaceForgeCardView view in s.Collection)
                view.Owned = character != null ? character.Cards.CountOf(view.Id) : 0;
        }

        private void UpdateSegment(object owner, int key)
        {
            if (ReferenceEquals(owner, _segmentOwner) && key == _segmentKey)
                return;
            _segmentOwner = owner;
            _segmentKey = key;
            _segmentSerial++;
        }

        private void FillSession(FurnaceForgeSnapshot s)
        {
            for (int index = 0; index < 4; index++)
            {
                s.Pressed[index] = -1;
                s.Marks[index] = FurnaceForgeMark.Pending;
                s.ErrorsMs[index] = double.NaN;
            }

            if (_session == null)
            {
                FurnaceForgeStageRules first = (_tutorialIntro ? _tutorialRules : _runRules).Stages[0];
                for (int index = 0; index < 4; index++)
                    s.Phrase[index] = (int)first.Recipe.Phrase[index];
                s.Workpiece = 1;
                s.WorkpieceCount = _runRules.Stages.Count;
                s.RecipeName = first.Recipe.DisplayName;
                s.Progress = 0;
                s.ProgressRequired = first.Recipe.RequiredProgress;
                s.CueSpeed = first.CueSpeed;
                s.Bpm = first.Bpm;
                s.Score = s.Combo = s.BestCombo = s.FeverActivations = 0;
                s.FeverActive = false;
                s.Phrases = s.SuccessfulPhrases = s.PerfectCount = s.GoodCount = s.MissCount = s.WrongActionCount = 0;
                s.FeverThreshold = _runRules.FeverThreshold;
                s.FeverMultiplier = _runRules.FeverMultiplier;
                s.HasDemonstration = false;
                s.CommandMeasure = 1;
                return;
            }

            FurnaceForgeSession session = _session;
            FurnaceRhythmRecipe recipe = session.Workpiece.Recipe;
            for (int index = 0; index < 4; index++)
                s.Phrase[index] = (int)recipe.Phrase[index];
            s.Workpiece = session.StageIndex + 1;
            s.WorkpieceCount = session.Rules.Stages.Count;
            s.RecipeName = recipe.DisplayName;
            s.Progress = session.Workpiece.Progress;
            s.ProgressRequired = recipe.RequiredProgress;
            s.CueSpeed = session.Stage.CueSpeed;
            s.Score = session.Score;
            s.Combo = session.Combo.Combo;
            s.BestCombo = session.Combo.BestCombo;
            s.FeverActive = session.Combo.FeverActive;
            s.FeverActivations = session.Combo.FeverActivations;
            s.FeverThreshold = session.Rules.FeverThreshold;
            s.FeverMultiplier = session.Rules.FeverMultiplier;
            s.Phrases = session.PhraseCount;
            s.SuccessfulPhrases = session.SuccessfulPhrases;
            s.PerfectCount = session.PerfectCount;
            s.GoodCount = session.GoodCount;
            s.MissCount = session.MissCount;
            s.WrongActionCount = session.WrongActionCount;
            s.CommandMeasure = session.CommandMeasure;
            s.HasDemonstration = session.FirstCommandMeasure > 1;

            // Marks come straight from the domain each frame: the live command, or the phrase the forge is answering.
            if (session.State == FurnaceForgeState.Command && session.Capture != null)
            {
                FurnacePhraseCapture capture = session.Capture;
                for (int index = 0; index < 4; index++)
                {
                    if (capture.HasPress(index))
                    {
                        FurnacePositionResult position = capture.PositionResult(index);
                        s.Pressed[index] = (int)capture.PressedAction(index);
                        s.Marks[index] = Mark(position.Outcome);
                        s.ErrorsMs[index] = position.SignedErrorSeconds * 1000d;
                    }
                    else if (capture.IsMissed(index, _now) || capture.IsFinalized)
                    {
                        s.Marks[index] = FurnaceForgeMark.Miss;
                    }
                }
            }
            else if (session.State != FurnaceForgeState.CountIn && session.State != FurnaceForgeState.Demonstration && session.LastPhrase != null &&
                     _hasLastPhrase)
            {
                IReadOnlyList<FurnacePositionResult> positions = session.LastPhrase.Positions;
                for (int index = 0; index < positions.Count && index < 4; index++)
                {
                    FurnacePositionResult position = positions[index];
                    s.Marks[index] = Mark(position.Outcome);
                    if (position.HasPress)
                    {
                        s.Pressed[index] = (int)position.Pressed;
                        s.ErrorsMs[index] = position.SignedErrorSeconds * 1000d;
                    }
                }
            }
        }

        private string TutorialText(FurnaceForgeView view)
        {
            switch (view)
            {
                case FurnaceForgeView.TutorialIntro:
                    return "FOUR ACTIONS FORGE EVERY PIECE.  PRESS EACH KEY ONCE TO FEEL IT, THEN BEGIN PRACTICE.";
                case FurnaceForgeView.CountIn when _tutorial:
                    return "LISTEN TO THE COUNT-IN.  ONE, TWO, THREE, FOUR.";
                case FurnaceForgeView.Demonstration when _tutorial:
                    return "WATCH AND LISTEN: THE FORGE PLAYS THE PHRASE FIRST.";
                case FurnaceForgeView.Command when _tutorial:
                    return "YOUR COMMAND: PLAY THE FOUR ACTIONS, ONE ON EACH BEAT.";
                case FurnaceForgeView.Response when _tutorial:
                    return "THE FORGE ANSWERS.  GET READY TO COMMAND AGAIN.";
                case FurnaceForgeView.TutorialDone:
                    return "PRACTICE COMPLETE.  FIVE WORKPIECES WAIT, EACH FASTER THAN THE LAST.";
                default:
                    return string.Empty;
            }
        }

        private static FurnaceForgeMark Mark(FurnacePositionOutcome outcome)
        {
            switch (outcome)
            {
                case FurnacePositionOutcome.Perfect: return FurnaceForgeMark.Perfect;
                case FurnacePositionOutcome.Good: return FurnaceForgeMark.Good;
                case FurnacePositionOutcome.WrongAction: return FurnaceForgeMark.WrongAction;
                default: return FurnaceForgeMark.Miss;
            }
        }

        private void Raise(FurnaceForgeCueKind kind, int action = -1, FurnaceForgeMark mark = FurnaceForgeMark.Pending, int position = -1,
            bool credited = false)
        {
            FurnaceForgeEventBus.Raise(new FurnaceForgeCue(kind, _segmentSerial, action, mark, position, credited));
        }
    }
}
