using System;
using System.Collections.Generic;
using FurnaceRhythm.Audio;
using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Presentation;
using UnityEngine;

namespace FurnaceRhythm
{
    /// <summary>
    /// Composition root of the forge scene: maps the forge config to validated domain rules, applies the active
    /// character's race passive to points only, and wires the controller, the view and the audio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceForgeGame : MonoBehaviour
    {
        [SerializeField] private FurnaceForgeConfig config;
        [SerializeField] private FurnaceWorkshopConfig workshopConfig;
        [SerializeField] private FurnaceRhythmArt art;
        [Tooltip("Legacy billet sprite, used when the art asset has no split stage.")]
        [SerializeField] private Sprite legacyBillet;
        [SerializeField] private FurnaceRaceCatalog raceCatalog;
        [Tooltip("Character slot prices, so the shop can sell slots. Missing: the built-in slots are used.")]
        [SerializeField] private FurnaceCharacterSlotConfig slotConfig;
        [SerializeField] private Transform presentationParent;

        private void Awake()
        {
            GameObject view = new GameObject("Forge Presentation");
            view.transform.SetParent(presentationParent != null ? presentationParent : transform, false);
            view.SetActive(false);
            view.AddComponent<FurnaceForgePresenter>().Configure(art, legacyBillet);
            view.AddComponent<FurnaceWorkshopPresenter>().Configure(art, legacyBillet);
            view.SetActive(true);

            if (FindAnyObjectByType<FurnaceForgeAudio>() == null)
                new GameObject("Forge Audio").AddComponent<FurnaceForgeAudio>();

            FurnaceForgeController controller = GetComponent<FurnaceForgeController>();
            if (controller == null)
                controller = gameObject.AddComponent<FurnaceForgeController>();

            FurnaceWorkshopController workshop = GetComponent<FurnaceWorkshopController>();
            if (workshop == null)
                workshop = gameObject.AddComponent<FurnaceWorkshopController>();
            // Slot prices are not saved, so apply the configured ones before the shop lists slots.
            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            if (account != null)
                account.ApplyRules(FurnaceRaceCatalogMapper.ToSlotRules(slotConfig));
            // The active smith's race applies to the rhythm score and to every workshop system (mining, crafting, selling, coins).
            FurnaceRaceModifiers modifiers = FurnaceRaceCatalogMapper.ActiveCharacterModifiers(FurnaceRaceCatalogMapper.ToRoster(raceCatalog));
            FurnaceWorkshopRules workshopRules = FurnaceWorkshopConfigMapper.Map(workshopConfig);
            workshop.Initialize(workshopRules);
            workshop.UseModifiers(modifiers);

            FurnaceForgeConfigMapper.Map(config, out FurnaceForgeRules runRules, out FurnaceForgeRules tutorialRules);
            controller.Initialize(runRules, tutorialRules, FurnaceDefaultCards.CreateCatalog(), FurnaceShiftScoring.FromModifiers(modifiers));
            controller.UseEconomy(workshopRules.Economy, (int)System.Math.Round(modifiers.Value(FurnaceModifierType.ForgeCoinGain)));
        }

        /// <summary>Assigns the scene's assets before it is saved.</summary>
        /// <param name="forgeConfig">Forge data, or null for the built-in rules.</param>
        /// <param name="gameplayArt">Art, or null for procedural fallbacks.</param>
        /// <param name="billet">Legacy billet sprite, or null.</param>
        /// <param name="catalog">Race catalog, or null for the built-in roster.</param>
        /// <param name="parent">UI parent, or null.</param>
        public void Configure(FurnaceForgeConfig forgeConfig, FurnaceRhythmArt gameplayArt, Sprite billet, FurnaceRaceCatalog catalog, Transform parent)
        {
            config = forgeConfig;
            presentationParent = parent;
            art = gameplayArt;
            legacyBillet = billet;
            raceCatalog = catalog;
        }

        /// <summary>Assigns the workshop data before the scene is saved.</summary>
        /// <param name="workshop">Workshop data, or null for the built-in workshop.</param>
        public void ConfigureWorkshop(FurnaceWorkshopConfig workshop)
        {
            workshopConfig = workshop;
        }

        /// <summary>Sets the character slot config.</summary>
        /// <param name="slots">Slot config.</param>
        public void ConfigureSlots(FurnaceCharacterSlotConfig slots)
        {
            slotConfig = slots;
        }
    }

