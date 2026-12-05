#if UNITY_EDITOR
using System.IO;
using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using FurnaceRhythm.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static FurnaceRhythm.EditorTools.FurnaceMenuUiFactory;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Builds the character scene: the new-player intro, the race awakening and reveal, and the player profile with
    /// character slots. Every control is wired to the behavior layer with persistent scene events.
    /// </summary>
    public static class FurnaceRhythmCharacterSceneBuilder
    {
        /// <summary>Path of the character scene.</summary>
        public const string CharacterScenePath = "Assets/_Project/Scenes/FurnaceRhythmCharacter.unity";

        private static readonly Color Midnight = FurnaceRhythmPalette.MidnightIndustrial;
        private static readonly Color Slate = FurnaceRhythmPalette.SlateMachinery;
        private static readonly Color Teal = FurnaceRhythmPalette.OxidizedTeal;
        private static readonly Color Cream = FurnaceRhythmPalette.IndustrialCream;
        private static readonly Color Cyan = FurnaceRhythmPalette.ElectricCyan;
        private static readonly Color Orange = FurnaceRhythmPalette.SafetyOrange;

        /// <summary>Gets the scene name used for scene loading.</summary>
        public static string CharacterSceneName => Path.GetFileNameWithoutExtension(CharacterScenePath);

        /// <summary>Builds the character scene and saves it.</summary>
        /// <returns>A short result line.</returns>
        [MenuItem("Furnace Rhythm/Build Character Scene")]
        public static string Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return "cancelled";

            FurnaceMenuArt art = FurnaceMenuArtGenerator.EnsureArt();
            FurnaceRaceCatalog catalog = FurnaceRaceAssetBuilder.EnsureAssets();
            FurnaceCharacterSlotConfig slots = FurnaceRaceAssetBuilder.LoadSlotConfig();
            Sprite rays = FurnaceRacePortraitGenerator.EnsureRays();
            if (art == null || catalog == null)
                return "missing art or catalog";

            FurnaceRhythmFrontEndSceneBuilder.SceneContext context = FurnaceRhythmFrontEndSceneBuilder.NewScene("Character");
            // Opening a new scene unloads unreferenced assets, so reload the configuration it will reference.
            catalog = AssetDatabase.LoadAssetAtPath<FurnaceRaceCatalog>(FurnaceRaceAssetBuilder.CatalogPath);
            slots = FurnaceRaceAssetBuilder.LoadSlotConfig();
            rays = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(rays));

            GameObject controllerObject = new GameObject("Character Controller");
            controllerObject.transform.SetParent(context.Managers, false);
            FurnaceCharacterController controller = controllerObject.AddComponent<FurnaceCharacterController>();
            controller.Configure("FurnaceRhythmLoading", "FurnaceRhythmMainMenu", FurnaceRhythmForgeSceneBuilder.ForgeSceneName);
            GameObject rootObject = new GameObject("Character Scene Root");
            rootObject.transform.SetParent(context.Managers, false);
            rootObject.AddComponent<FurnaceCharacterSceneRoot>().Configure(catalog, slots, controller);
            FurnaceRhythmFrontEndSceneBuilder.AddAudio(context);

            RectTransform canvas = context.Canvas;
            BuildBackdrop(canvas, art);

            RectTransform views = Stretch(CreateRect(canvas, "Views"));
            FurnaceCharacterCommandRelay relay = views.gameObject.AddComponent<FurnaceCharacterCommandRelay>();

            FurnaceMenuTransition intro = BuildIntro(canvas, art, catalog, relay, out Button awaken);
            FurnaceMenuTransition reveal = BuildReveal(canvas, views, art, catalog, rays, relay, out Button claim, out TMP_InputField nameField);
            FurnaceMenuTransition profile = BuildProfile(canvas, views, art, catalog, relay, out Button begin);
            relay.Configure(nameField);

            FurnaceMenuTransition fade = FurnaceRhythmFrontEndSceneBuilder.FadeOverlay(canvas, true);
            FurnaceCharacterScreens screens = views.gameObject.AddComponent<FurnaceCharacterScreens>();
            screens.Configure(intro, reveal, profile, awaken, claim, begin);

            UnityEventTools.AddPersistentListener(controller.DepartureStarted, screens.Lock);
            UnityEventTools.AddPersistentListener(controller.DepartureStarted, fade.Show);
            UnityEventTools.AddPersistentListener(controller.DepartureCancelled, fade.Hide);
            UnityEventTools.AddPersistentListener(controller.DepartureCancelled, screens.Unlock);
            EditorUtility.SetDirty(controller);

            return FurnaceRhythmFrontEndSceneBuilder.Save(context, CharacterScenePath) ? "saved " + CharacterScenePath : "save failed";
        }

        // ------------------------------------------------------------------ Backdrop

        private static void BuildBackdrop(RectTransform canvas, FurnaceMenuArt art)
        {
            RectTransform backdrop = Stretch(CreateRect(canvas, "Backdrop"));
            Stretch(CreateImage(backdrop, "Base", null, Midnight).rectTransform);
            Stretch(CreateImage(backdrop, "Brick Wall", art.Brick, Hex("2B414B", 0.45f), Image.Type.Tiled, 0.62f).rectTransform);
            Image heat = CreateImage(backdrop, "Forge Heart", art.Glow, Alpha(Orange, 0.18f));
            Place(heat.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(2200f, 1100f));
            heat.gameObject.AddComponent<FurnaceGlowPulse>().Configure(heat, 0.18f, 0.04f, 0.25f, 0.04f, 0.015f);
            Image cool = CreateImage(backdrop, "Cool Light", art.Glow, Alpha(Teal, 0.12f));
            Place(cool.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1800f, 900f));
            FurnaceRhythmFrontEndSceneBuilder.CeilingAndFloor(backdrop, art, 220f);
            FurnaceRhythmFrontEndSceneBuilder.BuildChain(backdrop, art, 0.08f, 7);
            FurnaceRhythmFrontEndSceneBuilder.BuildChain(backdrop, art, 0.93f, 5);

            RectTransform embers = Place(CreateRect(backdrop, "Embers"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2400f, 240f));
            embers.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, 18, Alpha(Orange, 0.5f), Alpha(Orange, 0f),
                new Vector2(6f, 10f), new Vector2(25f, 70f), new Vector2(3f, 6f), 0.5f, 30f, 12f, 0.4f);
            Stretch(CreateImage(backdrop, "Vignette", art.Vignette, new Color(0f, 0f, 0f, 0.8f)).rectTransform);
        }

        // ------------------------------------------------------------------ Intro

        private static FurnaceMenuTransition BuildIntro(RectTransform canvas, FurnaceMenuArt art, FurnaceRaceCatalog catalog,
            FurnaceCharacterCommandRelay relay, out Button awaken)
        {
            RectTransform card = CreatePanel(canvas, "Intro Panel", art, Slate, Hex("15242B", 0.97f), 3f);
            Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1120f, 700f));
            FurnaceMenuTransition transition = AddTransition(card.gameObject, 0.35f, new Vector2(0f, -30f), 0.97f, false, false, 0f, false);
            AddRivets(card, art, Alpha(Cream, 0.55f), 18f, 12f);
            Image glow = CreateImage(card, "Back Glow", art.Glow, Alpha(Orange, 0.12f));
            glow.transform.SetAsFirstSibling();
            Stretch(glow.rectTransform, -200f, -200f, -200f, -200f);

            Text(card, "Kicker", "FIRST SHIFT  /  THE AWAKENING", 20f, Orange, TextAlignmentOptions.Center, new Vector2(0f, -60f), new Vector2(1000f, 28f), 12f);
            TextMeshProUGUI title = CreateText(card, "Title", "EVERY SMITH IS BORN OF A FIRE", 50f, Cream, TextAlignmentOptions.Center, FontStyles.Bold, 4f,
                art.TitleMaterial);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(1040f, 72f));
            RectTransform stripes = CreateStripes(card, art, Alpha(Orange, 0.35f), 26f, Vector2.zero);
            Place(stripes, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(980f, 10f));

            TextMeshProUGUI body = Text(card, "Body",
                "Before your first shift the furnace reads your spark. It decides your <color=#F0A060>race</color> once, and that race " +
                "stays with this smith for good.\n\nEvery race changes how your strikes score, with a strength and a weakness. " +
                "Rarer races are flashier, not stronger: any race can top the board.",
                27f, Alpha(Cream, 0.92f), TextAlignmentOptions.Top, new Vector2(0f, -232f), new Vector2(940f, 220f), 0f);
            body.fontStyle = FontStyles.Normal;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 6f;

            TextMeshProUGUI odds = Text(card, "Odds", FurnaceRaceText.Odds(catalog), 19f, Alpha(Cyan, 0.9f), TextAlignmentOptions.Center,
                new Vector2(0f, -478f), new Vector2(1000f, 60f), 2f);
            odds.textWrappingMode = TextWrappingModes.Normal;

            awaken = CreateButton(card, "Awaken Button", "AWAKEN", art, CenteredStyle(Primary, 40f), new Vector2(380f, 92f), out FurnaceButtonFeedback awakenFeedback);
            awakenFeedback.SetClickCue(false, FurnaceUiCue.Ignite);
            Place((RectTransform)awaken.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(110f, 46f), new Vector2(380f, 92f));
            Button back = CreateButton(card, "Back Button", "BACK", art, CenteredStyle(Secondary, 26f), new Vector2(220f, 70f), out FurnaceButtonFeedback backFeedback);
            backFeedback.SetClickCue(false, FurnaceUiCue.Back);
            Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 57f), new Vector2(220f, 70f));
            FurnaceRhythmFrontEndSceneBuilder.LinkHorizontal(back, awaken);

            UnityEventTools.AddPersistentListener(awaken.onClick, relay.Awaken);
            UnityEventTools.AddPersistentListener(back.onClick, relay.BackToMenu);
            return transition;
        }

        // ------------------------------------------------------------------ Awakening and result

        private static FurnaceMenuTransition BuildReveal(RectTransform canvas, RectTransform views, FurnaceMenuArt art, FurnaceRaceCatalog catalog,
            Sprite raySprite, FurnaceCharacterCommandRelay relay, out Button claim, out TMP_InputField nameField)
        {
            RectTransform panel = Stretch(CreateRect(canvas, "Reveal Panel"));
            FurnaceMenuTransition transition = AddTransition(panel.gameObject, 0.3f, Vector2.zero, 1f, false, false, 0f, false);

            // Portrait stage on the left third.
            RectTransform shake = Place(CreateRect(panel, "Shake Root"), new Vector2(0.3f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f),
                new Vector2(640f, 860f));
            Image burst = CreateImage(shake, "Burst Glow", art.Glow, new Color(1f, 1f, 1f, 0f));
            Place(burst.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1100f, 1100f));
            Image rays = CreateImage(shake, "Rays", raySprite, new Color(1f, 1f, 1f, 0f));
            Place(rays.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(980f, 980f));
            RectTransform stage = Place(CreateRect(shake, "Portrait Stage"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f),
                new Vector2(440f, 440f));
            PortraitParts portrait = Portrait(stage, art, 440f);

            TextMeshProUGUI status = Text(shake, "Status", "THE FURNACE READS YOUR SPARK", 22f, Alpha(Cream, 0.8f), TextAlignmentOptions.Center,
                new Vector2(0f, -40f), new Vector2(640f, 30f), 10f);
            TextMeshProUGUI cycle = CreateText(shake, "Cycle Name", "?", 64f, Cream, TextAlignmentOptions.Center, FontStyles.Bold, 6f, art.TitleMaterial);
            Place(cycle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(640f, 80f));
            RectTransform banner = Place(CreateRect(shake, "Rarity Banner"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f),
                new Vector2(360f, 50f));
            CanvasGroup bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            Image bannerPlate = CreateImage(banner, "Plate", art.Chamfer, Alpha(Midnight, 0.85f), Image.Type.Sliced, 2f);
            Stretch(bannerPlate.rectTransform);
            TextMeshProUGUI bannerText = CreateText(banner, "Label", "RARE", 26f, Cream, TextAlignmentOptions.Center, FontStyles.Bold, 14f);
            Stretch(bannerText.rectTransform);

            TextMeshProUGUI skip = Text(panel, "Skip Hint", string.Empty, 18f, Alpha(Cream, 0.5f), TextAlignmentOptions.Bottom, Vector2.zero,
                new Vector2(900f, 30f), 6f);
            Place(skip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(900f, 30f));

            // Details card on the right, faded in once the race lands.
            RectTransform card = CreatePanel(panel, "Details Card", art, Slate, Hex("15242B", 0.97f), 3f);
            Place(card, new Vector2(0.72f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(820f, 900f));
            CanvasGroup cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            AddRivets(card, art, Alpha(Cream, 0.55f), 18f, 12f);
            RaceTextParts text = RaceText(card, art, true);

            Text(card, "Name Label", "NAME YOUR SMITH", 18f, Orange, TextAlignmentOptions.MidlineLeft, new Vector2(-170f, -742f), new Vector2(380f, 26f), 10f,
                new Vector2(0.5f, 1f));
            nameField = NameField(card, art);
            Place((RectTransform)nameField.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 44f), new Vector2(380f, 70f));
            claim = CreateButton(card, "Claim Button", "CLAIM", art, CenteredStyle(Primary, 36f), new Vector2(330f, 84f), out FurnaceButtonFeedback claimFeedback);
            claimFeedback.SetClickCue(false, FurnaceUiCue.Ignite);
            Place((RectTransform)claim.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 38f), new Vector2(330f, 84f));
            FurnaceRhythmFrontEndSceneBuilder.LinkHorizontal(nameField, claim);
            UnityEventTools.AddPersistentListener(claim.onClick, relay.Claim);

            // Effects above everything in the panel.
            // Sparks burst from the portrait's centre, so the layer is centred on the stage.
            RectTransform particles = Place(CreateRect(shake, "Particles"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f),
                new Vector2(440f, 440f));
            Image flash = CreateImage(panel, "Flash", null, new Color(1f, 1f, 1f, 0f));
            Stretch(flash.rectTransform);

            RectTransform viewObject = Stretch(CreateRect(views, "Reveal View"));
            FurnaceRaceDetailsView details = viewObject.gameObject.AddComponent<FurnaceRaceDetailsView>();
            details.ConfigurePortrait(catalog, portrait.Portrait, portrait.Frame, portrait.Light, portrait.Aura);
            details.ConfigureText(text.Name, text.Epithet, text.Chip, text.Rarity, text.Lore, text.PassiveName, text.PassiveText, text.Bonuses, text.Drawbacks);
            FurnaceRaceRevealView revealView = viewObject.gameObject.AddComponent<FurnaceRaceRevealView>();
            revealView.ConfigureStage(details, stage, shake, cycle, status, skip, bannerGroup, bannerText, cardGroup);
            revealView.ConfigureEffects(flash, burst, rays, particles, art.Glow, art.Ember);
            return transition;
        }

        // ------------------------------------------------------------------ Profile

        private static FurnaceMenuTransition BuildProfile(RectTransform canvas, RectTransform views, FurnaceMenuArt art, FurnaceRaceCatalog catalog,
            FurnaceCharacterCommandRelay relay, out Button begin)
        {
            RectTransform panel = Stretch(CreateRect(canvas, "Profile Panel"));
            FurnaceMenuTransition transition = AddTransition(panel.gameObject, 0.35f, new Vector2(0f, -20f), 1f, false, false, 0f, false);

            TextMeshProUGUI banner = Text(panel, "Created Banner", string.Empty, 22f, Orange, TextAlignmentOptions.Center, new Vector2(0f, -34f),
                new Vector2(1400f, 30f), 10f);

            // Identity column.
            RectTransform identity = Place(CreateRect(panel, "Identity"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-610f, 20f),
                new Vector2(560f, 900f));
            RectTransform stage = Place(CreateRect(identity, "Portrait"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(400f, 400f));
            PortraitParts portrait = Portrait(stage, art, 400f);
            TextMeshProUGUI characterName = CreateText(identity, "Character Name", "SMITH", 60f, Cream, TextAlignmentOptions.Center, FontStyles.Bold, 4f,
                art.TitleMaterial);
            Place(characterName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -462f), new Vector2(560f, 72f));
            TextMeshProUGUI raceName = Text(identity, "Race Name", "RACE", 30f, Cream, TextAlignmentOptions.MidlineRight, new Vector2(-14f, -548f),
                new Vector2(260f, 40f), 6f, new Vector2(0.5f, 1f), new Vector2(1f, 1f));
            Image chip = CreateImage(identity, "Rarity Chip", art.Chamfer, Cyan, Image.Type.Sliced, 2.5f);
            Place(chip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(14f, -550f), new Vector2(190f, 36f));
            TextMeshProUGUI rarity = CreateText(chip.transform, "Label", "COMMON", 18f, Midnight, TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            Stretch(rarity.rectTransform);
            TextMeshProUGUI epithet = Text(identity, "Epithet", string.Empty, 22f, Alpha(Cream, 0.7f), TextAlignmentOptions.Center, new Vector2(0f, -602f),
                new Vector2(560f, 30f), 2f);
            epithet.fontStyle = FontStyles.Italic;
            TextMeshProUGUI since = Text(identity, "Since", string.Empty, 18f, Alpha(Teal, 1f), TextAlignmentOptions.Center, new Vector2(0f, -646f),
                new Vector2(560f, 26f), 8f);

            // Forge rank and experience toward the next rank.
            TextMeshProUGUI rankText = Text(identity, "Forge Rank", "FORGE RANK 1", 20f, Orange, TextAlignmentOptions.Center, new Vector2(0f, -684f),
                new Vector2(560f, 28f), 6f);
            Image track = CreateImage(identity, "Experience Track", null, Hex("0F1C22", 0.95f));
            Place(track.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -720f), new Vector2(420f, 10f));
            Image fill = CreateImage(track.transform, "Experience Fill", null, Orange);
            Place(fill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(420f, 10f));

            // Race description.
            TextMeshProUGUI lore = Wrapped(Text(identity, "Race Lore", string.Empty, 17f, Alpha(Cream, 0.75f), TextAlignmentOptions.Top,
                new Vector2(0f, -744f), new Vector2(520f, 84f), 0f));
            lore.enableAutoSizing = true;
            lore.fontSizeMin = 13f;
            lore.fontSizeMax = 17f;

            // Forge record.
            RectTransform record = Section(panel, art, "Forge Record", "FORGE RECORD", new Vector2(300f, 360f), new Vector2(1160f, 190f), Cyan);
            string[] labels = { "SHIFTS", "WEAPONS FORGED", "BEST QUALITY", "BEST SCORE", "HIGHEST COMBO", "WORKPIECES" };
            TMP_Text[] values = new TMP_Text[labels.Length];
            for (int index = 0; index < labels.Length; index++)
            {
                RectTransform tile = CreatePanel(record, "Stat " + labels[index], art, Hex("2A3F46"), Hex("0F1C22", 0.95f), 2f);
                Place(tile, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f + index * 188f, 22f), new Vector2(176f, 104f));
                values[index] = Text(tile, "Value", "0", 34f, Cream, TextAlignmentOptions.Center, new Vector2(0f, -16f), new Vector2(170f, 44f), 2f);
                values[index].enableAutoSizing = true;
                values[index].fontSizeMin = 18f;
                values[index].fontSizeMax = 34f;
                Text(tile, "Label", labels[index], 14f, Alpha(Teal, 1f), TextAlignmentOptions.Center, new Vector2(0f, -68f), new Vector2(170f, 22f), 4f);
            }

            // Equipment.
            RectTransform equipment = Section(panel, art, "Equipment", "EQUIPMENT", new Vector2(-80f, 50f), new Vector2(400f, 340f), Orange);
            TMP_Text weapon = EquipmentRow(equipment, art, "WEAPON", -78f);
            TMP_Text hammer = EquipmentRow(equipment, art, "HAMMER", -186f);

            // Race passive.
            RectTransform passive = Section(panel, art, "Race Passive", "RACE PASSIVE", new Vector2(510f, 50f), new Vector2(740f, 340f), Orange);
            TextMeshProUGUI passiveName = Text(passive, "Passive Name", string.Empty, 28f, Cream, TextAlignmentOptions.MidlineLeft, new Vector2(28f, -70f),
                new Vector2(680f, 36f), 2f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            TextMeshProUGUI passiveText = Wrapped(Text(passive, "Passive Text", string.Empty, 19f, Alpha(Cream, 0.85f), TextAlignmentOptions.TopLeft,
                new Vector2(28f, -110f), new Vector2(680f, 60f), 0f, new Vector2(0f, 1f), new Vector2(0f, 1f)));
            TextMeshProUGUI bonuses = Wrapped(Text(passive, "Bonuses", string.Empty, 18f, FurnaceRaceText.BonusColor, TextAlignmentOptions.TopLeft,
                new Vector2(28f, -180f), new Vector2(330f, 150f), 0f, new Vector2(0f, 1f), new Vector2(0f, 1f)));
            TextMeshProUGUI drawbacks = Wrapped(Text(passive, "Drawbacks", string.Empty, 18f, FurnaceRaceText.DrawbackColor, TextAlignmentOptions.TopLeft,
                new Vector2(378f, -180f), new Vector2(330f, 150f), 0f, new Vector2(0f, 1f), new Vector2(0f, 1f)));

            // Character slots.
            TextMeshProUGUI summary = Text(panel, "Slot Summary", string.Empty, 18f, Alpha(Cyan, 0.95f), TextAlignmentOptions.MidlineLeft,
                new Vector2(-280f, -164f), new Vector2(1160f, 26f), 10f, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f));
            int slotCount = 3;
            Image[] plates = new Image[slotCount];
            TMP_Text[] titles = new TMP_Text[slotCount];
            TMP_Text[] details = new TMP_Text[slotCount];
            Image[] thumbs = new Image[slotCount];
            GameObject[] locks = new GameObject[slotCount];
            Button[] buttons = new Button[slotCount];
            for (int index = 0; index < slotCount; index++)
                SlotCard(panel, art, relay, index, new Vector2(-95f + index * 395f, -260f), out plates[index], out titles[index], out details[index],
                    out thumbs[index], out locks[index], out buttons[index]);

            // Actions.
            begin = CreateButton(panel, "Begin Shift Button", "BEGIN SHIFT", art, CenteredStyle(Primary, 38f), new Vector2(440f, 92f), out FurnaceButtonFeedback beginFeedback);
            beginFeedback.SetClickCue(false, FurnaceUiCue.Ignite);
            Place((RectTransform)begin.transform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(880f, -420f), new Vector2(440f, 92f));
            Button menu = CreateButton(panel, "Main Menu Button", "MAIN MENU", art, CenteredStyle(Secondary, 26f), new Vector2(280f, 72f),
                out FurnaceButtonFeedback menuFeedback);
            menuFeedback.SetClickCue(false, FurnaceUiCue.Back);
            Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(410f, -420f), new Vector2(280f, 72f));
            UnityEventTools.AddPersistentListener(begin.onClick, relay.ContinueToForge);
            UnityEventTools.AddPersistentListener(menu.onClick, relay.BackToMenu);
            Text(panel, "Hints", "ARROWS  NAVIGATE    ·    ENTER  SELECT    ·    ESC  MAIN MENU", 16f, Alpha(Cream, 0.45f), TextAlignmentOptions.MidlineLeft,
                new Vector2(-900f, -420f), new Vector2(800f, 26f), 4f, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f));

            RectTransform viewObject = Stretch(CreateRect(views, "Profile View"));
            FurnaceRaceDetailsView raceView = viewObject.gameObject.AddComponent<FurnaceRaceDetailsView>();
            raceView.ConfigurePortrait(catalog, portrait.Portrait, portrait.Frame, portrait.Light, portrait.Aura);
            raceView.ConfigureText(raceName, epithet, chip, rarity, lore, passiveName, passiveText, bonuses, drawbacks);
            FurnaceProfileView profileView = viewObject.gameObject.AddComponent<FurnaceProfileView>();
            profileView.Configure(raceView, characterName, since, banner, weapon, hammer, values);
            profileView.ConfigureSlots(plates, titles, details, thumbs, locks, buttons, summary);
            profileView.ConfigureProgression(rankText, fill);
            return transition;
        }

        private static void SlotCard(RectTransform panel, FurnaceMenuArt art, FurnaceCharacterCommandRelay relay, int index, Vector2 position,
            out Image plate, out TMP_Text title, out TMP_Text detail, out Image thumb, out GameObject lockIcon, out Button button)
        {
            RectTransform root = Place(CreateRect(panel, "Slot " + (index + 1)), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position,
                new Vector2(370f, 140f));
            Image frame = CreateImage(root, "Frame", art.Chamfer, Hex("3C5359"), Image.Type.Sliced, 1f);
            Stretch(frame.rectTransform);
            plate = CreateImage(root, "Plate", art.Chamfer, Hex("15242B"), Image.Type.Sliced, 1f);
            Stretch(plate.rectTransform, 3f, 3f, 3f, 3f);
            plate.raycastTarget = true;
            button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("9FF2FF");
            colors.selectedColor = Hex("9FF2FF");
            colors.pressedColor = Hex("6FAFBF");
            colors.disabledColor = Color.white;
            button.colors = colors;
            UnityEventTools.AddIntPersistentListener(button.onClick, relay.SelectSlot, index);

            Image well = CreateImage(root, "Portrait Well", art.Chamfer, Hex("0B1418"), Image.Type.Sliced, 2f);
            Place(well.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(108f, 108f));
            thumb = CreateImage(well.transform, "Thumb", null, Color.white);
            Stretch(thumb.rectTransform, 4f, 4f, 4f, 4f);
            thumb.preserveAspect = true;

            Text(root, "Index", "SLOT " + (index + 1), 14f, Alpha(Teal, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(140f, -22f), new Vector2(220f, 20f), 8f,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            title = Text(root, "Title", "EMPTY", 26f, Cream, TextAlignmentOptions.MidlineLeft, new Vector2(140f, -56f), new Vector2(220f, 34f), 2f,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            ((TextMeshProUGUI)title).enableAutoSizing = true;
            ((TextMeshProUGUI)title).fontSizeMin = 16f;
            ((TextMeshProUGUI)title).fontSizeMax = 26f;
            detail = Text(root, "Detail", string.Empty, 14f, Alpha(Cream, 0.65f), TextAlignmentOptions.MidlineLeft, new Vector2(140f, -96f), new Vector2(220f, 22f),
                3f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            ((TextMeshProUGUI)detail).enableAutoSizing = true;
            ((TextMeshProUGUI)detail).fontSizeMin = 10f;
            ((TextMeshProUGUI)detail).fontSizeMax = 14f;

            // A padlock drawn from a ring (shackle) and a block (body), centred on the portrait well.
            RectTransform padlock = Place(CreateRect(well.transform, "Lock"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 70f));
            Image shackle = CreateImage(padlock, "Shackle", art.Ring, Alpha(Cream, 0.6f));
            Place(shackle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(40f, 44f));
            Image body = CreateImage(padlock, "Body", art.Chamfer, Alpha(Cream, 0.7f), Image.Type.Sliced, 2f);
            Place(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(56f, 42f));
            lockIcon = padlock.gameObject;
            lockIcon.SetActive(false);
        }

        private static TMP_Text EquipmentRow(RectTransform section, FurnaceMenuArt art, string label, float y)
        {
            RectTransform row = CreatePanel(section, label + " Row", art, Hex("2A3F46"), Hex("0F1C22", 0.95f), 2f);
            Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(352f, 92f));
            Text(row, "Label", label, 14f, Alpha(Teal, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(20f, -22f), new Vector2(300f, 20f), 8f,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            TextMeshProUGUI value = Text(row, "Value", string.Empty, 26f, Cream, TextAlignmentOptions.MidlineLeft, new Vector2(20f, -56f), new Vector2(320f, 34f),
                2f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            value.enableAutoSizing = true;
            value.fontSizeMin = 16f;
            value.fontSizeMax = 26f;
            return value;
        }

        private static RectTransform Section(RectTransform parent, FurnaceMenuArt art, string name, string kicker, Vector2 position, Vector2 size, Color accent)
        {
            RectTransform section = CreatePanel(parent, name, art, Slate, Hex("15242B", 0.95f), 3f);
            Place(section, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            AddRivets(section, art, Alpha(Cream, 0.45f), 14f, 10f);
            Text(section, "Kicker", kicker, 16f, accent, TextAlignmentOptions.MidlineLeft, new Vector2(28f, -26f), new Vector2(size.x - 56f, 22f), 12f,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            return section;
        }

        // ------------------------------------------------------------------ Shared parts

        private struct PortraitParts
        {
            public Image Portrait;
            public Image Frame;
            public Image Light;
            public FurnacePortraitAura Aura;
        }

        private static PortraitParts Portrait(RectTransform stage, FurnaceMenuArt art, float size)
        {
            Image light = CreateImage(stage, "Back Light", art.Glow, Alpha(Orange, 0.4f));
            Place(light.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.9f, size * 1.9f));
            Image well = CreateImage(stage, "Well", art.Chamfer, Hex("0B1418"), Image.Type.Sliced, 1f);
            Stretch(well.rectTransform, size * 0.06f, size * 0.06f, size * 0.06f, size * 0.06f);
            Image portrait = CreateImage(stage, "Portrait", null, Color.white);
            Stretch(portrait.rectTransform, size * 0.08f, size * 0.08f, size * 0.08f, size * 0.08f);
            portrait.preserveAspect = true;
            RectTransform auraRect = Stretch(CreateRect(stage, "Aura"));
            FurnacePortraitAura aura = auraRect.gameObject.AddComponent<FurnacePortraitAura>();
            aura.Configure(art.Ember, 22, new Vector2(size * 1.05f, size * 1.05f));
            Image frame = CreateImage(stage, "Frame", null, Color.white);
            Stretch(frame.rectTransform);
            return new PortraitParts { Portrait = portrait, Frame = frame, Light = light, Aura = aura };
        }

        private struct RaceTextParts
        {
            public TMP_Text Name;
            public TMP_Text Epithet;
            public Image Chip;
            public TMP_Text Rarity;
            public TMP_Text Lore;
            public TMP_Text PassiveName;
            public TMP_Text PassiveText;
            public TMP_Text Bonuses;
            public TMP_Text Drawbacks;
        }

        private static RaceTextParts RaceText(RectTransform card, FurnaceMenuArt art, bool withLore)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            RaceTextParts parts = new RaceTextParts();
            Image chip = CreateImage(card, "Rarity Chip", art.Chamfer, Cyan, Image.Type.Sliced, 2.5f);
            Place(chip.rectTransform, topLeft, topLeft, new Vector2(52f, -44f), new Vector2(200f, 36f));
            parts.Chip = chip;
            parts.Rarity = CreateText(chip.transform, "Label", "COMMON", 18f, Midnight, TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            Stretch(parts.Rarity.rectTransform);
            TextMeshProUGUI name = CreateText(card, "Race Name", "RACE", 60f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 4f, art.TitleMaterial);
            Place(name.rectTransform, topLeft, topLeft, new Vector2(50f, -92f), new Vector2(720f, 72f));
            parts.Name = name;
            TextMeshProUGUI epithet = Text(card, "Epithet", string.Empty, 22f, Alpha(Cream, 0.7f), TextAlignmentOptions.MidlineLeft, new Vector2(52f, -166f),
                new Vector2(720f, 30f), 2f, topLeft, topLeft);
            epithet.fontStyle = FontStyles.Italic;
            parts.Epithet = epithet;
            RectTransform stripes = CreateStripes(card, art, Alpha(Orange, 0.3f), 26f, Vector2.zero);
            Place(stripes, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(716f, 8f));

            float y = -236f;
            if (withLore)
            {
                parts.Lore = Wrapped(Text(card, "Lore", string.Empty, 19f, Alpha(Cream, 0.8f), TextAlignmentOptions.TopLeft, new Vector2(52f, y),
                    new Vector2(716f, 100f), 0f, topLeft, topLeft));
                y -= 116f;
            }

            Text(card, "Passive Kicker", "RACE PASSIVE", 16f, Orange, TextAlignmentOptions.MidlineLeft, new Vector2(52f, y), new Vector2(716f, 22f), 12f,
                topLeft, topLeft);
            parts.PassiveName = Text(card, "Passive Name", string.Empty, 28f, Cream, TextAlignmentOptions.MidlineLeft, new Vector2(52f, y - 28f),
                new Vector2(716f, 36f), 2f, topLeft, topLeft);
            parts.PassiveText = Wrapped(Text(card, "Passive Text", string.Empty, 19f, Alpha(Cream, 0.85f), TextAlignmentOptions.TopLeft,
                new Vector2(52f, y - 70f), new Vector2(716f, 60f), 0f, topLeft, topLeft));
            parts.Bonuses = Wrapped(Text(card, "Bonuses", string.Empty, 18f, FurnaceRaceText.BonusColor, TextAlignmentOptions.TopLeft,
                new Vector2(52f, y - 140f), new Vector2(350f, 170f), 0f, topLeft, topLeft));
            parts.Drawbacks = Wrapped(Text(card, "Drawbacks", string.Empty, 18f, FurnaceRaceText.DrawbackColor, TextAlignmentOptions.TopLeft,
                new Vector2(418f, y - 140f), new Vector2(350f, 170f), 0f, topLeft, topLeft));
            return parts;
        }

        private static TMP_InputField NameField(RectTransform parent, FurnaceMenuArt art)
        {
            RectTransform root = CreateRect(parent, "Name Field");
            Image background = root.gameObject.AddComponent<Image>();
            background.sprite = art.Chamfer;
            background.type = Image.Type.Sliced;
            background.color = Hex("0B1418");
            RectTransform area = Stretch(CreateRect(root, "Text Area"), 20f, 6f, 20f, 6f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = CreateText(area, "Placeholder", "Apprentice", 28f, Alpha(Cream, 0.35f), TextAlignmentOptions.MidlineLeft,
                FontStyles.Italic, 1f);
            Stretch(placeholder.rectTransform);
            TextMeshProUGUI text = CreateText(area, "Text", string.Empty, 28f, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 1f);
            Stretch(text.rectTransform);

            TMP_InputField field = root.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = 16;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.caretColor = Orange;
            field.customCaretColor = true;
            field.selectionColor = Alpha(Orange, 0.35f);
            field.fontAsset = TMP_Settings.defaultFontAsset;
            field.pointSize = 28f;
            ColorBlock colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("CFE8EC");
            colors.selectedColor = Hex("CFE8EC");
            field.colors = colors;
            return field;
        }

        private static ButtonStyle CenteredStyle(ButtonStyle style, float size)
        {
            style.Centered = true;
            style.LabelSize = size;
            return style;
        }

        private static TextMeshProUGUI Wrapped(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.fontStyle = FontStyles.Normal;
            text.lineSpacing = 4f;
            return text;
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment,
            Vector2 position, Vector2 rectSize, float spacing)
        {
            return Text(parent, name, value, size, color, alignment, position, rectSize, spacing, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment,
            Vector2 position, Vector2 rectSize, float spacing, Vector2 anchor)
        {
            return Text(parent, name, value, size, color, alignment, position, rectSize, spacing, anchor, anchor);
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment,
            Vector2 position, Vector2 rectSize, float spacing, Vector2 anchor, Vector2 pivot)
        {
            TextMeshProUGUI text = CreateText(parent, name, value, size, color, alignment, FontStyles.Bold, spacing);
            Place(text.rectTransform, anchor, pivot, position, rectSize);
            return text;
        }
    }
}
#endif
