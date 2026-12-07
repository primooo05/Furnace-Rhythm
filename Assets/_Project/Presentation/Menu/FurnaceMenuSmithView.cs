using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Shows the active smith's name, rank and Forge Coins on the main menu. Display only.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceMenuSmithView : MonoBehaviour
    {
        [SerializeField] private TMP_Text smithName;
        [SerializeField] private TMP_Text details;
        [SerializeField] private Image hammerSwatch;

        /// <summary>Assigns the controls before the scene is saved by the editor builder.</summary>
        /// <param name="nameText">Smith name.</param>
        /// <param name="detailText">Rank and coins.</param>
        /// <param name="swatch">Equipped hammer's spark color.</param>
        public void Configure(TMP_Text nameText, TMP_Text detailText, Image swatch)
        {
            smithName = nameText;
            details = detailText;
            hammerSwatch = swatch;
        }

        private void OnEnable()
        {
            FurnaceMenuEventBus.SmithChanged += Show;
            if (FurnaceMenuEventBus.CurrentSmith != null)
                Show(FurnaceMenuEventBus.CurrentSmith);
        }

        private void OnDisable()
        {
            FurnaceMenuEventBus.SmithChanged -= Show;
        }

        private void Show(FurnaceMenuSmithSnapshot smith)
        {
            if (smith == null)
                return;

            if (smithName != null)
                smithName.text = smith.HasSmith ? smith.Name.ToUpperInvariant() : "NO SMITH YET";
            if (details != null)
                details.text = smith.HasSmith
                    ? "FORGE RANK " + smith.Rank + "   ·   " + smith.ForgeCoins.ToString("N0") + " FORGE COINS"
                    : "PRESS PLAY TO AWAKEN YOUR FIRST SMITH";
            if (hammerSwatch != null)
            {
                hammerSwatch.enabled = smith.HasSmith;
                if (ColorUtility.TryParseHtmlString(smith.HammerColor, out Color color))
                    hammerSwatch.color = color;
            }
        }
    }
}
