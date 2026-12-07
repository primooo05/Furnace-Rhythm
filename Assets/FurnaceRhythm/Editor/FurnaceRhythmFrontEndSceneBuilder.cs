#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using FurnaceRhythm.Audio;
using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using FurnaceRhythm.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FurnaceRhythm.EditorTools.FurnaceMenuUiFactory;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Builds the loading screen and main menu scenes, wires their controls to the behavior layer
    /// with persistent scene events, and orders Build Settings as Loading → Main Menu → Day 1.
    /// </summary>
    public static class FurnaceRhythmFrontEndSceneBuilder
    {
        /// <summary>Path of the loading scene, the game's entry point.</summary>
        public const string LoadingScenePath = SceneFolder + "/FurnaceRhythmLoading.unity";
        /// <summary>Path of the main menu scene.</summary>
        public const string MainMenuScenePath = SceneFolder + "/FurnaceRhythmMainMenu.unity";
        /// <summary>Path of the existing gameplay scene.</summary>
        public const string GameplayScenePath = SceneFolder + "/FurnaceRhythmDay1.unity";

        private const string SceneFolder = "Assets/_Project/Scenes";

        private static readonly Color Midnight = FurnaceRhythmPalette.MidnightIndustrial;
        private static readonly Color Slate = FurnaceRhythmPalette.SlateMachinery;
        private static readonly Color Teal = FurnaceRhythmPalette.OxidizedTeal;
        private static readonly Color Cream = FurnaceRhythmPalette.IndustrialCream;
        private static readonly Color Cyan = FurnaceRhythmPalette.ElectricCyan;
        private static readonly Color Orange = FurnaceRhythmPalette.SafetyOrange;
        private static readonly Color Coral = FurnaceRhythmPalette.FactoryCoral;

        private static string LoadingSceneName => Path.GetFileNameWithoutExtension(LoadingScenePath);
        private static string MainMenuSceneName => Path.GetFileNameWithoutExtension(MainMenuScenePath);
        private static string GameplaySceneName => Path.GetFileNameWithoutExtension(GameplayScenePath);

        /// <summary>Builds both front-end scenes and updates Build Settings.</summary>
        [MenuItem("Furnace Rhythm/Build Front-End Scenes (Loading + Main Menu)")]
        public static void BuildFrontEndScenes()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayScenePath) == null)
            {
                Debug.LogError("The gameplay scene is missing at " + GameplayScenePath + ". Run Furnace Rhythm → Build Day 1 Scene first.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            FurnaceMenuArt art = FurnaceMenuArtGenerator.EnsureArt();
            if (art == null)
                return;

            if (!BuildLoadingScene(art) || !BuildMainMenuScene(art) || !EnsureGameplayReturnRoute() || !EnsureGameplayRaceCatalog())
                return;

            if (!FurnaceRhythmCharacterSceneBuilder.Build().StartsWith("saved"))
            {
                Debug.LogError("Furnace Rhythm could not build the character scene.");
                return;
            }

            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(LoadingScenePath, OpenSceneMode.Single);
            Debug.Log("Furnace Rhythm front-end built. Build Settings: Loading → Main Menu → Character → Day 1. Press Play in the loading scene.");
        }

        /// <summary>Adds the Escape-to-menu component to a gameplay scene's manager group.</summary>
        /// <param name="managers">The scene's manager organizer.</param>
        public static void AddReturnToMenu(Transform managers)
        {
            GameObject returnObject = new GameObject("Return To Menu");
            returnObject.transform.SetParent(managers, false);
            FurnaceReturnToMenuController controller = returnObject.AddComponent<FurnaceReturnToMenuController>();
            controller.SetScenes(LoadingSceneName, MainMenuSceneName);
        }

        // Adds the return route to the existing Day 1 scene without rebuilding its gameplay objects.
        private static bool EnsureGameplayReturnRoute()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<FurnaceReturnToMenuController>(true) != null)
                    return true;
            }

            Transform managers = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "--- Managers ---")
                    managers = root.transform;
            }

            if (managers == null)
                managers = new GameObject("--- Managers ---").transform;

            AddReturnToMenu(managers);
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
                return true;

            Debug.LogError("Furnace Rhythm could not save the return-to-menu route into " + GameplayScenePath + ".");
            return false;
        }

        /// <summary>Gives the existing Day 1 scene the race catalog without rebuilding its gameplay objects.</summary>
        /// <returns>Whether the scene is ready.</returns>
        public static bool EnsureGameplayRaceCatalog()
        {
            FurnaceRaceCatalog catalog = FurnaceRaceAssetBuilder.EnsureAssets();
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            FurnaceRhythmGame game = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (game == null)
                    game = root.GetComponentInChildren<FurnaceRhythmGame>(true);
            }

            if (game == null)
            {
                Debug.LogError("Furnace Rhythm could not find the gameplay root in " + GameplayScenePath + ".");
                return false;
            }

            game.SetRaceCatalog(catalog);
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
                return true;

            Debug.LogError("Furnace Rhythm could not save the race catalog into " + GameplayScenePath + ".");
            return false;
        }

        /// <summary>Orders Build Settings so the loading screen is the entry point.</summary>
        public static void ConfigureBuildSettings()
        {
            // The forge is the shift scene; Day 1 stays in the build as the legacy single-button mode.
            List<string> order = new List<string> { LoadingScenePath, MainMenuScenePath, FurnaceRhythmCharacterSceneBuilder.CharacterScenePath };
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FurnaceRhythmForgeSceneBuilder.ForgeScenePath) != null)
                order.Add(FurnaceRhythmForgeSceneBuilder.ForgeScenePath);
            order.Add(GameplayScenePath);
            string[] frontOrder = order.ToArray();
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in frontOrder)
                scenes.Add(new EditorBuildSettingsScene(path, true));

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (System.Array.IndexOf(frontOrder, existing.path) < 0)
                    scenes.Add(existing);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ Loading scene

        private static bool BuildLoadingScene(FurnaceMenuArt art)
        {
            SceneContext context = NewScene("Loading");

            GameObject controllerObject = new GameObject("Loading Controller");
            controllerObject.transform.SetParent(context.Managers, false);
            FurnaceLoadingController controller = controllerObject.AddComponent<FurnaceLoadingController>();
            controller.SetScenes(MainMenuSceneName, FurnaceRhythmForgeSceneBuilder.ForgeSceneName);
            AddAudio(context);

            RectTransform canvas = context.Canvas;
            RectTransform backdrop = Stretch(CreateRect(canvas, "Backdrop"));
            Stretch(CreateImage(backdrop, "Base", null, Midnight).rectTransform);
            Image wall = CreateImage(backdrop, "Brick Wall", art.Brick, Hex("2B414B", 0.55f), UnityEngine.UI.Image.Type.Tiled, 0.62f);
            Stretch(wall.rectTransform);

            Image backGlow = CreateImage(backdrop, "Furnace Back Glow", art.Glow, Alpha(Orange, 0.3f));
            Place(backGlow.rectTransform, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, 1150f));
            backGlow.gameObject.AddComponent<FurnaceGlowPulse>().Configure(backGlow, 0.3f, 0.05f, 0.25f, 0.06f, 0.02f);

            CeilingAndFloor(backdrop, art, 340f);

            RectTransform smoke = Place(CreateRect(backdrop, "Smoke"), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(700f, 80f));
            smoke.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Glow, 10, Alpha(Cream, 0.05f), Alpha(Slate, 0f),
                new Vector2(7f, 11f), new Vector2(25f, 50f), new Vector2(180f, 280f), 2.2f, 35f, 6f, 0f);

            RectTransform stage = Place(CreateRect(backdrop, "Forge Stage"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(780f, 520f));
            BuildAnvil(stage, art, new Vector2(780f, 520f), 26, true);

            RectTransform ambient = Place(CreateRect(backdrop, "Workshop Embers"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(2400f, 220f));
            ambient.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, 26, Alpha(Orange, 0.7f), Alpha(Coral, 0f),
                new Vector2(6f, 10f), new Vector2(30f, 80f), new Vector2(3f, 7f), 0.5f, 26f, 10f, 0.4f);

            Image vignette = CreateImage(backdrop, "Vignette", art.Vignette, new Color(0f, 0f, 0f, 0.9f));
            Stretch(vignette.rectTransform);

            // Logo.
            RectTransform logo = Place(CreateRect(canvas, "Logo"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f),
                new Vector2(1400f, 200f));
            TextMeshProUGUI title = CreateText(logo, "Title", "FURNACE <color=#E6A04F>RHYTHM</color>", 104f, Cream, TextAlignmentOptions.Center,
                FontStyles.Bold, 10f, art.TitleMaterial);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1400f, 120f));
            TextMeshProUGUI subtitle = CreateText(logo, "Subtitle", "MASTER THE ART OF THE FORGE", 22f, Cyan, TextAlignmentOptions.Center,
                FontStyles.Bold, 22f);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(900f, 34f));
            foreach (float side in new[] { -1f, 1f })
            {
                Image rule = CreateImage(logo, "Rule", art.Rounded, Alpha(Orange, 0.8f), UnityEngine.UI.Image.Type.Sliced, 8f);
                Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(side * 330f, -145f), new Vector2(120f, 3f));
            }
            AddTransition(logo.gameObject, 0.6f, new Vector2(0f, 24f), 0.98f, false, true, 0.15f, false);

            // Progress.
            RectTransform loadingGroup = Place(CreateRect(canvas, "Loading Group"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(1040f, 150f));
            FurnaceMenuTransition loadingTransition = AddTransition(loadingGroup.gameObject, 0.35f, new Vector2(0f, -16f), 1f, true, false, 0f, false);

            TextMeshProUGUI status = CreateText(loadingGroup, "Status", "Heating the forge...", 26f, Cream, TextAlignmentOptions.MidlineLeft,
                FontStyles.Bold, 2f);
            Place(status.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, 0f), new Vector2(700f, 40f));
            CanvasGroup statusGroup = status.gameObject.AddComponent<CanvasGroup>();
            TextMeshProUGUI percent = CreateText(loadingGroup, "Percent", "0%", 30f, Orange, TextAlignmentOptions.MidlineRight, FontStyles.Bold, 2f);
            Place(percent.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, 0f), new Vector2(200f, 40f));

            RectTransform bar = CreatePanel(loadingGroup, "Progress Bar", art, Slate, Hex("0C171C"), 3f);
            Place(bar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1040f, 38f));
            RectTransform track = Stretch(CreateRect(bar.Find("Surface"), "Track"), 7f, 7f, 7f, 7f);
            Image fill = CreateImage(track, "Fill", art.Rounded, Orange, UnityEngine.UI.Image.Type.Sliced, 4f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            RectTransform stripes = CreateStripes(fill.transform, art, Hex("1D3039", 0.22f), 28f, new Vector2(-1.2f, 0f));
            Stretch(stripes);
            Image heatEdge = CreateImage(fill.transform, "Heat Edge", art.FadeHorizontal, Alpha(Hex("FFE2A8"), 0.55f));
            heatEdge.rectTransform.anchorMin = new Vector2(1f, 0f);
            heatEdge.rectTransform.anchorMax = new Vector2(1f, 1f);
            // Centered pivot so the mirror flip keeps the gradient inside the fill, brightest at its edge.
            heatEdge.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            heatEdge.rectTransform.sizeDelta = new Vector2(80f, 0f);
            heatEdge.rectTransform.anchoredPosition = new Vector2(-40f, 0f);
            heatEdge.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            RectTransform head = Place(CreateRect(track, "Fill Head"), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            Image headGlow = CreateImage(head, "Glow", art.Glow, Alpha(Hex("FFC77A"), 0.85f));
            Place(headGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 110f));
            headGlow.gameObject.AddComponent<FurnaceGlowPulse>().Configure(headGlow, 0.8f, 0.1f, 1.2f, 0.12f, 0.08f);
            Image headCore = CreateImage(head, "Core", art.Rounded, Hex("FFF1D2"), UnityEngine.UI.Image.Type.Sliced, 6f);
            Place(headCore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 24f));

            TextMeshProUGUI tip = CreateText(loadingGroup, "Tip", "TIP  ·  Press SPACE or CLICK as the marker crosses the cyan band.  ESC returns to the menu.",
                19f, Teal, TextAlignmentOptions.Center, FontStyles.Bold, 1.5f);
            Place(tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(1040f, 30f));

            // Failure panel.
            RectTransform errorCard = CreatePanel(canvas, "Error Panel", art, Coral, Hex("1A2329", 0.98f), 3f);
            Place(errorCard, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(900f, 270f));
            FurnaceMenuTransition errorTransition = AddTransition(errorCard.gameObject, 0.3f, new Vector2(0f, -24f), 0.97f, false, false, 0f, false);
            AddRivets(errorCard, art, Alpha(Cream, 0.7f), 16f, 12f);
            TextMeshProUGUI errorTitle = CreateText(errorCard, "Title", "THE FORGE WENT COLD", 40f, Coral, TextAlignmentOptions.Center, FontStyles.Bold, 6f);
            Place(errorTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(820f, 50f));
            TextMeshProUGUI errorReason = CreateText(errorCard, "Reason", "Loading could not finish.", 23f, Cream, TextAlignmentOptions.Center,
                FontStyles.Normal, 0f);
            errorReason.textWrappingMode = TextWrappingModes.Normal;
            Place(errorReason.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(780f, 60f));

            ButtonStyle retryStyle = Primary;
            retryStyle.LabelSize = 28f;
            retryStyle.Centered = true;
            Button retry = CreateButton(errorCard, "Retry Button", "RETRY", art, retryStyle, new Vector2(260f, 66f), out FurnaceButtonFeedback retryFeedback);
            retryFeedback.SetMotion(0f, 0.04f);
            Place((RectTransform)retry.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-145f, 30f), new Vector2(260f, 66f));
            ButtonStyle abandonStyle = Secondary;
            abandonStyle.LabelSize = 26f;
            abandonStyle.Centered = true;
            Button abandon = CreateButton(errorCard, "Abandon Button", "MAIN MENU", art, abandonStyle, new Vector2(260f, 66f),
                out FurnaceButtonFeedback abandonFeedback);
            abandonFeedback.SetMotion(0f, 0.04f);
            abandonFeedback.SetClickCue(true, FurnaceUiCue.Back);
            Place((RectTransform)abandon.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(145f, 30f), new Vector2(260f, 66f));
            UnityEventTools.AddPersistentListener(retry.onClick, controller.Retry);
            UnityEventTools.AddPersistentListener(abandon.onClick, controller.Abandon);
            LinkHorizontal(retry, abandon);
            errorCard.gameObject.SetActive(false);

            FurnaceMenuTransition fade = FadeOverlay(canvas, true);

            FurnaceLoadingView view = canvas.gameObject.AddComponent<FurnaceLoadingView>();
            view.ConfigureProgress(fill.rectTransform, head, percent, status, statusGroup);
            view.ConfigureFailure(errorTransition, errorReason, abandon.GetComponentInChildren<TMP_Text>(), retry, loadingTransition, fade);

            return Save(context, LoadingScenePath);
        }

        // ------------------------------------------------------------------ Main menu scene

        private static bool BuildMainMenuScene(FurnaceMenuArt art)
        {
            SceneContext context = NewScene("Main Menu");

            GameObject menuObject = new GameObject("Main Menu Controller");
            menuObject.transform.SetParent(context.Managers, false);
            FurnaceMainMenuController menu = menuObject.AddComponent<FurnaceMainMenuController>();
            GameObject settingsObject = new GameObject("Settings Controller");
            settingsObject.transform.SetParent(context.Managers, false);
            FurnaceSettingsController settings = settingsObject.AddComponent<FurnaceSettingsController>();
            GameObject redeemObject = new GameObject("Redeem Controller");
            redeemObject.transform.SetParent(context.Managers, false);
            redeemObject.AddComponent<FurnaceRedeemController>();
            AddAudio(context);

            RectTransform canvas = context.Canvas;
            BuildWorkshop(canvas, art);

            // Title.
            RectTransform titleBlock = Place(CreateRect(canvas, "Title Block"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -78f),
                new Vector2(760f, 300f));
            TextMeshProUGUI furnace = CreateText(titleBlock, "Title Furnace", "FURNACE", 112f, Cream, TextAlignmentOptions.TopLeft, FontStyles.Bold,
                8f, art.TitleMaterial);
            Place(furnace.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(760f, 118f));
            TextMeshProUGUI rhythm = CreateText(titleBlock, "Title Rhythm", "RHYTHM", 112f, Orange, TextAlignmentOptions.TopLeft, FontStyles.Bold,
                8f, art.GlowMaterial);
            Place(rhythm.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -100f), new Vector2(760f, 118f));
            Image ruleHeat = CreateImage(titleBlock, "Rule Heat", art.Rounded, Orange, UnityEngine.UI.Image.Type.Sliced, 8f);
            Place(ruleHeat.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, -232f), new Vector2(150f, 6f));
            Image ruleCyan = CreateImage(titleBlock, "Rule Energy", art.Rounded, Cyan, UnityEngine.UI.Image.Type.Sliced, 8f);
            Place(ruleCyan.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(164f, -232f), new Vector2(46f, 6f));
            TextMeshProUGUI subtitle = CreateText(titleBlock, "Subtitle", "MASTER THE ART OF THE FORGE", 22f, Cyan, TextAlignmentOptions.MidlineLeft,
                FontStyles.Bold, 18f);
            Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(226f, -232f), new Vector2(620f, 30f));
            AddTransition(titleBlock.gameObject, 0.7f, new Vector2(-40f, 0f), 1f, false, true, 0.2f, false);

            // Navigation.
            // Anchored to the top like the title, so the two never collide on short (ultrawide) canvases.
            RectTransform nav = Place(CreateRect(canvas, "Navigation"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -380f),
                new Vector2(500f, 600f));
            VerticalLayoutGroup layout = nav.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            AddTransition(nav.gameObject, 0.6f, new Vector2(-48f, 0f), 1f, false, true, 0.45f, false);

            Button play = NavButton(nav, art, "Play Button", "PLAY", "START SHIFT  >", null, Primary, 100f, out FurnaceButtonFeedback playFeedback);
            playFeedback.SetClickCue(false, FurnaceUiCue.Ignite);
            Image playEmber = CreateImage(play.transform, "Heat Halo", art.Glow, Alpha(Orange, 0.25f));
            playEmber.transform.SetAsFirstSibling();
            Stretch(playEmber.rectTransform, -90f, -60f, -90f, -60f);
            playEmber.gameObject.AddComponent<FurnaceGlowPulse>().Configure(playEmber, 0.22f, 0.08f, 0.5f, 0.05f, 0.02f);

            // Secondary buttons are 64 high so the REDEEM CODE entry fits without moving the title or footer.
            Button profile = NavButton(nav, art, "Profile Button", "PROFILE", "SMITH  ·  SLOTS", null, Secondary, 64f, out _);
            Button shop = NavButton(nav, art, "Shop Button", "SHOP", "HAMMERS  ·  ROCKS  ·  SLOTS", null, Secondary, 64f, out _);
            Button settingsButton = NavButton(nav, art, "Settings Button", "SETTINGS", "AUDIO  ·  DISPLAY", null, Secondary, 64f, out _);
            Button credits = NavButton(nav, art, "Credits Button", "CREDITS", "THE CREW", null, Secondary, 64f, out _);
            Button redeem = NavButton(nav, art, "Redeem Button", "REDEEM CODE", "REWARDS", null, Secondary, 64f, out _);

            RectTransform spacer = CreateRect(nav, "Spacer");
            spacer.gameObject.AddComponent<LayoutElement>().preferredHeight = 6f;
            ButtonStyle quitStyle = Secondary;
            quitStyle.Rest = Hex("1A2A31", 0.85f);
            quitStyle.Hot = Hex("3A2A30");
            quitStyle.Label = Coral;
            quitStyle.LabelHot = Hex("F0A0A3");
            quitStyle.Accent = Coral;
            quitStyle.LabelSize = 24f;
            Button quit = NavButton(nav, art, "Quit Button", "QUIT", null, null, quitStyle, 54f, out FurnaceButtonFeedback quitFeedback);
            quitFeedback.SetClickCue(true, FurnaceUiCue.Back);
            LinkVertical(play, profile, shop, settingsButton, credits, redeem, quit);

            // Side panels.
            Button settingsBack;
            Button creditsBack;
            FurnaceMenuTransition settingsPanel = BuildSettingsPanel(canvas, art, settings, out Selectable settingsFirst, out settingsBack);
            FurnaceMenuTransition creditsPanel = BuildCreditsPanel(canvas, art, out creditsBack);
            FurnaceMenuTransition redeemPanel = BuildRedeemPanel(canvas, art, out TMP_InputField codeField, out Button redeemBack);

            // Footer.
            RectTransform footer = Stretch(CreateRect(canvas, "Footer"));
            TextMeshProUGUI version = CreateText(footer, "Version", "BUILD 1.0  ·  PROTOTYPE", 17f, Alpha(Teal, 0.9f), TextAlignmentOptions.BottomLeft,
                FontStyles.Bold, 4f);
            Place(version.rectTransform, Vector2.zero, Vector2.zero, new Vector2(132f, 40f), new Vector2(600f, 26f));
            version.gameObject.AddComponent<FurnaceVersionLabel>();
            TextMeshProUGUI hints = CreateText(footer, "Input Hints", "ARROWS  NAVIGATE    ·    ENTER  SELECT    ·    ESC  BACK", 17f,
                Alpha(Cream, 0.55f), TextAlignmentOptions.BottomRight, FontStyles.Bold, 4f);
            Place(hints.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-110f, 40f), new Vector2(900f, 26f));
            AddTransition(footer.gameObject, 0.6f, new Vector2(0f, -12f), 1f, false, true, 0.8f, false);

            BuildSmithBadge(canvas, art);

            FurnaceMenuTransition fade = FadeOverlay(canvas, true);

            FurnaceMenuScreens screens = canvas.gameObject.AddComponent<FurnaceMenuScreens>();
            screens.Configure(
                new[] { settingsPanel, creditsPanel, redeemPanel },
                new[] { settingsFirst, (Selectable)creditsBack, codeField },
                play);

            menu.Configure(LoadingSceneName, GameplaySceneName, quit.gameObject);
            menu.SetCharacterScene(FurnaceRhythmCharacterSceneBuilder.CharacterSceneName);
            menu.SetForgeScene(FurnaceRhythmForgeSceneBuilder.ForgeSceneName);
            UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(profile.onClick, menu.OpenProfile);
            UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
            // SHOP opens the real forge shop for the active smith (the old "coming soon" panel is gone).
            UnityEventTools.AddPersistentListener(shop.onClick, menu.OpenShop);
            UnityEventTools.AddIntPersistentListener(settingsButton.onClick, screens.TogglePanel, 0);
            UnityEventTools.AddIntPersistentListener(credits.onClick, screens.TogglePanel, 1);
            UnityEventTools.AddIntPersistentListener(redeem.onClick, screens.TogglePanel, 2);
            foreach (Button back in new[] { settingsBack, creditsBack, redeemBack })
                UnityEventTools.AddPersistentListener(back.onClick, screens.CloseActive);
            UnityEventTools.AddPersistentListener(menu.BackRequested, screens.Back);
            UnityEventTools.AddPersistentListener(menu.DepartureStarted, screens.Lock);
            UnityEventTools.AddPersistentListener(menu.DepartureStarted, fade.Show);
            UnityEventTools.AddPersistentListener(menu.DepartureCancelled, fade.Hide);
            UnityEventTools.AddPersistentListener(menu.DepartureCancelled, screens.Unlock);
            EditorUtility.SetDirty(menu);

            return Save(context, MainMenuScenePath);
        }

        private static void BuildWorkshop(RectTransform canvas, FurnaceMenuArt art)
        {
            RectTransform backdrop = Stretch(CreateRect(canvas, "Workshop"));
            Stretch(CreateImage(backdrop, "Base", null, Midnight).rectTransform);
            Image wall = CreateImage(backdrop, "Brick Wall", art.Brick, Hex("2B414B", 0.6f), UnityEngine.UI.Image.Type.Tiled, 0.62f);
            Stretch(wall.rectTransform);

            Image wallLight = CreateImage(backdrop, "Furnace Wall Light", art.Glow, Alpha(Orange, 0.26f));
            Place(wallLight.rectTransform, new Vector2(0.84f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(1700f, 1300f));
            wallLight.gameObject.AddComponent<FurnaceGlowPulse>().Configure(wallLight, 0.26f, 0.04f, 0.2f, 0.07f, 0.015f);

            Image coolLight = CreateImage(backdrop, "Cool Window Light", art.Glow, Alpha(Teal, 0.12f));
            Place(coolLight.rectTransform, new Vector2(0.18f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(1400f, 900f));

            CeilingAndFloor(backdrop, art, 320f);
            BuildWallPipe(backdrop, art);
            BuildToolRack(backdrop, art);
            BuildChain(backdrop, art, 0.42f, 9);
            BuildChain(backdrop, art, 0.72f, 6);
            BuildFurnace(backdrop, art);

            // Workbench under the anvil.
            RectTransform bench = Place(CreateRect(backdrop, "Workbench"), new Vector2(0.6f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f),
                new Vector2(1000f, 310f));
            foreach (float x in new[] { -400f, 400f })
            {
                Image leg = CreateImage(bench, "Leg", art.Chamfer, Hex("1A2A31"), UnityEngine.UI.Image.Type.Sliced, 2f);
                Place(leg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 0f), new Vector2(70f, 220f));
            }
            RectTransform apron = CreatePanel(bench, "Apron", art, Hex("3C5359"), Hex("22353D"), 3f);
            Place(apron, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(940f, 88f));
            RectTransform benchStripes = CreateStripes(apron.Find("Surface"), art, Alpha(Orange, 0.55f), 36f, Vector2.zero);
            Place(benchStripes, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(880f, 16f));
            AddRivets(apron, art, Alpha(Cream, 0.6f), 18f, 12f);
            RectTransform top = CreatePanel(bench, "Bench Top", art, Cream, Hex("8E9284"), 3f);
            Place(top, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 46f));
            Image topShade = CreateImage(top, "Under Shade", art.FadeVertical, new Color(0f, 0f, 0f, 0.35f));
            Place(topShade.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(940f, 30f));
            topShade.rectTransform.localScale = new Vector3(1f, -1f, 1f);

            RectTransform stage = Place(CreateRect(backdrop, "Anvil Stage"), new Vector2(0.6f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 292f),
                new Vector2(700f, 467f));
            BuildAnvil(stage, art, new Vector2(700f, 467f), 22, false);

            RectTransform ambient = Place(CreateRect(backdrop, "Workshop Embers"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(2400f, 240f));
            ambient.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, 24, Alpha(Orange, 0.6f), Alpha(Coral, 0f),
                new Vector2(7f, 11f), new Vector2(25f, 70f), new Vector2(3f, 6f), 0.5f, 30f, 12f, 0.4f);

            // Readability scrim behind the menu column, then a vignette over everything.
            Image scrim = CreateImage(backdrop, "Menu Scrim", art.FadeHorizontal, Hex("121F25", 0.94f));
            scrim.rectTransform.anchorMin = new Vector2(0f, 0f);
            scrim.rectTransform.anchorMax = new Vector2(0f, 1f);
            scrim.rectTransform.pivot = new Vector2(0f, 0.5f);
            scrim.rectTransform.sizeDelta = new Vector2(1180f, 0f);
            scrim.rectTransform.anchoredPosition = Vector2.zero;
            Image vignette = CreateImage(backdrop, "Vignette", art.Vignette, new Color(0f, 0f, 0f, 0.85f));
            Stretch(vignette.rectTransform);
        }

        internal static void CeilingAndFloor(RectTransform backdrop, FurnaceMenuArt art, float floorHeight)
        {
            Image ceiling = CreateImage(backdrop, "Ceiling Shade", art.FadeVertical, new Color(0f, 0f, 0f, 0.6f));
            ceiling.rectTransform.anchorMin = new Vector2(0f, 1f);
            ceiling.rectTransform.anchorMax = new Vector2(1f, 1f);
            ceiling.rectTransform.pivot = new Vector2(0.5f, 1f);
            ceiling.rectTransform.sizeDelta = new Vector2(0f, 420f);
            ceiling.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            ceiling.rectTransform.anchoredPosition = new Vector2(0f, -420f);

            Image floor = CreateImage(backdrop, "Floor", null, Hex("132228"));
            floor.rectTransform.anchorMin = Vector2.zero;
            floor.rectTransform.anchorMax = new Vector2(1f, 0f);
            floor.rectTransform.pivot = new Vector2(0.5f, 0f);
            floor.rectTransform.sizeDelta = new Vector2(0f, floorHeight);
            Image floorEdge = CreateImage(backdrop, "Floor Edge", null, Alpha(Slate, 0.5f));
            floorEdge.rectTransform.anchorMin = Vector2.zero;
            floorEdge.rectTransform.anchorMax = new Vector2(1f, 0f);
            floorEdge.rectTransform.pivot = new Vector2(0.5f, 0f);
            floorEdge.rectTransform.sizeDelta = new Vector2(0f, 3f);
            floorEdge.rectTransform.anchoredPosition = new Vector2(0f, floorHeight);
            Image floorShade = CreateImage(backdrop, "Floor Shade", art.FadeVertical, new Color(0f, 0f, 0f, 0.55f));
            floorShade.rectTransform.anchorMin = Vector2.zero;
            floorShade.rectTransform.anchorMax = new Vector2(1f, 0f);
            floorShade.rectTransform.pivot = new Vector2(0.5f, 0f);
            floorShade.rectTransform.sizeDelta = new Vector2(0f, floorHeight);
        }

        private static void BuildAnvil(RectTransform stage, FurnaceMenuArt art, Vector2 size, int emberCount, bool floats)
        {
            Image shadow = CreateImage(stage, "Anvil Shadow", art.Glow, new Color(0f, 0f, 0f, 0.7f));
            Place(shadow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, size.y * 0.12f),
                new Vector2(size.x * 0.95f, size.y * 0.22f));

            RectTransform body = Stretch(CreateRect(stage, "Anvil Body"));
            if (floats)
                body.gameObject.AddComponent<FurnaceFloatMotion>().Configure(7f, 0.3f, 0.4f);

            // Measured from the billet art: the hot bar sits at about (0.535, 0.72) of the image.
            Vector2 billetAnchor = new Vector2(0.535f, 0.72f);
            Image heat = CreateImage(body, "Billet Heat", art.Glow, Alpha(Orange, 0.55f));
            Place(heat.rectTransform, billetAnchor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x * 0.7f, size.y * 0.55f));
            heat.gameObject.AddComponent<FurnaceGlowPulse>().Configure(heat, 0.5f, 0.12f, 0.45f, 0.08f, 0.05f);

            if (art.Billet != null)
            {
                Image anvil = CreateImage(body, "Hot Billet On Anvil", art.Billet, Color.white);
                anvil.preserveAspect = true;
                Stretch(anvil.rectTransform);
            }

            Image hotCore = CreateImage(body, "Billet Hot Core", art.Glow, Alpha(Hex("FFD38A"), 0.45f));
            Place(hotCore.rectTransform, billetAnchor, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(size.x * 0.36f, size.y * 0.16f));
            hotCore.gameObject.AddComponent<FurnaceGlowPulse>().Configure(hotCore, 0.42f, 0.14f, 0.45f, 0.1f, 0.03f);

            RectTransform embers = Place(CreateRect(body, "Billet Embers"), billetAnchor, new Vector2(0.5f, 0f), new Vector2(0f, 6f),
                new Vector2(size.x * 0.3f, 24f));
            embers.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, emberCount, Hex("FFC37A"), Alpha(Coral, 0f),
                new Vector2(1.4f, 3f), new Vector2(45f, 120f), new Vector2(4f, 9f), 0.35f, 18f, 4f, 0.35f);

            Image flash = CreateImage(body, "Strike Flash", art.Glow, Alpha(Hex("FFF0C8"), 0f));
            Place(flash.rectTransform, billetAnchor, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(size.x * 0.5f, size.y * 0.35f));
            RectTransform sparks = Place(CreateRect(body, "Strike Sparks"), billetAnchor, new Vector2(0.5f, 0.5f), new Vector2(0f, 16f),
                new Vector2(10f, 10f));
            sparks.gameObject.AddComponent<FurnaceSparkBurst>().Configure(art.Streak, 20, new Vector2(2.4f, 4.8f), flash);
        }

        internal static void BuildFurnace(RectTransform backdrop, FurnaceMenuArt art)
        {
            RectTransform furnace = Place(CreateRect(backdrop, "Furnace"), new Vector2(0.86f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
                new Vector2(560f, 1100f));
            Color body = Hex("33484F");
            Color bodyDark = Hex("263840");

            Image chimney = CreateImage(furnace, "Chimney", art.Chamfer, bodyDark, UnityEngine.UI.Image.Type.Sliced, 1f);
            Place(chimney.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 660f), new Vector2(250f, 700f));
            for (int i = 0; i < 3; i++)
            {
                Image band = CreateImage(chimney.transform, "Band", null, Alpha(Slate, 0.8f));
                Place(band.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f + i * 150f), new Vector2(262f, 14f));
            }

            RectTransform hood = CreatePanel(furnace, "Hood", art, Slate, body, 3f);
            Place(hood, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 600f), new Vector2(620f, 96f));
            AddRivets(hood, art, Alpha(Cream, 0.55f), 18f, 12f);
            RectTransform hoodStripes = CreateStripes(hood.Find("Surface"), art, Alpha(Orange, 0.45f), 30f, Vector2.zero);
            Place(hoodStripes, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 14f));

            RectTransform shell = CreatePanel(furnace, "Body", art, Slate, body, 4f);
            Place(shell, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(560f, 610f));
            AddRivets(shell, art, Alpha(Cream, 0.55f), 22f, 14f);
            foreach (float x in new[] { -235f, 235f })
            {
                Image rib = CreateImage(shell, "Rib", art.Rounded, Alpha(Teal, 0.35f), UnityEngine.UI.Image.Type.Sliced, 4f);
                Place(rib.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 60f), new Vector2(16f, 460f));
            }

            // Control strip echoing the cyan vents on the anvil art.
            RectTransform strip = CreatePanel(shell, "Control Strip", art, Hex("1A2A31"), Hex("101C21"), 2f);
            Place(strip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(300f, 62f));
            for (int i = 0; i < 3; i++)
            {
                Image light = CreateImage(strip, "Indicator", art.Rounded, Cyan, UnityEngine.UI.Image.Type.Sliced, 6f);
                Place(light.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f + i * 26f, 0f), new Vector2(10f, 30f));
                light.gameObject.AddComponent<FurnaceGlowPulse>().Configure(light, 0.85f, 0.12f, 0.35f + i * 0.1f, 0.05f, 0f);
            }
            Image gauge = CreateImage(strip, "Gauge", art.Ring, Cream);
            Place(gauge.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-50f, 0f), new Vector2(48f, 48f));
            Image needle = CreateImage(gauge.transform, "Needle", null, Orange);
            Place(needle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(3f, 16f));
            needle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -38f);
            Image warning = CreateImage(strip, "Heat Warning", art.Rounded, Coral, UnityEngine.UI.Image.Type.Sliced, 6f);
            Place(warning.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, 0f), new Vector2(70f, 14f));

            // Arched mouth with live fire.
            RectTransform mouth = Place(CreateRect(shell, "Mouth"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f),
                new Vector2(320f, 360f));
            Image fireLight = CreateImage(mouth, "Fire Light", art.Glow, Alpha(Orange, 0.65f));
            Place(fireLight.rectTransform, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 700f));
            fireLight.gameObject.AddComponent<FurnaceGlowPulse>().Configure(fireLight, 0.6f, 0.08f, 0.3f, 0.14f, 0.04f);
            Image frame = CreateImage(mouth, "Arch Frame", art.Arch, Cream);
            Stretch(frame.rectTransform);
            Image inner = CreateImage(mouth, "Arch Inner", art.Arch, Hex("4A1E1A"));
            Stretch(inner.rectTransform, 22f, 18f, 22f, 22f);
            Image fire = CreateImage(mouth, "Fire", art.Arch, Hex("D9762F"));
            Stretch(fire.rectTransform, 36f, 26f, 36f, 60f);
            Image fireCore = CreateImage(mouth, "Fire Core", art.Glow, Alpha(Hex("FFE3A3"), 0.9f));
            Place(fireCore.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(300f, 260f));
            fireCore.gameObject.AddComponent<FurnaceGlowPulse>().Configure(fireCore, 0.8f, 0.1f, 0.6f, 0.18f, 0.08f);
            for (int i = -2; i <= 2; i++)
            {
                Image bar = CreateImage(mouth, "Grate Bar", art.Rounded, Hex("1B1714"), UnityEngine.UI.Image.Type.Sliced, 4f);
                Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(i * 46f, 22f), new Vector2(12f, 150f));
            }
            Image sill = CreateImage(mouth, "Sill", art.Chamfer, Cream, UnityEngine.UI.Image.Type.Sliced, 2f);
            Place(sill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -6f), new Vector2(360f, 30f));

            RectTransform mouthEmbers = Place(CreateRect(furnace, "Mouth Embers"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 230f),
                new Vector2(220f, 60f));
            mouthEmbers.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, 28, Hex("FFC37A"), Alpha(Coral, 0f),
                new Vector2(2f, 4.5f), new Vector2(50f, 140f), new Vector2(4f, 9f), 0.35f, 22f, -8f, 0.35f);
            RectTransform smoke = Place(CreateRect(furnace, "Chimney Smoke"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 700f),
                new Vector2(220f, 60f));
            smoke.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Glow, 9, Alpha(Cream, 0.05f), Alpha(Slate, 0f),
                new Vector2(7f, 11f), new Vector2(25f, 45f), new Vector2(150f, 240f), 2.2f, 30f, -6f, 0f);

            Image spill = CreateImage(backdrop, "Floor Spill", art.Glow, Alpha(Orange, 0.32f));
            Place(spill.rectTransform, new Vector2(0.86f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 170f));
            spill.gameObject.AddComponent<FurnaceGlowPulse>().Configure(spill, 0.3f, 0.05f, 0.3f, 0.1f, 0.02f);
        }

        private static void BuildWallPipe(RectTransform backdrop, FurnaceMenuArt art)
        {
            Image pipe = CreateImage(backdrop, "Wall Pipe", art.Rounded, Hex("2E444C"), UnityEngine.UI.Image.Type.Sliced, 4f);
            pipe.rectTransform.anchorMin = new Vector2(0.3f, 0f);
            pipe.rectTransform.anchorMax = new Vector2(0.86f, 0f);
            pipe.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pipe.rectTransform.sizeDelta = new Vector2(0f, 26f);
            pipe.rectTransform.anchoredPosition = new Vector2(0f, 880f);
            Image pipeShine = CreateImage(pipe.transform, "Shine", null, Alpha(Slate, 0.6f));
            Place(pipeShine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(0f, 4f));
            pipeShine.rectTransform.anchorMin = new Vector2(0f, 1f);
            pipeShine.rectTransform.anchorMax = new Vector2(1f, 1f);
            for (int i = 0; i < 4; i++)
            {
                Image flange = CreateImage(pipe.transform, "Flange", art.Chamfer, Slate, UnityEngine.UI.Image.Type.Sliced, 3f);
                Place(flange.rectTransform, new Vector2(0.12f + i * 0.25f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 42f));
            }
        }

        private static void BuildToolRack(RectTransform backdrop, FurnaceMenuArt art)
        {
            Color tool = Hex("2C434C");
            Color toolHead = Hex("37515A");
            RectTransform rack = Place(CreateRect(backdrop, "Tool Rack"), new Vector2(0.47f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f),
                new Vector2(440f, 260f));
            Image rail = CreateImage(rack, "Rail", art.Chamfer, Hex("3A5058"), UnityEngine.UI.Image.Type.Sliced, 3f);
            Place(rail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(440f, 22f));
            AddRivets(rail.rectTransform, art, Alpha(Cream, 0.35f), 12f, 8f);

            float[] hammerX = { -150f, -70f };
            float[] hammerLength = { 170f, 140f };
            for (int i = 0; i < hammerX.Length; i++)
            {
                Image handle = CreateImage(rack, "Hammer Handle", art.Rounded, Hex("3D3A33"), UnityEngine.UI.Image.Type.Sliced, 5f);
                Place(handle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(hammerX[i], -30f), new Vector2(14f, hammerLength[i]));
                Image head = CreateImage(rack, "Hammer Head", art.Chamfer, toolHead, UnityEngine.UI.Image.Type.Sliced, 2.5f);
                Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(hammerX[i], -26f - hammerLength[i]),
                    new Vector2(64f - i * 10f, 34f));
            }

            foreach (float angle in new[] { 5f, -5f })
            {
                Image arm = CreateImage(rack, "Tong Arm", art.Rounded, tool, UnityEngine.UI.Image.Type.Sliced, 6f);
                Place(arm.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(40f, -28f), new Vector2(9f, 200f));
                arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            Image pivot = CreateImage(rack, "Tong Pivot", art.Rivet, Alpha(Cream, 0.4f));
            Place(pivot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(40f, -90f), new Vector2(14f, 14f));

            Image file = CreateImage(rack, "Rasp", art.Chamfer, tool, UnityEngine.UI.Image.Type.Sliced, 3f);
            Place(file.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(120f, -30f), new Vector2(22f, 150f));
            Image ring = CreateImage(rack, "Coil", art.Ring, tool);
            Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(186f, -24f), new Vector2(74f, 74f));
        }

        internal static void BuildChain(RectTransform backdrop, FurnaceMenuArt art, float anchorX, int links)
        {
            RectTransform chain = Place(CreateRect(backdrop, "Hanging Chain"), new Vector2(anchorX, 1f), new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(30f, links * 26f + 40f));
            Color linkColor = Hex("30464F");
            for (int i = 0; i < links; i++)
            {
                bool open = i % 2 == 0;
                Image link = open ? CreateImage(chain, "Link", art.Ring, linkColor) : CreateImage(chain, "Link", art.Rounded, linkColor, UnityEngine.UI.Image.Type.Sliced, 6f);
                Place(link.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 26f), open ? new Vector2(24f, 34f) : new Vector2(8f, 32f));
            }
            Image hook = CreateImage(chain, "Hook", art.Ring, Hex("3A525B"));
            Place(hook.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -links * 26f), new Vector2(40f, 40f));
        }

        // ------------------------------------------------------------------ Side panels

        private static RectTransform Card(RectTransform canvas, FurnaceMenuArt art, string name, string kicker, string title, Color accent,
            out RectTransform body, out Button back, out FurnaceMenuTransition transition)
        {
            RectTransform card = CreatePanel(canvas, name, art, Slate, Hex("15242B", 0.97f), 3f);
            Place(card, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-110f, 10f), new Vector2(780f, 740f));
            transition = AddTransition(card.gameObject, 0.26f, new Vector2(56f, 0f), 0.98f, false, false, 0f, false);
            AddRivets(card, art, Alpha(Cream, 0.55f), 18f, 12f);

            Image glow = CreateImage(card, "Back Glow", art.Glow, Alpha(accent, 0.08f));
            glow.transform.SetAsFirstSibling();
            Stretch(glow.rectTransform, -160f, -160f, -160f, -160f);

            TextMeshProUGUI kickerText = CreateText(card, "Kicker", kicker, 18f, accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 12f);
            Place(kickerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -42f), new Vector2(600f, 24f));
            TextMeshProUGUI titleText = CreateText(card, "Title", title, 46f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 6f, art.TitleMaterial);
            Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -72f), new Vector2(640f, 56f));
            RectTransform stripes = CreateStripes(card, art, Alpha(accent, 0.35f), 26f, Vector2.zero);
            Place(stripes, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(672f, 10f));

            body = CreateRect(card, "Body");
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(54f, 120f);
            body.offsetMax = new Vector2(-54f, -170f);

            TextMeshProUGUI escHint = CreateText(card, "Back Hint", "ESC  BACK", 17f, Alpha(Cream, 0.45f), TextAlignmentOptions.MidlineLeft,
                FontStyles.Bold, 6f);
            Place(escHint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 50f), new Vector2(300f, 30f));

            ButtonStyle backStyle = Secondary;
            backStyle.LabelSize = 24f;
            backStyle.Centered = true;
            back = CreateButton(card, "Back Button", "BACK", art, backStyle, new Vector2(200f, 60f), out FurnaceButtonFeedback backFeedback);
            backFeedback.SetMotion(0f, 0.04f);
            // The panel controller plays the Back cue when it closes, so the button stays silent.
            backFeedback.SetClickCue(false, FurnaceUiCue.Back);
            Place((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 34f), new Vector2(200f, 60f));

            card.gameObject.SetActive(false);
            return card;
        }

        // Top-right summary of the active smith, so the menu reflects saved progress (rank, coins, equipped hammer).
        private static void BuildSmithBadge(RectTransform canvas, FurnaceMenuArt art)
        {
            RectTransform badge = CreatePanel(canvas, "Smith Badge", art, Slate, Hex("15242B", 0.94f), 3f);
            Place(badge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -48f), new Vector2(520f, 92f));
            Image swatch = CreateImage(badge, "Hammer Swatch", art.Chamfer, Orange, UnityEngine.UI.Image.Type.Sliced, 2f);
            Place(swatch.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(14f, 56f));
            TextMeshProUGUI name = CreateText(badge, "Smith Name", "NO SMITH YET", 28f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 4f);
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -12f), new Vector2(450f, 36f));
            TextMeshProUGUI details = CreateText(badge, "Smith Details", string.Empty, 17f, Cyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 6f);
            Place(details.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -50f), new Vector2(450f, 28f));
            badge.gameObject.AddComponent<FurnaceMenuSmithView>().Configure(name, details, swatch);
            AddTransition(badge.gameObject, 0.6f, new Vector2(0f, 16f), 1f, false, true, 0.6f, false);
        }

        private static FurnaceMenuTransition BuildRedeemPanel(RectTransform canvas, FurnaceMenuArt art, out TMP_InputField field, out Button back)
        {
            RectTransform card = Card(canvas, art, "Redeem Panel", "03  /  FORGE CODES", "REDEEM CODE", Cyan, out RectTransform body, out back,
                out FurnaceMenuTransition transition);

            TextMeshProUGUI target = CreateText(body, "Target", "REDEEMING FOR", 18f, Cyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 8f);
            Place(target.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(672f, 28f));

            // Code input.
            RectTransform root = CreateRect(body, "Code Field");
            Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -40f), new Vector2(456f, 72f));
            Image background = root.gameObject.AddComponent<Image>();
            background.sprite = art.Chamfer;
            background.type = UnityEngine.UI.Image.Type.Sliced;
            background.color = Hex("0B1418");
            RectTransform area = Stretch(CreateRect(root, "Text Area"), 20f, 6f, 20f, 6f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = CreateText(area, "Placeholder", "XXXX-XXXX-XXXX", 28f, Alpha(Cream, 0.3f), TextAlignmentOptions.MidlineLeft,
                FontStyles.Italic, 4f);
            Stretch(placeholder.rectTransform);
            TextMeshProUGUI text = CreateText(area, "Text", string.Empty, 28f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 4f);
            Stretch(text.rectTransform);
            field = root.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = 40;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.caretColor = Cyan;
            field.customCaretColor = true;
            field.selectionColor = Alpha(Cyan, 0.35f);
            field.fontAsset = TMP_Settings.defaultFontAsset;
            field.pointSize = 28f;
            ColorBlock colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("CFE8EC");
            colors.selectedColor = Hex("CFE8EC");
            field.colors = colors;

            ButtonStyle redeemStyle = Primary;
            redeemStyle.Centered = true;
            redeemStyle.LabelSize = 28f;
            Button redeem = CreateButton(body, "Redeem Submit", "REDEEM", art, redeemStyle, new Vector2(200f, 72f), out FurnaceButtonFeedback redeemFeedback);
            // The controller plays a success or refusal cue once it has checked the code.
            redeemFeedback.SetClickCue(false, FurnaceUiCue.Confirm);
            Place((RectTransform)redeem.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(472f, -40f), new Vector2(200f, 72f));

            Image accent = CreateImage(body, "Accent", art.Rounded, Cyan, UnityEngine.UI.Image.Type.Sliced, 8f);
            Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -136f), new Vector2(672f, 5f));

            TextMeshProUGUI headline = CreateText(body, "Headline", "ENTER A CODE", 32f, Cream, TextAlignmentOptions.TopLeft, FontStyles.Bold, 4f,
                art.GlowMaterial);
            headline.textWrappingMode = TextWrappingModes.Normal;
            Place(headline.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -158f), new Vector2(672f, 84f));
            TextMeshProUGUI detail = CreateText(body, "Detail", string.Empty, 22f, Alpha(Cream, 0.8f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
            detail.textWrappingMode = TextWrappingModes.Normal;
            detail.lineSpacing = 6f;
            Place(detail.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -248f), new Vector2(672f, 190f));

            FurnaceRedeemView view = card.gameObject.AddComponent<FurnaceRedeemView>();
            view.Configure(field, headline, detail, target, accent);
            UnityEventTools.AddPersistentListener(redeem.onClick, view.Submit);
            UnityEventTools.AddPersistentListener(field.onSubmit, view.SubmitText);

            // Arrow keys move between the field, REDEEM and BACK.
            Navigation fieldNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = redeem, selectOnDown = back };
            field.navigation = fieldNav;
            Navigation redeemNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = field, selectOnDown = back };
            redeem.navigation = redeemNav;
            Navigation backNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = redeem };
            back.navigation = backNav;
            return transition;
        }

        private static FurnaceMenuTransition BuildCreditsPanel(RectTransform canvas, FurnaceMenuArt art, out Button back)
        {
            Card(canvas, art, "Credits Panel", "02  /  THE CREW", "CREDITS", Orange, out RectTransform body, out back,
                out FurnaceMenuTransition transition);

            VerticalLayoutGroup layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            // Team header. Text objects live under UI > Credits Panel > Body and can be edited in the scene.
            RectTransform team = CreateRect(body, "Team");
            team.gameObject.AddComponent<LayoutElement>().preferredHeight = 112f;
            TextMeshProUGUI teamLabel = CreateText(team, "Label", "DEVELOPED BY", 17f, Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold, 10f);
            Place(teamLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(672f, 24f));
            TextMeshProUGUI teamName = CreateText(team, "Team Name", "ANVIL FOUR", 44f, Orange, TextAlignmentOptions.TopLeft, FontStyles.Bold, 6f,
                art.GlowMaterial);
            Place(teamName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -26f), new Vector2(672f, 52f));
            TextMeshProUGUI tagline = CreateText(team, "Tagline", "Four members, one forge", 21f, Alpha(Cream, 0.7f), TextAlignmentOptions.TopLeft,
                FontStyles.Italic, 1f);
            Place(tagline.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -80f), new Vector2(672f, 28f));

            string[,] members =
            {
                { "Ponce", "GAME DESIGNER  ·  FLOW" },
                { "Malano", "UI DESIGNER  ·  BACKEND" },
                { "Garcia", "UI DESIGNER" },
                { "Salde", "BACKEND DEVELOPER" },
            };
            for (int i = 0; i < members.GetLength(0); i++)
            {
                RectTransform row = CreateRect(body, "Member " + members[i, 0]);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
                Image divider = CreateImage(row, "Divider", null, Alpha(Cream, 0.1f));
                divider.rectTransform.anchorMin = new Vector2(0f, 1f);
                divider.rectTransform.anchorMax = new Vector2(1f, 1f);
                divider.rectTransform.pivot = new Vector2(0.5f, 1f);
                divider.rectTransform.sizeDelta = new Vector2(0f, 2f);
                TextMeshProUGUI name = CreateText(row, "Name", members[i, 0], 28f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 2f);
                Stretch(name.rectTransform, 0f, 0f, 300f, 0f);
                TextMeshProUGUI role = CreateText(row, "Role", members[i, 1], 17f, Cyan, TextAlignmentOptions.MidlineRight, FontStyles.Bold, 8f);
                Stretch(role.rectTransform, 300f, 0f, 0f, 0f);
            }

            RectTransform builtWith = CreateRect(body, "Built With");
            builtWith.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            Image builtDivider = CreateImage(builtWith, "Divider", null, Alpha(Cream, 0.1f));
            builtDivider.rectTransform.anchorMin = new Vector2(0f, 1f);
            builtDivider.rectTransform.anchorMax = new Vector2(1f, 1f);
            builtDivider.rectTransform.pivot = new Vector2(0.5f, 1f);
            builtDivider.rectTransform.sizeDelta = new Vector2(0f, 2f);
            TextMeshProUGUI builtText = CreateText(builtWith, "Text", "BUILT WITH   Unity 6  ·  URP  ·  TextMesh Pro", 17f, Alpha(Teal, 0.95f),
                TextAlignmentOptions.BottomLeft, FontStyles.Bold, 4f);
            Stretch(builtText.rectTransform, 0f, 4f, 0f, 0f);

            return transition;
        }

        private static FurnaceMenuTransition BuildSettingsPanel(RectTransform canvas, FurnaceMenuArt art, FurnaceSettingsController controller,
            out Selectable first, out Button back)
        {
            RectTransform card = Card(canvas, art, "Settings Panel", "01  /  WORKSHOP CONTROLS", "SETTINGS", Cyan, out RectTransform body,
                out back, out FurnaceMenuTransition transition);

            VerticalLayoutGroup layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            SectionLabel(body, "AUDIO");
            Slider master = SliderRow(body, art, "MASTER VOLUME", out TMP_Text masterValue);
            Slider music = SliderRow(body, art, "MUSIC & AMBIENCE", out TMP_Text musicValue);
            Slider effects = SliderRow(body, art, "SOUND EFFECTS", out TMP_Text effectsValue);
            SectionLabel(body, "DISPLAY");
            StepperRow(body, art, "DISPLAY MODE", "FULLSCREEN", out Button modeLeft, out Button modeRight, out TMP_Text modeValue);
            StepperRow(body, art, "RESOLUTION", "1920 × 1080", out Button sizeLeft, out Button sizeRight, out TMP_Text sizeValue);

            TextMeshProUGUI note = CreateText(card, "Display Note", "Display options apply in standalone builds.", 17f, Alpha(Orange, 0.85f),
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 2f);
            Place(note.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 106f), new Vector2(672f, 26f));
            TextMeshProUGUI saved = CreateText(card, "Autosave Note", "Changes save automatically.", 17f, Alpha(Teal, 0.9f),
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 2f);
            Place(saved.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 50f), new Vector2(400f, 30f));

            UnityEventTools.AddPersistentListener(master.onValueChanged, controller.SetMasterVolume);
            UnityEventTools.AddPersistentListener(music.onValueChanged, controller.SetMusicVolume);
            UnityEventTools.AddPersistentListener(effects.onValueChanged, controller.SetEffectsVolume);
            UnityEventTools.AddPersistentListener(modeLeft.onClick, controller.ToggleDisplayMode);
            UnityEventTools.AddPersistentListener(modeRight.onClick, controller.ToggleDisplayMode);
            UnityEventTools.AddPersistentListener(sizeLeft.onClick, controller.PreviousResolution);
            UnityEventTools.AddPersistentListener(sizeRight.onClick, controller.NextResolution);

            FurnaceSettingsView view = card.gameObject.AddComponent<FurnaceSettingsView>();
            view.Configure(new[] { master, music, effects }, new[] { masterValue, musicValue, effectsValue }, modeValue, sizeValue,
                new Selectable[] { modeLeft, modeRight }, new Selectable[] { sizeLeft, sizeRight }, note);

            first = master;
            return transition;
        }

        private static void SectionLabel(RectTransform body, string label)
        {
            RectTransform section = CreateRect(body, label + " Section");
            section.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            TextMeshProUGUI text = CreateText(section, "Label", label, 17f, Cyan, TextAlignmentOptions.BottomLeft, FontStyles.Bold, 14f);
            Stretch(text.rectTransform, 0f, 8f, 0f, 0f);
            Image line = CreateImage(section, "Rule", null, Alpha(Cyan, 0.2f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 2f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 2f);
        }

        private static RectTransform Row(RectTransform body, FurnaceMenuArt art, string label, out Image focus, out TextMeshProUGUI labelText)
        {
            RectTransform row = CreateRect(body, label + " Row");
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;
            focus = CreateImage(row, "Focus", art.Chamfer, Alpha(ButtonHot, 0f), UnityEngine.UI.Image.Type.Sliced, 1.5f);
            Stretch(focus.rectTransform, -14f, 2f, -14f, 2f);
            labelText = CreateText(row, "Label", label, 23f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 3f);
            Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300f, 40f));
            return row;
        }

        private static Slider SliderRow(RectTransform body, FurnaceMenuArt art, string label, out TMP_Text value)
        {
            RectTransform row = Row(body, art, label, out Image focus, out TextMeshProUGUI labelText);

            RectTransform root = Place(CreateRect(row, "Slider"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-92f, 0f), new Vector2(270f, 44f));
            Image track = CreateImage(root, "Track", art.Rounded, Hex("0B151A"), UnityEngine.UI.Image.Type.Sliced, 5f);
            Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(-24f, 12f);

            RectTransform fillArea = CreateRect(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-24f, 12f);
            Image fill = CreateImage(fillArea, "Fill", art.Rounded, Orange, UnityEngine.UI.Image.Type.Sliced, 5f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            RectTransform handleArea = CreateRect(root, "Handle Slide Area");
            Stretch(handleArea, 12f, 0f, 12f, 0f);
            Image handle = CreateImage(handleArea, "Handle", art.Chamfer, Color.white, UnityEngine.UI.Image.Type.Sliced, 3f);
            handle.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(22f, -4f);
            handle.raycastTarget = true;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            ColorBlock colors = slider.colors;
            colors.normalColor = Cream;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Cyan;
            colors.pressedColor = Cyan;
            colors.disabledColor = Alpha(Slate, 0.6f);
            colors.fadeDuration = 0.08f;
            slider.colors = colors;
            // The track itself is clickable so the whole bar responds, not only the handle.
            track.raycastTarget = true;

            value = CreateText(row, "Value", "80%", 23f, Orange, TextAlignmentOptions.MidlineRight, FontStyles.Bold, 1f);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(80f, 40f));

            FurnaceButtonFeedback feedback = root.gameObject.AddComponent<FurnaceButtonFeedback>();
            feedback.Configure(slider, null, null, focus, labelText, Cream, Color.white);
            feedback.SetClickCue(false, FurnaceUiCue.Confirm);
            return slider;
        }

        private static void StepperRow(RectTransform body, FurnaceMenuArt art, string label, string initial, out Button left, out Button right,
            out TMP_Text value)
        {
            RectTransform row = Row(body, art, label, out Image focus, out TextMeshProUGUI labelText);
            focus.color = Alpha(ButtonHot, 0f);

            left = CreateSmallButton(row, "Previous", "<", art, new Vector2(50f, 46f), FurnaceUiCue.Confirm);
            Place((RectTransform)left.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-292f, 0f), new Vector2(50f, 46f));
            right = CreateSmallButton(row, "Next", ">", art, new Vector2(50f, 46f), FurnaceUiCue.Confirm);
            Place((RectTransform)right.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(50f, 46f));
            value = CreateText(row, "Value", initial, 22f, Cream, TextAlignmentOptions.Center, FontStyles.Bold, 3f);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(222f, 40f));
        }

        // ------------------------------------------------------------------ Shared pieces

        private static Button NavButton(RectTransform nav, FurnaceMenuArt art, string name, string label, string hint, string chip,
            ButtonStyle style, float height, out FurnaceButtonFeedback feedback)
        {
            Button button = CreateButton(nav, name, label, art, style, new Vector2(500f, height), out feedback);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            Transform content = button.transform.Find("Content");

            if (!string.IsNullOrEmpty(hint))
            {
                Color hintColor = style.Rest == Primary.Rest ? Alpha(Midnight, 0.8f) : Alpha(Teal, 1f);
                TextMeshProUGUI hintText = CreateText(content, "Hint", hint, 17f, hintColor, TextAlignmentOptions.MidlineRight, FontStyles.Bold, 6f);
                Stretch(hintText.rectTransform, 0f, 0f, 30f, 0f);
            }

            if (!string.IsNullOrEmpty(chip))
            {
                Image chipImage = CreateImage(content, "Chip", art.Chamfer, Coral, UnityEngine.UI.Image.Type.Sliced, 2.5f);
                Place(chipImage.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(92f, 30f));
                TextMeshProUGUI chipText = CreateText(chipImage.transform, "Label", chip, 15f, Midnight, TextAlignmentOptions.Center, FontStyles.Bold, 6f);
                Stretch(chipText.rectTransform);
            }

            return button;
        }

        internal static void LinkVertical(params Selectable[] selectables)
        {
            for (int i = 0; i < selectables.Length; i++)
            {
                Navigation navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = selectables[(i + selectables.Length - 1) % selectables.Length],
                    selectOnDown = selectables[(i + 1) % selectables.Length],
                };
                selectables[i].navigation = navigation;
            }
        }

        internal static void LinkHorizontal(Selectable left, Selectable right)
        {
            left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = right };
            right.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left };
        }

        internal static FurnaceMenuTransition FadeOverlay(RectTransform canvas, bool fadeInOnStart)
        {
            Image overlay = CreateImage(canvas, "Screen Fade", null, Hex("070D10"));
            Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;
            return AddTransition(overlay.gameObject, 0.45f, Vector2.zero, 1f, !fadeInOnStart, false, 0.05f, fadeInOnStart);
        }

        internal static void AddAudio(SceneContext context)
        {
            GameObject audioObject = new GameObject("Menu Audio");
            audioObject.transform.SetParent(context.Managers, false);
            audioObject.AddComponent<FurnaceMenuAudio>();
        }

        internal sealed class SceneContext
        {
            public Scene Scene;
            public Transform Managers;
            public RectTransform Canvas;
        }

        internal static SceneContext NewScene(string label)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject managers = new GameObject("--- Managers ---");
            GameObject environment = new GameObject("Environment");
            GameObject ui = new GameObject("UI");

            GameObject cameraObject = new GameObject(label + " Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(environment.transform, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Midnight;

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(managers.transform, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            GameObject canvasObject = new GameObject(label + " Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvasObject.transform.SetParent(ui.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            // Matches the gameplay HUD so every screen shares one reference resolution.
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            return new SceneContext { Scene = scene, Managers = managers.transform, Canvas = (RectTransform)canvasObject.transform };
        }

        internal static bool Save(SceneContext context, string path)
        {
            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

            EditorSceneManager.MarkSceneDirty(context.Scene);
            if (EditorSceneManager.SaveScene(context.Scene, path))
                return true;

            Debug.LogError("Furnace Rhythm could not save the scene at " + path + ".");
            return false;
        }
    }
}
#endif
