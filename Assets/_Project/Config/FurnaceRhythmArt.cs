using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Sprite references for the gameplay stage and HUD. Only the presentation layer reads these (R-5.7);
    /// the editor art generator fills the asset, and any sprite can be swapped for painted art in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Gameplay Art", fileName = "FurnaceRhythmArt")]
    public sealed class FurnaceRhythmArt : ScriptableObject
    {
        [Header("Stage")]
        [SerializeField] private Sprite anvilBase;
        [SerializeField] private Sprite billet;
        [SerializeField] private Sprite billetCold;
        [Tooltip("Where the billet sits on the anvil sprite, normalized to the anvil image (x, y from bottom-left).")]
        [SerializeField] private Rect billetRect = new Rect(0.39f, 0.62f, 0.29f, 0.21f);

        [Header("Shared UI")]
        [SerializeField] private Sprite glow;
        [SerializeField] private Sprite ember;
        [SerializeField] private Sprite streak;
        [SerializeField] private Sprite ring;
        [SerializeField] private Sprite chamfer;
        [SerializeField] private Sprite rounded;
        [SerializeField] private Sprite vignette;
        [SerializeField] private Sprite fadeVertical;
        [SerializeField] private Sprite fadeHorizontal;
        [SerializeField] private Sprite rivet;
        [SerializeField] private Sprite grain;
        [SerializeField] private Material titleMaterial;

        [Header("Phase glyphs")]
        [SerializeField] private Sprite iconHeat;
        [SerializeField] private Sprite iconHammer;
        [SerializeField] private Sprite iconQuench;

        /// <summary>Gets the anvil without the billet.</summary>
        public Sprite AnvilBase => anvilBase;
        /// <summary>Gets the billet cut from the concept art.</summary>
        public Sprite Billet => billet;
        /// <summary>Gets the quenched-steel version of the billet, or null.</summary>
        public Sprite BilletCold => billetCold;
        /// <summary>Gets the billet placement on the anvil sprite, normalized to the anvil image.</summary>
        public Rect BilletRect => billetRect;
        /// <summary>Gets the soft radial glow.</summary>
        public Sprite Glow => glow;
        /// <summary>Gets the ember particle.</summary>
        public Sprite Ember => ember;
        /// <summary>Gets the spark streak.</summary>
        public Sprite Streak => streak;
        /// <summary>Gets the thin ring.</summary>
        public Sprite Ring => ring;
        /// <summary>Gets the chamfered 9-slice panel.</summary>
        public Sprite Chamfer => chamfer;
        /// <summary>Gets the rounded 9-slice panel.</summary>
        public Sprite Rounded => rounded;
        /// <summary>Gets the screen vignette.</summary>
        public Sprite Vignette => vignette;
        /// <summary>Gets the vertical fade, opaque at the bottom.</summary>
        public Sprite FadeVertical => fadeVertical;
        /// <summary>Gets the horizontal fade, opaque on the left.</summary>
        public Sprite FadeHorizontal => fadeHorizontal;
        /// <summary>Gets the rivet.</summary>
        public Sprite Rivet => rivet;
        /// <summary>Gets the tiling brushed-metal grain.</summary>
        public Sprite Grain => grain;
        /// <summary>Gets the TextMesh Pro material with a drop shadow, or null to use the font default.</summary>
        public Material TitleMaterial => titleMaterial;
        /// <summary>Gets the flame glyph for Heat.</summary>
        public Sprite IconHeat => iconHeat;
        /// <summary>Gets the hammer glyph for Hammer.</summary>
        public Sprite IconHammer => iconHammer;
        /// <summary>Gets the water-drop glyph for Quench.</summary>
        public Sprite IconQuench => iconQuench;

        /// <summary>Values written by the editor art generator.</summary>
        public struct Sprites
        {
            /// <summary>Anvil without the billet.</summary>
            public Sprite AnvilBase;
            /// <summary>Billet cut from the concept art.</summary>
            public Sprite Billet;
            /// <summary>Quenched-steel billet.</summary>
            public Sprite BilletCold;
            /// <summary>Billet placement normalized to the anvil image.</summary>
            public Rect BilletRect;
            /// <summary>Soft radial glow.</summary>
            public Sprite Glow;
            /// <summary>Ember particle.</summary>
            public Sprite Ember;
            /// <summary>Spark streak.</summary>
            public Sprite Streak;
            /// <summary>Thin ring.</summary>
            public Sprite Ring;
            /// <summary>Chamfered 9-slice panel.</summary>
            public Sprite Chamfer;
            /// <summary>Rounded 9-slice panel.</summary>
            public Sprite Rounded;
            /// <summary>Screen vignette.</summary>
            public Sprite Vignette;
            /// <summary>Vertical fade.</summary>
            public Sprite FadeVertical;
            /// <summary>Horizontal fade.</summary>
            public Sprite FadeHorizontal;
            /// <summary>Rivet.</summary>
            public Sprite Rivet;
            /// <summary>Brushed-metal grain.</summary>
            public Sprite Grain;
            /// <summary>Flame glyph.</summary>
            public Sprite IconHeat;
            /// <summary>Hammer glyph.</summary>
            public Sprite IconHammer;
            /// <summary>Water-drop glyph.</summary>
            public Sprite IconQuench;
            /// <summary>Title text material.</summary>
            public Material TitleMaterial;
        }

        /// <summary>Assigns every sprite at once. Used by the editor art generator.</summary>
        /// <param name="sprites">Sprites to store.</param>
        /// <exception cref="ArgumentNullException">The anvil or billet sprite is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The billet rect is outside the unit square.</exception>
        public void Assign(Sprites sprites)
        {
            if (sprites.AnvilBase == null)
                throw new ArgumentNullException(nameof(sprites), "The anvil sprite is required.");
            if (sprites.Billet == null)
                throw new ArgumentNullException(nameof(sprites), "The billet sprite is required.");
            Rect r = sprites.BilletRect;
            if (r.width <= 0f || r.height <= 0f || r.xMin < 0f || r.yMin < 0f || r.xMax > 1f || r.yMax > 1f)
                throw new ArgumentOutOfRangeException(nameof(sprites), "The billet rect must lie inside the anvil image.");

            anvilBase = sprites.AnvilBase;
            billet = sprites.Billet;
            billetCold = sprites.BilletCold;
            billetRect = r;
            glow = sprites.Glow;
            ember = sprites.Ember;
            streak = sprites.Streak;
            ring = sprites.Ring;
            chamfer = sprites.Chamfer;
            rounded = sprites.Rounded;
            vignette = sprites.Vignette;
            fadeVertical = sprites.FadeVertical;
            fadeHorizontal = sprites.FadeHorizontal;
            rivet = sprites.Rivet;
            grain = sprites.Grain;
            iconHeat = sprites.IconHeat;
            iconHammer = sprites.IconHammer;
            iconQuench = sprites.IconQuench;
            titleMaterial = sprites.TitleMaterial;
        }
    }
}
