using FurnaceRhythm.Config;
using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Resolves the sprites the gameplay views draw with. Uses the configured <see cref="FurnaceRhythmArt"/>
    /// and falls back to small procedural sprites, so a scene built before the art existed still renders.
    /// </summary>
    internal sealed class FurnaceRhythmArtSource
    {
        private static Sprite _fallbackGlow;
        private static Sprite _fallbackRing;
        private static Sprite _fallbackPanel;

        /// <summary>Creates the source.</summary>
        /// <param name="art">Configured art, or null.</param>
        /// <param name="legacyAnvil">Concept anvil (with baked billet) used when no split art is configured.</param>
        public FurnaceRhythmArtSource(FurnaceRhythmArt art, Sprite legacyAnvil)
        {
            HasSplitStage = art != null && art.AnvilBase != null && art.Billet != null;
            Anvil = HasSplitStage ? art.AnvilBase : legacyAnvil;
            Billet = HasSplitStage ? art.Billet : null;
            BilletCold = HasSplitStage ? art.BilletCold : null;
            BilletRect = art != null ? art.BilletRect : new Rect(0.39f, 0.62f, 0.29f, 0.21f);
            Glow = Pick(art != null ? art.Glow : null, ref _fallbackGlow, CreateGlow);
            Ring = Pick(art != null ? art.Ring : null, ref _fallbackRing, CreateRing);
            Chamfer = Pick(art != null ? art.Chamfer : null, ref _fallbackPanel, CreatePanel);
            Rounded = Pick(art != null ? art.Rounded : null, ref _fallbackPanel, CreatePanel);
            Ember = art != null && art.Ember != null ? art.Ember : Glow;
            Streak = art != null && art.Streak != null ? art.Streak : FurnaceUi.White;
            Vignette = art != null ? art.Vignette : null;
            FadeVertical = art != null ? art.FadeVertical : null;
            FadeHorizontal = art != null ? art.FadeHorizontal : null;
            Rivet = art != null ? art.Rivet : null;
            Grain = art != null ? art.Grain : null;
            TitleMaterial = art != null ? art.TitleMaterial : null;
            Icons = new[] { art != null ? art.IconHeat : null, art != null ? art.IconHammer : null, art != null ? art.IconQuench : null };
        }

        /// <summary>Gets whether the billet is a separate sprite from the anvil.</summary>
        public bool HasSplitStage { get; }
        /// <summary>Gets the anvil sprite.</summary>
        public Sprite Anvil { get; }
        /// <summary>Gets the billet sprite, or null when it is baked into the anvil.</summary>
        public Sprite Billet { get; }
        /// <summary>Gets the quenched billet, or null.</summary>
        public Sprite BilletCold { get; }
        /// <summary>Gets the billet placement normalized to the anvil image.</summary>
        public Rect BilletRect { get; }
        /// <summary>Gets the soft glow.</summary>
        public Sprite Glow { get; }
        /// <summary>Gets the ring.</summary>
        public Sprite Ring { get; }
        /// <summary>Gets the chamfered panel.</summary>
        public Sprite Chamfer { get; }
        /// <summary>Gets the rounded panel.</summary>
        public Sprite Rounded { get; }
        /// <summary>Gets the ember dot.</summary>
        public Sprite Ember { get; }
        /// <summary>Gets the spark streak.</summary>
        public Sprite Streak { get; }
        /// <summary>Gets the vignette, or null.</summary>
        public Sprite Vignette { get; }
        /// <summary>Gets the vertical fade, or null.</summary>
        public Sprite FadeVertical { get; }
        /// <summary>Gets the horizontal fade (opaque on the left), or null.</summary>
        public Sprite FadeHorizontal { get; }
        /// <summary>Gets the rivet, or null.</summary>
        public Sprite Rivet { get; }
        /// <summary>Gets the brushed grain, or null.</summary>
        public Sprite Grain { get; }
        /// <summary>Gets the drop-shadow text material, or null.</summary>
        public Material TitleMaterial { get; }
        /// <summary>Gets the Heat, Hammer and Quench glyphs; entries may be null.</summary>
        public Sprite[] Icons { get; }

        private static Sprite Pick(Sprite configured, ref Sprite fallback, System.Func<Sprite> create)
        {
            if (configured != null)
                return configured;
            if (fallback == null)
                fallback = create();
            return fallback;
        }

        private static Sprite CreateGlow()
        {
            return Procedural("Fallback Glow", 128, 0, (dx, dy) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 2.4f));
        }

        private static Sprite CreateRing()
        {
            return Procedural("Fallback Ring", 64, 0, (dx, dy) =>
                Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01((Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.8f) - 0.03f) / 0.06f)));
        }

        private static Sprite CreatePanel()
        {
            return Procedural("Fallback Panel", 64, 18, (dx, dy) =>
            {
                float x = Mathf.Max(0f, Mathf.Abs(dx) * 32f - 18f);
                float y = Mathf.Max(0f, Mathf.Abs(dy) * 32f - 18f);
                return Mathf.Clamp01(13.5f - Mathf.Sqrt(x * x + y * y));
            });
        }

        private static Sprite Procedural(string name, int size, int border, System.Func<float, float, float> alpha)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                    float dy = ((y + 0.5f) / size - 0.5f) * 2f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(dx, dy));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
