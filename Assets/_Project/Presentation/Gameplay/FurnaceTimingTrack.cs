using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// The timing lane: a riveted housing, a Good band with a Perfect core, and a glowing needle with a
    /// phase-colored trail. It only displays the progress and windows it is given; judging stays in the domain.
    /// Every effect sits behind the band or outside the lane, so nothing ever covers the target.
    /// </summary>
    internal sealed class FurnaceTimingTrack
    {
        private const float _laneWidth = 1180f;
        private const float _laneHeight = 44f;
        private const float _trailLength = 230f;

        private RectTransform _goodRect;
        private RectTransform _perfectRect;
        private RectTransform _approachRect;
        private RectTransform _markerRect;
        private RectTransform _trailRect;
        private RectTransform _ringRect;
        private RectTransform _leftBracket;
        private RectTransform _rightBracket;
        private Image _good;
        private Image _goodEdgeTop;
        private Image _goodEdgeBottom;
        private Image _perfect;
        private Image _perfectLine;
        private Image _approach;
        private Image _bandFlash;
        private Image _markerCore;
        private Image _markerFrame;
        private Image _markerCapTop;
        private Image _markerCapBottom;
        private Image _markerGlow;
        private Image _trail;
        private Image _trailCore;
        private Image _ring;
        private Image _bracketLeftImage;
        private Image _bracketRightImage;

        // _target is the judged center; _center is where the band is drawn while it slides to a new spot.
        private const float _slideSeconds = 0.18f;
        private float _target = 0.68f;
        private float _center = 0.68f;
        private float _slideFrom = 0.68f;
        private float _slideAge = _slideSeconds;
        private bool _windowsSet;
        private float _perfectWindow = 0.045f;
        private float _goodWindow = 0.12f;
        // Drawn window sizes; they ease to the judged ones when adaptive difficulty resizes the band.
        private float _shownPerfect = 0.045f;
        private float _shownGood = 0.12f;
        private float _perfectFrom = 0.045f;
        private float _goodFrom = 0.12f;
        private float _progress;
        private float _direction = 1f;
        private float _beatAge = 10f;
        private float _bounceFlash;
        private TMPro.TextMeshProUGUI _directionHint;
        private int _phase;
        private bool _live;
        private bool _resolved;
        private FurnaceRhythmGrade _grade;
        private float _resolveAge;
        private float _enterGood;
        private float _enterPerfect;
        private bool _wasInGood;
        private bool _wasInPerfect;
        private float _clock;
        private float _idleAlpha;

        /// <summary>Gets how close the marker is to the Good band, from zero (far) to one (inside).</summary>
        public float Anticipation { get; private set; }

        /// <summary>Gets the marker's position in the parent's space, for effects that originate at the needle.</summary>
        public Vector2 MarkerLocalPosition => _markerRect != null ? (Vector2)_markerRect.parent.localPosition + _markerRect.anchoredPosition : Vector2.zero;

        /// <summary>Builds the track.</summary>
        /// <param name="parent">Parent rect.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="anchor">Anchor in the parent.</param>
        /// <param name="position">Offset from the anchor.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art, Vector2 anchor, Vector2 position)
        {
            RectTransform root = FurnaceUi.Place(FurnaceUi.Rect(parent, "Timing Track"), anchor, new Vector2(0.5f, 0.5f), position,
                new Vector2(_laneWidth + 80f, 100f));

            RectTransform housing = FurnaceUi.Panel(root, "Housing", art, FurnaceUi.Surface, out Image housingSurface);
            FurnaceUi.Stretch(housing);
            if (art.Rivet != null)
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    foreach (float y in new[] { -1f, 1f })
                    {
                        Image rivet = FurnaceUi.Image(housingSurface.transform, "Rivet", art.Rivet, FurnaceUi.WithAlpha(FurnaceRhythmPalette.IndustrialCream, 0.45f));
                        FurnaceUi.Center(rivet.rectTransform, new Vector2(x * (_laneWidth * 0.5f + 20f), y * 30f), new Vector2(12f, 12f));
                    }
                }
            }

            // Approach glow sits behind the lane so it can bloom past the lane edges without covering the band.
            _approach = FurnaceUi.Image(root, "Approach Glow", art.Glow, Color.clear);
            _approachRect = _approach.rectTransform;

            RectTransform laneFrame = FurnaceUi.Center(FurnaceUi.Rect(root, "Lane Frame"), Vector2.zero, new Vector2(_laneWidth + 8f, _laneHeight + 8f));
            Image laneOutline = FurnaceUi.Image(laneFrame, "Outline", null, FurnaceUi.Outline);
            FurnaceUi.Stretch(laneOutline.rectTransform);

            RectTransform lane = FurnaceUi.Center(FurnaceUi.Rect(laneFrame, "Lane"), Vector2.zero, new Vector2(_laneWidth, _laneHeight));
            lane.gameObject.AddComponent<RectMask2D>();
            Image laneBase = FurnaceUi.Image(lane, "Lane Base", null, new Color32(0x22, 0x37, 0x3F, 0xFF));
            FurnaceUi.Stretch(laneBase.rectTransform);
            if (art.FadeVertical != null)
            {
                Image shade = FurnaceUi.Image(lane, "Lane Shade", art.FadeVertical, new Color(0f, 0f, 0f, 0.45f));
                FurnaceUi.Stretch(shade.rectTransform);
            }

            for (int i = 1; i < 20; i++)
            {
                bool major = i % 5 == 0;
                Image tick = FurnaceUi.Image(lane, "Tick", null, FurnaceUi.WithAlpha(FurnaceRhythmPalette.IndustrialCream, major ? 0.22f : 0.1f));
                FurnaceUi.Place(tick.rectTransform, new Vector2(i / 20f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2f, major ? 14f : 8f));
            }

            _good = FurnaceUi.Image(lane, "Good Band", null, FurnaceRhythmPalette.OxidizedTeal);
            _goodRect = _good.rectTransform;
            _goodEdgeTop = FurnaceUi.Image(_goodRect, "Edge Top", null, FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0.6f));
            FurnaceUi.Place(_goodEdgeTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            StretchHorizontal(_goodEdgeTop.rectTransform, 1f, 3f);
            _goodEdgeBottom = FurnaceUi.Image(_goodRect, "Edge Bottom", null, FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0.35f));
            StretchHorizontal(_goodEdgeBottom.rectTransform, 0f, 3f);

            _perfect = FurnaceUi.Image(lane, "Perfect Core", null, FurnaceRhythmPalette.ElectricCyan);
            _perfectRect = _perfect.rectTransform;
            _perfectLine = FurnaceUi.Image(_perfectRect, "Center Line", null, FurnaceRhythmPalette.IndustrialCream);
            FurnaceUi.Place(_perfectLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            _perfectLine.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _perfectLine.rectTransform.anchorMax = new Vector2(0.5f, 1f);

            _bandFlash = FurnaceUi.Image(lane, "Band Flash", null, Color.clear);
            FurnaceUi.Stretch(_bandFlash.rectTransform);

            // The fade sprite is opaque on its left edge; mirrored about a left pivot it trails behind the needle.
            _trail = FurnaceUi.Image(lane, "Trail", art.FadeHorizontal, Color.clear);
            _trailRect = _trail.rectTransform;
            FurnaceUi.Place(_trailRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(_trailLength, 26f));
            _trailRect.localScale = new Vector3(-1f, 1f, 1f);
            _trailCore = FurnaceUi.Image(_trailRect, "Trail Core", art.FadeHorizontal, Color.clear);
            FurnaceUi.Place(_trailCore.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(_trailLength * 0.7f, 5f));

            // Everything below lives outside the lane mask so the needle and brackets can extend past it.
            RectTransform markerLayer = FurnaceUi.Center(FurnaceUi.Rect(root, "Marker Layer"), Vector2.zero, new Vector2(_laneWidth, _laneHeight));
            _bracketLeftImage = FurnaceUi.Image(markerLayer, "Band Bracket L", null, FurnaceRhythmPalette.IndustrialCream);
            _leftBracket = _bracketLeftImage.rectTransform;
            _bracketRightImage = FurnaceUi.Image(markerLayer, "Band Bracket R", null, FurnaceRhythmPalette.IndustrialCream);
            _rightBracket = _bracketRightImage.rectTransform;

            _ring = FurnaceUi.Image(markerLayer, "Hit Ring", art.Ring, Color.clear);
            _ringRect = _ring.rectTransform;
            FurnaceUi.Center(_ringRect, Vector2.zero, new Vector2(150f, 150f));

            _markerRect = FurnaceUi.Center(FurnaceUi.Rect(markerLayer, "Marker"), Vector2.zero, new Vector2(16f, 80f));
            _markerGlow = FurnaceUi.Image(_markerRect, "Glow", art.Glow, Color.clear);
            FurnaceUi.Center(_markerGlow.rectTransform, Vector2.zero, new Vector2(130f, 130f));
            _markerFrame = FurnaceUi.Image(_markerRect, "Needle Outline", null, FurnaceUi.Outline);
            FurnaceUi.Center(_markerFrame.rectTransform, Vector2.zero, new Vector2(14f, 74f));
            _markerCore = FurnaceUi.Image(_markerRect, "Needle", null, FurnaceRhythmPalette.IndustrialCream);
            FurnaceUi.Center(_markerCore.rectTransform, Vector2.zero, new Vector2(6f, 66f));
            _markerCapTop = Diamond(_markerRect, "Cap Top", 37f);
            _markerCapBottom = Diamond(_markerRect, "Cap Bottom", -37f);
            _directionHint = FurnaceUi.Text(markerLayer, "Direction Hint", ">>>", 26f, FurnaceRhythmPalette.IndustrialCream);
            _directionHint.characterSpacing = -4f;
            FurnaceUi.Center(_directionHint.rectTransform, Vector2.zero, new Vector2(80f, 40f));
            _directionHint.alpha = 0f;

            ApplyWindows();
            SetIdle(true);
        }

        /// <summary>Sets the timing windows that the band represents.</summary>
        /// <param name="center">Normalized target center.</param>
        /// <param name="perfect">Perfect half-width.</param>
        /// <param name="good">Good half-width.</param>
        public void SetWindows(float center, float perfect, float good)
        {
            if (_windowsSet && Mathf.Approximately(center, _target) && Mathf.Approximately(perfect, _perfectWindow) &&
                Mathf.Approximately(good, _goodWindow))
                return;
            // A drifting target changes a little every frame and is followed directly. A jump to a new spot or
            // a resize slides quickly so the eye can follow it; the first value snaps.
            bool small = _windowsSet && Mathf.Abs(center - _target) < 0.03f && Mathf.Abs(good - _goodWindow) < 0.002f &&
                         Mathf.Abs(perfect - _perfectWindow) < 0.002f;
            if (small)
            {
                if (_slideAge >= _slideSeconds)
                    _center = center;
                _target = center;
                ApplyWindows();
                return;
            }

            _slideFrom = _windowsSet ? _center : center;
            _perfectFrom = _windowsSet ? _shownPerfect : perfect;
            _goodFrom = _windowsSet ? _shownGood : good;
            _slideAge = _windowsSet ? 0f : _slideSeconds;
            _windowsSet = true;
            _target = center;
            _center = _slideAge >= _slideSeconds ? center : _slideFrom;
            _perfectWindow = perfect;
            _goodWindow = good;
            if (_slideAge >= _slideSeconds)
            {
                _shownPerfect = perfect;
                _shownGood = good;
            }
            else
            {
                _shownPerfect = _perfectFrom;
                _shownGood = _goodFrom;
            }

            ApplyWindows();
        }

        /// <summary>Starts a new beat with the given phase color.</summary>
        /// <param name="phase">Zero-based phase.</param>
        /// <param name="reversed">True when the marker sweeps right to left.</param>
        public void BeginBeat(int phase, bool reversed)
        {
            _phase = phase;
            _direction = reversed ? -1f : 1f;
            _beatAge = 0f;
            _directionHint.text = reversed ? "<<<" : ">>>";
            _trailRect.localScale = new Vector3(-_direction, 1f, 1f);
            _live = true;
            _resolved = false;
            _wasInGood = false;
            _wasInPerfect = false;
            _enterGood = 0f;
            _enterPerfect = 0f;
            _grade = FurnaceRhythmGrade.None;
        }

        /// <summary>Points the marker's trail and direction hint; a change mid-beat is a bounce.</summary>
        /// <param name="heading">1 when the marker moves right, -1 when it moves left.</param>
        public void SetHeading(float heading)
        {
            heading = heading < 0f ? -1f : 1f;
            if (Mathf.Approximately(heading, _direction))
                return;

            // Bounced: flip the trail, flash the chevron, and let the band light up again on the second pass.
            _direction = heading;
            _trailRect.localScale = new Vector3(-_direction, 1f, 1f);
            _directionHint.text = _direction < 0f ? "<<<" : ">>>";
            _beatAge = 0f;
            _wasInGood = false;
            _wasInPerfect = false;
            _bounceFlash = 1f;
        }

        /// <summary>Shows or hides the idle state used between beats and on overlays.</summary>
        /// <param name="idle">True when no beat is running.</param>
        public void SetIdle(bool idle)
        {
            if (idle)
            {
                _live = false;
                _resolved = false;
                _progress = 0f;
            }
        }

        /// <summary>Updates the marker position from the published progress.</summary>
        /// <param name="progress">Normalized progress.</param>
        public void SetProgress(float progress)
        {
            _progress = Mathf.Clamp01(progress);
        }

        /// <summary>Freezes the marker and plays the judgment feedback.</summary>
        /// <param name="grade">Judged grade.</param>
        public void Resolve(FurnaceRhythmGrade grade)
        {
            _resolved = true;
            _live = false;
            _grade = grade;
            _resolveAge = 0f;
        }

        /// <summary>Advances the track's animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        /// <returns>1 on the frame the marker enters the Good band, 2 when it enters the Perfect core, 0 otherwise.</returns>
        public int Tick(float deltaTime)
        {
            _clock += deltaTime;
            int crossed = 0;
            if (_slideAge < _slideSeconds)
            {
                _slideAge += deltaTime;
                float slide = FurnaceUi.EaseOut(Mathf.Clamp01(_slideAge / _slideSeconds));
                _center = Mathf.LerpUnclamped(_slideFrom, _target, slide);
                _shownPerfect = Mathf.Lerp(_perfectFrom, _perfectWindow, slide);
                _shownGood = Mathf.Lerp(_goodFrom, _goodWindow, slide);
                ApplyWindows();
            }

            float distance = Mathf.Abs(_progress - _target);
            bool inGood = distance <= _goodWindow;
            bool inPerfect = distance <= _perfectWindow;
            if (_live)
            {
                if (inGood && !_wasInGood)
                {
                    _enterGood = 1f;
                    crossed = 1;
                }

                if (inPerfect && !_wasInPerfect)
                {
                    _enterPerfect = 1f;
                    crossed = 2;
                }

                _wasInGood |= inGood;
                _wasInPerfect |= inPerfect;
            }

            _enterGood = Mathf.MoveTowards(_enterGood, 0f, deltaTime / 0.25f);
            _enterPerfect = Mathf.MoveTowards(_enterPerfect, 0f, deltaTime / 0.3f);
            _resolveAge += deltaTime;

            // Anticipation rises over the stretch before the band; it stays at zero after the marker passes.
            float lead = _goodWindow * 3.2f;
            float before = _direction > 0f ? (_target - _goodWindow) - _progress : _progress - (_target + _goodWindow);
            Anticipation = !_live ? 0f : inGood ? 1f : before > 0f ? 1f - Mathf.Clamp01(before / lead) : 0f;
            float anticipation = Anticipation * Anticipation;

            Color accent = FurnaceUi.PhaseColor(_phase);
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 3f);
            _idleAlpha = Mathf.MoveTowards(_idleAlpha, _live || _resolved ? 1f : 0.4f, deltaTime / 0.2f);

            // Band.
            _good.color = Color.Lerp(FurnaceRhythmPalette.OxidizedTeal, Color.Lerp(FurnaceRhythmPalette.OxidizedTeal, FurnaceRhythmPalette.ElectricCyan, 0.35f),
                anticipation * 0.6f + _enterGood * 0.4f);
            _goodEdgeTop.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0.45f + anticipation * 0.5f);
            _goodEdgeBottom.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0.25f + anticipation * 0.4f);
            _perfect.color = Color.Lerp(FurnaceRhythmPalette.ElectricCyan, new Color(0.86f, 1f, 0.98f, 1f), _enterPerfect * 0.85f + (inPerfect && _live ? 0.35f : 0f));
            _perfectLine.color = Color.Lerp(FurnaceRhythmPalette.IndustrialCream, Color.white, _enterPerfect);
            Color bracket = Color.Lerp(FurnaceUi.WithAlpha(FurnaceRhythmPalette.IndustrialCream, 0.55f), FurnaceRhythmPalette.ElectricCyan, anticipation);
            _bracketLeftImage.color = bracket;
            _bracketRightImage.color = bracket;
            float bracketHeight = _laneHeight + 18f + anticipation * 10f + _enterPerfect * 10f;
            _leftBracket.sizeDelta = new Vector2(4f, bracketHeight);
            _rightBracket.sizeDelta = new Vector2(4f, bracketHeight);

            float approachAlpha = _live ? 0.08f + anticipation * 0.4f + _enterPerfect * 0.3f : 0.05f + pulse * 0.04f;
            Color approachColor = Color.Lerp(FurnaceRhythmPalette.ElectricCyan, FurnaceRhythmPalette.IndustrialCream, _enterPerfect * 0.6f);
            _approach.color = FurnaceUi.WithAlpha(approachColor, approachAlpha);
            float approachWidth = _goodWindow * 2f * _laneWidth * (2.4f + anticipation * 0.6f);
            _approachRect.sizeDelta = new Vector2(approachWidth, 180f + anticipation * 40f);

            // Marker.
            float x = (_progress - 0.5f) * _laneWidth;
            float shake = 0f;
            Color markerColor = FurnaceRhythmPalette.IndustrialCream;
            Color glowColor = accent;
            float glowAlpha = 0.35f + anticipation * 0.3f;
            float glowSize = 120f + anticipation * 40f;
            if (_live && inPerfect)
            {
                glowColor = Color.Lerp(FurnaceRhythmPalette.ElectricCyan, Color.white, 0.4f);
                glowAlpha = 0.95f;
                glowSize = 190f;
                markerColor = Color.white;
            }
            else if (_live && inGood)
            {
                glowColor = FurnaceRhythmPalette.ElectricCyan;
                glowAlpha = 0.75f;
                glowSize = 160f;
            }

            if (_resolved)
            {
                Color gradeColor = FurnaceUi.GradeColor(_grade);
                float fade = Mathf.Clamp01(_resolveAge / 0.35f);
                markerColor = Color.Lerp(Color.white, gradeColor, fade);
                glowColor = gradeColor;
                glowAlpha = Mathf.Lerp(1f, 0.4f, fade);
                glowSize = _grade == FurnaceRhythmGrade.Perfect ? 230f : _grade == FurnaceRhythmGrade.Good ? 180f : 130f;
                if (_grade == FurnaceRhythmGrade.Miss)
                    shake = Mathf.Sin(_resolveAge * 80f) * 9f * Mathf.Clamp01(1f - _resolveAge / 0.3f);

                float flash = Mathf.Clamp01(1f - _resolveAge / (_grade == FurnaceRhythmGrade.Perfect ? 0.3f : 0.22f));
                float flashStrength = _grade == FurnaceRhythmGrade.Perfect ? 0.55f : _grade == FurnaceRhythmGrade.Good ? 0.35f : 0.3f;
                _bandFlash.color = FurnaceUi.WithAlpha(gradeColor, flash * flash * flashStrength);

                float ring = FurnaceUi.EaseOut(_resolveAge / 0.4f);
                float ringMax = _grade == FurnaceRhythmGrade.Perfect ? 2.1f : 1.5f;
                _ringRect.anchoredPosition = new Vector2(x, 0f);
                _ringRect.localScale = Vector3.one * Mathf.Lerp(0.3f, ringMax, ring);
                _ring.color = _grade == FurnaceRhythmGrade.Miss ? Color.clear : FurnaceUi.WithAlpha(gradeColor, (1f - ring) * 0.9f);
            }
            else
            {
                _bandFlash.color = Color.clear;
                _ring.color = Color.clear;
            }

            _markerRect.anchoredPosition = new Vector2(x + shake, 0f);
            _markerCore.color = FurnaceUi.WithAlpha(markerColor, _idleAlpha);
            _markerCapTop.color = FurnaceUi.WithAlpha(markerColor, _idleAlpha);
            _markerCapBottom.color = FurnaceUi.WithAlpha(markerColor, _idleAlpha);
            _markerFrame.color = FurnaceUi.WithAlpha(FurnaceUi.Outline, _idleAlpha);
            _markerGlow.color = FurnaceUi.WithAlpha(glowColor, glowAlpha * _idleAlpha);
            _markerGlow.rectTransform.sizeDelta = new Vector2(glowSize, glowSize);

            _trailRect.anchoredPosition = new Vector2(x, 0f);
            // A brief chevron ahead of the marker says which way this beat runs.
            _beatAge += deltaTime;
            _bounceFlash = Mathf.MoveTowards(_bounceFlash, 0f, deltaTime / 0.25f);
            if (_bounceFlash > 0f)
            {
                glowAlpha = Mathf.Max(glowAlpha, _bounceFlash);
                _markerGlow.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, glowAlpha * _idleAlpha);
                _markerGlow.rectTransform.sizeDelta = Vector2.one * (glowSize + 80f * _bounceFlash);
            }

            float hint = _live ? Mathf.Clamp01(1f - (_beatAge - 0.35f) / 0.25f) * Mathf.Clamp01(_beatAge / 0.08f) : 0f;
            _directionHint.alpha = hint * (0.6f + 0.4f * Mathf.Sin(_clock * 18f));
            _directionHint.color = Color.Lerp(FurnaceRhythmPalette.IndustrialCream, accent, 0.5f) * new Color(1f, 1f, 1f, _directionHint.alpha);
            _directionHint.rectTransform.anchoredPosition = new Vector2(x + _direction * (56f + _beatAge * 60f), 0f);
            float trailAlpha = _live ? 0.35f + anticipation * 0.25f : 0f;
            Color trailColor = _live && inGood ? FurnaceRhythmPalette.ElectricCyan : accent;
            _trail.color = FurnaceUi.WithAlpha(trailColor, trailAlpha * 0.6f);
            _trailCore.color = FurnaceUi.WithAlpha(Color.Lerp(trailColor, Color.white, 0.4f), trailAlpha);
            return crossed;
        }

        private void ApplyWindows()
        {
            if (_goodRect == null)
                return;
            SetSpan(_goodRect, _center - _shownGood, _center + _shownGood);
            SetSpan(_perfectRect, _center - _shownPerfect, _center + _shownPerfect);
            _approachRect.anchorMin = _approachRect.anchorMax = new Vector2(0.5f, 0.5f);
            _approachRect.pivot = new Vector2(0.5f, 0.5f);
            _approachRect.anchoredPosition = new Vector2((_center - 0.5f) * _laneWidth, 0f);
            float left = (_center - _shownGood - 0.5f) * _laneWidth;
            float right = (_center + _shownGood - 0.5f) * _laneWidth;
            FurnaceUi.Center(_leftBracket, new Vector2(left - 2f, 0f), new Vector2(4f, _laneHeight + 18f));
            FurnaceUi.Center(_rightBracket, new Vector2(right + 2f, 0f), new Vector2(4f, _laneHeight + 18f));
        }

        private static void SetSpan(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchHorizontal(RectTransform rect, float anchorY, float height)
        {
            rect.anchorMin = new Vector2(0f, anchorY);
            rect.anchorMax = new Vector2(1f, anchorY);
            rect.pivot = new Vector2(0.5f, anchorY);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, height);
        }

        private static Image Diamond(RectTransform parent, string name, float y)
        {
            Image outline = FurnaceUi.Image(parent, name + " Outline", null, FurnaceUi.Outline);
            FurnaceUi.Center(outline.rectTransform, new Vector2(0f, y), new Vector2(18f, 18f));
            outline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image cap = FurnaceUi.Image(outline.transform, name, null, FurnaceRhythmPalette.IndustrialCream);
            FurnaceUi.Stretch(cap.rectTransform, 3f);
            return cap;
        }
    }
}
