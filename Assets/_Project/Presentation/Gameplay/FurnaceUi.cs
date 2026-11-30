using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Runtime uGUI building blocks and the shared visual vocabulary of the gameplay HUD: grade colors,
    /// easing, and the forged-panel style. Kept in one place so every HUD piece reads as one family.
    /// </summary>
    internal static class FurnaceUi
    {
        /// <summary>Near-black outline used around every interactive or HUD element.</summary>
        public static readonly Color Outline = new Color32(0x0B, 0x15, 0x19, 0xFF);
        /// <summary>Deep panel surface.</summary>
        public static readonly Color Surface = new Color32(0x15, 0x24, 0x2A, 0xF2);
        /// <summary>Raised panel surface.</summary>
        public static readonly Color SurfaceRaised = new Color32(0x1D, 0x30, 0x39, 0xFF);
        /// <summary>Recessed slot color for empty states.</summary>
        public static readonly Color Slot = new Color32(0x0F, 0x1C, 0x21, 0xFF);
        /// <summary>Dim label color.</summary>
        public static readonly Color Caption = new Color32(0x8A, 0xA3, 0x9F, 0xFF);

        private static Sprite _white;

        /// <summary>Gets a 1×1 white sprite for flat fills.</summary>
        public static Sprite White
        {
            get
            {
                if (_white == null)
                {
                    _white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
                    _white.hideFlags = HideFlags.HideAndDontSave;
                }

                return _white;
            }
        }

        /// <summary>Returns the color for a grade.</summary>
        /// <param name="grade">Grade to color.</param>
        /// <returns>Cyan for Perfect, orange for Good, coral for Miss, slate otherwise.</returns>
        public static Color GradeColor(FurnaceRhythmGrade grade)
        {
            switch (grade)
            {
                case FurnaceRhythmGrade.Perfect: return FurnaceRhythmPalette.ElectricCyan;
                case FurnaceRhythmGrade.Good: return FurnaceRhythmPalette.SafetyOrange;
                case FurnaceRhythmGrade.Miss: return FurnaceRhythmPalette.FactoryCoral;
                default: return FurnaceRhythmPalette.SlateMachinery;
            }
        }

        /// <summary>Returns the display name of a grade.</summary>
        /// <param name="grade">Grade to name.</param>
        /// <returns>The uppercase name, or a dash for no grade.</returns>
        public static string GradeName(FurnaceRhythmGrade grade)
        {
            switch (grade)
            {
                case FurnaceRhythmGrade.Perfect: return "PERFECT";
                case FurnaceRhythmGrade.Good: return "GOOD";
                case FurnaceRhythmGrade.Miss: return "MISS";
                default: return "—";
            }
        }

        /// <summary>Returns the accent of a forging phase.</summary>
        /// <param name="phase">0 Heat, 1 Hammer, 2 Quench.</param>
        /// <returns>Orange, cream, or cyan.</returns>
        public static Color PhaseColor(int phase)
        {
            switch (phase)
            {
                case 0: return FurnaceRhythmPalette.SafetyOrange;
                case 1: return FurnaceRhythmPalette.IndustrialCream;
                default: return FurnaceRhythmPalette.ElectricCyan;
            }
        }

        /// <summary>Returns the color that represents a workpiece quality label.</summary>
        /// <param name="miss">Misses on the workpiece.</param>
        /// <param name="perfect">Perfects on the workpiece.</param>
        /// <returns>Coral when reworked, cyan for a masterwork, orange otherwise.</returns>
        public static Color QualityColor(int miss, int perfect)
        {
            return miss > 0 ? FurnaceRhythmPalette.FactoryCoral : perfect >= 3 ? FurnaceRhythmPalette.ElectricCyan : FurnaceRhythmPalette.SafetyOrange;
        }

        /// <summary>Returns a color with a new alpha.</summary>
        /// <param name="color">Source color.</param>
        /// <param name="alpha">New alpha.</param>
        /// <returns>The adjusted color.</returns>
        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Cubic ease-out.</summary>
        /// <param name="t">Progress from zero to one.</param>
        /// <returns>Eased progress.</returns>
        public static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        /// <summary>Back ease-out with a small overshoot, used sparingly for pops.</summary>
        /// <param name="t">Progress from zero to one.</param>
        /// <param name="overshoot">Overshoot strength; 1.70158 is the classic value.</param>
        /// <returns>Eased progress.</returns>
        public static float EaseOutBack(float t, float overshoot = 1.4f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        /// <summary>Creates an empty rect.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <returns>The new rect.</returns>
        public static RectTransform Rect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Creates a non-raycast image.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="sprite">Sprite, or null for a flat fill.</param>
        /// <param name="color">Tint.</param>
        /// <param name="sliced">True to 9-slice the sprite.</param>
        /// <param name="pixelsPerUnitMultiplier">9-slice border scale.</param>
        /// <returns>The image.</returns>
        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false,
            float pixelsPerUnitMultiplier = 1f)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite != null ? sprite : White;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            }

            return image;
        }

        /// <summary>Creates a non-raycast text label.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="value">Initial text.</param>
        /// <param name="size">Font size.</param>
        /// <param name="color">Text color.</param>
        /// <param name="alignment">Alignment.</param>
        /// <param name="material">Optional shared font material, for example the drop-shadow title material.</param>
        /// <returns>The label.</returns>
        public static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, Material material = null)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            if (material != null)
                text.fontSharedMaterial = material;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.text = value;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Anchors a rect at a point with a fixed size.</summary>
        /// <param name="rect">Rect to place.</param>
        /// <param name="anchor">Anchor in the parent.</param>
        /// <param name="pivot">Pivot of the rect.</param>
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

        /// <summary>Centers a rect on its parent's center.</summary>
        /// <param name="rect">Rect to place.</param>
        /// <param name="position">Offset from the parent center.</param>
        /// <param name="size">Size.</param>
        /// <returns>The same rect.</returns>
        public static RectTransform Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            return Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        }

        /// <summary>Stretches a rect over its parent with optional insets.</summary>
        /// <param name="rect">Rect to stretch.</param>
        /// <param name="inset">Inset on every side.</param>
        /// <returns>The same rect.</returns>
        public static RectTransform Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        /// <summary>
        /// Creates a forged panel: a dark outline, a chamfered metal surface and an optional brushed-grain layer.
        /// The returned rect is the outer frame; children usually go under <paramref name="surface"/>.
        /// </summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="name">Object name.</param>
        /// <param name="art">Sprite source.</param>
        /// <param name="surfaceColor">Fill color of the surface.</param>
        /// <param name="surface">The inner surface image.</param>
        /// <param name="grain">True to add a subtle brushed-metal layer.</param>
        /// <returns>The outer frame rect.</returns>
        public static RectTransform Panel(Transform parent, string name, FurnaceRhythmArtSource art, Color surfaceColor, out Image surface,
            bool grain = true)
        {
            Image frame = Image(parent, name, art.Chamfer, Outline, true, 1.6f);
            surface = Image(frame.transform, "Surface", art.Chamfer, surfaceColor, true, 1.8f);
            Stretch(surface.rectTransform, 3f);
            if (grain && art.Grain != null)
            {
                Image grainImage = Image(surface.transform, "Grain", art.Grain, new Color(1f, 1f, 1f, 0.035f));
                grainImage.type = UnityEngine.UI.Image.Type.Tiled;
                grainImage.pixelsPerUnitMultiplier = 1.5f;
                Stretch(grainImage.rectTransform, 4f);
            }

            return frame.rectTransform;
        }
    }
}
