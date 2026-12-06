using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// An on-screen forge action for mouse and touch. It reports on pointer down, not on click, so the press is timed
    /// when the finger lands; it is never keyboard-navigable, so it cannot steal focus from menus.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceForgeActionButton : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField, Range(0, 3)] private int action;

        /// <summary>Sets the action this button presses.</summary>
        /// <param name="forgeAction">Action index, 0 Heat to 3 Quench.</param>
        public void SetAction(int forgeAction)
        {
            action = Mathf.Clamp(forgeAction, 0, 3);
        }

        /// <summary>Raises the action press.</summary>
        /// <param name="eventData">Pointer data.</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            FurnaceForgeEventBus.PressActionButton(action);
        }
    }

    /// <summary>Shared look of the forge screens: action names and colors, rarity names and colors, buttons and the card face.</summary>
    internal static class FurnaceForgeLook
    {
        public static readonly string[] ActionNames = { "HEAT", "STRIKE", "TURN", "QUENCH" };
        public static readonly string[] RarityNames = { "COMMON", "UNCOMMON", "RARE", "EPIC", "LEGEND", "MYTHIC" };

        // Each action has its own color and its own glyph, so the phrase stays readable in grayscale and with sound off.
        public static readonly string[] ActionGlyphs = { "H", "S", "T", "Q" };

        public static Color ActionColor(int action)
        {
            switch (action)
            {
                case 0: return FurnaceRhythmPalette.SafetyOrange;
                case 1: return FurnaceRhythmPalette.IndustrialCream;
                case 2: return FurnaceRhythmPalette.MachineViolet;
                case 3: return FurnaceRhythmPalette.ElectricCyan;
                default: return FurnaceRhythmPalette.SlateMachinery;
            }
        }

        public static Color MarkColor(FurnaceForgeMark mark)
        {
            switch (mark)
            {
                case FurnaceForgeMark.Perfect: return FurnaceRhythmPalette.ElectricCyan;
                case FurnaceForgeMark.Good: return FurnaceRhythmPalette.SafetyOrange;
                case FurnaceForgeMark.Miss: return FurnaceRhythmPalette.FactoryCoral;
                case FurnaceForgeMark.WrongAction: return FurnaceRhythmPalette.MachineViolet;
                default: return FurnaceRhythmPalette.SlateMachinery;
            }
        }

        public static string MarkName(FurnaceForgeMark mark)
        {
            switch (mark)
            {
                case FurnaceForgeMark.Perfect: return "PERFECT";
                case FurnaceForgeMark.Good: return "GOOD";
                case FurnaceForgeMark.Miss: return "MISS";
                case FurnaceForgeMark.WrongAction: return "WRONG";
                default: return string.Empty;
            }
        }

        /// <summary>Parses a #RRGGBB color, or returns cream.</summary>
        /// <param name="hex">Color string.</param>
        /// <returns>The color.</returns>
        public static Color Tint(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : FurnaceRhythmPalette.IndustrialCream;
        }

        public static Color RarityColor(int rarity)
        {
            switch (rarity)
            {
                case 0: return FurnaceRhythmPalette.IndustrialCream;
                case 1: return FurnaceRhythmPalette.OxidizedTeal;
                case 2: return FurnaceRhythmPalette.ElectricCyan;
                case 3: return FurnaceRhythmPalette.MachineViolet;
                case 4: return FurnaceRhythmPalette.SafetyOrange;
                default: return FurnaceRhythmPalette.FactoryCoral;
            }
        }

        public static string RarityName(int rarity)
        {
            return rarity >= 0 && rarity < RarityNames.Length ? RarityNames[rarity] : "UNKNOWN";
        }

        /// <summary>Builds a chamfered button that raises a forge command.</summary>
        public static Button BuildButton(RectTransform parent, FurnaceRhythmArtSource art, string label, Color accent, Vector2 position, Vector2 size,
            FurnaceForgeCommand command, out TextMeshProUGUI text)
        {
            return BuildButton(parent, art, label, accent, position, size, () => FurnaceForgeEventBus.Request(command), out text);
        }

        /// <summary>Builds a chamfered button that runs an action when clicked.</summary>
        public static Button BuildButton(RectTransform parent, FurnaceRhythmArtSource art, string label, Color accent, Vector2 position, Vector2 size,
            System.Action onClick, out TextMeshProUGUI text)
        {
            Image frame = FurnaceUi.Image(parent, label + " Button", art.Chamfer, accent, true, 1.8f);
            frame.raycastTarget = true;
            FurnaceUi.Center(frame.rectTransform, position, size);
            Image surface = FurnaceUi.Image(frame.transform, "Surface", art.Chamfer, Color.white, true, 2f);
            FurnaceUi.Stretch(surface.rectTransform, 4f);
            text = FurnaceUi.Text(frame.transform, "Label", label, 22f, FurnaceRhythmPalette.IndustrialCream);
            text.characterSpacing = 5f;
            FurnaceUi.Stretch(text.rectTransform, 6f);

            Button button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color32(0x1D, 0x30, 0x39, 0xFF);
            colors.highlightedColor = new Color32(0x2D, 0x4B, 0x57, 0xFF);
            colors.selectedColor = new Color32(0x37, 0x5C, 0x69, 0xFF);
            colors.pressedColor = new Color32(0x14, 0x22, 0x29, 0xFF);
            colors.disabledColor = new Color32(0x16, 0x22, 0x28, 0xFF);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Builds a card face: rarity frame, procedural emblem, name and rarity line.</summary>
        public static FurnaceForgeCardFace BuildCard(RectTransform parent, FurnaceRhythmArtSource art, string name, Vector2 position, Vector2 size)
        {
            FurnaceForgeCardFace face = new FurnaceForgeCardFace();
            face.Frame = FurnaceUi.Image(parent, name, art.Chamfer, FurnaceRhythmPalette.IndustrialCream, true, 1.4f);
            FurnaceUi.Center(face.Frame.rectTransform, position, size);
            Image body = FurnaceUi.Image(face.Frame.transform, "Body", art.Chamfer, FurnaceUi.Surface, true, 1.6f);
            FurnaceUi.Stretch(body.rectTransform, Mathf.Max(4f, size.x * 0.025f));
            RectTransform emblem = FurnaceUi.Rect(body.transform, "Emblem");
            FurnaceUi.Place(emblem, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -size.y * 0.08f), new Vector2(size.x * 0.7f, size.x * 0.7f));
            face.Emblem = emblem;
            face.Glow = FurnaceUi.Image(emblem, "Glow", art.Glow, Color.clear);
            FurnaceUi.Stretch(face.Glow.rectTransform, -size.x * 0.2f);
            face.Rings = new Image[3];
            for (int index = 0; index < face.Rings.Length; index++)
            {
                face.Rings[index] = FurnaceUi.Image(emblem, "Ring " + index, art.Ring, Color.clear);
                FurnaceUi.Stretch(face.Rings[index].rectTransform, index * size.x * 0.08f);
            }

            face.Shards = new Image[6];
            for (int index = 0; index < face.Shards.Length; index++)
            {
                face.Shards[index] = FurnaceUi.Image(emblem, "Shard " + index, art.Chamfer, Color.clear, true, 4f);
                FurnaceUi.Center(face.Shards[index].rectTransform, Vector2.zero, new Vector2(size.x * 0.12f, size.x * 0.12f));
            }

            face.Core = FurnaceUi.Image(emblem, "Core", art.Rounded != null ? art.Rounded : art.Glow, Color.clear);
            FurnaceUi.Center(face.Core.rectTransform, Vector2.zero, new Vector2(size.x * 0.16f, size.x * 0.16f));

            float textSize = Mathf.Max(12f, size.x * 0.085f);
            face.Name = FurnaceUi.Text(body.transform, "Name", string.Empty, textSize, FurnaceRhythmPalette.IndustrialCream);
            face.Name.textWrappingMode = TextWrappingModes.Normal;
            FurnaceUi.Place(face.Name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, size.y * 0.13f),
                new Vector2(size.x * 0.9f, size.y * 0.2f));
            face.Rarity = FurnaceUi.Text(body.transform, "Rarity", string.Empty, textSize * 0.7f, FurnaceUi.Caption);
            face.Rarity.characterSpacing = 6f;
            FurnaceUi.Place(face.Rarity.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, size.y * 0.04f),
                new Vector2(size.x * 0.9f, size.y * 0.08f));
            return face;
        }
    }

    /// <summary>A card face built by <see cref="FurnaceForgeLook.BuildCard"/>.</summary>
    internal sealed class FurnaceForgeCardFace
    {
        public Image Frame;
        public RectTransform Emblem;
        public Image Glow;
        public Image[] Rings;
        public Image[] Shards;
        public Image Core;
        public TextMeshProUGUI Name;
        public TextMeshProUGUI Rarity;

        /// <summary>Shows a card not found yet: its rarity frame, dimmed, with no name or emblem.</summary>
        public void ShowLocked(int rarity)
        {
            Show(null);
            Frame.color = FurnaceUi.WithAlpha(FurnaceForgeLook.RarityColor(rarity), 0.35f);
            Name.text = "?";
            Rarity.text = FurnaceForgeLook.RarityName(rarity);
            Rarity.color = FurnaceUi.WithAlpha(FurnaceForgeLook.RarityColor(rarity), 0.6f);
        }

        /// <summary>Shows a card, or an empty slot when the card is null. The emblem is drawn from the card's motif and rarity.</summary>
        public void Show(FurnaceForgeCardView card)
        {
            Frame.gameObject.SetActive(true);
            if (card == null)
            {
                Frame.color = FurnaceUi.WithAlpha(FurnaceRhythmPalette.SlateMachinery, 0.6f);
                Name.text = "—";
                Rarity.text = string.Empty;
                Glow.color = Color.clear;
                Core.color = Color.clear;
                foreach (Image ring in Rings)
                    ring.color = Color.clear;
                foreach (Image shard in Shards)
                    shard.color = Color.clear;
                return;
            }

            Color color = FurnaceForgeLook.RarityColor(card.Rarity);
            Frame.color = color;
            Name.text = card.Name.ToUpperInvariant();
            Rarity.text = FurnaceForgeLook.RarityName(card.Rarity);
            Rarity.color = color;
            Glow.color = FurnaceUi.WithAlpha(color, 0.12f + card.Rarity * 0.06f);
            Core.color = color;

            // Motif 0–11: ring count, shard count and spin differ per motif; rarer cards get more of everything.
            int motif = Mathf.Abs(card.Motif);
            int rings = 1 + motif % 3;
            int shards = Mathf.Clamp(2 + motif / 3 + card.Rarity / 2, 2, Shards.Length);
            float spin = motif * 17f;
            for (int index = 0; index < Rings.Length; index++)
                Rings[index].color = index < rings ? FurnaceUi.WithAlpha(color, 0.75f - index * 0.18f) : Color.clear;
            float radius = Emblem.rect.width * 0.3f;
            if (radius <= 0f)
                radius = Emblem.sizeDelta.x * 0.3f;
            for (int index = 0; index < Shards.Length; index++)
            {
                Image shard = Shards[index];
                if (index >= shards)
                {
                    shard.color = Color.clear;
                    continue;
                }

                float angle = (spin + index * 360f / shards) * Mathf.Deg2Rad;
                shard.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                shard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + spin + index * 360f / shards);
                shard.color = index % 2 == 0 ? color : FurnaceRhythmPalette.IndustrialCream;
            }
        }
    }
}