    /// <summary>Maps <see cref="FurnaceForgeConfig"/> to validated domain rules, reporting any problem and falling back to the built-in rules.</summary>
    public static class FurnaceForgeConfigMapper
    {
        /// <summary>Maps the config, or returns the built-in rules when it is missing or invalid.</summary>
        /// <param name="config">The config asset, or null.</param>
        /// <param name="runRules">Rules for the run.</param>
        /// <param name="tutorialRules">Rules for the tutorial.</param>
        /// <returns>True when the config itself was used.</returns>
        public static bool Map(FurnaceForgeConfig config, out FurnaceForgeRules runRules, out FurnaceForgeRules tutorialRules)
        {
            string error = string.Empty;
            if (config != null && TryMap(config, out runRules, out tutorialRules, out error))
                return true;
            if (config != null)
                Debug.LogError("The forge config '" + config.name + "' is invalid and the built-in forge rules are used instead: " + error, config);
            runRules = FurnaceDefaultForge.CreateRules();
            tutorialRules = FurnaceDefaultForge.CreateTutorialRules();
            return false;
        }

        /// <summary>Validates and maps the config.</summary>
        /// <param name="config">The config asset.</param>
        /// <param name="runRules">Rules for the run.</param>
        /// <param name="tutorialRules">Rules for the tutorial.</param>
        /// <param name="error">The first problem found, or empty.</param>
        /// <returns>True when valid.</returns>
        public static bool TryMap(FurnaceForgeConfig config, out FurnaceForgeRules runRules, out FurnaceForgeRules tutorialRules, out string error)
        {
            runRules = tutorialRules = null;
            error = string.Empty;
            try
            {
                if (config.Stages == null || config.Stages.Length == 0)
                {
                    error = "it has no workpieces.";
                    return false;
                }

                FurnaceTimingWindows windows = new FurnaceTimingWindows(config.PerfectWindowMs / 1000d, config.GoodWindowMs / 1000d);
                List<FurnaceForgeStageRules> stages = new List<FurnaceForgeStageRules>();
                for (int index = 0; index < config.Stages.Length; index++)
                {
                    if (!TryStage(config.Stages[index], out FurnaceForgeStageRules stage, out error))
                    {
                        error = "workpiece " + (index + 1) + ": " + error;
                        return false;
                    }

                    stages.Add(stage);
                }

                if (!TryStage(config.Tutorial, out FurnaceForgeStageRules tutorial, out error))
                {
                    error = "tutorial: " + error;
                    return false;
                }

                runRules = new FurnaceForgeRules(stages, windows, config.CaptureWindowSeconds, config.BaseProgress, config.FailurePenalty,
                    config.FeverThreshold, config.FeverMultiplier, config.LeadInSeconds);
                tutorialRules = new FurnaceForgeRules(new[] { tutorial }, windows, config.CaptureWindowSeconds, config.BaseProgress, config.FailurePenalty,
                    config.FeverThreshold, config.FeverMultiplier, config.TutorialLeadInSeconds);
                return true;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static bool TryStage(FurnaceForgeConfig.Stage source, out FurnaceForgeStageRules stage, out string error)
        {
            stage = null;
            if (source == null)
            {
                error = "missing.";
                return false;
            }

            if (!FurnaceRhythmRecipe.TryCreate(source.recipeId, source.recipeName, source.phrase, source.requiredProgress, out FurnaceRhythmRecipe recipe,
                    out error))
                return false;
            if (source.cardOdds == null || source.cardOdds.Length != 6)
            {
                error = "card odds need six values.";
                return false;
            }

            double[] odds = new double[6];
            for (int index = 0; index < odds.Length; index++)
                odds[index] = source.cardOdds[index];
            stage = new FurnaceForgeStageRules(source.bpm, source.cueSpeed, recipe, new FurnaceCardRarityTable(odds));
            error = string.Empty;
            return true;
        }
    }
}
