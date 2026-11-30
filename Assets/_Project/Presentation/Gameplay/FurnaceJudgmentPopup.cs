using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Pops each judgment (PERFECT / GOOD / MISS with points or EARLY/LATE) at a random spot around the stage,
    /// where it stamps in at a tilt and flies off as it fades, and shows the workpiece banner when a piece is
    /// finished. Spawn zones sit beside and above the anvil and never reach the phase rail or the timing lane,
    /// so a pop never hides the target.
    /// </summary>
    internal sealed class FurnaceJudgmentPopup
    {
        private const int _phaseCount = 3;
        private static readonly string[] _phaseNames = { "HEAT", "HAMMER", "QUENCH" };

        private const int _popCount = 6;
        private const float _popLife = 0.95f;

        // Spawn zones in canvas units from the screen center (1920x1080 reference): left of the anvil,
        // right of the anvil, and the band above it. All stay above the phase rail (about y -290).
        private static readonly Rect[] _zones =
        {
            new Rect(-780f, -140f, 380f, 420f),
            new Rect(400f, -140f, 380f, 420f),
            new Rect(-320f, 250f, 640f, 120f)
        };

        private sealed class Pop
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public TextMeshProUGUI Word;
            public TextMeshProUGUI Detail;
            public Image Plate;
            public FurnaceRhythmGrade Grade;
            public Vector2 Origin;
            public Vector2 Velocity;
            public float Tilt;
            public float Spin;
            public float Age = 10f;
        }

        private readonly Pop[] _pops = new Pop[_popCount];
        private int _nextPop;
        private int _lastZone = -1;

        private RectTransform _bannerRoot;
        private CanvasGroup _bannerGroup;
        private TextMeshProUGUI _bannerKicker;
        private TextMeshProUGUI _bannerQuality;
        private TextMeshProUGUI _bannerPoints;
        private TextMeshProUGUI _bannerAdapt;
        private readonly Image[] _chipFrames = new Image[_phaseCount];
        private readonly Image[] _chipIcons = new Image[_phaseCount];
        private readonly TextMeshProUGUI[] _chipLabels = new TextMeshProUGUI[_phaseCount];
        private float _bannerAge = 10f;
        private float _bannerHold = 1f;

        private TextMeshProUGUI _prompt;
        private float _promptAlpha;
        private float _clock;

        /// <summary>Builds the pop-up layers.</summary>
        /// <param name="parent">Full-screen rect.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="position">Center of the pop-up relative to the parent center.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art, Vector2 position)
        {
            RectTransform popLayer = FurnaceUi.Center(FurnaceUi.Rect(parent, "Judgment Pops"), Vector2.zero, Vector2.zero);
            for (int i = 0; i < _popCount; i++)
            {
                Pop pop = new Pop();
                pop.Root = FurnaceUi.Center(FurnaceUi.Rect(popLayer, "Judgment " + i), Vector2.zero, new Vector2(560f, 130f));
                pop.Group = pop.Root.gameObject.AddComponent<CanvasGroup>();
                pop.Group.blocksRaycasts = false;
                pop.Group.interactable = false;
                pop.Plate = FurnaceUi.Image(pop.Root, "Glow Plate", art.Glow, Color.clear);
                FurnaceUi.Center(pop.Plate.rectTransform, new Vector2(0f, 6f), new Vector2(620f, 220f));
                pop.Word = FurnaceUi.Text(pop.Root, "Word", string.Empty, 84f, Color.white, TextAlignmentOptions.Center, art.TitleMaterial);
                pop.Word.characterSpacing = 6f;
                FurnaceUi.Center(pop.Word.rectTransform, new Vector2(0f, 18f), new Vector2(560f, 96f));
                pop.Detail = FurnaceUi.Text(pop.Root, "Detail", string.Empty, 28f, FurnaceRhythmPalette.IndustrialCream,
                    TextAlignmentOptions.Center, art.TitleMaterial);
                pop.Detail.characterSpacing = 4f;
                FurnaceUi.Center(pop.Detail.rectTransform, new Vector2(0f, -46f), new Vector2(460f, 36f));
                pop.Group.alpha = 0f;
                _pops[i] = pop;
            }

            BuildBanner(parent, art, position);

            _prompt = FurnaceUi.Text(parent, "Start Prompt", "PRESS  SPACE  OR  CLICK  TO  LIGHT  THE  FORGE", 30f,
                FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Center, art.TitleMaterial);
            _prompt.characterSpacing = 4f;
            FurnaceUi.Center(_prompt.rectTransform, position + new Vector2(0f, -4f), new Vector2(1100f, 44f));
            _prompt.alpha = 0f;
        }

        /// <summary>Shows or hides the ready prompt.</summary>
        /// <param name="visible">True before the shift starts.</param>
        public void SetPromptVisible(bool visible)
        {
            _promptAlpha = visible ? 1f : 0f;
        }

        /// <summary>Pops a judgment.</summary>
        /// <param name="grade">Judged grade.</param>
        /// <param name="points">Points awarded.</param>
        /// <param name="message">Domain judgment message, used for EARLY/LATE on a miss.</param>
        public void ShowJudgment(FurnaceRhythmGrade grade, int points, string message)
        {
            Pop pop = _pops[_nextPop];
            _nextPop = (_nextPop + 1) % _popCount;
            pop.Grade = grade;
            pop.Age = 0f;

            // Never the same zone twice in a row, so consecutive pops jump around the screen.
            int zone = Random.Range(0, _zones.Length - 1);
            if (zone >= _lastZone && _lastZone >= 0)
                zone++;
            zone = Mathf.Clamp(zone, 0, _zones.Length - 1);
            _lastZone = zone;
            Rect area = _zones[zone];
            pop.Origin = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));

            // Fly away from the stage center and upward; a miss drops instead of floating.
            Vector2 away = pop.Origin.sqrMagnitude > 1f ? pop.Origin.normalized : Vector2.up;
            float speed = grade == FurnaceRhythmGrade.Perfect ? 150f : grade == FurnaceRhythmGrade.Good ? 115f : 70f;
            pop.Velocity = grade == FurnaceRhythmGrade.Miss
                ? new Vector2(away.x * 40f, -30f)
                : new Vector2(away.x * speed, 120f + Random.Range(0f, 60f));
            pop.Tilt = Random.Range(-12f, 12f);
            pop.Spin = (pop.Tilt >= 0f ? 1f : -1f) * Random.Range(4f, 10f);

            Color color = FurnaceUi.GradeColor(grade);
            pop.Word.text = FurnaceUi.GradeName(grade) + (grade == FurnaceRhythmGrade.Perfect ? "!" : string.Empty);
            pop.Word.color = grade == FurnaceRhythmGrade.Perfect ? Color.Lerp(color, Color.white, 0.25f) : color;
            pop.Word.fontSize = grade == FurnaceRhythmGrade.Perfect ? 92f : grade == FurnaceRhythmGrade.Good ? 74f : 64f;
            if (grade == FurnaceRhythmGrade.Miss)
            {
                string timing = message != null && message.Contains("EARLY") ? "TOO EARLY" : "TOO LATE";
                pop.Detail.text = timing;
                pop.Detail.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.FactoryCoral, 0.9f);
            }
            else
            {
                pop.Detail.text = "+" + points;
                pop.Detail.color = FurnaceRhythmPalette.IndustrialCream;
            }

            pop.Plate.color = FurnaceUi.WithAlpha(color, 0f);
            pop.Root.SetAsLastSibling();
            _bannerAge = 10f;
        }

        /// <summary>Shows the workpiece banner with its quality and three phase chips.</summary>
        /// <param name="orderIndex">Zero-based workpiece.</param>
        /// <param name="quality">Quality label from the domain.</param>
        /// <param name="qualityColor">Quality color.</param>
        /// <param name="points">Points earned on the workpiece.</param>
        /// <param name="grades">Heat, Hammer and Quench grades.</param>
        /// <param name="hold">Seconds the banner stays before fading.</param>
        /// <param name="adapt">Difficulty change line, or empty when the forge held steady.</param>
        /// <param name="adaptColor">Color of the difficulty change line.</param>
        public void ShowBanner(int orderIndex, string quality, Color qualityColor, int points, FurnaceRhythmGrade[] grades, float hold,
            string adapt, Color adaptColor)
        {
            _bannerAdapt.text = adapt ?? string.Empty;
            _bannerAdapt.color = adaptColor;
            _bannerKicker.text = "WORKPIECE  " + (orderIndex + 1) + " / 5  FORGED";
            _bannerQuality.text = quality;
            _bannerQuality.color = qualityColor;
            _bannerPoints.text = "+" + points;
            for (int i = 0; i < _phaseCount; i++)
            {
                Color c = FurnaceUi.GradeColor(grades[i]);
                _chipFrames[i].color = c;
                _chipIcons[i].color = c;
                _chipLabels[i].text = FurnaceUi.GradeName(grades[i]);
                _chipLabels[i].color = c;
            }

            _bannerHold = Mathf.Max(0.3f, hold);
            _bannerAge = 0f;
        }

        /// <summary>Hides everything immediately.</summary>
        public void Clear()
        {
            foreach (Pop pop in _pops)
                pop.Age = 10f;
            _bannerAge = 10f;
        }

        /// <summary>Advances the pop-up animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            _clock += deltaTime;
            foreach (Pop pop in _pops)
                TickPop(pop, deltaTime);

            _bannerAge += deltaTime;
            float bannerLife = _bannerHold;
            if (_bannerAge < bannerLife)
            {
                float t = _bannerAge;
                float appear = FurnaceUi.EaseOut(t / 0.2f);
                float fade = Mathf.Clamp01((t - (bannerLife - 0.2f)) / 0.2f);
                _bannerGroup.alpha = appear * (1f - fade);
                _bannerRoot.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, appear);
                for (int i = 0; i < _phaseCount; i++)
                {
                    float chip = FurnaceUi.EaseOutBack((t - 0.08f - i * 0.07f) / 0.18f);
                    _chipFrames[i].rectTransform.localScale = Vector3.one * Mathf.Max(0f, chip);
                }
            }
            else
            {
                _bannerGroup.alpha = 0f;
            }

            float promptTarget = _promptAlpha * (0.65f + 0.35f * Mathf.Sin(_clock * 3f));
            _prompt.alpha = Mathf.MoveTowards(_prompt.alpha, promptTarget, deltaTime / 0.2f);
        }

        private static void TickPop(Pop pop, float deltaTime)
        {
            pop.Age += deltaTime;
            if (pop.Age >= _popLife)
            {
                pop.Group.alpha = 0f;
                return;
            }

            float t = pop.Age;
            // Stamp in fast, hang for a beat, then fly off while fading so the next judgment has room.
            bool perfect = pop.Grade == FurnaceRhythmGrade.Perfect;
            bool miss = pop.Grade == FurnaceRhythmGrade.Miss;
            float stamp = FurnaceUi.EaseOutBack(t / 0.12f, perfect ? 2.2f : 1.2f);
            float scale = Mathf.LerpUnclamped(miss ? 1.12f : 1.6f, 1f, stamp);
            float flight = Mathf.Max(0f, t - 0.22f);
            float fade = Mathf.Clamp01((t - (_popLife - 0.3f)) / 0.3f);
            float shake = miss ? Mathf.Sin(t * 70f) * 8f * Mathf.Clamp01(1f - t / 0.25f) : 0f;
            Vector2 drift = pop.Velocity * flight + new Vector2(0f, miss ? -120f * flight * flight : 0f);
            pop.Root.anchoredPosition = pop.Origin + drift + new Vector2(shake, 0f);
            pop.Root.localScale = Vector3.one * scale * Mathf.Lerp(1f, 0.85f, fade);
            pop.Root.localRotation = Quaternion.Euler(0f, 0f, pop.Tilt + pop.Spin * flight);
            pop.Group.alpha = 1f - fade;
            float plate = perfect ? 0.32f : pop.Grade == FurnaceRhythmGrade.Good ? 0.18f : 0.12f;
            pop.Plate.color = FurnaceUi.WithAlpha(pop.Plate.color, plate * Mathf.Clamp01(1f - t / _popLife));
        }

        private void BuildBanner(RectTransform parent, FurnaceRhythmArtSource art, Vector2 position)
        {
            _bannerRoot = FurnaceUi.Center(FurnaceUi.Rect(parent, "Workpiece Banner"), position + new Vector2(0f, 4f), new Vector2(760f, 150f));
            _bannerGroup = _bannerRoot.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            RectTransform panel = FurnaceUi.Panel(_bannerRoot, "Plate", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Stretch(panel);

            _bannerKicker = FurnaceUi.Text(surface.transform, "Kicker", string.Empty, 16f, FurnaceUi.Caption, TextAlignmentOptions.Left);
            _bannerKicker.characterSpacing = 6f;
            FurnaceUi.Place(_bannerKicker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(420f, 22f));
            _bannerQuality = FurnaceUi.Text(surface.transform, "Quality", string.Empty, 46f, Color.white, TextAlignmentOptions.Left, art.TitleMaterial);
            FurnaceUi.Place(_bannerQuality.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(26f, -68f), new Vector2(420f, 56f));
            _bannerPoints = FurnaceUi.Text(surface.transform, "Points", string.Empty, 26f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left,
                art.TitleMaterial);
            FurnaceUi.Place(_bannerPoints.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 12f), new Vector2(300f, 30f));
            _bannerAdapt = FurnaceUi.Text(surface.transform, "Adapt", string.Empty, 14f, FurnaceRhythmPalette.IndustrialCream, TextAlignmentOptions.Left);
            _bannerAdapt.characterSpacing = 3f;
            FurnaceUi.Place(_bannerAdapt.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(124f, 16f), new Vector2(250f, 22f));

            for (int i = 0; i < _phaseCount; i++)
            {
                Image frame = FurnaceUi.Image(surface.transform, _phaseNames[i] + " Chip", art.Chamfer, Color.white, true, 2.4f);
                FurnaceUi.Place(frame.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62f - (2 - i) * 92f, 4f),
                    new Vector2(80f, 92f));
                Image face = FurnaceUi.Image(frame.transform, "Face", art.Chamfer, FurnaceUi.Slot, true, 2.6f);
                FurnaceUi.Stretch(face.rectTransform, 4f);
                Image icon = FurnaceUi.Image(frame.transform, "Glyph", art.Icons[i], Color.white);
                icon.preserveAspect = true;
                FurnaceUi.Center(icon.rectTransform, new Vector2(0f, 12f), new Vector2(42f, 42f));
                if (art.Icons[i] == null)
                    icon.enabled = false;
                TextMeshProUGUI label = FurnaceUi.Text(frame.transform, "Grade", string.Empty, 13f, Color.white);
                FurnaceUi.Center(label.rectTransform, new Vector2(0f, -28f), new Vector2(76f, 18f));
                _chipFrames[i] = frame;
                _chipIcons[i] = icon;
                _chipLabels[i] = label;
            }

            _bannerGroup.alpha = 0f;
        }
    }
}
