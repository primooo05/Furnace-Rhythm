using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>The list of race assets that can be rolled, plus how each rarity tier is presented.</summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Race Catalog", fileName = "FurnaceRaceCatalog")]
    public sealed class FurnaceRaceCatalog : ScriptableObject
    {
        [SerializeField] private FurnaceRaceAsset[] races = Array.Empty<FurnaceRaceAsset>();
        [SerializeField] private FurnaceRarityStyle[] rarityStyles = Array.Empty<FurnaceRarityStyle>();
        [Tooltip("Shown when a saved race is no longer in the catalog.")]
        [SerializeField] private Sprite unknownPortrait;

        /// <summary>Gets the race assets.</summary>
        public FurnaceRaceAsset[] Races => races ?? Array.Empty<FurnaceRaceAsset>();
        /// <summary>Gets the rarity styles.</summary>
        public FurnaceRarityStyle[] RarityStyles => rarityStyles ?? Array.Empty<FurnaceRarityStyle>();
        /// <summary>Gets the portrait used for an unknown race.</summary>
        public Sprite UnknownPortrait => unknownPortrait;

        /// <summary>Finds a race asset by ID.</summary>
        /// <param name="raceId">Race ID.</param>
        /// <returns>The asset, or null.</returns>
        public FurnaceRaceAsset Find(string raceId)
        {
            if (string.IsNullOrEmpty(raceId))
                return null;

            foreach (FurnaceRaceAsset race in Races)
            {
                if (race != null && race.RaceId == raceId)
                    return race;
            }

            return null;
        }

        /// <summary>Gets the style for a tier, or a neutral fallback.</summary>
        /// <param name="tier">Rarity tier.</param>
        /// <returns>The configured style.</returns>
        public FurnaceRarityStyle StyleFor(FurnaceRarityTier tier)
        {
            foreach (FurnaceRarityStyle style in RarityStyles)
            {
                if (style.Tier == tier)
                    return style;
            }

            return new FurnaceRarityStyle(tier, null, Color.white, null, 0.3f);
        }

        /// <summary>Replaces the contents; used by the editor tooling that seeds the shipped roster.</summary>
        /// <param name="raceAssets">Race assets.</param>
        /// <param name="styles">Rarity styles.</param>
        /// <param name="unknown">Portrait for unknown races.</param>
        public void Configure(FurnaceRaceAsset[] raceAssets, FurnaceRarityStyle[] styles, Sprite unknown)
        {
            races = raceAssets ?? Array.Empty<FurnaceRaceAsset>();
            rarityStyles = styles ?? Array.Empty<FurnaceRarityStyle>();
            unknownPortrait = unknown;
        }
    }
}
