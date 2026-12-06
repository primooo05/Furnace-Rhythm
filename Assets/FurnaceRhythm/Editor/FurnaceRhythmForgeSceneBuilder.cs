#if UNITY_EDITOR
using System.Collections.Generic;
using FurnaceRhythm.Audio;
using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Builds the command-and-response forge scene (Milestone 02) and its config asset, and points the character
    /// screen's BEGIN SHIFT and the loading screen at it. The legacy Day 1 scene is kept unchanged.
    /// </summary>
    public static class FurnaceRhythmForgeSceneBuilder
    {
        /// <summary>Path of the forge scene.</summary>
        public const string ForgeScenePath = "Assets/_Project/Scenes/FurnaceRhythmForge.unity";
        /// <summary>Name of the forge scene.</summary>
        public const string ForgeSceneName = "FurnaceRhythmForge";
        /// <summary>Path of the forge config asset.</summary>
        public const string ConfigPath = "Assets/_Project/Config/FurnaceForgeConfig.asset";

        /// <summary>Where the workshop config lives.</summary>
        public const string WorkshopConfigPath = "Assets/_Project/Config/FurnaceWorkshopConfig.asset";
        private const string _tuningPath = "Assets/_Project/Config/FurnaceRhythmTuning.asset";
        private const string _artPath = "Assets/_Project/Config/FurnaceRhythmArt.asset";

        /// <summary>Builds the forge scene, then routes the front end to it.</summary>
        /// <returns>A short report.</returns>
        [MenuItem("Furnace Rhythm/Build Forge Scene")]
        public static string Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return "cancelled";

            EnsureConfig();
            EnsureWorkshopConfig();
            FurnaceMenuArt menuArt = FurnaceMenuArtGenerator.EnsureArt();
            if (menuArt == null)
                return "missing menu art";
            FurnaceGameplayArtGenerator.EnsureArt(menuArt);
            FurnaceRaceAssetBuilder.EnsureAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // A new scene unloads unreferenced assets: load everything the scene will reference afterwards.
            menuArt = FurnaceMenuArtGenerator.EnsureArt();
            FurnaceForgeConfig config = AssetDatabase.LoadAssetAtPath<FurnaceForgeConfig>(ConfigPath);
            FurnaceWorkshopConfig workshopConfig = AssetDatabase.LoadAssetAtPath<FurnaceWorkshopConfig>(WorkshopConfigPath);
            FurnaceRhythmArt art = AssetDatabase.LoadAssetAtPath<FurnaceRhythmArt>(_artPath);
            FurnaceRhythmTuning tuning = AssetDatabase.LoadAssetAtPath<FurnaceRhythmTuning>(_tuningPath);
            FurnaceRaceCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnaceRaceCatalog>(FurnaceRaceAssetBuilder.CatalogPath);
            FurnaceCharacterSlotConfig slotConfig = AssetDatabase.LoadAssetAtPath<FurnaceCharacterSlotConfig>(FurnaceRaceAssetBuilder.SlotConfigPath);

            GameObject managers = new GameObject("--- Managers ---");
            GameObject environment = new GameObject("Environment");
            GameObject ui = new GameObject("UI");

            GameObject cameraObject = new GameObject("Forge Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(environment.transform, false);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FurnaceRhythmPalette.MidnightIndustrial;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(managers.transform, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            GameObject audio = new GameObject("Forge Audio");
            audio.transform.SetParent(managers.transform, false);
            audio.AddComponent<FurnaceForgeAudio>();

            FurnaceGameplayBackdropBuilder.Build(ui.transform, menuArt);

            GameObject game = new GameObject("Forge Game");
            game.transform.SetParent(managers.transform, false);
            game.AddComponent<FurnaceForgeController>();
            game.AddComponent<FurnaceWorkshopController>();
            FurnaceForgeGame root = game.AddComponent<FurnaceForgeGame>();
            root.Configure(config, art, tuning != null ? tuning.HotBilletSprite : null, catalog, ui.transform);
            root.ConfigureWorkshop(workshopConfig);
            root.ConfigureSlots(slotConfig);
            EditorUtility.SetDirty(root);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ForgeScenePath))
                return "could not save " + ForgeScenePath;

            FurnaceRhythmFrontEndSceneBuilder.ConfigureBuildSettings();
            string routing = RouteFrontEnd();
            AssetDatabase.SaveAssets();
            return "built " + ForgeScenePath + "; " + routing;
        }

        /// <summary>Creates the config from the built-in rules when it does not exist. An existing config is never overwritten.</summary>
        /// <returns>The config asset.</returns>
        public static FurnaceForgeConfig EnsureConfig()
        {
            FurnaceForgeConfig config = AssetDatabase.LoadAssetAtPath<FurnaceForgeConfig>(ConfigPath);
            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<FurnaceForgeConfig>();
            List<FurnaceRhythmRecipe> recipes = FurnaceDefaultForge.CreateRecipes();
            double[][] odds = FurnaceDefaultCards.StagePercentages();
            FurnaceForgeConfig.Stage[] stages = new FurnaceForgeConfig.Stage[recipes.Count];
            for (int index = 0; index < recipes.Count; index++)
                stages[index] = ToStage(recipes[index], FurnaceDefaultForge.StageBpm[index], FurnaceDefaultForge.StageCueSpeed[index], odds[index]);

            FurnaceForgeRules defaults = FurnaceDefaultForge.CreateRules();
            FurnaceForgeRules tutorialRules = FurnaceDefaultForge.CreateTutorialRules();
            FurnaceForgeStageRules tutorial = tutorialRules.Stages[0];
            double[] tutorialOdds = new double[6];
            for (int rarity = 0; rarity < 6; rarity++)
                tutorialOdds[rarity] = tutorial.CardTable.PercentOf((FurnaceCardRarity)rarity);
            config.Set(stages, ToStage(tutorial.Recipe, tutorial.Bpm, tutorial.CueSpeed, tutorialOdds),
                (float)(defaults.Windows.PerfectSeconds * 1000d), (float)(defaults.Windows.GoodSeconds * 1000d), (float)defaults.CaptureWindowSeconds,
                (float)defaults.LeadInSeconds, (float)tutorialRules.LeadInSeconds, defaults.BaseProgress, defaults.FailurePenalty, defaults.FeverThreshold,
                (float)defaults.FeverMultiplier);
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>Creates the workshop config from the built-in workshop when it does not exist. An existing config is never overwritten.</summary>
        /// <returns>The config asset.</returns>
        public static FurnaceWorkshopConfig EnsureWorkshopConfig()
        {
            FurnaceWorkshopConfig config = AssetDatabase.LoadAssetAtPath<FurnaceWorkshopConfig>(WorkshopConfigPath);
            if (config != null)
            {
                // Configs made before the shop existed get the built-in shop and hammers once; nothing else in them changes.
                if (!config.EconomySeeded)
                {
                    SeedEconomy(config);
                    EditorUtility.SetDirty(config);
                    AssetDatabase.SaveAssets();
                }

                return config;
            }

            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            List<FurnaceWorkshopConfig.Material> materials = new List<FurnaceWorkshopConfig.Material>();
            foreach (FurnaceMaterialDefinition material in rules.Materials.Materials)
            {
                materials.Add(new FurnaceWorkshopConfig.Material
                {
                    id = material.Id, displayName = material.DisplayName, rarity = (int)material.Rarity, baseValue = material.BaseValue,
                    damage = material.Contribution.Damage, durability = material.Contribution.Durability, weight = material.Contribution.Weight,
                    element = material.Element, tint = material.Tint
                });
            }

            List<FurnaceWorkshopConfig.Rock> rocks = new List<FurnaceWorkshopConfig.Rock>();
            foreach (FurnaceRockDefinition rock in rules.Rocks.Rocks)
            {
                List<FurnaceWorkshopConfig.Drop> drops = new List<FurnaceWorkshopConfig.Drop>();
                foreach (FurnaceDropEntry drop in rock.Drops)
                    drops.Add(new FurnaceWorkshopConfig.Drop
                    {
                        materialId = drop.MaterialId, weight = (float)drop.Weight, minQuantity = drop.MinQuantity, maxQuantity = drop.MaxQuantity
                    });
                rocks.Add(new FurnaceWorkshopConfig.Rock
                {
                    id = rock.Id, displayName = rock.DisplayName, price = rock.Price, rolls = rock.Rolls, hitsToBreak = rock.HitsToBreak, drops = drops.ToArray(),
                    tint = rock.Tint
                });
            }

            List<FurnaceWorkshopConfig.Recipe> recipes = new List<FurnaceWorkshopConfig.Recipe>();
            foreach (FurnaceWeaponRecipe recipe in rules.Recipes)
            {
                recipes.Add(new FurnaceWorkshopConfig.Recipe
                {
                    id = recipe.Id, displayName = recipe.DisplayName, weaponType = recipe.WeaponType, materials = ToAmounts(recipe.Requirements),
                    baseDamage = recipe.BaseStats.Damage, baseDurability = recipe.BaseStats.Durability, baseWeight = recipe.BaseStats.Weight,
                    requiredRank = recipe.RequiredRank
                });
            }

            config = ScriptableObject.CreateInstance<FurnaceWorkshopConfig>();
            config.SetCatalogs(materials.ToArray(), rocks.ToArray(), recipes.ToArray(), ToAmounts(rules.StarterKit), ToAmounts(rules.RunReward));
            SeedEconomy(config);
            AssetDatabase.CreateAsset(config, WorkshopConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>Fills the config's shop offers and hammers from the built-in economy.</summary>
        /// <param name="config">The config.</param>
        public static void SeedEconomy(FurnaceWorkshopConfig config)
        {
            FurnaceEconomyRules economy = FurnaceDefaultWorkshop.CreateEconomy(FurnaceDefaultWorkshop.CreateMaterials());
            List<FurnaceWorkshopConfig.MaterialOffer> offers = new List<FurnaceWorkshopConfig.MaterialOffer>();
            foreach (FurnaceMaterialOffer offer in economy.MaterialOffers)
                offers.Add(new FurnaceWorkshopConfig.MaterialOffer { materialId = offer.MaterialId, price = (int)offer.Price });
            List<FurnaceWorkshopConfig.Hammer> hammers = new List<FurnaceWorkshopConfig.Hammer>();
            foreach (FurnaceHammerDefinition hammer in economy.Hammers.Hammers)
            {
                hammers.Add(new FurnaceWorkshopConfig.Hammer
                {
                    id = hammer.Id, displayName = hammer.DisplayName, rarity = (int)hammer.Rarity, price = (int)hammer.Price, requiredRank = hammer.RequiredRank,
                    effect = hammer.Effect, sparkColor = hammer.SparkColor, headTint = hammer.HeadTint, strikePitch = (float)hammer.StrikePitch,
                    coinBonusPercent = hammer.CoinBonusPercent
                });
            }

            config.SetEconomy(offers.ToArray(), hammers.ToArray());
        }

        private static FurnaceWorkshopConfig.Amount[] ToAmounts(IReadOnlyList<FurnaceItemCount> items)
        {
            FurnaceWorkshopConfig.Amount[] amounts = new FurnaceWorkshopConfig.Amount[items.Count];
            for (int index = 0; index < amounts.Length; index++)
                amounts[index] = new FurnaceWorkshopConfig.Amount { itemId = items[index].ItemId, count = items[index].Count };
            return amounts;
        }

        private static FurnaceForgeConfig.Stage ToStage(FurnaceRhythmRecipe recipe, double bpm, double cueSpeed, double[] odds)
        {
            string[] phrase = new string[recipe.Phrase.Count];
            for (int index = 0; index < phrase.Length; index++)
                phrase[index] = recipe.Phrase[index].ToString();
            float[] cardOdds = new float[odds.Length];
            for (int index = 0; index < odds.Length; index++)
                cardOdds[index] = (float)odds[index];
            return new FurnaceForgeConfig.Stage
            {
                bpm = (float)bpm,
                cueSpeed = (float)cueSpeed,
                recipeId = recipe.Id,
                recipeName = recipe.DisplayName,
                phrase = phrase,
                requiredProgress = recipe.RequiredProgress,
                cardOdds = cardOdds
            };
        }

        // Points the existing front-end scenes at the forge without rebuilding them, so nothing else in them changes.
        private static string RouteFrontEnd()
        {
            string report = string.Empty;
            report += Patch(FurnaceRhythmCharacterSceneBuilder.CharacterScenePath, scene =>
            {
                FurnaceCharacterController controller = Object.FindAnyObjectByType<FurnaceCharacterController>();
                if (controller == null)
                    return false;
                controller.Configure("FurnaceRhythmLoading", "FurnaceRhythmMainMenu", ForgeSceneName);
                EditorUtility.SetDirty(controller);
                return true;
            });
            report += Patch(FurnaceRhythmFrontEndSceneBuilder.LoadingScenePath, scene =>
            {
                FurnaceLoadingController controller = Object.FindAnyObjectByType<FurnaceLoadingController>();
                if (controller == null)
                    return false;
                controller.SetScenes("FurnaceRhythmMainMenu", ForgeSceneName);
                EditorUtility.SetDirty(controller);
                return true;
            });
            return report;
        }

        private static string Patch(string path, System.Func<Scene, bool> change)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                return path + " missing; ";
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!change(scene))
                return path + " has no controller; ";
            EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene) ? "routed " + System.IO.Path.GetFileNameWithoutExtension(path) + "; " : "could not save " + path + "; ";
        }
    }
}
#endif
