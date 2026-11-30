using System.Collections;
using System.Collections.Generic;
using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Plays the race awakening: the forge stirs, portraits cycle and slow down, then land on the race the behavior
    /// layer already rolled and saved. It never chooses anything; it only receives the result ID and reveals it.
    /// Higher rarity tiers get a stronger flash, more sparks, a screen shake and light rays.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRaceRevealView : MonoBehaviour
    {
        [SerializeField] private FurnaceRaceDetailsView details;
        [Header("Stage")]
        [SerializeField] private RectTransform portraitStage;
        [SerializeField] private RectTransform shakeRoot;
        [SerializeField] private TMP_Text cycleName;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text skipHint;
        [SerializeField] private CanvasGroup rarityBanner;
        [SerializeField] private TMP_Text rarityBannerText;
        [SerializeField] private CanvasGroup detailsCard;
        [Header("Effects")]
        [SerializeField] private Image flash;
        [SerializeField] private Image burstGlow;
        [SerializeField] private Image rays;
        [SerializeField] private RectTransform particleLayer;
        [SerializeField] private Sprite sparkSprite;
        [SerializeField] private Sprite emberSprite;
        [Header("Timing")]
        [SerializeField, Min(0.1f)] private float stirSeconds = 0.75f;
        [SerializeField, Range(8, 30)] private int cycleSteps = 17;
        [SerializeField] private Vector2 cycleInterval = new Vector2(0.055f, 0.3f);
        [SerializeField, Min(0.2f)] private float landingHoldSeconds = 1.1f;

        private Coroutine _routine;
        private string _raceId = string.Empty;
        private bool _canSkip;
        private bool _skipRequested;
        private bool _landed;
        private float _shake;
        private float _shakeStrength;
        private float _flash;
        private Color _flashColor = Color.white;
        private float _detailsTarget;
        private float _bannerPop;
        private float _raysAlpha;
        private float _raysSpin;
        private FurnaceUiParticles _sparks;
        private FurnaceUiParticles _embers;

        /// <summary>Assigns the stage before the scene is saved by the editor builder.</summary>
        /// <param name="raceDetails">Details view (portrait and text).</param>
        /// <param name="stage">Portrait group that pulses with each cycle step.</param>
        /// <param name="shake">Group shaken on the landing.</param>
        /// <param name="nameText">Large name under the portrait.</param>
        /// <param name="statusText">Line above the portrait.</param>
        /// <param name="skipText">Skip hint.</param>
        /// <param name="banner">Rarity banner group.</param>
        /// <param name="bannerText">Rarity banner text.</param>
        /// <param name="card">Details card shown once the race is revealed.</param>
        public void ConfigureStage(FurnaceRaceDetailsView raceDetails, RectTransform stage, RectTransform shake, TMP_Text nameText, TMP_Text statusText,
            TMP_Text skipText, CanvasGroup banner, TMP_Text bannerText, CanvasGroup card)
        {
            details = raceDetails;
            portraitStage = stage;
            shakeRoot = shake;
            cycleName = nameText;
            status = statusText;
            skipHint = skipText;
            rarityBanner = banner;
            rarityBannerText = bannerText;
            detailsCard = card;
        }

        /// <summary>Assigns effect parts before the scene is saved by the editor builder.</summary>
        /// <param name="flashImage">Full-screen flash.</param>
        /// <param name="glow">Burst glow behind the portrait.</param>
        /// <param name="rayImage">Rotating rays for the top tiers.</param>
        /// <param name="particles">Layer for sparks and embers.</param>
        /// <param name="spark">Spark sprite.</param>
        /// <param name="ember">Ember sprite.</param>
        public void ConfigureEffects(Image flashImage, Image glow, Image rayImage, RectTransform particles, Sprite spark, Sprite ember)
        {
            flash = flashImage;
            burstGlow = glow;
            rays = rayImage;
            particleLayer = particles;
            sparkSprite = spark;
            emberSprite = ember;
        }

        private void Awake()
        {
            if (particleLayer != null)
            {
                _sparks = new FurnaceUiParticles(particleLayer, sparkSprite, 160);
                _embers = new FurnaceUiParticles(particleLayer, emberSprite, 60);
            }

            ResetVisuals();
        }

        private void OnEnable()
        {
            FurnaceCharacterEventBus.StageChanged += OnStage;
            FurnaceCharacterEventBus.RevealSkipRequested += OnSkip;
            if (FurnaceCharacterEventBus.CurrentStage.HasValue)
                OnStage(FurnaceCharacterEventBus.CurrentStage.Value);
        }

        private void OnDisable()
        {
            FurnaceCharacterEventBus.StageChanged -= OnStage;
            FurnaceCharacterEventBus.RevealSkipRequested -= OnSkip;
        }

        private void OnSkip()
        {
            if (_routine != null && !_landed && _canSkip)
                _skipRequested = true;
        }

        private void OnStage(FurnaceCharacterStageSnapshot snapshot)
        {
            if (snapshot.Stage == FurnaceCharacterStage.Awakening)
            {
                if (_routine != null && snapshot.RaceId == _raceId)
                    return;

                _raceId = snapshot.RaceId;
                _canSkip = snapshot.CanSkipReveal;
                _skipRequested = false;
                _landed = false;
                ResetVisuals();
                if (_routine != null)
                    StopCoroutine(_routine);
                _routine = StartCoroutine(Reveal());
            }
            else if (snapshot.Stage == FurnaceCharacterStage.Result)
            {
                // Reached directly (for example after the reveal finished): make sure the decided race is on screen.
                if (!_landed || snapshot.RaceId != _raceId)
                {
                    _raceId = snapshot.RaceId;
                    if (_routine != null)
                        StopCoroutine(_routine);
                    _routine = null;
                    Land(false);
                }

                if (details != null)
                    details.Show(_raceId);
                _detailsTarget = 1f;
                SetText(skipHint, string.Empty);
            }
        }

        private void Update()
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (shakeRoot != null)
            {
                _shake = Mathf.Max(0f, _shake - delta);
                float amount = _shakeStrength * _shake / 0.45f;
                shakeRoot.anchoredPosition = amount > 0.01f
                    ? new Vector2(Mathf.Sin(Time.unscaledTime * 91f) * amount, Mathf.Cos(Time.unscaledTime * 73f) * amount)
                    : Vector2.zero;
            }

            if (flash != null)
            {
                _flash = Mathf.Max(0f, _flash - delta * 2.2f);
                Color color = _flashColor;
                color.a = _flash;
                flash.color = color;
                flash.enabled = _flash > 0.001f;
            }

            if (rays != null)
            {
                _raysSpin += delta * 14f;
                rays.rectTransform.localEulerAngles = new Vector3(0f, 0f, _raysSpin);
                Color color = rays.color;
                color.a = Mathf.MoveTowards(color.a, _raysAlpha, delta * 1.5f);
                rays.color = color;
            }

            if (rarityBanner != null)
            {
                _bannerPop = Mathf.Min(1f, _bannerPop + delta * 3.2f);
                float scale = _landed ? FurnaceUi.EaseOutBack(_bannerPop, 2.2f) : 0f;
                rarityBanner.transform.localScale = new Vector3(scale, scale, 1f);
                rarityBanner.alpha = _landed ? Mathf.Clamp01(_bannerPop * 2f) : 0f;
            }

            if (detailsCard != null)
            {
                detailsCard.alpha = Mathf.MoveTowards(detailsCard.alpha, _detailsTarget, delta * 3f);
                detailsCard.interactable = _detailsTarget > 0.5f;
                detailsCard.blocksRaycasts = _detailsTarget > 0.5f;
            }

            if (portraitStage != null)
                portraitStage.localScale = Vector3.Lerp(portraitStage.localScale, Vector3.one, delta * 10f);

            _sparks?.Tick(delta);
            _embers?.Tick(delta);
        }

        private IEnumerator Reveal()
        {
            FurnaceRaceCatalog catalog = details != null ? details.Catalog : null;
            SetText(status, "THE FORGE STIRS");
            SetText(cycleName, "•  •  •");
            SetText(skipHint, _canSkip ? "SPACE  SKIP" : string.Empty);
            if (details != null)
                details.ShowPortraitOnly(null, false);

            // 1. Stir: the glow builds and embers rise before anything is shown.
            float elapsed = 0f;
            while (elapsed < stirSeconds && !_skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                if (burstGlow != null)
                    burstGlow.color = new Color(1f, 0.55f, 0.2f, Mathf.Lerp(0.05f, 0.4f, elapsed / stirSeconds));
                if (Random.value < 0.35f)
                    EmitEmbers(2);
                yield return null;
            }

            // 2. Cycle: portraits flicker past, slowing toward the decided result.
            List<FurnaceRaceAsset> sequence = BuildSequence(catalog, _raceId, cycleSteps);
            SetText(status, "YOUR BLOOD ANSWERS");
            for (int step = 0; step < sequence.Count - 1 && !_skipRequested; step++)
            {
                FurnaceRaceAsset shown = sequence[step];
                if (details != null)
                    details.ShowPortraitOnly(shown, false);
                SetText(cycleName, shown != null ? shown.DisplayName.ToUpperInvariant() : "?");
                if (cycleName != null)
                    cycleName.color = new Color(0.85f, 0.85f, 0.8f, 0.75f);
                if (portraitStage != null)
                    portraitStage.localScale = Vector3.one * 1.04f;
                FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Hover);

                float t = step / (float)Mathf.Max(1, sequence.Count - 2);
                float wait = Mathf.Lerp(cycleInterval.x, cycleInterval.y, t * t);
                float waited = 0f;
                while (waited < wait && !_skipRequested)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            // 3. Land on the result with rarity-scaled effects.
            Land(true);
            float hold = landingHoldSeconds * (_skipRequested ? 0.4f : 1f) * (1f + 0.4f * Intensity(catalog));
            elapsed = 0f;
            while (elapsed < hold)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _routine = null;
            FurnaceCharacterEventBus.RequestCommand(FurnaceCharacterCommand.RevealFinished);
        }

        private void Land(bool withEffects)
        {
            _landed = true;
            _bannerPop = withEffects ? 0f : 1f;
            FurnaceRaceCatalog catalog = details != null ? details.Catalog : null;
            FurnaceRaceAsset race = catalog != null ? catalog.Find(_raceId) : null;
            FurnaceRarityStyle style = catalog != null && race != null ? catalog.StyleFor(race.Rarity) : default;
            float intensity = race != null ? style.RevealIntensity : 0.2f;

            if (details != null)
                details.ShowPortraitOnly(race, true);
            SetText(status, "YOUR LINEAGE AWAKENS");
            SetText(cycleName, race != null ? race.DisplayName.ToUpperInvariant() : "UNKNOWN LINEAGE");
            if (cycleName != null)
                cycleName.color = race != null ? race.AccentColor : Color.white;
            SetText(rarityBannerText, race != null ? style.Label : string.Empty);
            if (rarityBannerText != null)
                rarityBannerText.color = race != null ? style.Color : Color.white;
            SetText(skipHint, string.Empty);
            if (burstGlow != null)
            {
                Color glow = race != null ? style.Color : Color.white;
                glow.a = 0.35f + 0.5f * intensity;
                burstGlow.color = glow;
            }

            _raysAlpha = intensity >= 0.75f ? 0.25f + 0.35f * intensity : 0f;
            if (!withEffects)
            {
                if (rays != null)
                {
                    Color color = rays.color;
                    color.a = _raysAlpha;
                    rays.color = color;
                }
                return;
            }

            _flashColor = Color.Lerp(Color.white, race != null ? style.Color : Color.white, 0.45f);
            _flash = 0.35f + 0.6f * intensity;
            _shakeStrength = 4f + 20f * intensity * intensity;
            _shake = intensity >= 0.4f ? 0.45f : 0.2f;
            if (portraitStage != null)
                portraitStage.localScale = Vector3.one * (1.08f + 0.12f * intensity);
            EmitSparks(Mathf.RoundToInt(16f + 90f * intensity), race != null ? style.Color : Color.white);
            EmitEmbers(Mathf.RoundToInt(6f + 30f * intensity));
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Ignite);
            if (intensity >= 0.9f)
                StartCoroutine(SecondBurst(race != null ? race.AccentColor : Color.white));
        }

        private IEnumerator SecondBurst(Color color)
        {
            float waited = 0f;
            while (waited < 0.32f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            _flash = Mathf.Max(_flash, 0.45f);
            EmitSparks(70, color);
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Confirm);
        }

        private void ResetVisuals()
        {
            _detailsTarget = 0f;
            _raysAlpha = 0f;
            _flash = 0f;
            _shake = 0f;
            if (detailsCard != null)
            {
                detailsCard.alpha = 0f;
                detailsCard.interactable = false;
                detailsCard.blocksRaycasts = false;
            }

            if (rarityBanner != null)
            {
                rarityBanner.alpha = 0f;
                rarityBanner.transform.localScale = Vector3.zero;
            }

            if (rays != null)
                rays.color = new Color(1f, 1f, 1f, 0f);
            if (flash != null)
                flash.enabled = false;
            _sparks?.Clear();
            _embers?.Clear();
        }

        private void EmitSparks(int count, Color color)
        {
            _sparks?.Emit(new FurnaceUiParticles.Burst
            {
                Origin = Vector2.zero,
                OriginJitter = new Vector2(60f, 60f),
                Count = count,
                Angle = 90f,
                Spread = 360f,
                Speed = new Vector2(380f, 1100f),
                Gravity = -700f,
                Drag = 1.4f,
                Lifetime = new Vector2(0.45f, 1.1f),
                Size = new Vector2(4f, 9f),
                EndScale = 0.4f,
                Aspect = 5f,
                AlignToVelocity = true,
                StartColor = Color.Lerp(Color.white, color, 0.35f),
                EndColor = new Color(color.r, color.g * 0.6f, color.b * 0.4f, 0f),
            });
        }

        private void EmitEmbers(int count)
        {
            _embers?.Emit(new FurnaceUiParticles.Burst
            {
                Origin = new Vector2(0f, -220f),
                OriginJitter = new Vector2(260f, 20f),
                Count = count,
                Angle = 90f,
                Spread = 40f,
                Speed = new Vector2(60f, 180f),
                Gravity = 40f,
                Drag = 0.3f,
                Lifetime = new Vector2(1f, 2.2f),
                Size = new Vector2(6f, 12f),
                EndScale = 0.3f,
                Aspect = 1f,
                AlignToVelocity = false,
                StartColor = new Color(1f, 0.75f, 0.35f, 0.9f),
                EndColor = new Color(1f, 0.3f, 0.1f, 0f),
            });
        }

        private float Intensity(FurnaceRaceCatalog catalog)
        {
            FurnaceRaceAsset race = catalog != null ? catalog.Find(_raceId) : null;
            return race != null ? catalog.StyleFor(race.Rarity).RevealIntensity : 0f;
        }

        // Display-only shuffle: decides which other portraits flicker past, never which race is awarded.
        private static List<FurnaceRaceAsset> BuildSequence(FurnaceRaceCatalog catalog, string resultId, int steps)
        {
            List<FurnaceRaceAsset> pool = new List<FurnaceRaceAsset>();
            FurnaceRaceAsset result = null;
            if (catalog != null)
            {
                foreach (FurnaceRaceAsset race in catalog.Races)
                {
                    if (race == null)
                        continue;
                    pool.Add(race);
                    if (race.RaceId == resultId)
                        result = race;
                }
            }

            List<FurnaceRaceAsset> sequence = new List<FurnaceRaceAsset>();
            FurnaceRaceAsset previous = null;
            for (int i = 0; i < steps - 1 && pool.Count > 0; i++)
            {
                FurnaceRaceAsset pick = pool[Random.Range(0, pool.Count)];
                // No repeats in a row, and the result does not appear just before it lands.
                bool lastSteps = i >= steps - 3;
                if (pool.Count > 2 && (pick == previous || (lastSteps && pick == result)))
                {
                    i--;
                    continue;
                }

                sequence.Add(pick);
                previous = pick;
            }

            sequence.Add(result);
            return sequence;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
