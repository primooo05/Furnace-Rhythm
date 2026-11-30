using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// End-of-shift results: animated score reveal, rank stamp, Perfect/Good/Miss and best streak, and one
    /// card per workpiece with its three phase grades. Replay and Main Menu only raise commands on the event
    /// bus; the behavior layer decides what happens.
    /// </summary>
    internal sealed class FurnaceShiftResultsPanel
    {
        private const int _orderCount = 5;
        private const int _phaseCount = 3;
        private const float _scoreRevealStart = 0.3f;
        private const float _scoreRevealSeconds = 1.0f;
        private const float _buttonsAt = 1.2f;

        /// <summary>One workpiece row of the results.</summary>
        public struct WorkpieceResult
        {
            /// <summary>True once the workpiece was finished.</summary>
            public bool Done;
            /// <summary>Domain quality label.</summary>
            public string Quality;
            /// <summary>Quality color.</summary>
            public Color QualityColor;
            /// <summary>Points earned on the workpiece.</summary>
            public int Points;
            /// <summary>Heat, Hammer and Quench grades.</summary>
            public FurnaceRhythmGrade[] Grades;
        }

        private GameObject _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private TextMeshProUGUI _rank;
        private Image _rankRing;
        private TextMeshProUGUI _score;
        private readonly TextMeshProUGUI[] _statValues = new TextMeshProUGUI[4];
        private readonly RectTransform[] _statRects = new RectTransform[4];
        private readonly RectTransform[] _cards = new RectTransform[_orderCount];
        private readonly CanvasGroup[] _cardGroups = new CanvasGroup[_orderCount];
        private readonly TextMeshProUGUI[] _cardQuality = new TextMeshProUGUI[_orderCount];
        private readonly TextMeshProUGUI[] _cardPoints = new TextMeshProUGUI[_orderCount];
        private readonly Image[] _cardAccent = new Image[_orderCount];
        private readonly Image[,] _chipIcons = new Image[_orderCount, _phaseCount];
        private readonly Image[,] _chipFrames = new Image[_orderCount, _phaseCount];
        private readonly TextMeshProUGUI[,] _chipLetters = new TextMeshProUGUI[_orderCount, _phaseCount];
        private CanvasGroup _buttonsGroup;
        private Button _replay;
        private Button _menu;

        private int _finalScore;
        private float _age = 10f;
        private bool _visible;
        private bool _buttonsReady;

        /// <summary>Gets whether the panel is showing.</summary>
        public bool Visible => _visible;

        /// <summary>Builds the hidden panel.</summary>
        /// <param name="parent">Full-screen rect.</param>
        /// <param name="art">Sprite source.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art)
        {
            RectTransform root = FurnaceUi.Stretch(FurnaceUi.Rect(parent, "Shift Results"));
            _root = root.gameObject;
            _group = _root.AddComponent<CanvasGroup>();
            Image scrim = FurnaceUi.Image(root, "Scrim", null, FurnaceUi.WithAlpha(new Color32(0x0A, 0x13, 0x17, 0xFF), 0.82f));
            FurnaceUi.Stretch(scrim.rectTransform, -60f);
            if (art.Vignette != null)
            {
                Image vignette = FurnaceUi.Image(root, "Vignette", art.Vignette, new Color(0f, 0f, 0f, 0.7f));
                FurnaceUi.Stretch(vignette.rectTransform, -60f);
            }

            _panel = FurnaceUi.Panel(root, "Results Panel", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Center(_panel, new Vector2(0f, 10f), new Vector2(1200f, 740f));
            Transform s = surface.transform;

            TextMeshProUGUI caption = FurnaceUi.Text(s, "Caption", "SHIFT COMPLETE  ·  DAY 1", 18f, FurnaceUi.Caption);
            caption.characterSpacing = 10f;
            Top(caption.rectTransform, -40f, new Vector2(800f, 26f));

            _rankRing = FurnaceUi.Image(s, "Rank Ring", art.Ring, Color.clear);
            Top(_rankRing.rectTransform, -104f, new Vector2(160f, 160f));
            _rank = FurnaceUi.Text(s, "Rank", string.Empty, 60f, Color.white, TextAlignmentOptions.Center, art.TitleMaterial);
            _rank.characterSpacing = 8f;
            Top(_rank.rectTransform, -104f, new Vector2(1000f, 72f));

            TextMeshProUGUI scoreCaption = FurnaceUi.Text(s, "Score Caption", "FINAL SCORE", 16f, FurnaceUi.Caption);
            scoreCaption.characterSpacing = 8f;
            Top(scoreCaption.rectTransform, -160f, new Vector2(400f, 22f));
            _score = FurnaceUi.Text(s, "Score", "0", 96f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Center, art.TitleMaterial);
            Top(_score.rectTransform, -222f, new Vector2(800f, 104f));

            string[] statNames = { "PERFECT", "GOOD", "MISS", "BEST STREAK" };
            Color[] statColors = { FurnaceRhythmPalette.ElectricCyan, FurnaceRhythmPalette.SafetyOrange, FurnaceRhythmPalette.FactoryCoral,
                FurnaceRhythmPalette.IndustrialCream };
            for (int i = 0; i < statNames.Length; i++)
            {
                RectTransform stat = FurnaceUi.Panel(s, statNames[i] + " Stat", art, FurnaceUi.Slot, out Image statSurface, false);
                FurnaceUi.Place(stat, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 262f, -320f), new Vector2(244f, 84f));
                Image accent = FurnaceUi.Image(statSurface.transform, "Accent", null, statColors[i]);
                FurnaceUi.Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(5f, 52f));
                TextMeshProUGUI name = FurnaceUi.Text(statSurface.transform, "Name", statNames[i], 15f, FurnaceUi.Caption, TextAlignmentOptions.Left);
                name.characterSpacing = 4f;
                FurnaceUi.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -10f), new Vector2(200f, 22f));
                _statValues[i] = FurnaceUi.Text(statSurface.transform, "Value", "0", 40f, statColors[i], TextAlignmentOptions.Left, art.TitleMaterial);
                FurnaceUi.Place(_statValues[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 6f), new Vector2(200f, 46f));
                _statRects[i] = stat;
            }

            for (int i = 0; i < _orderCount; i++)
                BuildCard(s, art, i);

            RectTransform buttons = FurnaceUi.Place(FurnaceUi.Rect(s, "Buttons"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f),
                new Vector2(760f, 76f));
            _buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();
            _replay = BuildButton(buttons, art, "Replay", "FORGE AGAIN", "SPACE", FurnaceRhythmPalette.SafetyOrange, new Vector2(-196f, 0f),
                FurnaceRhythmCommand.Replay, FurnaceUiCue.Ignite);
            _menu = BuildButton(buttons, art, "Main Menu", "MAIN MENU", "ESC", FurnaceRhythmPalette.SlateMachinery, new Vector2(196f, 0f),
                FurnaceRhythmCommand.ReturnToMenu, FurnaceUiCue.Back);
            Navigation replayNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _menu, selectOnLeft = _menu };
            Navigation menuNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _replay, selectOnRight = _replay };
            _replay.navigation = replayNav;
            _menu.navigation = menuNav;

            _root.SetActive(false);
        }

        /// <summary>Shows the results and starts the reveal.</summary>
        /// <param name="rank">Domain rank label.</param>
        /// <param name="rankColor">Rank color.</param>
        /// <param name="score">Final score.</param>
        /// <param name="perfect">Perfect count.</param>
        /// <param name="good">Good count.</param>
        /// <param name="miss">Miss count.</param>
        /// <param name="bestStreak">Best streak.</param>
        /// <param name="workpieces">Five workpiece results.</param>
        public void Show(string rank, Color rankColor, int score, int perfect, int good, int miss, int bestStreak, WorkpieceResult[] workpieces)
        {
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            _visible = true;
            _age = 0f;
            _buttonsReady = false;
            _finalScore = score;
            _rank.text = rank;
            _rank.color = rankColor;
            _rankRing.color = Color.clear;
            _score.text = "0";
            int[] stats = { perfect, good, miss, bestStreak };
            for (int i = 0; i < stats.Length; i++)
                _statValues[i].text = stats[i].ToString();

            for (int i = 0; i < _orderCount; i++)
            {
                WorkpieceResult result = workpieces != null && i < workpieces.Length ? workpieces[i] : default;
                _cardQuality[i].text = result.Done ? result.Quality : "—";
                _cardQuality[i].color = result.Done ? result.QualityColor : FurnaceUi.Caption;
                _cardAccent[i].color = result.Done ? result.QualityColor : FurnaceUi.Slot;
                _cardPoints[i].text = result.Done ? "+" + result.Points : string.Empty;
                for (int p = 0; p < _phaseCount; p++)
                {
                    FurnaceRhythmGrade grade = result.Grades != null && p < result.Grades.Length ? result.Grades[p] : FurnaceRhythmGrade.None;
                    Color c = FurnaceUi.GradeColor(grade);
                    _chipFrames[i, p].color = c;
                    _chipIcons[i, p].color = c;
                    _chipLetters[i, p].text = grade == FurnaceRhythmGrade.None ? "—" : FurnaceUi.GradeName(grade);
                    _chipLetters[i, p].color = c;
                }
            }

            _replay.interactable = false;
            _menu.interactable = false;
            Apply();
        }

        /// <summary>Hides the panel with a short fade.</summary>
        public void Hide()
        {
            if (!_visible)
                return;
            _visible = false;
            _age = 0f;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(_root.transform))
                EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Advances the reveal or fade.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            if (!_root.activeSelf)
                return;
            _age += deltaTime;
            if (!_visible)
            {
                _group.alpha = 1f - Mathf.Clamp01(_age / 0.2f);
                if (_age >= 0.2f)
                    _root.SetActive(false);
                return;
            }

            Apply();
            if (!_buttonsReady && _age >= _buttonsAt)
            {
                _buttonsReady = true;
                _replay.interactable = true;
                _menu.interactable = true;
                FurnaceButtonFeedback.SelectSilently(_replay);
            }
        }

        private void Apply()
        {
            float t = _age;
            _group.alpha = FurnaceUi.EaseOut(t / 0.22f);
            float panel = FurnaceUi.EaseOut(t / 0.3f);
            _panel.anchoredPosition = new Vector2(0f, 10f - (1f - panel) * 40f);
            _panel.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, panel);

            float reveal = FurnaceUi.EaseOut((t - _scoreRevealStart) / _scoreRevealSeconds);
            _score.text = Mathf.RoundToInt(_finalScore * Mathf.Clamp01(reveal)).ToString("N0");
            _score.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01((t - _scoreRevealStart - _scoreRevealSeconds) / 0.25f) * Mathf.PI) * 0.06f);

            float stamp = (t - (_scoreRevealStart + _scoreRevealSeconds * 0.8f)) / 0.18f;
            _rank.alpha = Mathf.Clamp01(stamp * 2f);
            _rank.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.6f, 1f, FurnaceUi.EaseOutBack(stamp, 1.1f));
            float ring = Mathf.Clamp01((t - (_scoreRevealStart + _scoreRevealSeconds * 0.8f + 0.1f)) / 0.5f);
            _rankRing.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 7f, FurnaceUi.EaseOut(ring)), Mathf.Lerp(0.5f, 1.4f, FurnaceUi.EaseOut(ring)), 1f);
            _rankRing.color = FurnaceUi.WithAlpha(_rank.color, ring > 0f && ring < 1f ? (1f - ring) * 0.7f : 0f);

            for (int i = 0; i < _statRects.Length; i++)
            {
                float a = FurnaceUi.EaseOut((t - 0.35f - i * 0.06f) / 0.25f);
                _statRects[i].localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, a);
                _statValues[i].alpha = a;
            }

            for (int i = 0; i < _orderCount; i++)
            {
                float a = FurnaceUi.EaseOut((t - 0.55f - i * 0.08f) / 0.28f);
                _cardGroups[i].alpha = a;
                _cards[i].anchoredPosition = new Vector2(_cards[i].anchoredPosition.x, -492f - (1f - a) * 24f);
            }

            float buttons = FurnaceUi.EaseOut((t - _buttonsAt + 0.15f) / 0.25f);
            _buttonsGroup.alpha = buttons;
            _buttonsGroup.interactable = _buttonsReady;
            _buttonsGroup.blocksRaycasts = _buttonsReady;
        }

        private void BuildCard(Transform parent, FurnaceRhythmArtSource art, int index)
        {
            RectTransform card = FurnaceUi.Panel(parent, "Workpiece " + (index + 1), art, FurnaceUi.SurfaceRaised, out Image surface, false);
            FurnaceUi.Place(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2((index - 2) * 216f, -492f), new Vector2(200f, 196f));
            _cardGroups[index] = card.gameObject.AddComponent<CanvasGroup>();
            _cards[index] = card;

            _cardAccent[index] = FurnaceUi.Image(surface.transform, "Accent", null, FurnaceUi.Slot);
            FurnaceUi.Place(_cardAccent[index].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(170f, 4f));
            TextMeshProUGUI number = FurnaceUi.Text(surface.transform, "Number", "WORKPIECE " + (index + 1), 13f, FurnaceUi.Caption);
            number.characterSpacing = 4f;
            FurnaceUi.Place(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(190f, 20f));
            _cardQuality[index] = FurnaceUi.Text(surface.transform, "Quality", "—", 19f, Color.white);
            FurnaceUi.Place(_cardQuality[index].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(190f, 26f));

            for (int p = 0; p < _phaseCount; p++)
            {
                Image frame = FurnaceUi.Image(surface.transform, "Chip " + (p + 1), art.Chamfer, Color.white, true, 3f);
                FurnaceUi.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((p - 1) * 58f, -8f), new Vector2(52f, 64f));
                Image face = FurnaceUi.Image(frame.transform, "Face", art.Chamfer, FurnaceUi.Slot, true, 3.2f);
                FurnaceUi.Stretch(face.rectTransform, 3f);
                Image icon = FurnaceUi.Image(frame.transform, "Glyph", art.Icons[p], Color.white);
                icon.preserveAspect = true;
                FurnaceUi.Center(icon.rectTransform, new Vector2(0f, 9f), new Vector2(28f, 28f));
                if (art.Icons[p] == null)
                    icon.enabled = false;
                TextMeshProUGUI letter = FurnaceUi.Text(frame.transform, "Grade", "—", 9f, Color.white);
                FurnaceUi.Center(letter.rectTransform, new Vector2(0f, -19f), new Vector2(50f, 14f));
                _chipFrames[index, p] = frame;
                _chipIcons[index, p] = icon;
                _chipLetters[index, p] = letter;
            }

            _cardPoints[index] = FurnaceUi.Text(surface.transform, "Points", string.Empty, 22f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Center,
                art.TitleMaterial);
            FurnaceUi.Place(_cardPoints[index].rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(190f, 30f));
        }

        /// <summary>Builds a chamfered command button with an optional key plate; shared with the leave dialog.</summary>
        /// <param name="parent">Button row.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="name">Object name prefix.</param>
        /// <param name="label">Button text.</param>
        /// <param name="key">Key hint, or null for none.</param>
        /// <param name="accent">Frame color.</param>
        /// <param name="position">Position in the row.</param>
        /// <param name="command">Command raised on click.</param>
        /// <param name="cue">Sound cue on click.</param>
        /// <returns>The button.</returns>
        internal static Button BuildButton(RectTransform parent, FurnaceRhythmArtSource art, string name, string label, string key, Color accent,
            Vector2 position, FurnaceRhythmCommand command, FurnaceUiCue cue)
        {
            Image frame = FurnaceUi.Image(parent, name + " Button", art.Chamfer, accent, true, 1.8f);
            frame.raycastTarget = true;
            FurnaceUi.Center(frame.rectTransform, position, new Vector2(360f, 72f));
            Image surface = FurnaceUi.Image(frame.transform, "Surface", art.Chamfer, Color.white, true, 2f);
            FurnaceUi.Stretch(surface.rectTransform, 4f);
            RectTransform content = FurnaceUi.Stretch(FurnaceUi.Rect(frame.transform, "Content"));
            TextMeshProUGUI text = FurnaceUi.Text(content, "Label", label, 26f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left);
            text.characterSpacing = 6f;
            FurnaceUi.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(240f, 40f));
            if (!string.IsNullOrEmpty(key))
            {
                Image keyPlate = FurnaceUi.Image(content, "Key", art.Chamfer, FurnaceUi.WithAlpha(accent, 0.3f), true, 3f);
                FurnaceUi.Place(keyPlate.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(84f, 34f));
                TextMeshProUGUI keyText = FurnaceUi.Text(keyPlate.transform, "Key Label", key, 15f, FurnaceRhythmPalette.IndustrialCream);
                FurnaceUi.Stretch(keyText.rectTransform);
            }
            Image glow = FurnaceUi.Image(frame.transform, "Glow", art.Glow, FurnaceUi.WithAlpha(accent, 0f));
            FurnaceUi.Stretch(glow.rectTransform, -40f);
            glow.transform.SetAsFirstSibling();

            Button button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color32(0x1D, 0x30, 0x39, 0xFF);
            colors.highlightedColor = new Color32(0x2D, 0x4B, 0x57, 0xFF);
            colors.selectedColor = new Color32(0x2D, 0x4B, 0x57, 0xFF);
            colors.pressedColor = new Color32(0x14, 0x22, 0x29, 0xFF);
            colors.disabledColor = new Color32(0x1D, 0x30, 0x39, 0xFF);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => FurnaceRhythmEventBus.RequestCommand(command));

            FurnaceButtonFeedback feedback = frame.gameObject.AddComponent<FurnaceButtonFeedback>();
            feedback.Configure(button, content, null, glow, text, FurnaceRhythmPalette.IndustrialCream, Color.white);
            feedback.SetClickCue(true, cue);
            feedback.SetMotion(6f, 0.03f);
            return button;
        }

        private static void Top(RectTransform rect, float y, Vector2 size)
        {
            FurnaceUi.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), size);
        }
    }
}
