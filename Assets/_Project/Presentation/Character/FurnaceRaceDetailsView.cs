using FurnaceRhythm.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Fills a race's portrait, rarity frame, name, lore, passive, bonuses and drawbacks from the catalog.
    /// Any field may be left unassigned, so the reveal and the profile can share it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRaceDetailsView : MonoBehaviour
    {
        [SerializeField] private FurnaceRaceCatalog catalog;
        [Header("Portrait")]
        [SerializeField] private Image portrait;
        [SerializeField] private Image frame;
        [SerializeField] private Image backLight;
        [SerializeField] private FurnacePortraitAura aura;
        [Header("Text")]
        [SerializeField] private TMP_Text raceName;
        [SerializeField] private TMP_Text epithet;
        [SerializeField] private Image rarityChip;
        [SerializeField] private TMP_Text rarityLabel;
        [SerializeField] private TMP_Text lore;
        [SerializeField] private TMP_Text passiveName;
        [SerializeField] private TMP_Text passiveDescription;
        [SerializeField] private TMP_Text bonuses;
        [SerializeField] private TMP_Text drawbacks;

        /// <summary>Gets the catalog used for lookups.</summary>
        public FurnaceRaceCatalog Catalog => catalog;

        /// <summary>Assigns the catalog and portrait parts before the scene is saved by the editor builder.</summary>
        /// <param name="raceCatalog">Race catalog.</param>
        /// <param name="portraitImage">Portrait image.</param>
        /// <param name="frameImage">Rarity frame image.</param>
        /// <param name="light">Glow behind the portrait.</param>
        /// <param name="portraitAura">Optional ambient effect.</param>
        public void ConfigurePortrait(FurnaceRaceCatalog raceCatalog, Image portraitImage, Image frameImage, Image light, FurnacePortraitAura portraitAura)
        {
            catalog = raceCatalog;
            portrait = portraitImage;
            frame = frameImage;
            backLight = light;
            aura = portraitAura;
        }

        /// <summary>Assigns text fields before the scene is saved by the editor builder. Any may be null.</summary>
        /// <param name="nameText">Race name.</param>
        /// <param name="epithetText">Tagline.</param>
        /// <param name="chip">Rarity chip background.</param>
        /// <param name="rarityText">Rarity label.</param>
        /// <param name="loreText">Lore.</param>
        /// <param name="passiveTitle">Passive name.</param>
        /// <param name="passiveText">Passive description.</param>
        /// <param name="bonusText">Benefit list.</param>
        /// <param name="drawbackText">Drawback list.</param>
        public void ConfigureText(TMP_Text nameText, TMP_Text epithetText, Image chip, TMP_Text rarityText, TMP_Text loreText, TMP_Text passiveTitle,
            TMP_Text passiveText, TMP_Text bonusText, TMP_Text drawbackText)
        {
            raceName = nameText;
            epithet = epithetText;
            rarityChip = chip;
            rarityLabel = rarityText;
            lore = loreText;
            passiveName = passiveTitle;
            passiveDescription = passiveText;
            bonuses = bonusText;
            drawbacks = drawbackText;
        }

        /// <summary>Shows a race.</summary>
        /// <param name="raceId">Race ID; an unknown ID shows a neutral placeholder.</param>
        public void Show(string raceId)
        {
            FurnaceRaceAsset race = catalog != null ? catalog.Find(raceId) : null;
            FurnaceRarityStyle style = catalog != null && race != null ? catalog.StyleFor(race.Rarity) : default;
            Color accent = race != null ? race.AccentColor : new Color(0.7f, 0.72f, 0.7f, 1f);

            ShowPortraitOnly(race, race != null);
            Set(raceName, race != null ? race.DisplayName.ToUpperInvariant() : "UNKNOWN LINEAGE", accent);
            Set(epithet, race != null ? race.Epithet : "This race is not in the current catalog.", null);
            Set(rarityLabel, race != null ? style.Label : "—", null);
            if (rarityChip != null)
                rarityChip.color = race != null ? style.Color : Color.gray;
            Set(lore, race != null ? race.Lore : string.Empty, null);
            Set(passiveName, race != null ? race.PassiveName.ToUpperInvariant() : string.Empty, accent);
            Set(passiveDescription, race != null ? race.PassiveDescription : string.Empty, null);
            Set(bonuses, FurnaceRaceText.List(race, true), null);
            Set(drawbacks, FurnaceRaceText.List(race, false), null);
        }

        /// <summary>Shows a portrait without changing any text, for the cycling part of the reveal.</summary>
        /// <param name="race">Race to show, or null for the unknown silhouette.</param>
        /// <param name="withRarity">Whether to show the race's rarity frame; otherwise a plain iron frame.</param>
        public void ShowPortraitOnly(FurnaceRaceAsset race, bool withRarity)
        {
            if (portrait != null)
            {
                Sprite sprite = race != null && race.Portrait != null ? race.Portrait : catalog != null ? catalog.UnknownPortrait : null;
                portrait.sprite = sprite;
                portrait.enabled = sprite != null;
                portrait.color = Color.white;
            }

            FurnaceRarityStyle style = catalog != null ? catalog.StyleFor(withRarity && race != null ? race.Rarity : FurnaceRarityTier.Common) : default;
            if (frame != null)
            {
                frame.sprite = style.Frame != null ? style.Frame : frame.sprite;
                frame.color = withRarity && race != null ? style.Color : new Color(0.55f, 0.6f, 0.6f, 1f);
            }

            if (backLight != null)
            {
                Color light = race != null ? race.AccentColor : new Color(0.4f, 0.5f, 0.5f, 1f);
                light.a = withRarity ? 0.35f + 0.35f * style.RevealIntensity : 0.25f;
                backLight.color = light;
            }

            if (aura != null)
                aura.SetEffect(withRarity && race != null ? race.VisualEffect : FurnaceRaceVisualEffect.None,
                    race != null ? race.AccentColor : Color.white);
        }

        private static void Set(TMP_Text text, string value, Color? color)
        {
            if (text == null)
                return;
            text.text = value ?? string.Empty;
            if (color.HasValue)
                text.color = color.Value;
        }
    }
}
