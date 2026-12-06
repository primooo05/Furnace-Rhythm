using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// The workpiece stage: a static anvil on a workbench and a separate billet whose heat, motion and
    /// effects show the phase. Heat brightens the bar and lifts embers, Hammer swings and strikes it,
    /// Quench throws cyan steam while the bar cools to steel. Effect strength scales with the grade.
    /// </summary>
    internal sealed class FurnaceForgeStage
    {
        private static readonly Vector2 _anvilSize = new Vector2(660f, 440f);
        private static readonly Vector2 _hammerPivot = new Vector2(300f, 182f);
        private const float _hammerReach = 262f;
        private const float _hammerRaised = -32f;
        private static readonly Color _dullRed = new Color(0.72f, 0.22f, 0.1f, 1f);
        private static readonly Color _steelLight = new Color32(0xB8, 0xD6, 0xD8, 0xFF);

        private RectTransform _shakeRoot;
        private RectTransform _billetRoot;
        private RectTransform _hammerPivotRect;
        private Image _billetCold;
        private Image _billetHot;
        private Image _billetWhite;
        private Image _billetLegacyTint;
        private Image _backLight;
        private Image _surfaceLight;
        private Image _benchLight;
        private Image _quenchAura;
        private Image _strikeFlash;
        private Image[] _shimmer;
        private Image[] _rings;
        private CanvasGroup _hammerGroup;
        private Image _hammerHead;
        private Image _hammerBand;
        private Color _sparkColor = new Color(1f, 0.8f, 0.48f, 1f);
        private Image _screenFlash;
        private Image _missVignette;
        private FurnaceUiParticles _sparks;
        private FurnaceUiParticles _embers;
        private FurnaceUiParticles _steam;
        private Vector2 _billetCenter;
        private Vector2 _billetSize;
        private bool _splitStage;

        private int _phase;
        private bool _beatLive;
        private float _heat = 0.3f;
        private float _heatTarget = 0.3f;
        private float _heatSpeed = 4f;
        private float _windUp;
        private float _hammerAngle = _hammerRaised;
        private float _hammerVisible;
        private float _strikeAge = 10f;
        private float _impact;
        private FurnaceRhythmGrade _impactGrade;
        private float _squash;
        private float _shake;
        private float _shakeDuration = 0.2f;
        private float _shakeAge = 10f;
        private float _flash;
        private Color _flashColor;
        private float _screenFlashAlpha;
        private Color _screenFlashColor;
        private float _miss;
        private float[] _ringAges = { 10f, 10f };
        private float[] _ringMax = { 1f, 1f };
        private Color[] _ringColors = { Color.white, Color.white };
        private float _slide;
        private float _slideTarget;
        private float _slideFrom;
        private float _slideAge = 10f;
        private float _slideDelay;
        private float _emberCarry;
        private float _quenchGlow;
        private float _clock;

        /// <summary>Builds the stage centered on the parent.</summary>
        /// <param name="parent">Full-screen rect.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="position">Stage center offset from the parent center.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art, Vector2 position)
        {
            RectTransform stage = FurnaceUi.Center(FurnaceUi.Rect(parent, "Forge Stage"), position, _anvilSize);
            _shakeRoot = FurnaceUi.Stretch(FurnaceUi.Rect(stage, "Shake Root"));
            _splitStage = art.HasSplitStage;

            Rect billet = art.BilletRect;
            _billetSize = new Vector2(billet.width * _anvilSize.x, billet.height * _anvilSize.y);
            _billetCenter = new Vector2((billet.center.x - 0.5f) * _anvilSize.x, (billet.center.y - 0.5f) * _anvilSize.y);

            _backLight = FurnaceUi.Image(_shakeRoot, "Forge Back Light", art.Glow, Color.clear);
            FurnaceUi.Center(_backLight.rectTransform, _billetCenter + new Vector2(0f, 10f), new Vector2(1100f, 760f));
            _quenchAura = FurnaceUi.Image(_shakeRoot, "Quench Aura", art.Glow, Color.clear);
            FurnaceUi.Center(_quenchAura.rectTransform, _billetCenter + new Vector2(0f, 40f), new Vector2(620f, 380f));

            BuildBench(_shakeRoot, art);

            Image shadow = FurnaceUi.Image(_shakeRoot, "Anvil Shadow", art.Glow, new Color(0f, 0f, 0f, 0.65f));
            FurnaceUi.Center(shadow.rectTransform, new Vector2(10f, -180f), new Vector2(640f, 90f));

            Image anvil = FurnaceUi.Image(_shakeRoot, "Anvil", art.Anvil, Color.white);
            anvil.preserveAspect = true;
            FurnaceUi.Stretch(anvil.rectTransform);

            _surfaceLight = FurnaceUi.Image(_shakeRoot, "Billet Surface Light", art.Glow, Color.clear);
            FurnaceUi.Center(_surfaceLight.rectTransform, _billetCenter + new Vector2(0f, -18f), new Vector2(_billetSize.x * 2.3f, _billetSize.y * 1.9f));

            _billetRoot = FurnaceUi.Rect(_shakeRoot, "Billet");
            // Pivot at the bar's base so squash flattens it onto the anvil.
            FurnaceUi.Place(_billetRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.2f),
                _billetCenter + new Vector2(0f, -_billetSize.y * 0.3f), _billetSize);
            if (_splitStage)
            {
                _billetCold = FurnaceUi.Image(_billetRoot, "Billet Steel", art.BilletCold != null ? art.BilletCold : art.Billet,
                    art.BilletCold != null ? Color.white : new Color(0.35f, 0.4f, 0.45f, 1f));
                FurnaceUi.Stretch(_billetCold.rectTransform);
                _billetHot = FurnaceUi.Image(_billetRoot, "Billet Hot", art.Billet, Color.white);
                FurnaceUi.Stretch(_billetHot.rectTransform);
                _billetWhite = FurnaceUi.Image(_billetRoot, "Billet White Heat", art.Billet, Color.clear);
                FurnaceUi.Stretch(_billetWhite.rectTransform);
            }
            else
            {
                // Without split art the bar is baked into the anvil; a soft tint over it still shows heat.
                _billetLegacyTint = FurnaceUi.Image(_billetRoot, "Billet Heat Tint", art.Glow, Color.clear);
                FurnaceUi.Stretch(_billetLegacyTint.rectTransform, -20f);
            }

            _shimmer = new Image[3];
            for (int i = 0; i < _shimmer.Length; i++)
            {
                _shimmer[i] = FurnaceUi.Image(_shakeRoot, "Heat Shimmer " + (i + 1), art.Glow, Color.clear);
                FurnaceUi.Center(_shimmer[i].rectTransform, _billetCenter + new Vector2(0f, 70f + i * 34f), new Vector2(_billetSize.x * 0.9f, 26f));
            }

            BuildHammer(_shakeRoot, art);

            RectTransform effects = FurnaceUi.Stretch(FurnaceUi.Rect(_shakeRoot, "Stage Effects"));
            _strikeFlash = FurnaceUi.Image(effects, "Strike Flash", art.Glow, Color.clear);
            FurnaceUi.Center(_strikeFlash.rectTransform, _billetCenter + new Vector2(0f, 30f), new Vector2(520f, 340f));
            _rings = new Image[2];
            for (int i = 0; i < _rings.Length; i++)
            {
                _rings[i] = FurnaceUi.Image(effects, "Impact Ring " + (i + 1), art.Ring, Color.clear);
                FurnaceUi.Center(_rings[i].rectTransform, _billetCenter + new Vector2(0f, 30f), new Vector2(240f, 240f));
            }

            _steam = new FurnaceUiParticles(effects, art.Glow, 48);
            _embers = new FurnaceUiParticles(effects, art.Ember, 90);
            _sparks = new FurnaceUiParticles(effects, art.Streak, 70);
            ResetVisuals();
        }

        /// <summary>Builds the full-screen flash and miss vignette; call after the HUD so they sit on top.</summary>
        /// <param name="parent">Full-screen rect.</param>
        /// <param name="art">Sprite source.</param>
        public void BuildScreenEffects(RectTransform parent, FurnaceRhythmArtSource art)
        {
            _screenFlash = FurnaceUi.Image(parent, "Judgment Screen Flash", art.Glow, Color.clear);
            FurnaceUi.Center(_screenFlash.rectTransform, new Vector2(0f, -120f), new Vector2(2600f, 1800f));
            _missVignette = FurnaceUi.Image(parent, "Miss Vignette", art.Vignette, Color.clear);
            FurnaceUi.Stretch(_missVignette.rectTransform, -40f);
        }

        /// <summary>Returns the stage to its resting state for a fresh shift.</summary>
        public void ResetVisuals()
        {
            _heat = _heatTarget = 0.2f;
            _hammerVisible = 0f;
            _beatLive = false;
            _slide = _slideTarget = 0f;
            _slideAge = 10f;
            _sparks?.Clear();
            _embers?.Clear();
            _steam?.Clear();
        }

        /// <summary>Brings in a fresh bar from the furnace side.</summary>
        public void BeginWorkpiece()
        {
            _heat = _heatTarget = 0.28f;
            _heatSpeed = 6f;
            StartSlide(1f, 0f, 0f);
        }

        /// <summary>Sends the finished bar off to the left after a short beat.</summary>
        /// <param name="delay">Seconds to hold before sliding.</param>
        public void FinishWorkpiece(float delay)
        {
            StartSlide(0f, -1f, delay);
        }

        /// <summary>Starts a beat of the given phase.</summary>
        /// <param name="phase">0 Heat, 1 Hammer, 2 Quench.</param>
        public void BeginBeat(int phase)
        {
            _phase = phase;
            _beatLive = true;
            _windUp = 0f;
            _strikeAge = 10f;
            if (phase == 0)
                _heatSpeed = 3f;
        }

        /// <summary>Applies the equipped hammer's look. Cosmetic only.</summary>
        /// <param name="spark">Strike spark color.</param>
        /// <param name="headTint">Hammer head color.</param>
        public void SetHammerLook(Color spark, Color headTint)
        {
            _sparkColor = spark;
            if (_hammerHead != null)
                _hammerHead.color = headTint;
            if (_hammerBand != null)
                _hammerBand.color = FurnaceUi.WithAlpha(spark, 0.8f);
        }

        /// <summary>Stops beat-driven motion, for example on overlays.</summary>
        public void EndBeat()
        {
            _beatLive = false;
        }

        /// <summary>Feeds live beat progress so the stage can build toward the hit.</summary>
        /// <param name="progress">Normalized marker progress.</param>
        /// <param name="target">Normalized target center.</param>
        /// <param name="anticipation">Zero to one as the marker approaches the band.</param>
        public void SetBeatProgress(float progress, float target, float anticipation)
        {
            if (!_beatLive)
                return;

            float build = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / Mathf.Max(0.01f, target)));
            if (_phase == 0)
                _heatTarget = Mathf.Lerp(0.3f, 0.82f, build);
            else if (_phase == 1)
                _windUp = build;
            _quenchGlow = _phase == 2 ? 0.25f + anticipation * 0.45f : 0f;
        }

        /// <summary>Plays the hit feedback for a judged beat.</summary>
        /// <param name="phase">Phase that was judged.</param>
        /// <param name="grade">Judged grade.</param>
        public void Resolve(int phase, FurnaceRhythmGrade grade)
        {
            _beatLive = false;
            _impactGrade = grade;
            bool perfect = grade == FurnaceRhythmGrade.Perfect;
            bool good = grade == FurnaceRhythmGrade.Good;
            Color gradeColor = FurnaceUi.GradeColor(grade);
            Vector2 top = _billetCenter + new Vector2(0f, _billetSize.y * 0.25f);

            if (grade == FurnaceRhythmGrade.Miss)
            {
                _miss = 1f;
                Shake(phase == 1 ? 6f : 4f, 0.18f);
            }
            else
            {
                Flash(perfect ? Color.Lerp(FurnaceRhythmPalette.ElectricCyan, Color.white, 0.5f) : FurnaceRhythmPalette.SafetyOrange,
                    perfect ? 1f : 0.65f);
                ScreenFlash(perfect ? FurnaceRhythmPalette.ElectricCyan : FurnaceRhythmPalette.SafetyOrange, perfect ? 0.16f : 0.08f);
                Ring(0, gradeColor, perfect ? 2.3f : 1.6f);
                if (perfect)
                    Ring(1, FurnaceRhythmPalette.IndustrialCream, 1.5f);
            }

            switch (phase)
            {
                case 0:
                    _heatTarget = perfect ? 1.15f : good ? 0.98f : 0.6f;
                    _heatSpeed = 9f;
                    _embers.Emit(EmberBurst(top, perfect ? 30 : good ? 16 : 4, perfect ? 1f : 0.7f));
                    if (grade != FurnaceRhythmGrade.Miss)
                        Shake(perfect ? 5f : 3f, 0.16f);
                    break;
                case 1:
                    _strikeAge = 0f;
                    _impact = 1f;
                    _squash = perfect ? 1f : good ? 0.65f : 0.3f;
                    if (grade == FurnaceRhythmGrade.Miss)
                    {
                        _sparks.Emit(SparkBurst(top, 6, 0.5f, new Color(0.6f, 0.62f, 0.6f, 1f)));
                    }
                    else
                    {
                        _sparks.Emit(SparkBurst(top, perfect ? 46 : 24, perfect ? 1.2f : 0.85f, perfect ? Color.Lerp(_sparkColor, Color.white, 0.6f) : _sparkColor));
                        _embers.Emit(EmberBurst(top, perfect ? 12 : 6, 0.8f));
                        Shake(perfect ? 16f : 9f, perfect ? 0.26f : 0.2f);
                    }

                    _heatTarget = Mathf.Max(0.55f, _heat - 0.08f);
                    break;
                default:
                    int puffs = perfect ? 26 : good ? 16 : 8;
                    _steam.Emit(SteamBurst(top, puffs, perfect ? 1.2f : good ? 0.95f : 0.6f));
                    _heatTarget = grade == FurnaceRhythmGrade.Miss ? 0.42f : 0f;
                    _heatSpeed = 1.6f;
                    _quenchGlow = 0f;
                    if (grade != FurnaceRhythmGrade.Miss)
                        Shake(perfect ? 4f : 2f, 0.16f);
                    break;
            }
        }

        /// <summary>Advances the stage's animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            _clock += deltaTime;
            _heat = Mathf.MoveTowards(_heat, _heatTarget, deltaTime * _heatSpeed * Mathf.Max(0.15f, Mathf.Abs(_heatTarget - _heat)));

            UpdateBillet(deltaTime);
            UpdateHammer(deltaTime);
            UpdateLights(deltaTime);
            UpdateEffects(deltaTime);

            // Ambient rising embers scale with heat; the Heat beat adds more.
            float rate = Mathf.Clamp01(_heat) * (_phase == 0 && _beatLive ? 26f : 7f) * (1f - Mathf.Abs(_slide));
            _emberCarry += rate * deltaTime;
            while (_emberCarry >= 1f)
            {
                _emberCarry -= 1f;
                Vector2 origin = _billetCenter + new Vector2(_slide * 520f, _billetSize.y * 0.2f);
                _embers.Emit(new FurnaceUiParticles.Burst
                {
                    Origin = origin, OriginJitter = new Vector2(_billetSize.x * 0.4f, 6f), Count = 1, Angle = 90f, Spread = 40f,
                    Speed = new Vector2(40f, 110f), Gravity = 20f, Drag = 0.3f, Lifetime = new Vector2(0.9f, 1.8f),
                    Size = new Vector2(5f, 10f), EndScale = 0.3f, Aspect = 1f,
                    StartColor = new Color(1f, 0.78f, 0.42f, 0.9f), EndColor = FurnaceUi.WithAlpha(FurnaceRhythmPalette.FactoryCoral, 0f)
                });
            }

            _sparks.Tick(deltaTime);
            _embers.Tick(deltaTime);
            _steam.Tick(deltaTime);
        }

        private void UpdateBillet(float deltaTime)
        {
            _slideAge += deltaTime;
            if (_slideAge >= _slideDelay)
            {
                float t = FurnaceUi.EaseOut((_slideAge - _slideDelay) / 0.38f);
                _slide = Mathf.Lerp(_slideFrom, _slideTarget, t);
            }

            _squash = Mathf.MoveTowards(_squash, 0f, deltaTime / 0.22f);
            float squash = Mathf.Sin(Mathf.Clamp01(_squash) * Mathf.PI * 0.5f) * 0.16f;
            float rest = _heat > 0.9f ? Mathf.Sin(_clock * 9f) * 0.004f : 0f;
            _billetRoot.localScale = new Vector3(1f + squash * 0.7f + rest, 1f - squash + rest, 1f);
            Vector2 basePosition = _billetCenter + new Vector2(0f, -_billetSize.y * 0.3f);
            _billetRoot.anchoredPosition = basePosition + new Vector2(_slide * 520f, 0f);
            float visible = 1f - Mathf.Clamp01(Mathf.Abs(_slide) * 1.6f - 0.3f);

            float heat = _heat;
            if (_splitStage)
            {
                float hot = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((heat - 0.1f) / 0.45f));
                Color hotTint = Color.Lerp(_dullRed, Color.white, Mathf.Clamp01((heat - 0.35f) / 0.5f));
                hotTint.a = hot * visible;
                _billetHot.color = hotTint;
                Color steel = Color.Lerp(Color.white, _steelLight, _quenchGlow * 0.3f);
                steel.a = visible;
                _billetCold.color = steel;
                float white = Mathf.Clamp01((heat - 0.86f) / 0.3f);
                _billetWhite.color = new Color(1f, 0.97f, 0.78f, white * 0.55f * visible);
            }
            else
            {
                Color tint = Color.Lerp(FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0.25f), new Color(1f, 0.85f, 0.5f, 0.4f),
                    Mathf.Clamp01(heat));
                tint.a *= visible;
                _billetLegacyTint.color = tint;
            }

            float shimmer = Mathf.Clamp01((heat - 0.6f) / 0.5f) * visible;
            for (int i = 0; i < _shimmer.Length; i++)
            {
                RectTransform rect = _shimmer[i].rectTransform;
                float phase = _clock * (2.2f + i * 0.6f) + i * 1.7f;
                rect.anchoredPosition = _billetCenter + new Vector2(Mathf.Sin(phase) * 8f + _slide * 520f, 74f + i * 30f + Mathf.Repeat(_clock * 18f + i * 10f, 30f));
                rect.localScale = new Vector3(1f + Mathf.Sin(phase * 1.3f) * 0.15f, 1f, 1f);
                _shimmer[i].color = new Color(1f, 0.86f, 0.6f, shimmer * (0.07f - i * 0.015f));
            }
        }

        private void UpdateHammer(float deltaTime)
        {
            bool show = _phase == 1 && (_beatLive || _strikeAge < 0.6f);
            _hammerVisible = Mathf.MoveTowards(_hammerVisible, show ? 1f : 0f, deltaTime / 0.16f);
            _hammerGroup.alpha = _hammerVisible;

            _strikeAge += deltaTime;
            float angle;
            if (_strikeAge < 0.05f)
            {
                angle = Mathf.Lerp(_hammerAngle, 0f, _strikeAge / 0.05f);
            }
            else if (_strikeAge < 0.6f)
            {
                // After contact: brief rest on the bar, a glancing bounce on a miss, then recover upward.
                float after = _strikeAge - 0.05f;
                float bounce = _impactGrade == FurnaceRhythmGrade.Miss ? Mathf.Sin(Mathf.Clamp01(after / 0.18f) * Mathf.PI) * -12f : 0f;
                angle = Mathf.Lerp(0f, _hammerRaised * 0.3f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((after - 0.12f) / 0.4f))) + bounce;
            }
            else
            {
                float lift = Mathf.Lerp(_hammerRaised * 0.45f, _hammerRaised, _windUp);
                angle = Mathf.MoveTowards(_hammerAngle, lift, deltaTime * 180f);
            }

            if (_strikeAge >= 0.05f)
                _hammerAngle = angle;
            _hammerPivotRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void UpdateLights(float deltaTime)
        {
            float heat = Mathf.Clamp01(_heat);
            float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(_clock * 3.1f, 0.37f);
            float visible = 1f - Mathf.Clamp01(Mathf.Abs(_slide) * 1.4f);
            Color orange = FurnaceRhythmPalette.SafetyOrange;
            _backLight.color = FurnaceUi.WithAlpha(orange, (0.05f + heat * 0.24f) * flicker * Mathf.Lerp(0.5f, 1f, visible));
            _backLight.rectTransform.localScale = Vector3.one * (0.85f + heat * 0.2f);
            _surfaceLight.color = FurnaceUi.WithAlpha(Color.Lerp(orange, new Color(1f, 0.9f, 0.7f), Mathf.Clamp01(_heat - 0.8f)), heat * 0.55f * flicker * visible);
            _benchLight.color = FurnaceUi.WithAlpha(orange, (0.06f + heat * 0.16f) * flicker);
            _quenchAura.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, _quenchGlow * 0.22f);
        }

        private void UpdateEffects(float deltaTime)
        {
            _shakeAge += deltaTime;
            float shake = _shakeAge < _shakeDuration ? _shake * Mathf.Pow(1f - _shakeAge / _shakeDuration, 2f) : 0f;
            _shakeRoot.anchoredPosition = shake > 0f
                ? new Vector2((Mathf.PerlinNoise(_clock * 40f, 1.3f) - 0.5f) * 2f * shake, (Mathf.PerlinNoise(2.7f, _clock * 40f) - 0.5f) * 2f * shake)
                : Vector2.zero;

            _flash = Mathf.MoveTowards(_flash, 0f, deltaTime / 0.22f);
            _strikeFlash.color = FurnaceUi.WithAlpha(_flashColor, _flash * _flash * 0.8f);
            _strikeFlash.rectTransform.localScale = Vector3.one * (0.8f + (1f - _flash) * 0.4f);

            _screenFlashAlpha = Mathf.MoveTowards(_screenFlashAlpha, 0f, deltaTime / 0.18f);
            if (_screenFlash != null)
                _screenFlash.color = FurnaceUi.WithAlpha(_screenFlashColor, _screenFlashAlpha);

            _miss = Mathf.MoveTowards(_miss, 0f, deltaTime / 0.32f);
            if (_missVignette != null)
                _missVignette.color = new Color(FurnaceRhythmPalette.FactoryCoral.r, FurnaceRhythmPalette.FactoryCoral.g * 0.6f,
                    FurnaceRhythmPalette.FactoryCoral.b * 0.6f, _miss * 0.9f);

            for (int i = 0; i < _rings.Length; i++)
            {
                _ringAges[i] += deltaTime;
                float t = Mathf.Clamp01(_ringAges[i] / (0.42f + i * 0.08f));
                _rings[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, _ringMax[i], FurnaceUi.EaseOut(t));
                _rings[i].color = FurnaceUi.WithAlpha(_ringColors[i], t < 1f ? (1f - t) * 0.85f : 0f);
            }
        }

        private void StartSlide(float from, float to, float delay)
        {
            _slideFrom = from;
            _slideTarget = to;
            _slide = from;
            _slideAge = 0f;
            _slideDelay = delay;
            if (delay > 0f)
                _slide = _slideFrom;
        }

        private void Shake(float amplitude, float duration)
        {
            if (_shakeAge < _shakeDuration && _shake > amplitude)
                return;
            _shake = amplitude;
            _shakeDuration = duration;
            _shakeAge = 0f;
        }

        private void Flash(Color color, float strength)
        {
            _flashColor = color;
            _flash = strength;
        }

        private void ScreenFlash(Color color, float alpha)
        {
            _screenFlashColor = color;
            _screenFlashAlpha = alpha;
        }

        private void Ring(int index, Color color, float maxScale)
        {
            _ringAges[index] = 0f;
            _ringMax[index] = maxScale;
            _ringColors[index] = color;
        }

        private static FurnaceUiParticles.Burst SparkBurst(Vector2 origin, int count, float power, Color color)
        {
            return new FurnaceUiParticles.Burst
            {
                Origin = origin, OriginJitter = new Vector2(30f, 4f), Count = count, Angle = 90f, Spread = 170f,
                Speed = new Vector2(260f, 760f) * power, Gravity = -1500f, Drag = 1.2f, Lifetime = new Vector2(0.28f, 0.6f),
                Size = new Vector2(5f, 8f), EndScale = 0.5f, Aspect = 4.5f, AlignToVelocity = true,
                StartColor = color, EndColor = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, 0f)
            };
        }

        private static FurnaceUiParticles.Burst EmberBurst(Vector2 origin, int count, float power)
        {
            return new FurnaceUiParticles.Burst
            {
                Origin = origin, OriginJitter = new Vector2(70f, 6f), Count = count, Angle = 90f, Spread = 70f,
                Speed = new Vector2(120f, 320f) * power, Gravity = -60f, Drag = 1.1f, Lifetime = new Vector2(0.7f, 1.4f),
                Size = new Vector2(6f, 12f), EndScale = 0.3f, Aspect = 1f,
                StartColor = new Color(1f, 0.85f, 0.5f, 1f), EndColor = FurnaceUi.WithAlpha(FurnaceRhythmPalette.FactoryCoral, 0f)
            };
        }

        private static FurnaceUiParticles.Burst SteamBurst(Vector2 origin, int count, float power)
        {
            return new FurnaceUiParticles.Burst
            {
                Origin = origin + new Vector2(0f, 10f), OriginJitter = new Vector2(80f, 8f), Count = count, Angle = 90f, Spread = 60f,
                Speed = new Vector2(70f, 210f) * power, Gravity = 30f, Drag = 1.4f, Lifetime = new Vector2(0.8f, 1.5f),
                Size = new Vector2(70f, 120f) * Mathf.Lerp(0.7f, 1f, power), EndScale = 2.6f, Aspect = 1f,
                StartColor = new Color(0.78f, 0.98f, 0.97f, 0.5f), EndColor = FurnaceUi.WithAlpha(FurnaceRhythmPalette.ElectricCyan, 0f)
            };
        }

        private void BuildBench(RectTransform parent, FurnaceRhythmArtSource art)
        {
            RectTransform bench = FurnaceUi.Center(FurnaceUi.Rect(parent, "Workbench"), new Vector2(0f, -176f), new Vector2(980f, 10f));
            foreach (float x in new[] { -400f, 400f })
            {
                Image leg = FurnaceUi.Image(bench, "Leg", art.Chamfer, new Color32(0x16, 0x24, 0x2A, 0xFF), true, 2f);
                FurnaceUi.Place(leg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(x, -20f), new Vector2(54f, 140f));
            }

            RectTransform top = FurnaceUi.Panel(bench, "Bench Top", art, new Color32(0x8E, 0x92, 0x84, 0xFF), out Image topSurface, false);
            FurnaceUi.Place(top, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(980f, 44f));
            Image topShine = FurnaceUi.Image(topSurface.transform, "Top Shine", null, FurnaceUi.WithAlpha(FurnaceRhythmPalette.IndustrialCream, 0.6f));
            FurnaceUi.Place(topShine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(950f, 6f));

            _benchLight = FurnaceUi.Image(bench, "Bench Light", art.Glow, Color.clear);
            FurnaceUi.Center(_benchLight.rectTransform, new Vector2(0f, 4f), new Vector2(900f, 120f));
        }

        private void BuildHammer(RectTransform parent, FurnaceRhythmArtSource art)
        {
            _hammerPivotRect = FurnaceUi.Center(FurnaceUi.Rect(parent, "Hammer"), _hammerPivot, new Vector2(10f, 10f));
            _hammerGroup = _hammerPivotRect.gameObject.AddComponent<CanvasGroup>();
            _hammerGroup.blocksRaycasts = false;
            _hammerGroup.interactable = false;

            Image handleOutline = FurnaceUi.Image(_hammerPivotRect, "Handle Outline", art.Rounded, FurnaceUi.Outline, true, 4f);
            FurnaceUi.Place(handleOutline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(70f, 0f),
                new Vector2(_hammerReach + 70f, 26f));
            Image handle = FurnaceUi.Image(handleOutline.transform, "Handle", art.Rounded, new Color32(0x5B, 0x47, 0x36, 0xFF), true, 4.5f);
            FurnaceUi.Stretch(handle.rectTransform, 4f);
            Image grip = FurnaceUi.Image(handleOutline.transform, "Grip", art.Rounded, new Color32(0x2B, 0x3E, 0x45, 0xFF), true, 4.5f);
            FurnaceUi.Place(grip.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(96f, 18f));

            Image headOutline = FurnaceUi.Image(_hammerPivotRect, "Head Outline", art.Chamfer, FurnaceUi.Outline, true, 2f);
            FurnaceUi.Center(headOutline.rectTransform, new Vector2(-_hammerReach, 0f), new Vector2(78f, 112f));
            Image head = FurnaceUi.Image(headOutline.transform, "Head", art.Chamfer, FurnaceRhythmPalette.SlateMachinery, true, 2.2f);
            FurnaceUi.Stretch(head.rectTransform, 4f);
            _hammerHead = head;
            Image face = FurnaceUi.Image(headOutline.transform, "Strike Face", null, FurnaceRhythmPalette.IndustrialCream);
            FurnaceUi.Place(face.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(62f, 12f));
            Image band = FurnaceUi.Image(headOutline.transform, "Band", null, FurnaceUi.WithAlpha(FurnaceRhythmPalette.SafetyOrange, 0.8f));
            FurnaceUi.Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(62f, 6f));
            _hammerBand = band;
            _hammerGroup.alpha = 0f;
        }
    }
}
