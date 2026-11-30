using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>How a rarity tier looks: its frame, colour and reveal intensity. Rarity is never shown by recolouring a portrait.</summary>
    [Serializable]
    public struct FurnaceRarityStyle
    {
        [SerializeField] private FurnaceRarityTier tier;
        [SerializeField] private string label;
        [SerializeField] private Color color;
        [Tooltip("Frame drawn around the portrait for this tier.")]
        [SerializeField] private Sprite frame;
        [Tooltip("Reveal intensity from 0 (calm) to 1 (strongest): scales the flash, sparks, shake and glow.")]
        [SerializeField, Range(0f, 1f)] private float revealIntensity;

        /// <summary>Creates a style.</summary>
        /// <param name="rarityTier">Tier.</param>
        /// <param name="displayLabel">Label, for example "LEGENDARY".</param>
        /// <param name="tierColor">Tier colour.</param>
        /// <param name="frameSprite">Frame sprite.</param>
        /// <param name="intensity">Reveal intensity, 0 to 1.</param>
        public FurnaceRarityStyle(FurnaceRarityTier rarityTier, string displayLabel, Color tierColor, Sprite frameSprite, float intensity)
        {
            tier = rarityTier;
            label = displayLabel;
            color = tierColor;
            frame = frameSprite;
            revealIntensity = Mathf.Clamp01(intensity);
        }

        /// <summary>Gets the tier.</summary>
        public FurnaceRarityTier Tier => tier;
        /// <summary>Gets the label.</summary>
        public string Label => string.IsNullOrEmpty(label) ? tier.ToString().ToUpperInvariant() : label;
        /// <summary>Gets the tier colour.</summary>
        public Color Color => color;
        /// <summary>Gets the frame sprite, or null.</summary>
        public Sprite Frame => frame;
        /// <summary>Gets the reveal intensity.</summary>
        public float RevealIntensity => Mathf.Clamp01(revealIntensity);
    }
}
