using System.Collections.Generic;
using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Builds the forge screen at runtime and draws forge snapshots: the four-position rhythm field with travelling cue
    /// markers, the HUD (workpiece, progress, score, combo, Forge Fever), judgments, and the tutorial, reward, summary,
    /// pause and calibration screens. It only reads snapshots and cues (R-3.9); buttons raise commands on the bus.
    /// Every state is shown in text and color as well as sound, so muted play stays readable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceForgePresenter : MonoBehaviour
    {
        private const float _slotSpacing = 270f;
        private const float _markerTravelPixelsPerSecond = 230f;
        private const float _markerMaxHeight = 330f;
        private const int _popupCount = 8;

        // Each workpiece lays its four slots out a little differently, so the field itself shows the stage changing.
        private static readonly float[][] _slotOffsets =
        {
            new[] { 0f, 0f, 0f, 0f },
            new[] { 0f, 14f, 14f, 0f },
            new[] { 18f, 0f, 0f, 18f },
            new[] { 0f, 22f, -6f, 16f },
            new[] { 24f, -8f, 24f, -8f }
        };

        private FurnaceRhythmArt _art;
        private Sprite _legacySprite;
        private FurnaceRhythmArtSource _source;
        private bool _built;
        private FurnaceForgeSnapshot _s;
        private FurnaceForgeView _view = (FurnaceForgeView)(-1);
        private int _shownWorkpiece = -1;
        private bool _feverShown;

        private FurnaceForgeStage _stage;
        private CanvasGroup _effectsGroup;
        private CanvasGroup _playGroup;
        private TextMeshProUGUI _workpieceText;
        private TextMeshProUGUI _recipeText;
        private RectTransform _progressFill;
        private TextMeshProUGUI _progressText;
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _comboText;
        private Image[] _feverPips;
        private TextMeshProUGUI _feverText;
        private Image _feverEdge;
        private TextMeshProUGUI _banner;
        private TextMeshProUGUI _tutorialLine;
        private TextMeshProUGUI _phraseText;
        private TextMeshProUGUI _speedText;
        private TextMeshProUGUI _diagnostics;

        private RectTransform _field;
        private Slot[] _slots;
        private Image _playhead;
        private readonly List<Popup> _popups = new List<Popup>();

        private Overlay _idle;
        private Overlay _intro;
        private Overlay _tutorialDone;
        private Overlay _reward;
        private Overlay _summary;
        private Overlay _pause;
        private Overlay _calibration;
        private Overlay _collection;
        private FurnaceForgeCardFace[] _collectionCards;
        private TextMeshProUGUI[] _collectionCounts;
        private TextMeshProUGUI _collectionTitle;
        private Image _dim;

        private TextMeshProUGUI _idleList;
        private Image[] _introKeys;
        private TextMeshProUGUI _introText;
        private TextMeshProUGUI _doneText;
        private FurnaceForgeCardFace _rewardCard;
        private TextMeshProUGUI _rewardTitle;
        private TextMeshProUGUI _rewardDetail;
        private string _hammerLook = string.Empty;
        private TextMeshProUGUI _rewardWarning;
        private float _rewardAge;
        private TextMeshProUGUI _summaryStats;
        private FurnaceForgeCardFace[] _summaryCards;
        private TextMeshProUGUI _reducedLabel;
        private TextMeshProUGUI _calibrationText;
        private TextMeshProUGUI _calibrationOffset;
        private Image _calibrationPulse;
        private Button _rewardContinue;

        private sealed class Slot
        {
            public RectTransform Root;
            public Image Plate;
            public Image Highlight;
            public TextMeshProUGUI Glyph;
            public TextMeshProUGUI Key;
            public TextMeshProUGUI Name;
            public Image Ring;
            public TextMeshProUGUI MarkText;
            public Image Marker;
            public TextMeshProUGUI MarkerGlyph;
            public float Flash;
        }

        private sealed class Popup
        {
            public RectTransform Root;
            public TextMeshProUGUI Text;
            public float Age = 10f;
            public Vector2 Origin;
        }

        private sealed class Overlay
        {
            public GameObject Root;
            public Button Default;
        }

        /// <summary>Sets the art before the view is enabled.</summary>
        /// <param name="art">Gameplay art, or null for procedural fallbacks.</param>
        /// <param name="legacySprite">Legacy billet sprite, or null.</param>
        public void Configure(FurnaceRhythmArt art, Sprite legacySprite)
        {
            _art = art;
            _legacySprite = legacySprite;
        }

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            FurnaceForgeEventBus.SnapshotChanged += OnSnapshot;
            FurnaceForgeEventBus.CueRaised += OnCue;
        }

        private void OnDisable()
        {
            FurnaceForgeEventBus.SnapshotChanged -= OnSnapshot;
            FurnaceForgeEventBus.CueRaised -= OnCue;
        }

        // ---------------------------------------------------------------- Updates

        private void OnSnapshot(FurnaceForgeSnapshot snapshot)
        {
            if (!_built)
                return;
            _s = snapshot;
            if (snapshot.View != _view)
                EnterView(snapshot.View);
            if (snapshot.Workpiece != _shownWorkpiece && IsPlayView(snapshot.View))
            {
                _shownWorkpiece = snapshot.Workpiece;
                _stage.BeginWorkpiece();
            }

            string hammerLook = snapshot.HammerSparkColor + snapshot.HammerTint;
            if (hammerLook != _hammerLook)
            {
                _hammerLook = hammerLook;
                _stage.SetHammerLook(FurnaceForgeLook.Tint(snapshot.HammerSparkColor), FurnaceForgeLook.Tint(snapshot.HammerTint));
            }

            DrawHud(snapshot);
            DrawField(snapshot);
            DrawOverlays(snapshot);
        }

        private void Update()
        {
            if (!_built)
                return;
            float dt = Time.unscaledDeltaTime;
            _stage.Tick(dt);
            bool reduced = _s != null && _s.ReducedEffects;
            _effectsGroup.alpha = reduced ? 0f : 1f;
            foreach (Slot slot in _slots)
            {
                slot.Flash = Mathf.MoveTowards(slot.Flash, 0f, dt * 3f);
                slot.Plate.rectTransform.localScale = Vector3.one * (1f + (reduced ? 0f : slot.Flash * 0.08f));
            }

            foreach (Popup popup in _popups)
            {
                popup.Age += dt;
                float t = popup.Age / 0.9f;
                popup.Root.gameObject.SetActive(t < 1f);
                if (t >= 1f)
                    continue;
                popup.Root.anchoredPosition = popup.Origin + new Vector2(0f, reduced ? 0f : FurnaceUi.EaseOut(t) * 60f);
                popup.Text.alpha = 1f - t * t;
            }

            if (_view == FurnaceForgeView.Reward)
            {
                _rewardAge += dt;
                float pop = FurnaceUi.EaseOutBack(Mathf.Clamp01(_rewardAge / 0.45f));
                _rewardCard.Frame.rectTransform.localScale = Vector3.one * (reduced ? 1f : Mathf.Lerp(0.6f, 1f, pop));
                if (!reduced)
                    _rewardCard.Emblem.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_rewardAge * 1.3f) * 4f);
            }
        }

        private static bool IsPlayView(FurnaceForgeView view)
        {
            return view == FurnaceForgeView.CountIn || view == FurnaceForgeView.Demonstration || view == FurnaceForgeView.Command ||
                   view == FurnaceForgeView.Response;
        }

        private void EnterView(FurnaceForgeView view)
        {
            FurnaceForgeView previous = _view;
            _view = view;
            _idle.Root.SetActive(view == FurnaceForgeView.Idle);
            _intro.Root.SetActive(view == FurnaceForgeView.TutorialIntro);
            _tutorialDone.Root.SetActive(view == FurnaceForgeView.TutorialDone);
            _reward.Root.SetActive(view == FurnaceForgeView.Reward);
            _summary.Root.SetActive(view == FurnaceForgeView.Summary);
            _pause.Root.SetActive(view == FurnaceForgeView.Paused);
            _calibration.Root.SetActive(view == FurnaceForgeView.Calibration);
            _collection.Root.SetActive(view == FurnaceForgeView.Collection);
            bool overlay = !IsPlayView(view);
            _dim.gameObject.SetActive(overlay);
            _playGroup.alpha = overlay ? 0.35f : 1f;

            if (view == FurnaceForgeView.Reward)
            {
                _rewardAge = 0f;
                _stage.FinishWorkpiece(0.2f);
            }

            if (view == FurnaceForgeView.Idle || view == FurnaceForgeView.TutorialIntro || previous == FurnaceForgeView.Summary)
            {
                _shownWorkpiece = -1;
                _stage.ResetVisuals();
            }

            Overlay active = view == FurnaceForgeView.Idle ? _idle
                : view == FurnaceForgeView.TutorialIntro ? _intro
                : view == FurnaceForgeView.TutorialDone ? _tutorialDone
                : view == FurnaceForgeView.Reward ? _reward
                : view == FurnaceForgeView.Summary ? _summary
                : view == FurnaceForgeView.Paused ? _pause
                : view == FurnaceForgeView.Calibration ? _calibration
                : view == FurnaceForgeView.Collection ? _collection
                : null;
            EventSystem system = EventSystem.current;
            if (system != null)
                system.SetSelectedGameObject(active != null && active.Default != null ? active.Default.gameObject : null);
        }

        private void DrawHud(FurnaceForgeSnapshot s)
        {
            _workpieceText.text = s.Tutorial && (IsPlayView(s.View) || s.View == FurnaceForgeView.TutorialIntro)
                ? "PRACTICE"
                : "WORKPIECE " + s.Workpiece + " / " + s.WorkpieceCount;
            _recipeText.text = s.RecipeName.ToUpperInvariant();
            float fraction = s.ProgressRequired > 0 ? Mathf.Clamp01(s.Progress / (float)s.ProgressRequired) : 0f;
            _progressFill.localScale = new Vector3(fraction, 1f, 1f);
            _progressText.text = s.Progress + " / " + s.ProgressRequired;
            _scoreText.text = s.Score.ToString("N0");
            _comboText.text = "COMBO " + s.Combo + "   BEST " + s.BestCombo;
            _speedText.text = Mathf.RoundToInt((float)s.Bpm) + " BPM   ·   CUE ×" + s.CueSpeed.ToString("0.0");

            int lit = s.FeverActive ? _feverPips.Length : Mathf.Min(s.Combo, _feverPips.Length);
            for (int index = 0; index < _feverPips.Length; index++)
                _feverPips[index].color = index < lit
                    ? (s.FeverActive ? FurnaceRhythmPalette.SafetyOrange : FurnaceRhythmPalette.ElectricCyan)
                    : FurnaceUi.WithAlpha(FurnaceRhythmPalette.SlateMachinery, 0.5f);
            _feverText.text = s.FeverActive
                ? "FORGE FEVER  ×" + s.FeverMultiplier.ToString("0.0#")
                : "FEVER IN " + Mathf.Max(0, s.FeverThreshold - s.Combo);
            _feverText.color = s.FeverActive ? FurnaceRhythmPalette.SafetyOrange : FurnaceUi.Caption;

            float pulse = 0f;
            if (s.FeverActive && IsPlayView(s.View))
            {
                double fraction01 = s.BeatPosition - System.Math.Floor(s.BeatPosition);
                pulse = s.ReducedEffects ? 0.35f : 0.25f + 0.35f * Mathf.Exp(-(float)fraction01 * 5f);
            }

            _feverEdge.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, pulse);
            if (s.FeverActive != _feverShown)
                _feverShown = s.FeverActive;

            if (s.DiagnosticsAllowed)
            {
                _diagnostics.gameObject.SetActive(true);
                _diagnostics.text = "F3 DIAGNOSTICS\nview " + s.View + "   segment " + s.Segment + "\nclock " + s.Now.ToString("0.000") + "   beat " +
                                    s.BeatPosition.ToString("0.00") + "\nbpm " + s.Bpm.ToString("0.#") + "   spb " + s.SecondsPerBeat.ToString("0.000") +
                                    "\ncommand measure " + s.CommandMeasure + "\ninput offset " + s.InputOffsetMs + " ms\nlast error " +
                                    (double.IsNaN(s.LastErrorMs) ? "—" : s.LastErrorMs.ToString("0.0") + " ms");
            }
            else
            {
                _diagnostics.gameObject.SetActive(false);
            }
        }

        private void DrawField(FurnaceForgeSnapshot s)
        {
            bool play = IsPlayView(s.View) || s.View == FurnaceForgeView.Paused || s.View == FurnaceForgeView.TutorialIntro || s.View == FurnaceForgeView.Idle;
            _field.gameObject.SetActive(play);
            long beat = (long)System.Math.Floor(s.BeatPosition);
            long measure = beat >= 0 ? beat / 4 : -1;
            int beatInMeasure = beat >= 0 ? (int)(beat % 4) : -1;
            long firstCommand = s.HasDemonstration ? 2 : 1;
            bool commandMeasure = measure >= firstCommand && (measure - firstCommand) % 2 == 0;
            bool live = IsPlayView(s.View);

            int stageIndex = Mathf.Clamp(s.Workpiece - 1, 0, _slotOffsets.Length - 1);
            for (int index = 0; index < _slots.Length; index++)
            {
                Slot slot = _slots[index];
                int action = s.Phrase[index];
                Color color = FurnaceForgeLook.ActionColor(action);
                slot.Root.anchoredPosition = new Vector2((index - 1.5f) * _slotSpacing, s.Tutorial ? 0f : _slotOffsets[stageIndex][index]);
                slot.Plate.color = FurnaceUi.WithAlpha(color, 0.9f);
                slot.Glyph.text = FurnaceForgeLook.ActionGlyphs[action];
                slot.Key.text = s.KeyNames[action];
                slot.Name.text = FurnaceForgeLook.ActionNames[action];

                bool current = live && beatInMeasure == index && measure >= 1;
                float highlight = 0f;
                if (current)
                {
                    double within = s.BeatPosition - beat;
                    highlight = (commandMeasure ? 0.9f : 0.45f) * Mathf.Exp(-(float)within * 3f);
                }

                slot.Highlight.color = FurnaceUi.WithAlpha(commandMeasure ? color : FurnaceRhythmPalette.IndustrialCream, highlight);

                FurnaceForgeMark mark = s.Marks[index];
                slot.Ring.color = mark == FurnaceForgeMark.Pending
                    ? FurnaceUi.WithAlpha(FurnaceRhythmPalette.SlateMachinery, 0.6f)
                    : FurnaceForgeLook.MarkColor(mark);
                if (mark == FurnaceForgeMark.Pending)
                {
                    slot.MarkText.text = string.Empty;
                }
                else
                {
                    string pressed = s.Pressed[index] >= 0 ? FurnaceForgeLook.ActionNames[s.Pressed[index]] : "—";
                    string error = double.IsNaN(s.ErrorsMs[index]) ? string.Empty : "\n" + (s.ErrorsMs[index] > 0 ? "+" : string.Empty) +
                                                                                    s.ErrorsMs[index].ToString("0") + " MS";
                    slot.MarkText.text = FurnaceForgeLook.MarkName(mark) + "\n" + pressed + error;
                    slot.MarkText.color = FurnaceForgeLook.MarkColor(mark);
                }

                // Cue markers fall toward the slot. Their speed is the workpiece's cue speed, independent of the BPM.
                long target = s.View == FurnaceForgeView.Response ? s.CommandMeasure + 2 : s.CommandMeasure;
                double beatTime = s.SegmentStart + (target * 4 + index) * s.SecondsPerBeat;
                float height = (float)((beatTime - s.Now) * s.CueSpeed * _markerTravelPixelsPerSecond);
                bool pending = s.View == FurnaceForgeView.Response || mark == FurnaceForgeMark.Pending;
                bool visible = live && pending && height <= _markerMaxHeight && height >= -30f;
                slot.Marker.gameObject.SetActive(visible);
                if (visible)
                {
                    slot.Marker.rectTransform.anchoredPosition = new Vector2(0f, 80f + Mathf.Max(0f, height));
                    float fade = height < 0f ? 1f + height / 30f : Mathf.Clamp01((_markerMaxHeight - height) / 60f);
                    slot.Marker.color = FurnaceUi.WithAlpha(color, fade);
                    slot.MarkerGlyph.text = s.KeyNames[action];
                    slot.MarkerGlyph.alpha = fade;
                }
            }

            _playhead.gameObject.SetActive(live && measure >= 1);
            if (live && measure >= 1)
            {
                float within = (float)(s.BeatPosition - measure * 4);
                _playhead.rectTransform.anchoredPosition = new Vector2((within - 1.5f) * _slotSpacing, 0f);
                _playhead.color = FurnaceUi.WithAlpha(commandMeasure ? FurnaceRhythmPalette.ElectricCyan : FurnaceRhythmPalette.IndustrialCream, 0.55f);
            }

            switch (s.View)
            {
                case FurnaceForgeView.CountIn:
                    int count = beat < 0 ? 0 : (int)Mathf.Clamp(beatInMeasure + 1, 1, 4);
                    _banner.text = beat < 0 ? "GET READY" : "COUNT-IN  " + count;
                    _banner.color = FurnaceRhythmPalette.IndustrialCream;
                    break;
                case FurnaceForgeView.Demonstration:
                    _banner.text = "WATCH THE FORGE";
                    _banner.color = FurnaceRhythmPalette.IndustrialCream;
                    break;
                case FurnaceForgeView.Command:
                    _banner.text = "YOUR COMMAND";
                    _banner.color = FurnaceRhythmPalette.ElectricCyan;
                    break;
                case FurnaceForgeView.Response:
                    _banner.text = "THE FORGE ANSWERS";
                    _banner.color = FurnaceRhythmPalette.SafetyOrange;
                    break;
                default:
                    _banner.text = string.Empty;
                    break;
            }

            // Overlays show their own copy of the tutorial text.
            _tutorialLine.text = live ? s.TutorialText : string.Empty;
            if (live && s.HasLastPhrase && s.LastPhraseMeasure >= s.CommandMeasure - 2)
            {
                _phraseText.text = s.LastPhraseMessage + (s.LastProgressGain > 0 ? "   +" + s.LastProgressGain + " PROGRESS" : string.Empty);
                _phraseText.color = s.LastPhraseSuccess ? FurnaceRhythmPalette.ElectricCyan : FurnaceRhythmPalette.FactoryCoral;
            }
            else
            {
                _phraseText.text = string.Empty;
            }
        }

        private void DrawOverlays(FurnaceForgeSnapshot s)
        {
            switch (s.View)
            {
                case FurnaceForgeView.TutorialIntro:
                    _introText.text = s.TutorialText;
                    for (int index = 0; index < _introKeys.Length; index++)
                        _introKeys[index].color = s.TutorialTried[index]
                            ? FurnaceForgeLook.ActionColor(index)
                            : FurnaceUi.WithAlpha(FurnaceForgeLook.ActionColor(index), 0.25f);
                    break;
                case FurnaceForgeView.TutorialDone:
                    _doneText.text = s.TutorialText;
                    break;
                case FurnaceForgeView.Reward:
                    _rewardCard.Show(s.Reward);
                    _rewardCard.Frame.gameObject.SetActive(s.Reward != null);
                    _rewardTitle.text = s.Reward == null ? "WORKPIECE COMPLETE" : s.Reward.IsNew ? "NEW CARD FORGED" : "CARD FORGED";
                    _rewardDetail.text = s.Reward == null ? string.Empty : "OWNED  ×" + s.Reward.Owned + "   ·   " + FurnaceForgeLook.RarityName(s.Reward.Rarity) +
                                                                       (s.Reward.Coins > 0 ? "   ·   +" + s.Reward.Coins.ToString("N0") + " FORGE COINS" : string.Empty);
                    _rewardWarning.text = s.RewardWarning;
                    break;
                case FurnaceForgeView.Summary:
                    _summaryStats.text = "SCORE  " + s.Score.ToString("N0") + "\nPHRASES  " + s.SuccessfulPhrases + " / " + s.Phrases + "      BEST COMBO  " +
                                         s.BestCombo + "      FEVERS  " + s.FeverActivations + "\nPERFECT " + s.PerfectCount + "   GOOD " + s.GoodCount +
                                         "   MISS " + s.MissCount + "   WRONG " + s.WrongActionCount +
                                         RewardLine(s);
                    for (int index = 0; index < _summaryCards.Length; index++)
                        _summaryCards[index].Show(index < s.EarnedCards.Length ? s.EarnedCards[index] : null);
                    break;
                case FurnaceForgeView.Paused:
                    _reducedLabel.text = "REDUCED EFFECTS: " + (s.ReducedEffects ? "ON" : "OFF");
                    break;
                case FurnaceForgeView.Collection:
                    _collectionTitle.text = s.HasCharacter
                        ? "COLLECTION   " + s.CollectionOwned + " / " + s.Collection.Length
                        : "COLLECTION   ·   CHOOSE A SMITH FROM THE MAIN MENU TO COLLECT";
                    for (int index = 0; index < _collectionCards.Length; index++)
                    {
                        bool exists = index < s.Collection.Length;
                        _collectionCards[index].Frame.gameObject.SetActive(exists);
                        if (!exists)
                            continue;
                        FurnaceForgeCardView card = s.Collection[index];
                        if (card.Owned > 0)
                            _collectionCards[index].Show(card);
                        else
                            _collectionCards[index].ShowLocked(card.Rarity);
                        _collectionCounts[index].text = card.Owned > 1 ? "×" + card.Owned : string.Empty;
                    }
                    break;
                case FurnaceForgeView.Calibration:
                    _calibrationText.text = s.CalibrationMessage + "\n" + (s.CalibrationRunning
                        ? "TAPS  " + s.CalibrationTaps + " / " + s.CalibrationTapsNeeded
                        : "CURRENT OFFSET  " + Signed(s.InputOffsetMs) + " MS");
                    _calibrationOffset.text = Signed(s.CalibrationCandidateMs) + " MS";
                    double fraction = s.BeatPosition - System.Math.Floor(s.BeatPosition);
                    _calibrationPulse.color = s.CalibrationRunning && s.BeatPosition >= 0
                        ? FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, Mathf.Exp(-(float)fraction * 6f))
                        : FurnaceUi.WithAlpha(FurnaceRhythmPalette.SlateMachinery, 0.4f);
                    break;
            }
        }

        private static string RewardLine(FurnaceForgeSnapshot s)
        {
            string experience = s.ExperienceGained > 0 ? "+" + s.ExperienceGained + " FORGE XP" : string.Empty;
            string coins = s.CoinsEarned > 0 ? "+" + s.CoinsEarned.ToString("N0") + " FORGE COINS" : string.Empty;
            string joined = experience.Length > 0 && coins.Length > 0 ? experience + "      " + coins : experience + coins;
            return joined.Length > 0 ? "\n" + joined : string.Empty;
        }

        private static string Signed(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }

        private void OnCue(FurnaceForgeCue cue)
        {
            if (!_built)
                return;
            switch (cue.Kind)
            {
                case FurnaceForgeCueKind.Judged:
                    if (cue.Position < 0 || cue.Position >= _slots.Length)
                        break;
                    _slots[cue.Position].Flash = 1f;
                    ShowPopup(cue.Position, FurnaceForgeLook.MarkName(cue.Mark), FurnaceForgeLook.MarkColor(cue.Mark));
                    int phase = cue.Action == 0 ? 0 : cue.Action == 3 ? 2 : 1;
                    FurnaceRhythmGrade grade = cue.Mark == FurnaceForgeMark.Perfect ? FurnaceRhythmGrade.Perfect
                        : cue.Mark == FurnaceForgeMark.Good ? FurnaceRhythmGrade.Good
                        : FurnaceRhythmGrade.Miss;
                    _stage.BeginBeat(phase);
                    _stage.Resolve(phase, grade);
                    break;
                case FurnaceForgeCueKind.ActionPressed:
                    if (!cue.Credited && cue.Action >= 0 && _s != null && IsPlayView(_s.View))
                    {
                        // Acknowledged but not credited: show it so a mistimed press is never silent or invisible.
                        int slot = Mathf.Clamp(cue.Action, 0, 3);
                        ShowPopup(slot, "OFF BEAT", FurnaceUi.Caption);
                    }
                    break;
                case FurnaceForgeCueKind.FeverOn:
                    _banner.text = "FORGE FEVER!";
                    break;
            }
        }

        private void ShowPopup(int slotIndex, string text, Color color)
        {
            Popup popup = _popups[0];
            foreach (Popup candidate in _popups)
            {
                if (candidate.Age > popup.Age)
                    popup = candidate;
            }

            popup.Age = 0f;
            popup.Text.text = text;
            popup.Text.color = color;
            popup.Origin = _slots[slotIndex].Root.anchoredPosition + new Vector2(0f, 100f);
            popup.Root.anchoredPosition = popup.Origin;
            popup.Root.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- Construction

        private void Build()
        {
            _source = new FurnaceRhythmArtSource(_art, _legacySprite);
            GameObject canvasObject = new GameObject("Forge Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform root = FurnaceUi.Stretch(FurnaceUi.Rect(canvasObject.transform, "Forge Root"));
            RectTransform play = FurnaceUi.Stretch(FurnaceUi.Rect(root, "Play Layer"));
            _playGroup = play.gameObject.AddComponent<CanvasGroup>();

            _stage = new FurnaceForgeStage();
            _stage.Build(FurnaceUi.Stretch(FurnaceUi.Rect(play, "Stage Layer")), _source, new Vector2(0f, 150f));

            _feverEdge = FurnaceUi.Image(play, "Fever Edge", _source.Vignette, Color.clear);
            FurnaceUi.Stretch(_feverEdge.rectTransform, -20f);

            BuildHud(play);
            BuildField(play);
            BuildActionButtons(play);

            RectTransform effects = FurnaceUi.Stretch(FurnaceUi.Rect(root, "Screen Effects"));
            _effectsGroup = effects.gameObject.AddComponent<CanvasGroup>();
            _effectsGroup.blocksRaycasts = false;
            _stage.BuildScreenEffects(effects, _source);

            _dim = FurnaceUi.Image(root, "Overlay Dim", null, new Color(0.03f, 0.06f, 0.08f, 0.72f));
            FurnaceUi.Stretch(_dim.rectTransform);
            _dim.raycastTarget = true;
            BuildOverlays(root);

            _diagnostics = FurnaceUi.Text(root, "Diagnostics", string.Empty, 15f, FurnaceRhythmPalette.ElectricCyan, TextAlignmentOptions.TopLeft);
            FurnaceUi.Place(_diagnostics.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -150f), new Vector2(420f, 200f));
            _diagnostics.gameObject.SetActive(false);
            _built = true;
            EnterView(FurnaceForgeView.Idle);
        }

        private void BuildHud(RectTransform parent)
        {
            RectTransform left = FurnaceUi.Panel(parent, "Workpiece Panel", _source, FurnaceUi.Surface, out _);
            FurnaceUi.Place(left, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(620f, 118f));
            _workpieceText = FurnaceUi.Text(left, "Workpiece", string.Empty, 18f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            _workpieceText.characterSpacing = 6f;
            FurnaceUi.Place(_workpieceText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(560f, 26f));
            _recipeText = FurnaceUi.Text(left, "Recipe", string.Empty, 28f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left);
            FurnaceUi.Place(_recipeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -40f), new Vector2(400f, 34f));
            _progressText = FurnaceUi.Text(left, "Progress Value", string.Empty, 18f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Right);
            FurnaceUi.Place(_progressText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -44f), new Vector2(200f, 28f));
            Image track = FurnaceUi.Image(left, "Progress Track", _source.Chamfer, FurnaceUi.Slot, true, 4f);
            FurnaceUi.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(572f, 18f));
            Image fill = FurnaceUi.Image(track.transform, "Progress Fill", null, FurnaceRhythmPalette.SafetyOrange);
            _progressFill = fill.rectTransform;
            FurnaceUi.Stretch(_progressFill, 3f);
            _progressFill.pivot = new Vector2(0f, 0.5f);
            _progressFill.localScale = new Vector3(0f, 1f, 1f);

            RectTransform right = FurnaceUi.Panel(parent, "Score Panel", _source, FurnaceUi.Surface, out _);
            FurnaceUi.Place(right, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(520f, 118f));
            _scoreText = FurnaceUi.Text(right, "Score", "0", 38f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Right);
            FurnaceUi.Place(_scoreText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -10f), new Vector2(300f, 44f));
            _comboText = FurnaceUi.Text(right, "Combo", string.Empty, 17f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            _comboText.characterSpacing = 4f;
            FurnaceUi.Place(_comboText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -18f), new Vector2(240f, 26f));
            _feverPips = new Image[5];
            for (int index = 0; index < _feverPips.Length; index++)
            {
                _feverPips[index] = FurnaceUi.Image(right, "Fever Pip " + index, _source.Chamfer, Color.gray, true, 4f);
                FurnaceUi.Place(_feverPips[index].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f + index * 46f, 20f),
                    new Vector2(38f, 22f));
            }

            _feverText = FurnaceUi.Text(right, "Fever", string.Empty, 17f, FurnaceUi.Caption, TextAlignmentOptions.Right);
            _feverText.characterSpacing = 4f;
            FurnaceUi.Place(_feverText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(240f, 26f));

            _speedText = FurnaceUi.Text(parent, "Speed", string.Empty, 15f, FurnaceUi.Caption);
            _speedText.characterSpacing = 6f;
            FurnaceUi.Place(_speedText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(500f, 24f));
            _banner = FurnaceUi.Text(parent, "Banner", string.Empty, 40f, FurnaceRhythmPalette.IndustrialCream);
            _banner.characterSpacing = 4f;
            // Fits between the two HUD panels at any banner text.
            _banner.enableAutoSizing = true;
            _banner.fontSizeMin = 26f;
            _banner.fontSizeMax = 40f;
            FurnaceUi.Place(_banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(680f, 56f));
            _tutorialLine = FurnaceUi.Text(parent, "Tutorial Line", string.Empty, 22f, FurnaceRhythmPalette.SafetyOrange);
            _tutorialLine.characterSpacing = 3f;
            FurnaceUi.Place(_tutorialLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1300f, 32f));
            _phraseText = FurnaceUi.Text(parent, "Phrase Result", string.Empty, 30f, FurnaceRhythmPalette.ElectricCyan);
            _phraseText.characterSpacing = 6f;
            FurnaceUi.Place(_phraseText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 458f), new Vector2(1000f, 40f));
        }

        private void BuildField(RectTransform parent)
        {
            RectTransform panel = FurnaceUi.Panel(parent, "Rhythm Field", _source, FurnaceUi.WithAlpha(FurnaceUi.Surface, 0.9f), out _);
            FurnaceUi.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1180f, 300f));
            _field = panel;
            RectTransform lanes = FurnaceUi.Rect(panel, "Lanes");
            FurnaceUi.Place(lanes, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1100f, 10f));

            _playhead = FurnaceUi.Image(lanes, "Playhead", null, Color.clear);
            FurnaceUi.Center(_playhead.rectTransform, Vector2.zero, new Vector2(6f, 250f));

            _slots = new Slot[4];
            for (int index = 0; index < _slots.Length; index++)
            {
                Slot slot = new Slot();
                slot.Root = FurnaceUi.Rect(lanes, "Slot " + (index + 1));
                FurnaceUi.Center(slot.Root, new Vector2((index - 1.5f) * _slotSpacing, 0f), new Vector2(220f, 200f));
                slot.Highlight = FurnaceUi.Image(slot.Root, "Beat Highlight", _source.Glow, Color.clear);
                FurnaceUi.Center(slot.Highlight.rectTransform, new Vector2(0f, 30f), new Vector2(300f, 220f));
                slot.Plate = FurnaceUi.Image(slot.Root, "Required Action", _source.Chamfer, Color.white, true, 2f);
                FurnaceUi.Center(slot.Plate.rectTransform, new Vector2(0f, 30f), new Vector2(190f, 92f));
                Image inner = FurnaceUi.Image(slot.Plate.transform, "Inner", _source.Chamfer, FurnaceUi.Outline, true, 2.2f);
                FurnaceUi.Stretch(inner.rectTransform, 5f);
                slot.Glyph = FurnaceUi.Text(slot.Plate.transform, "Glyph", string.Empty, 40f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left);
                FurnaceUi.Place(slot.Glyph.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(50f, 60f));
                slot.Name = FurnaceUi.Text(slot.Plate.transform, "Action", string.Empty, 22f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Right);
                slot.Name.characterSpacing = 4f;
                FurnaceUi.Place(slot.Name.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 10f), new Vector2(130f, 30f));
                slot.Key = FurnaceUi.Text(slot.Plate.transform, "Key", string.Empty, 16f, FurnaceUi.Caption, TextAlignmentOptions.Right);
                FurnaceUi.Place(slot.Key.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, -18f), new Vector2(130f, 24f));

                slot.Ring = FurnaceUi.Image(slot.Root, "Captured", _source.Chamfer, Color.gray, true, 3f);
                FurnaceUi.Center(slot.Ring.rectTransform, new Vector2(0f, -62f), new Vector2(190f, 70f));
                Image ringInner = FurnaceUi.Image(slot.Ring.transform, "Inner", _source.Chamfer, FurnaceUi.Slot, true, 3.2f);
                FurnaceUi.Stretch(ringInner.rectTransform, 4f);
                slot.MarkText = FurnaceUi.Text(slot.Ring.transform, "Captured Text", string.Empty, 14f, FurnaceRhythmPalette.IndustrialCream);
                slot.MarkText.textWrappingMode = TextWrappingModes.Normal;
                FurnaceUi.Stretch(slot.MarkText.rectTransform, 6f);

                slot.Marker = FurnaceUi.Image(slot.Root, "Cue Marker", _source.Chamfer, Color.white, true, 3f);
                FurnaceUi.Center(slot.Marker.rectTransform, new Vector2(0f, 80f), new Vector2(90f, 34f));
                slot.MarkerGlyph = FurnaceUi.Text(slot.Marker.transform, "Marker Key", string.Empty, 18f, FurnaceUi.Outline);
                FurnaceUi.Stretch(slot.MarkerGlyph.rectTransform);
                slot.Marker.gameObject.SetActive(false);
                _slots[index] = slot;
            }

            for (int index = 0; index < _popupCount; index++)
            {
                Popup popup = new Popup();
                popup.Root = FurnaceUi.Rect(lanes, "Judgment " + index);
                FurnaceUi.Center(popup.Root, Vector2.zero, new Vector2(260f, 40f));
                popup.Text = FurnaceUi.Text(popup.Root, "Word", string.Empty, 30f, Color.white);
                popup.Text.characterSpacing = 6f;
                FurnaceUi.Stretch(popup.Text.rectTransform);
                popup.Root.gameObject.SetActive(false);
                _popups.Add(popup);
            }
        }

        private void BuildActionButtons(RectTransform parent)
        {
            RectTransform row = FurnaceUi.Rect(parent, "Action Buttons");
            FurnaceUi.Place(row, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1180f, 100f));
            string[] keys = { "D  ·  LEFT", "F  ·  UP", "J  ·  DOWN", "K  ·  RIGHT" };
            for (int index = 0; index < 4; index++)
            {
                Image frame = FurnaceUi.Image(row, FurnaceForgeLook.ActionNames[index] + " Button", _source.Chamfer, FurnaceForgeLook.ActionColor(index), true, 2f);
                frame.raycastTarget = true;
                FurnaceUi.Center(frame.rectTransform, new Vector2((index - 1.5f) * _slotSpacing, 0f), new Vector2(240f, 84f));
                Image surface = FurnaceUi.Image(frame.transform, "Surface", _source.Chamfer, FurnaceUi.SurfaceRaised, true, 2.2f);
                FurnaceUi.Stretch(surface.rectTransform, 4f);
                TextMeshProUGUI name = FurnaceUi.Text(frame.transform, "Action", FurnaceForgeLook.ActionNames[index], 24f,
                    FurnaceForgeLook.ActionColor(index));
                name.characterSpacing = 6f;
                FurnaceUi.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(220f, 32f));
                TextMeshProUGUI key = FurnaceUi.Text(frame.transform, "Keys", keys[index], 15f, FurnaceUi.Caption);
                FurnaceUi.Place(key.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(220f, 24f));
                frame.gameObject.AddComponent<FurnaceForgeActionButton>().SetAction(index);
            }
        }

        private void BuildCollection(RectTransform root)
        {
            const int columns = 17;
            const int capacity = 85;
            _collection = NewOverlay(root, "Collection", new Vector2(1860f, 1000f), string.Empty, out RectTransform panel);
            _collectionTitle = Body(panel, "Title", -26f, new Vector2(1700f, 56f), 36f);
            _collectionTitle.color = FurnaceRhythmPalette.SafetyOrange;
            _collectionCards = new FurnaceForgeCardFace[capacity];
            _collectionCounts = new TextMeshProUGUI[capacity];
            Vector2 size = new Vector2(98f, 138f);
            for (int index = 0; index < capacity; index++)
            {
                int column = index % columns;
                int row = index / columns;
                Vector2 position = new Vector2((column - (columns - 1) / 2f) * 106f, 305f - row * 150f);
                _collectionCards[index] = FurnaceForgeLook.BuildCard(panel, _source, "Card " + (index + 1), position, size);
                _collectionCards[index].Name.enableAutoSizing = true;
                _collectionCards[index].Name.fontSizeMin = 8f;
                _collectionCards[index].Name.fontSizeMax = 12f;
                _collectionCounts[index] = FurnaceUi.Text(_collectionCards[index].Frame.transform, "Count", string.Empty, 13f,
                    FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.TopRight);
                FurnaceUi.Place(_collectionCounts[index].rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -4f), new Vector2(40f, 18f));
            }

            TextMeshProUGUI odds = Body(panel, "Odds", -878f, new Vector2(1700f, 26f), 15f);
            odds.color = FurnaceUi.Caption;
            odds.text = "20 COMMON · 20 UNCOMMON · 15 RARE · 15 EPIC · 10 LEGEND · 5 MYTHIC   ·   LATER WORKPIECES FAVOUR RARER CARDS";
            _collection.Default = Button(panel, "BACK", FurnaceRhythmPalette.SlateMachinery, new Vector2(0f, -455f), FurnaceForgeCommand.CloseCollection);
        }

        private Overlay NewOverlay(RectTransform parent, string name, Vector2 size, string title, out RectTransform panel)
        {
            panel = FurnaceUi.Panel(parent, name, _source, FurnaceUi.Surface, out _);
            FurnaceUi.Center(panel, Vector2.zero, size);
            if (!string.IsNullOrEmpty(title))
            {
                TextMeshProUGUI heading = FurnaceUi.Text(panel, "Title", title, 44f, FurnaceRhythmPalette.SafetyOrange);
                heading.characterSpacing = 8f;
                FurnaceUi.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(size.x - 60f, 56f));
            }

            Overlay overlay = new Overlay { Root = panel.gameObject };
            panel.gameObject.SetActive(false);
            return overlay;
        }

        private Button Button(RectTransform panel, string label, Color accent, Vector2 position, FurnaceForgeCommand command, float width = 360f)
        {
            return FurnaceForgeLook.BuildButton(panel, _source, label, accent, position, new Vector2(width, 66f), command, out _);
        }

        private TextMeshProUGUI Body(RectTransform panel, string name, float y, Vector2 size, float fontSize = 22f)
        {
            TextMeshProUGUI text = FurnaceUi.Text(panel, name, string.Empty, fontSize, FurnaceRhythmPalette.IndustrialCream);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.lineSpacing = 18f;
            FurnaceUi.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), size);
            return text;
        }

        private void BuildOverlays(RectTransform root)
        {
            Color orange = FurnaceRhythmPalette.SafetyOrange;
            Color slate = FurnaceRhythmPalette.SlateMachinery;
            Color cyan = FurnaceRhythmPalette.ElectricCyan;

            _idle = NewOverlay(root, "Shift Start", new Vector2(980f, 860f), "THE FORGE IS HOT", out RectTransform idle);
            _idleList = Body(idle, "Workpieces", -110f, new Vector2(860f, 220f), 21f);
            _idleList.text = "FIVE WORKPIECES, EACH FASTER THAN THE LAST.\nPLAY EACH PHRASE ON THE BEAT; THE FORGE ANSWERS.\n" +
                             "FIVE CLEAN PHRASES IN A ROW LIGHT FORGE FEVER.\nEVERY FINISHED WORKPIECE FORGES A CARD AND EARNS FORGE COINS.";
            _idle.Default = Button(idle, "BEGIN SHIFT", orange, new Vector2(0f, -40f), FurnaceForgeCommand.StartRun, 420f);
            Button(idle, "MINE ROCKS", cyan, new Vector2(-220f, -120f), FurnaceForgeCommand.OpenMine);
            Button(idle, "CRAFT A WEAPON", cyan, new Vector2(220f, -120f), FurnaceForgeCommand.OpenRecipes);
            Button(idle, "WEAPONS", cyan, new Vector2(-220f, -195f), FurnaceForgeCommand.OpenArmory);
            Button(idle, "CARD COLLECTION", slate, new Vector2(220f, -195f), FurnaceForgeCommand.OpenCollection);
            Button(idle, "CALIBRATE", slate, new Vector2(-220f, -270f), FurnaceForgeCommand.OpenCalibration);
            Button(idle, "REPLAY TUTORIAL", slate, new Vector2(220f, -270f), FurnaceForgeCommand.ReplayTutorial);
            Button(idle, "SHOP", cyan, new Vector2(-220f, -345f), FurnaceForgeCommand.OpenShop);
            Button(idle, "MAIN MENU", slate, new Vector2(220f, -345f), FurnaceForgeCommand.MainMenu);

            _intro = NewOverlay(root, "Tutorial Intro", new Vector2(1180f, 600f), "LEARN THE FORGE", out RectTransform intro);
            _introText = Body(intro, "Explanation", -100f, new Vector2(1060f, 120f));
            _introKeys = new Image[4];
            string[] words = { "HEAT THE METAL", "STRIKE IT", "TURN IT", "QUENCH IT" };
            for (int index = 0; index < 4; index++)
            {
                Image key = FurnaceUi.Image(intro, "Key " + index, _source.Chamfer, Color.gray, true, 2f);
                FurnaceUi.Center(key.rectTransform, new Vector2((index - 1.5f) * 260f, 10f), new Vector2(230f, 110f));
                Image keyInner = FurnaceUi.Image(key.transform, "Inner", _source.Chamfer, FurnaceUi.Outline, true, 2.2f);
                FurnaceUi.Stretch(keyInner.rectTransform, 5f);
                TextMeshProUGUI letter = FurnaceUi.Text(key.transform, "Letter", "DFJK"[index] + "", 40f, FurnaceRhythmPalette.IndustrialCream);
                FurnaceUi.Place(letter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(200f, 50f));
                TextMeshProUGUI word = FurnaceUi.Text(key.transform, "Word", words[index], 16f, FurnaceForgeLook.ActionColor(index));
                FurnaceUi.Place(word.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(220f, 24f));
                _introKeys[index] = key;
            }

            _intro.Default = Button(intro, "BEGIN PRACTICE", orange, new Vector2(0f, -180f), FurnaceForgeCommand.BeginTutorialPractice, 420f);
            Button(intro, "CALIBRATE", slate, new Vector2(-230f, -258f), FurnaceForgeCommand.OpenCalibration);
            Button(intro, "MAIN MENU", slate, new Vector2(230f, -258f), FurnaceForgeCommand.MainMenu);

            _tutorialDone = NewOverlay(root, "Tutorial Done", new Vector2(980f, 420f), "READY TO FORGE", out RectTransform done);
            _doneText = Body(done, "Text", -110f, new Vector2(860f, 100f));
            _tutorialDone.Default = Button(done, "START SHIFT", orange, new Vector2(0f, -110f), FurnaceForgeCommand.Continue, 420f);

            _reward = NewOverlay(root, "Reward Reveal", new Vector2(760f, 860f), string.Empty, out RectTransform reward);
            _rewardTitle = Body(reward, "Title", -28f, new Vector2(700f, 56f), 40f);
            _rewardTitle.color = orange;
            _rewardCard = FurnaceForgeLook.BuildCard(reward, _source, "Card", new Vector2(0f, 40f), new Vector2(360f, 500f));
            _rewardDetail = Body(reward, "Detail", -640f, new Vector2(700f, 30f), 20f);
            _rewardWarning = Body(reward, "Warning", -676f, new Vector2(700f, 30f), 17f);
            _rewardWarning.color = FurnaceRhythmPalette.FactoryCoral;
            _rewardContinue = Button(reward, "CONTINUE", orange, new Vector2(0f, -370f), FurnaceForgeCommand.Continue, 420f);
            _reward.Default = _rewardContinue;

            _summary = NewOverlay(root, "Run Summary", new Vector2(1500f, 860f), "SHIFT COMPLETE", out RectTransform summary);
            _summaryStats = Body(summary, "Stats", -100f, new Vector2(1400f, 170f), 24f);
            _summaryCards = new FurnaceForgeCardFace[5];
            for (int index = 0; index < _summaryCards.Length; index++)
                _summaryCards[index] = FurnaceForgeLook.BuildCard(summary, _source, "Card " + (index + 1), new Vector2((index - 2f) * 250f, -40f),
                    new Vector2(220f, 300f));
            _summary.Default = Button(summary, "FORGE AGAIN", orange, new Vector2(-420f, -350f), FurnaceForgeCommand.ForgeAgain);
            Button(summary, "COLLECTION", slate, new Vector2(0f, -350f), FurnaceForgeCommand.OpenCollection);
            Button(summary, "MAIN MENU", slate, new Vector2(420f, -350f), FurnaceForgeCommand.MainMenu);

            _pause = NewOverlay(root, "Pause", new Vector2(760f, 800f), "PAUSED", out RectTransform pause);
            _pause.Default = Button(pause, "RESUME", orange, new Vector2(0f, 230f), FurnaceForgeCommand.Resume, 460f);
            Button(pause, "RESTART", slate, new Vector2(0f, 152f), FurnaceForgeCommand.Restart, 460f);
            Button(pause, "REPLAY TUTORIAL", slate, new Vector2(0f, 74f), FurnaceForgeCommand.ReplayTutorial, 460f);
            Button(pause, "CALIBRATE TIMING", slate, new Vector2(0f, -4f), FurnaceForgeCommand.OpenCalibration, 460f);
            Button(pause, "COLLECTION", slate, new Vector2(0f, -82f), FurnaceForgeCommand.OpenCollection, 460f);
            FurnaceForgeLook.BuildButton(pause, _source, "REDUCED EFFECTS: OFF", slate, new Vector2(0f, -160f), new Vector2(460f, 66f),
                FurnaceForgeCommand.ToggleReducedEffects, out _reducedLabel);
            Button(pause, "MAIN MENU", slate, new Vector2(0f, -238f), FurnaceForgeCommand.MainMenu, 460f);
            TextMeshProUGUI resumeNote = Body(pause, "Note", -730f, new Vector2(700f, 30f), 15f);
            resumeNote.color = FurnaceUi.Caption;
            resumeNote.text = "RESUMING STARTS A FRESH COUNT-IN · THE UNFINISHED PHRASE IS REPLAYED";

            _calibration = NewOverlay(root, "Calibration", new Vector2(1000f, 720f), "TIMING CALIBRATION", out RectTransform calibration);
            _calibrationText = Body(calibration, "Instructions", -100f, new Vector2(900f, 110f));
            _calibrationPulse = FurnaceUi.Image(calibration, "Beat Pulse", _source.Glow, Color.clear);
            FurnaceUi.Center(_calibrationPulse.rectTransform, new Vector2(0f, 60f), new Vector2(160f, 160f));
            _calibrationOffset = FurnaceUi.Text(calibration, "Offset", "0 MS", 44f, cyan);
            FurnaceUi.Center(_calibrationOffset.rectTransform, new Vector2(0f, -40f), new Vector2(300f, 60f));
            Button(calibration, "-5", slate, new Vector2(-250f, -40f), FurnaceForgeCommand.OffsetDown, 120f);
            Button(calibration, "+5", slate, new Vector2(250f, -40f), FurnaceForgeCommand.OffsetUp, 120f);
            _calibration.Default = Button(calibration, "START TAPPING", orange, new Vector2(0f, -140f), FurnaceForgeCommand.StartCalibration, 420f);
            Button(calibration, "SAVE OFFSET", cyan, new Vector2(-220f, -230f), FurnaceForgeCommand.SaveCalibration);
            Button(calibration, "BACK", slate, new Vector2(220f, -230f), FurnaceForgeCommand.CloseCalibration);
            BuildCollection(root);

            TextMeshProUGUI convention = Body(calibration, "Convention", -660f, new Vector2(900f, 30f), 15f);
            convention.color = FurnaceUi.Caption;
            convention.text = "A POSITIVE OFFSET MEANS YOUR PRESSES LAND LATE; THE FORGE SUBTRACTS IT ONCE WHEN JUDGING";
        }
    }
}
