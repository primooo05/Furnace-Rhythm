using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Designer-editable definition of one race: identity, odds, passive, modifiers and art.
    /// Rules read a copy of the numbers; only presentation reads the text, portrait and colours.
    /// </summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Race", fileName = "Race_New")]
    public sealed class FurnaceRaceAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable ID stored in saves. Lowercase letters, digits, '_' or '-'. Never change it after release.")]
        [SerializeField] private string raceId = "new_race";
        [SerializeField] private string displayName = "New Race";
        [Tooltip("Short tagline under the name, for example 'Heat-gifted smiths'.")]
        [SerializeField] private string epithet = string.Empty;
        [SerializeField] private FurnaceRarityTier rarity = FurnaceRarityTier.Common;
        [Tooltip("Relative roll weight. The chance is this weight divided by the sum of all weights. Zero removes the race from rolls.")]
        [SerializeField, Min(0f)] private float rollWeight = 100f;
        [SerializeField, TextArea(2, 4)] private string lore = string.Empty;

        [Header("Passive")]
        [SerializeField] private string passiveName = string.Empty;
        [SerializeField, TextArea(2, 3)] private string passiveDescription = string.Empty;
        [SerializeField] private FurnaceRaceStatModifier[] modifiers = Array.Empty<FurnaceRaceStatModifier>();

        [Header("Presentation")]
        [SerializeField] private Sprite portrait;
        [Tooltip("The race's own colour identity, used for name text and portrait light. Rarity has its own frame colour.")]
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private FurnaceRaceVisualEffect visualEffect = FurnaceRaceVisualEffect.None;

        /// <summary>Gets the stable save ID.</summary>
        public string RaceId => raceId;
        /// <summary>Gets the display name.</summary>
        public string DisplayName => displayName;
        /// <summary>Gets the tagline.</summary>
        public string Epithet => epithet;
        /// <summary>Gets the rarity tier.</summary>
        public FurnaceRarityTier Rarity => rarity;
        /// <summary>Gets the roll weight.</summary>
        public float RollWeight => rollWeight;
        /// <summary>Gets the lore text.</summary>
        public string Lore => lore;
        /// <summary>Gets the passive's name.</summary>
        public string PassiveName => passiveName;
        /// <summary>Gets the passive's description.</summary>
        public string PassiveDescription => passiveDescription;
        /// <summary>Gets the configured modifiers.</summary>
        public FurnaceRaceStatModifier[] Modifiers => modifiers ?? Array.Empty<FurnaceRaceStatModifier>();
        /// <summary>Gets the portrait sprite, or null.</summary>
        public Sprite Portrait => portrait;
        /// <summary>Gets the race's accent colour.</summary>
        public Color AccentColor => accentColor;
        /// <summary>Gets the optional ambient effect.</summary>
        public FurnaceRaceVisualEffect VisualEffect => visualEffect;

        /// <summary>Fills every field; used by the editor tooling that seeds the shipped roster.</summary>
        /// <param name="id">Save ID.</param>
        /// <param name="name">Display name.</param>
        /// <param name="tagline">Tagline.</param>
        /// <param name="tier">Rarity.</param>
        /// <param name="weight">Roll weight; negative values become zero.</param>
        /// <param name="loreText">Lore.</param>
        /// <param name="passive">Passive name.</param>
        /// <param name="passiveText">Passive description.</param>
        /// <param name="stats">Modifiers.</param>
        /// <param name="accent">Accent colour.</param>
        /// <param name="effect">Ambient effect.</param>
        public void Configure(string id, string name, string tagline, FurnaceRarityTier tier, float weight, string loreText, string passive,
            string passiveText, FurnaceRaceStatModifier[] stats, Color accent, FurnaceRaceVisualEffect effect)
        {
            raceId = id;
            displayName = name;
            epithet = tagline;
            rarity = tier;
            rollWeight = Mathf.Max(0f, weight);
            lore = loreText;
            passiveName = passive;
            passiveDescription = passiveText;
            modifiers = stats ?? Array.Empty<FurnaceRaceStatModifier>();
            accentColor = accent;
            visualEffect = effect;
        }

        /// <summary>Assigns the portrait sprite.</summary>
        /// <param name="sprite">Portrait, or null.</param>
        public void SetPortrait(Sprite sprite)
        {
            portrait = sprite;
        }
    }
}
