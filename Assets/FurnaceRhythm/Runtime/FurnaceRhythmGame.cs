using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Presentation;
using UnityEngine;

namespace FurnaceRhythm
{
    /// <summary>Wires the shift controller and its presentation view for the sample scene.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRhythmGame : MonoBehaviour
    {
        [Header("Shift configuration")]
        [SerializeField] private FurnaceRhythmTuning tuning;
        [Tooltip("Stage and HUD sprites. Optional: the presenter falls back to the tuning sprite and procedural shapes.")]
        [SerializeField] private FurnaceRhythmArt art;
        [SerializeField] private Transform presentationParent;
        [Header("Character")]
        [Tooltip("Race catalog used to apply the active character's race passive. Without it, the built-in roster is used.")]
        [SerializeField] private FurnaceRaceCatalog raceCatalog;

        private void Awake()
        {
            InitializeShift();
            ApplyActiveCharacter();
        }

        // The race passive changes points only, never timing, and is fixed for the whole visit to the forge.
        private void ApplyActiveCharacter()
        {
            FurnaceRhythmController controller = GetComponent<FurnaceRhythmController>();
            FurnaceRaceModifiers modifiers = FurnaceRaceCatalogMapper.ActiveCharacterModifiers(FurnaceRaceCatalogMapper.ToRoster(raceCatalog));
            controller.UseScoring(FurnaceShiftScoring.FromModifiers(modifiers));
            if (GetComponent<FurnaceShiftProgressRecorder>() == null)
                gameObject.AddComponent<FurnaceShiftProgressRecorder>();
        }

        /// <summary>Assigns the race catalog before the scene is saved.</summary>
        /// <param name="catalog">Race catalog, or null for the built-in roster.</param>
        public void SetRaceCatalog(FurnaceRaceCatalog catalog)
        {
            raceCatalog = catalog;
        }

        private void InitializeShift()
        {
            FurnaceShiftSettings settings = tuning != null
                ? new FurnaceShiftSettings(
                    tuning.BeatDurationSeconds,
                    tuning.TargetCenter,
                    tuning.PerfectWindow,
                    tuning.GoodWindow,
                    tuning.JudgmentHoldSeconds,
                    tuning.OrderResultHoldSeconds)
                : FurnaceShiftSettings.Default;

            GameObject presentationObject = new GameObject("Furnace Rhythm Presentation");
            presentationObject.transform.SetParent(presentationParent != null ? presentationParent : transform, false);
            presentationObject.SetActive(false);
            FurnaceRhythmPresenter presenter = presentationObject.AddComponent<FurnaceRhythmPresenter>();
            presenter.Configure(tuning, art, settings.TargetCenter, settings.PerfectWindow, settings.GoodWindow);
            presentationObject.SetActive(true);

            FurnaceRhythmController controller = GetComponent<FurnaceRhythmController>();
            if (controller == null)
                controller = gameObject.AddComponent<FurnaceRhythmController>();
            if (tuning != null && tuning.MoveTargetEachBeat)
            {
                float minimum = Mathf.Min(tuning.MinimumTargetCenter, tuning.MaximumTargetCenter);
                float maximum = Mathf.Max(tuning.MinimumTargetCenter, tuning.MaximumTargetCenter);
                float shift = Mathf.Min(tuning.MinimumTargetShift, maximum - minimum);
                FurnaceTargetRange range = new FurnaceTargetRange(minimum, maximum, shift, Mathf.Clamp01(tuning.ReverseChance),
                    Mathf.Clamp(tuning.TargetDriftAmplitude, 0f, 0.3f), Mathf.Clamp(tuning.TargetDriftSpeed, 0f, 20f),
                    Mathf.Clamp01(tuning.BounceChance));
                int seed = System.Environment.TickCount;
                if (tuning.AdaptDifficulty)
                {
                    FurnaceAdaptiveDifficulty difficulty = new FurnaceAdaptiveDifficulty(tuning.AdaptStep, tuning.HardestWindowScale,
                        tuning.EasiestWindowScale, tuning.FastestBeatScale, tuning.SlowestBeatScale);
                    controller.Initialize(settings, range, difficulty, seed);
                }
                else
                {
                    controller.Initialize(settings, range, seed);
                }
            }
            else
            {
                controller.Initialize(settings);
            }
        }

        /// <summary>Assigns the timing and art configuration before the scene is saved.</summary>
        /// <param name="shiftTuning">Configuration asset, or null to use domain defaults.</param>
        public void SetTuning(FurnaceRhythmTuning shiftTuning)
        {
            tuning = shiftTuning;
        }

        /// <summary>Assigns the gameplay art definition before the scene is saved.</summary>
        /// <param name="gameplayArt">Art asset, or null to use fallbacks.</param>
        public void SetArt(FurnaceRhythmArt gameplayArt)
        {
            art = gameplayArt;
        }

        /// <summary>Assigns the scene object that organizes runtime presentation objects.</summary>
        /// <param name="parent">The UI hierarchy transform, or null to parent under this object.</param>
        public void SetPresentationParent(Transform parent)
        {
            presentationParent = parent;
        }
    }
}
