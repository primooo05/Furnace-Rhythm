using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// The forged top bar: score (left), workpiece progress (center) and combo (right). Each block is
    /// anchored to its own screen edge so wider or taller displays add space instead of cropping.
    /// </summary>
    internal sealed class FurnaceHudBar
    {
        private const int _orderCount = 5;
        private const int _bonusSteps = 5;
        private const float _countUpSeconds = 0.32f;

        private readonly Image[] _segmentFrames = new Image[_orderCount];
        private readonly Image[] _segmentFills = new Image[_orderCount];
        private readonly RectTransform[] _segmentRects = new RectTransform[_orderCount];
        private readonly float[] _segmentPop = new float[_orderCount];
        private readonly Color[] _segmentQuality = new Color[_orderCount];
        private readonly bool[] _segmentDone = new bool[_orderCount];
        private readonly Image[] _pips = new Image[_bonusSteps];

        private TextMeshProUGUI _scoreValue;
        private TextMeshProUGUI _scoreGain;
        private TextMeshProUGUI _orderValue;
        private TextMeshProUGUI _comboValue;
        private TextMeshProUGUI _comboCaption;
        private TextMeshProUGUI _nextBonus;
        private Image _comboGlow;
        private Image _comboRing;
        private RectTransform _comboPanel;

        private int _displayedScore;
        private int _scoreFrom;
        private int _scoreTo;
        private float _scoreElapsed = _countUpSeconds;
        private float _scorePulse;
        private float _gainElapsed = 1f;
        private int _streak;
        private int _currentOrder;
        private bool _orderActive;
        private float _comboPop;
        private float _milestone;
        private float _comboBreak;
        private float _clock;

        /// <summary>Builds the bar under a full-screen rect.</summary>
        /// <param name="root">Full-screen HUD rect.</param>
        /// <param name="art">Sprite source.</param>
        public void Build(RectTransform root, FurnaceRhythmArtSource art)
        {
            BuildScore(root, art);
            BuildWorkpieces(root, art);
            BuildCombo(root, art);
            ResetShift();
        }

        /// <summary>Clears all shift values for a new shift.</summary>
        public void ResetShift()
        {
            _displayedScore = _scoreFrom = _scoreTo = 0;
            _scoreElapsed = _countUpSeconds;
            _scoreValue.text = "0";
            _streak = 0;
            _currentOrder = 0;
            _orderActive = false;
            for (int i = 0; i < _orderCount; i++)
            {
                _segmentDone[i] = false;
                _segmentPop[i] = 0f;
            }

            RefreshCombo(0);
        }

        /// <summary>Sets the score target; the label counts up toward it.</summary>
        /// <param name="score">New shift score.</param>
        /// <param name="gained">Points just awarded, shown as a floating chip when positive.</param>
        /// <param name="gainColor">Chip color.</param>
        public void SetScore(int score, int gained, Color gainColor)
        {
            if (score == _scoreTo)
                return;

            _scoreFrom = _displayedScore;
            _scoreTo = score;
            _scoreElapsed = 0f;
            if (gained > 0)
            {
                _scorePulse = 1f;
                _gainElapsed = 0f;
                _scoreGain.text = "+" + gained;
                _scoreGain.color = gainColor;
            }
        }

        /// <summary>Sets the streak, pulsing on growth and milestones and flashing when the combo breaks.</summary>
        /// <param name="streak">Current streak.</param>
        public void SetStreak(int streak)
        {
            if (streak == _streak)
                return;

            if (streak > _streak)
            {
                _comboPop = 1f;
                if (streak == 3 || streak == 5 || (streak >= 10 && streak % 5 == 0))
                    _milestone = 1f;
            }
            else if (_streak >= 2 && streak == 0)
            {
                _comboBreak = 1f;
            }

            _streak = streak;
            RefreshCombo(streak);
        }

        /// <summary>Sets the current workpiece and whether it is still being forged.</summary>
        /// <param name="orderIndex">Zero-based workpiece.</param>
        /// <param name="active">True while the workpiece is being forged.</param>
        public void SetWorkpiece(int orderIndex, bool active)
        {
            _currentOrder = Mathf.Clamp(orderIndex, 0, _orderCount - 1);
            _orderActive = active;
            _orderValue.text = (_currentOrder + 1) + " / " + _orderCount;
        }

        /// <summary>Marks a workpiece as forged with its quality color.</summary>
        /// <param name="orderIndex">Zero-based workpiece.</param>
        /// <param name="quality">Quality color.</param>
        public void CompleteWorkpiece(int orderIndex, Color quality)
        {
            if (orderIndex < 0 || orderIndex >= _orderCount)
                return;
            _segmentDone[orderIndex] = true;
            _segmentQuality[orderIndex] = quality;
            _segmentPop[orderIndex] = 1f;
        }

        /// <summary>Advances the bar's animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            _clock += deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 4.2f);

            if (_scoreElapsed < _countUpSeconds)
            {
                _scoreElapsed += deltaTime;
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(_scoreFrom, _scoreTo, FurnaceUi.EaseOut(_scoreElapsed / _countUpSeconds)));
            }
            else
            {
                _displayedScore = _scoreTo;
            }

            _scoreValue.text = _displayedScore.ToString("N0");
            _scorePulse = Mathf.MoveTowards(_scorePulse, 0f, deltaTime / 0.28f);
            _scoreValue.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(_scorePulse * Mathf.PI) * 0.08f);
            _scoreValue.color = Color.Lerp(FurnaceRhythmPalette.IndustrialCream, Color.white, _scorePulse);

            _gainElapsed += deltaTime;
            float gain = Mathf.Clamp01(_gainElapsed / 0.7f);
            _scoreGain.alpha = gain < 1f ? (1f - gain * gain) : 0f;
            _scoreGain.rectTransform.anchoredPosition = new Vector2(-28f, -58f + FurnaceUi.EaseOut(gain) * 22f);

            for (int i = 0; i < _orderCount; i++)
            {
                _segmentPop[i] = Mathf.MoveTowards(_segmentPop[i], 0f, deltaTime / 0.4f);
                float pop = _segmentPop[i];
                _segmentRects[i].localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.14f);
                if (_segmentDone[i])
                {
                    _segmentFrames[i].color = FurnaceUi.Outline;
                    _segmentFills[i].color = Color.Lerp(_segmentQuality[i], Color.white, pop * 0.7f);
                }
                else if (i == _currentOrder && _orderActive)
                {
                    _segmentFrames[i].color = FurnaceRhythmPalette.IndustrialCream;
                    _segmentFills[i].color = Color.Lerp(new Color32(0x5A, 0x2E, 0x1E, 0xFF), FurnaceRhythmPalette.SafetyOrange, 0.35f + pulse * 0.4f);
                }
                else
                {
                    _segmentFrames[i].color = FurnaceUi.Outline;
                    _segmentFills[i].color = FurnaceUi.Slot;
                }
            }

            _comboPop = Mathf.MoveTowards(_comboPop, 0f, deltaTime / 0.22f);
            _milestone = Mathf.MoveTowards(_milestone, 0f, deltaTime / 0.6f);
            _comboBreak = Mathf.MoveTowards(_comboBreak, 0f, deltaTime / 0.45f);
            float popScale = 1f + Mathf.Sin(_comboPop * Mathf.PI) * (0.1f + _milestone * 0.12f);
            _comboValue.rectTransform.localScale = Vector3.one * popScale;
            float shake = _comboBreak > 0f ? Mathf.Sin(_clock * 70f) * 7f * _comboBreak : 0f;
            _comboValue.rectTransform.anchoredPosition = new Vector2(26f + shake, -62f);
            Color comboColor = _streak > 0 ? FurnaceRhythmPalette.SafetyOrange : FurnaceUi.Caption;
            _comboValue.color = Color.Lerp(Color.Lerp(comboColor, Color.white, _milestone * 0.6f), FurnaceRhythmPalette.FactoryCoral, _comboBreak);
            _comboCaption.color = Color.Lerp(FurnaceUi.Caption, FurnaceRhythmPalette.FactoryCoral, _comboBreak);
            _comboGlow.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, 0.05f + Mathf.Min(_streak, 5) * 0.025f + _milestone * 0.35f);

            float ring = 1f - _milestone;
            _comboRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.6f, FurnaceUi.EaseOut(ring));
            _comboRing.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, _milestone * 0.8f);

            int filled = Mathf.Min(_streak, _bonusSteps);
            for (int i = 0; i < _bonusSteps; i++)
            {
                _pips[i].color = i < filled
                    ? Color.Lerp(FurnaceRhythmPalette.SafetyOrange, Color.white, _milestone * 0.5f)
                    : FurnaceUi.Slot;
            }
        }

        private void RefreshCombo(int streak)
        {
            _comboValue.text = streak > 0 ? "×" + streak : "—";
            int bonus = Mathf.Min(streak, _bonusSteps) * 10;
            _nextBonus.text = "+" + bonus;
            _nextBonus.color = bonus > 0 ? FurnaceRhythmPalette.SafetyOrange : FurnaceUi.Caption;
        }

        private void BuildScore(RectTransform root, FurnaceRhythmArtSource art)
        {
            RectTransform panel = FurnaceUi.Panel(root, "Score Panel", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -24f), new Vector2(380f, 108f));

            Image notch = FurnaceUi.Image(surface.transform, "Heat Notch", art.Rounded, FurnaceRhythmPalette.SafetyOrange, true, 6f);
            FurnaceUi.Place(notch.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(6f, 64f));

            TextMeshProUGUI caption = FurnaceUi.Text(surface.transform, "Caption", "SCORE", 17f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            caption.characterSpacing = 8f;
            FurnaceUi.Place(caption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(200f, 24f));

            _scoreValue = FurnaceUi.Text(surface.transform, "Value", "0", 56f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left,
                art.TitleMaterial);
            FurnaceUi.Place(_scoreValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, -64f), new Vector2(260f, 64f));

            _scoreGain = FurnaceUi.Text(surface.transform, "Gain", "+0", 28f, FurnaceRhythmPalette.ElectricCyan, TextAlignmentOptions.Right,
                art.TitleMaterial);
            FurnaceUi.Place(_scoreGain.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-28f, -58f), new Vector2(140f, 40f));
            _scoreGain.alpha = 0f;
        }

        private void BuildWorkpieces(RectTransform root, FurnaceRhythmArtSource art)
        {
            RectTransform panel = FurnaceUi.Panel(root, "Workpiece Panel", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Place(panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(640f, 108f));

            TextMeshProUGUI caption = FurnaceUi.Text(surface.transform, "Caption", "WORKPIECE", 17f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            caption.characterSpacing = 8f;
            FurnaceUi.Place(caption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(240f, 24f));
            _orderValue = FurnaceUi.Text(surface.transform, "Value", "1 / 5", 22f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Right);
            FurnaceUi.Place(_orderValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -10f), new Vector2(160f, 28f));

            for (int i = 0; i < _orderCount; i++)
            {
                Image frame = FurnaceUi.Image(surface.transform, "Ingot " + (i + 1), art.Chamfer, FurnaceUi.Outline, true, 3f);
                FurnaceUi.Place(frame.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 118f, 34f),
                    new Vector2(106f, 34f));
                Image fill = FurnaceUi.Image(frame.transform, "Fill", art.Chamfer, FurnaceUi.Slot, true, 3.4f);
                FurnaceUi.Stretch(fill.rectTransform, 3f);
                Image shine = FurnaceUi.Image(fill.transform, "Shine", null, new Color(1f, 1f, 1f, 0.12f));
                FurnaceUi.Place(shine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(84f, 3f));
                TextMeshProUGUI number = FurnaceUi.Text(frame.transform, "Number", (i + 1).ToString(), 15f,
                    new Color(0.04f, 0.08f, 0.1f, 0.55f));
                FurnaceUi.Stretch(number.rectTransform);
                _segmentFrames[i] = frame;
                _segmentFills[i] = fill;
                _segmentRects[i] = frame.rectTransform;
            }
        }

        private void BuildCombo(RectTransform root, FurnaceRhythmArtSource art)
        {
            _comboPanel = FurnaceUi.Panel(root, "Combo Panel", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Place(_comboPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -24f), new Vector2(380f, 108f));

            _comboGlow = FurnaceUi.Image(surface.transform, "Combo Glow", art.Glow, FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, 0f));
            FurnaceUi.Place(_comboGlow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(90f, -6f), new Vector2(300f, 160f));
            _comboRing = FurnaceUi.Image(surface.transform, "Milestone Ring", art.Ring, Color.clear);
            FurnaceUi.Place(_comboRing.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80f, -8f), new Vector2(120f, 120f));

            _comboCaption = FurnaceUi.Text(surface.transform, "Caption", "COMBO", 17f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            _comboCaption.characterSpacing = 8f;
            FurnaceUi.Place(_comboCaption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(200f, 24f));

            _comboValue = FurnaceUi.Text(surface.transform, "Value", "—", 56f, FurnaceRhythmPalette.SafetyOrange, TextAlignmentOptions.Left,
                art.TitleMaterial);
            FurnaceUi.Place(_comboValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, -62f), new Vector2(150f, 64f));

            TextMeshProUGUI nextCaption = FurnaceUi.Text(surface.transform, "Next Caption", "NEXT HIT", 15f, FurnaceUi.Caption, TextAlignmentOptions.Right);
            nextCaption.characterSpacing = 4f;
            FurnaceUi.Place(nextCaption.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -14f), new Vector2(160f, 22f));
            _nextBonus = FurnaceUi.Text(surface.transform, "Next Bonus", "+0", 32f, FurnaceRhythmPalette.SafetyOrange, TextAlignmentOptions.Right,
                art.TitleMaterial);
            FurnaceUi.Place(_nextBonus.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-28f, -54f), new Vector2(140f, 40f));

            for (int i = 0; i < _bonusSteps; i++)
            {
                Image pip = FurnaceUi.Image(surface.transform, "Bonus Pip " + (i + 1), art.Chamfer, FurnaceUi.Slot, true, 6f);
                FurnaceUi.Place(pip.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f - (_bonusSteps - 1 - i) * 30f, 14f),
                    new Vector2(24f, 9f));
                _pips[i] = pip;
            }
        }
    }
}
