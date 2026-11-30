#if UNITY_EDITOR
using FurnaceRhythm.Events;
using FurnaceRhythm.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>Editor helpers that create the front-end's uGUI building blocks in a consistent style.</summary>
    public static class FurnaceMenuUiFactory
    {
        /// <summary>Gets a deep panel surface color.</summary>
        public static readonly Color PanelSurface = Hex("16262D");
        /// <summary>Gets the resting color of secondary buttons.</summary>
        public static readonly Color ButtonRest = Hex("203540");
        /// <summary>Gets the highlighted color of secondary buttons.</summary>
        public static readonly Color ButtonHot = Hex("2D4B57");

        /// <summary>Parses a hex color.</summary>
        /// <param name="hex">Six or eight hex digits without '#'.</param>
        /// <param name="alpha">Alpha applied when the hex has none.</param>
        /// <returns>The color.</returns>
        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            if (hex.Length == 6)
                color.a = alpha;
            return color;
        }

        /// <summary>Returns a color with a new alpha.</summary>
        /// <param name="color">Source color.</param>
        /// <param name="alpha">New alpha.</param>
        /// <returns>The adjusted color.</returns>
        public static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Creates an empty rect.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <returns>The new rect.</returns>
        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = LayerMask.NameToLayer("UI");
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Anchors a rect at a point with a fixed size.</summary>
        /// <param name="rect">Rect to place.</param>
        /// <param name="anchor">Anchor in the parent (0..1).</param>
        /// <param name="pivot">Pivot of the rect (0..1).</param>
        /// <param name="position">Offset from the anchor.</param>
        /// <param name="size">Size.</param>
        /// <returns>The same rect.</returns>
        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Stretches a rect over its parent with optional insets.</summary>
        /// <param name="rect">Rect to stretch.</param>
        /// <param name="left">Left inset.</param>
        /// <param name="bottom">Bottom inset.</param>
        /// <param name="right">Right inset.</param>
        /// <param name="top">Top inset.</param>
        /// <returns>The same rect.</returns>
        public static RectTransform Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Creates a non-interactive image.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="sprite">Sprite, or null for a flat color.</param>
        /// <param name="color">Tint.</param>
        /// <param name="type">Image draw type.</param>
        /// <param name="pixelsPerUnitMultiplier">Scale for sliced borders and tiles.</param>
        /// <returns>The image.</returns>
        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, Image.Type type = UnityEngine.UI.Image.Type.Simple,
            float pixelsPerUnitMultiplier = 1f)
        {
            RectTransform rect = CreateRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Creates a TextMeshPro label.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="value">Text.</param>
        /// <param name="size">Font size.</param>
        /// <param name="color">Color.</param>
        /// <param name="alignment">Alignment.</param>
        /// <param name="style">Font style.</param>
        /// <param name="spacing">Character spacing.</param>
        /// <param name="material">Optional material preset.</param>
        /// <returns>The label.</returns>
        public static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, Color color,
            TextAlignmentOptions alignment, FontStyles style = FontStyles.Bold, float spacing = 0f, Material material = null)
        {
            RectTransform rect = CreateRect(parent, name);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            if (material != null)
                text.fontSharedMaterial = material;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.characterSpacing = spacing;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Creates a two-layer industrial panel: a light frame and an inset surface.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="art">Shared art.</param>
        /// <param name="frame">Frame color.</param>
        /// <param name="surface">Surface color.</param>
        /// <param name="inset">Frame thickness.</param>
        /// <returns>The panel root (the frame); content goes under the surface.</returns>
        public static RectTransform CreatePanel(Transform parent, string name, FurnaceMenuArt art, Color frame, Color surface, float inset = 3f)
        {
            Image frameImage = CreateImage(parent, name, art.Chamfer, frame, UnityEngine.UI.Image.Type.Sliced, 1f);
            Image surfaceImage = CreateImage(frameImage.transform, "Surface", art.Chamfer, surface, UnityEngine.UI.Image.Type.Sliced, 1f);
            Stretch(surfaceImage.rectTransform, inset, inset, inset, inset);
            Image grain = CreateImage(surfaceImage.transform, "Forged Grain", art.Grain, Alpha(Color.white, 0.035f), UnityEngine.UI.Image.Type.Tiled, 1.6f);
            Stretch(grain.rectTransform, 6f, 6f, 6f, 6f);
            return frameImage.rectTransform;
        }

        /// <summary>Adds rivets to the four corners of a rect.</summary>
        /// <param name="parent">Rect to decorate.</param>
        /// <param name="art">Shared art.</param>
        /// <param name="color">Rivet tint.</param>
        /// <param name="inset">Distance from each corner.</param>
        /// <param name="size">Rivet size.</param>
        public static void AddRivets(RectTransform parent, FurnaceMenuArt art, Color color, float inset, float size)
        {
            Vector2[] corners = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            foreach (Vector2 corner in corners)
            {
                Image rivet = CreateImage(parent, "Rivet", art.Rivet, color);
                Vector2 offset = new Vector2(corner.x < 0.5f ? inset : -inset, corner.y < 0.5f ? inset : -inset);
                Place(rivet.rectTransform, corner, new Vector2(0.5f, 0.5f), offset, new Vector2(size, size));
            }
        }

        /// <summary>Creates a tiling hazard-stripe strip.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="art">Shared art.</param>
        /// <param name="color">Stripe tint.</param>
        /// <param name="tile">Reference pixels per repeat.</param>
        /// <param name="scroll">Scroll speed in repeats per second.</param>
        /// <returns>The strip's rect.</returns>
        public static RectTransform CreateStripes(Transform parent, FurnaceMenuArt art, Color color, float tile, Vector2 scroll)
        {
            RectTransform rect = CreateRect(parent, "Hazard Stripes");
            RawImage raw = rect.gameObject.AddComponent<RawImage>();
            raw.texture = art.Stripes;
            raw.color = color;
            raw.raycastTarget = false;
            FurnaceUvScroll uvScroll = rect.gameObject.AddComponent<FurnaceUvScroll>();
            uvScroll.Configure(scroll, tile);
            return rect;
        }

        /// <summary>Adds a fade transition to an object.</summary>
        /// <param name="target">Object to animate.</param>
        /// <param name="seconds">Duration.</param>
        /// <param name="offset">Offset while hidden.</param>
        /// <param name="scale">Scale while hidden.</param>
        /// <param name="visibleAtStart">Whether it begins visible.</param>
        /// <param name="revealOnStart">Whether it reveals itself on start.</param>
        /// <param name="delay">Reveal delay.</param>
        /// <param name="concealOnStart">Whether it begins visible and hides on start.</param>
        /// <returns>The transition.</returns>
        public static FurnaceMenuTransition AddTransition(GameObject target, float seconds, Vector2 offset, float scale,
            bool visibleAtStart, bool revealOnStart, float delay, bool concealOnStart)
        {
            if (target.GetComponent<CanvasGroup>() == null)
                target.AddComponent<CanvasGroup>();
            FurnaceMenuTransition transition = target.AddComponent<FurnaceMenuTransition>();
            transition.Configure(seconds, offset, scale, visibleAtStart, revealOnStart, delay, concealOnStart);
            return transition;
        }

        /// <summary>Describes a menu button's look.</summary>
        public struct ButtonStyle
        {
            /// <summary>Gets or sets the resting fill.</summary>
            public Color Rest;
            /// <summary>Gets or sets the hovered/focused fill.</summary>
            public Color Hot;
            /// <summary>Gets or sets the pressed fill.</summary>
            public Color Pressed;
            /// <summary>Gets or sets the label color at rest.</summary>
            public Color Label;
            /// <summary>Gets or sets the label color when highlighted.</summary>
            public Color LabelHot;
            /// <summary>Gets or sets the accent bar and glow color.</summary>
            public Color Accent;
            /// <summary>Gets or sets the label size.</summary>
            public float LabelSize;
            /// <summary>Gets or sets whether the label is centered (otherwise left-aligned).</summary>
            public bool Centered;
        }

        /// <summary>Gets the style for secondary buttons.</summary>
        public static ButtonStyle Secondary => new ButtonStyle
        {
            Rest = ButtonRest,
            Hot = ButtonHot,
            Pressed = Hex("172830"),
            Label = FurnaceRhythmPalette.IndustrialCream,
            LabelHot = Color.white,
            Accent = FurnaceRhythmPalette.ElectricCyan,
            LabelSize = 32f,
        };

        /// <summary>Gets the style for the primary heat-orange button.</summary>
        public static ButtonStyle Primary => new ButtonStyle
        {
            Rest = FurnaceRhythmPalette.SafetyOrange,
            Hot = Hex("F6BC72"),
            Pressed = Hex("C4853C"),
            Label = FurnaceRhythmPalette.MidnightIndustrial,
            LabelHot = Hex("0E1A20"),
            Accent = FurnaceRhythmPalette.IndustrialCream,
            LabelSize = 44f,
        };

        /// <summary>Creates a styled button with forge feedback.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="label">Label text.</param>
        /// <param name="art">Shared art.</param>
        /// <param name="style">Visual style.</param>
        /// <param name="size">Size (used when not under a layout group).</param>
        /// <param name="feedback">The created feedback component.</param>
        /// <returns>The button.</returns>
        public static Button CreateButton(Transform parent, string name, string label, FurnaceMenuArt art, ButtonStyle style, Vector2 size,
            out FurnaceButtonFeedback feedback)
        {
            RectTransform root = CreateRect(parent, name);
            root.sizeDelta = size;

            Image glow = CreateImage(root, "Glow", art.Glow, Alpha(style.Accent, 0f), UnityEngine.UI.Image.Type.Simple);
            Stretch(glow.rectTransform, -60f, -40f, -60f, -40f);

            // Everything visible lives under Content so the whole plate slides and scales on highlight,
            // while the root keeps a fixed rect for layout. The glow stays outside, behind the plate.
            RectTransform content = Stretch(CreateRect(root, "Content"));
            Image background = CreateImage(content, "Body", art.Chamfer, Color.white, UnityEngine.UI.Image.Type.Sliced, 1f);
            Stretch(background.rectTransform);
            background.raycastTarget = true;

            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = style.Rest;
            colors.highlightedColor = style.Hot;
            colors.selectedColor = style.Hot;
            colors.pressedColor = style.Pressed;
            colors.disabledColor = Alpha(Color.Lerp(style.Rest, FurnaceRhythmPalette.MidnightIndustrial, 0.6f), 0.7f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Image grain = CreateImage(content, "Forged Grain", art.Grain, Alpha(Color.white, 0.05f), UnityEngine.UI.Image.Type.Tiled, 1.6f);
            Stretch(grain.rectTransform, 4f, 4f, 4f, 4f);

            TextMeshProUGUI text = CreateText(content, "Label", label, style.LabelSize, style.Label,
                style.Centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 4f);
            Stretch(text.rectTransform, style.Centered ? 0f : 34f, 0f, 0f, 0f);

            Image accent = CreateImage(content, "Accent", art.Rounded, style.Accent, UnityEngine.UI.Image.Type.Sliced, 4f);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.offsetMin = new Vector2(6f, 11f);
            accent.rectTransform.offsetMax = new Vector2(6f, -11f);

            feedback = root.gameObject.AddComponent<FurnaceButtonFeedback>();
            feedback.Configure(button, content, accent.rectTransform, glow, text, style.Label, style.LabelHot);
            return button;
        }

        /// <summary>Creates a compact square button for steppers and close actions.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="glyph">Short label.</param>
        /// <param name="art">Shared art.</param>
        /// <param name="size">Button size.</param>
        /// <param name="cue">Cue played on click.</param>
        /// <returns>The button.</returns>
        public static Button CreateSmallButton(Transform parent, string name, string glyph, FurnaceMenuArt art, Vector2 size, FurnaceUiCue cue)
        {
            ButtonStyle style = Secondary;
            style.LabelSize = 30f;
            style.Centered = true;
            Button button = CreateButton(parent, name, glyph, art, style, size, out FurnaceButtonFeedback feedback);
            feedback.SetMotion(0f, 0.06f);
            feedback.SetClickCue(true, cue);
            return button;
        }
    }
}
#endif
