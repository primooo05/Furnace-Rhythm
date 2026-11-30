using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// HEAT → HAMMER → QUENCH as three glyph medallions on a rail. The current step is lit and enlarged,
    /// completed steps carry their grade color, and upcoming steps stay dim, so the phase reads without text.
    /// </summary>
    internal sealed class FurnacePhaseRail
    {
        private const int _phaseCount = 3;
        private const float _spacing = 300f;
        private static readonly string[] _names = { "HEAT", "HAMMER", "QUENCH" };

        private readonly RectTransform[] _badges = new RectTransform[_phaseCount];
        private readonly Image[] _frames = new Image[_phaseCount];
        private readonly Image[] _faces = new Image[_phaseCount];
        private readonly Image[] _icons = new Image[_phaseCount];
        private readonly Image[] _glows = new Image[_phaseCount];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[_phaseCount];
        private readonly TextMeshProUGUI[] _grades = new TextMeshProUGUI[_phaseCount];
        private readonly Image[] _links = new Image[_phaseCount - 1];
        private readonly FurnaceRhythmGrade[] _phaseGrades = new FurnaceRhythmGrade[_phaseCount];
        private readonly float[] _stamp = new float[_phaseCount];

        private int _current;
        private bool _active;
        private float _emphasis;
        private float _clock;

        /// <summary>Builds the rail centered on a point of the parent.</summary>
        /// <param name="parent">Parent rect.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="anchor">Anchor in the parent.</param>
        /// <param name="position">Offset from the anchor.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art, Vector2 anchor, Vector2 position)
        {
            RectTransform root = FurnaceUi.Place(FurnaceUi.Rect(parent, "Phase Rail"), anchor, new Vector2(0.5f, 0.5f), position,
                new Vector2(_spacing * 2f + 200f, 110f));

            for (int i = 0; i < _phaseCount - 1; i++)
            {
                Image track = FurnaceUi.Image(root, "Rail " + (i + 1), null, FurnaceUi.Outline);
                FurnaceUi.Center(track.rectTransform, new Vector2((i - 0.5f) * _spacing, 8f), new Vector2(_spacing - 70f, 10f));
                Image fill = FurnaceUi.Image(track.transform, "Fill", null, FurnaceUi.Slot);
                FurnaceUi.Stretch(fill.rectTransform, 2f);
                _links[i] = fill;
            }

            for (int i = 0; i < _phaseCount; i++)
            {
                Color accent = FurnaceUi.PhaseColor(i);
                RectTransform badge = FurnaceUi.Center(FurnaceUi.Rect(root, _names[i] + " Badge"), new Vector2((i - 1) * _spacing, 8f),
                    new Vector2(70f, 70f));
                _glows[i] = FurnaceUi.Image(badge, "Glow", art.Glow, FurnaceUi.WithAlpha(accent, 0f));
                FurnaceUi.Center(_glows[i].rectTransform, Vector2.zero, new Vector2(190f, 190f));
                _frames[i] = FurnaceUi.Image(badge, "Frame", art.Chamfer, FurnaceUi.Outline, true, 2.2f);
                FurnaceUi.Stretch(_frames[i].rectTransform);
                _faces[i] = FurnaceUi.Image(_frames[i].transform, "Face", art.Chamfer, FurnaceUi.Slot, true, 2.4f);
                FurnaceUi.Stretch(_faces[i].rectTransform, 4f);
                _icons[i] = FurnaceUi.Image(_frames[i].transform, "Glyph", art.Icons[i], accent);
                _icons[i].preserveAspect = true;
                FurnaceUi.Center(_icons[i].rectTransform, Vector2.zero, new Vector2(46f, 46f));
                if (art.Icons[i] == null)
                    _icons[i].enabled = false;

                _labels[i] = FurnaceUi.Text(badge, "Label", _names[i], 17f, FurnaceUi.Caption);
                _labels[i].characterSpacing = 6f;
                FurnaceUi.Place(_labels[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(180f, 24f));
                _grades[i] = FurnaceUi.Text(badge, "Grade", string.Empty, 13f, FurnaceUi.Caption);
                FurnaceUi.Place(_grades[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(180f, 18f));
                _badges[i] = badge;
            }

            ResetWorkpiece();
        }

        /// <summary>Clears every step for a new workpiece.</summary>
        public void ResetWorkpiece()
        {
            for (int i = 0; i < _phaseCount; i++)
            {
                _phaseGrades[i] = FurnaceRhythmGrade.None;
                _stamp[i] = 0f;
            }

            _current = 0;
        }

        /// <summary>Sets the active step.</summary>
        /// <param name="phase">Zero-based phase.</param>
        /// <param name="active">True while a beat is live or resolving.</param>
        public void SetPhase(int phase, bool active)
        {
            _current = Mathf.Clamp(phase, 0, _phaseCount - 1);
            _active = active;
        }

        /// <summary>Records a phase grade and stamps the badge.</summary>
        /// <param name="phase">Zero-based phase.</param>
        /// <param name="grade">Recorded grade.</param>
        public void SetGrade(int phase, FurnaceRhythmGrade grade)
        {
            if (phase < 0 || phase >= _phaseCount)
                return;
            _phaseGrades[phase] = grade;
            _stamp[phase] = 1f;
        }

        /// <summary>Sets how strongly the current badge glows, for example as the marker nears the target.</summary>
        /// <param name="amount">Zero to one.</param>
        public void SetEmphasis(float amount)
        {
            _emphasis = Mathf.Clamp01(amount);
        }

        /// <summary>Advances the rail's animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            _clock += deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 5f);
            for (int i = 0; i < _phaseCount; i++)
            {
                _stamp[i] = Mathf.MoveTowards(_stamp[i], 0f, deltaTime / 0.35f);
                Color accent = FurnaceUi.PhaseColor(i);
                FurnaceRhythmGrade grade = _phaseGrades[i];
                bool done = grade != FurnaceRhythmGrade.None;
                bool current = _active && i == _current && !done;
                float scale = 1f;

                if (done)
                {
                    Color gradeColor = FurnaceUi.GradeColor(grade);
                    _frames[i].color = Color.Lerp(gradeColor, Color.white, _stamp[i] * 0.6f);
                    _faces[i].color = Color.Lerp(FurnaceUi.Slot, gradeColor, 0.22f);
                    _icons[i].color = gradeColor;
                    _glows[i].color = FurnaceUi.WithAlpha(gradeColor, 0.06f + _stamp[i] * 0.5f);
                    _labels[i].color = FurnaceRhythmPalette.IndustrialCream;
                    _grades[i].text = FurnaceUi.GradeName(grade);
                    _grades[i].color = gradeColor;
                    scale = 1f + Mathf.Sin(_stamp[i] * Mathf.PI) * 0.2f;
                }
                else if (current)
                {
                    _frames[i].color = accent;
                    _faces[i].color = Color.Lerp(FurnaceUi.SurfaceRaised, accent, 0.12f + _emphasis * 0.16f);
                    _icons[i].color = Color.Lerp(accent, Color.white, _emphasis * 0.45f);
                    _glows[i].color = FurnaceUi.WithAlpha(accent, 0.18f + pulse * 0.08f + _emphasis * 0.3f);
                    _labels[i].color = accent;
                    _grades[i].text = "NOW";
                    _grades[i].color = FurnaceUi.WithAlpha(accent, 0.75f);
                    scale = 1.14f + pulse * 0.025f + _emphasis * 0.05f;
                }
                else
                {
                    _frames[i].color = FurnaceUi.Outline;
                    _faces[i].color = FurnaceUi.Slot;
                    _icons[i].color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SlateMachinery, 0.85f);
                    _glows[i].color = Color.clear;
                    _labels[i].color = FurnaceUi.WithAlpha(FurnaceUi.Caption, 0.7f);
                    _grades[i].text = string.Empty;
                }

                _badges[i].localScale = Vector3.one * scale;
            }

            for (int i = 0; i < _links.Length; i++)
            {
                FurnaceRhythmGrade grade = _phaseGrades[i];
                _links[i].color = grade != FurnaceRhythmGrade.None
                    ? FurnaceUi.WithAlpha(FurnaceUi.GradeColor(grade), 0.8f)
                    : FurnaceUi.Slot;
            }
        }
    }
}
