#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>Sprites and materials shared by the front-end scenes.</summary>
    public sealed class FurnaceMenuArt
    {
        /// <summary>Gets or sets the rounded 9-slice panel.</summary>
        public Sprite Rounded { get; set; }
        /// <summary>Gets or sets the chamfered (cut-corner) 9-slice industrial panel.</summary>
        public Sprite Chamfer { get; set; }
        /// <summary>Gets or sets the soft radial glow.</summary>
        public Sprite Glow { get; set; }
        /// <summary>Gets or sets the ember particle.</summary>
        public Sprite Ember { get; set; }
        /// <summary>Gets or sets the spark streak.</summary>
        public Sprite Streak { get; set; }
        /// <summary>Gets or sets the screen vignette.</summary>
        public Sprite Vignette { get; set; }
        /// <summary>Gets or sets the vertical fade (opaque at the bottom).</summary>
        public Sprite FadeVertical { get; set; }
        /// <summary>Gets or sets the horizontal fade (opaque on the left).</summary>
        public Sprite FadeHorizontal { get; set; }
        /// <summary>Gets or sets the tiling brick wall.</summary>
        public Sprite Brick { get; set; }
        /// <summary>Gets or sets the tiling brushed-metal grain.</summary>
        public Sprite Grain { get; set; }
        /// <summary>Gets or sets the rivet.</summary>
        public Sprite Rivet { get; set; }
        /// <summary>Gets or sets the arched furnace mouth.</summary>
        public Sprite Arch { get; set; }
        /// <summary>Gets or sets the thin ring.</summary>
        public Sprite Ring { get; set; }
        /// <summary>Gets or sets the tiling hazard-stripe texture.</summary>
        public Texture2D Stripes { get; set; }
        /// <summary>Gets or sets the hot billet art.</summary>
        public Sprite Billet { get; set; }
        /// <summary>Gets or sets the TMP material with a drop shadow, for titles.</summary>
        public Material TitleMaterial { get; set; }
        /// <summary>Gets or sets the TMP material with a heat glow, for accent titles.</summary>
        public Material GlowMaterial { get; set; }
    }

    /// <summary>
    /// Generates the small procedural textures the menus are built from. Files are written only when
    /// missing, so an artist can replace any of them with painted art without the builder undoing it.
    /// </summary>
    public static class FurnaceMenuArtGenerator
    {
        private const string _folder = "Assets/_Project/Art/UI";
        private const string _billetPath = "Assets/_Project/Art/hot_billet_anvil_concept.png";

        /// <summary>Creates any missing UI art and loads all of it.</summary>
        /// <returns>The loaded art, or null if something could not be imported.</returns>
        public static FurnaceMenuArt EnsureArt()
        {
            if (!AssetDatabase.IsValidFolder(_folder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "UI");

            FurnaceMenuArt art = new FurnaceMenuArt
            {
                Rounded = Ensure("ui_panel_rounded.png", 64, 64, 20, false, RoundedPixel),
                Chamfer = Ensure("ui_panel_chamfer.png", 64, 64, 18, false, ChamferPixel),
                Glow = Ensure("ui_glow_soft.png", 256, 256, 0, false, GlowPixel),
                Ember = Ensure("ui_particle_ember.png", 32, 32, 0, false, EmberPixel),
                Streak = Ensure("ui_particle_streak.png", 64, 8, 0, false, StreakPixel),
                Vignette = Ensure("ui_vignette.png", 256, 256, 0, false, VignettePixel),
                FadeVertical = Ensure("ui_fade_vertical.png", 4, 128, 0, false, (x, y, w, h) => new Color(1f, 1f, 1f, 1f - y / (h - 1f))),
                FadeHorizontal = Ensure("ui_fade_horizontal.png", 128, 4, 0, false, (x, y, w, h) => new Color(1f, 1f, 1f, 1f - x / (w - 1f))),
                Brick = Ensure("bg_brick_tile.png", 256, 128, 0, true, BrickPixel),
                Grain = Ensure("ui_metal_grain.png", 128, 128, 0, true, GrainPixel),
                Rivet = Ensure("ui_rivet.png", 32, 32, 0, false, RivetPixel),
                Arch = Ensure("ui_furnace_arch.png", 128, 160, 0, false, ArchPixel),
                Ring = Ensure("ui_ring.png", 64, 64, 0, false, RingPixel),
            };
            Sprite stripes = Ensure("ui_hazard_stripes.png", 64, 64, 0, true, StripePixel);
            art.Stripes = stripes != null ? stripes.texture : null;
            art.Billet = AssetDatabase.LoadAssetAtPath<Sprite>(_billetPath);

            art.TitleMaterial = EnsureTitleMaterial("tmp_title_shadow.mat", new Color(0f, 0f, 0f, 0.65f), 0.9f, -0.9f, 0.1f, 0.35f);
            art.GlowMaterial = EnsureTitleMaterial("tmp_title_heat_glow.mat", new Color(0.9f, 0.42f, 0.12f, 0.4f), 0f, 0f, 0.08f, 0.55f);

            bool complete = art.Rounded != null && art.Chamfer != null && art.Glow != null && art.Ember != null &&
                            art.Streak != null && art.Vignette != null && art.FadeVertical != null && art.FadeHorizontal != null &&
                            art.Brick != null && art.Grain != null && art.Rivet != null && art.Arch != null && art.Ring != null &&
                            art.Stripes != null;
            if (!complete)
            {
                Debug.LogError("Furnace Rhythm could not generate or import the menu UI art in " + _folder + ".");
                return null;
            }

            if (art.Billet == null)
                Debug.LogWarning("The hot billet sprite is missing at " + _billetPath + "; run Build Day 1 Scene first. Menus will omit it.");
            return art;
        }

        private static Sprite Ensure(string fileName, int width, int height, int border, bool repeat,
            Func<int, int, int, int, Color> pixel)
        {
            string path = _folder + "/" + fileName;
            string absolute = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
            if (!File.Exists(absolute))
            {
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                        pixels[y * width + x] = pixel(x, y, width, height);
                }

                texture.SetPixels(pixels);
                texture.Apply(false, false);
                File.WriteAllBytes(absolute, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;

            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteBorder != new Vector4(border, border, border, border) ||
                           importer.wrapMode != (repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp) ||
                           importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = new Vector4(border, border, border, border);
                importer.maxTextureSize = 512;

                // Tiled and sliced images need full-rect meshes.
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material EnsureTitleMaterial(string fileName, Color underlay, float offsetX, float offsetY, float dilate,
            float softness)
        {
            string path = _folder + "/" + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
            {
                TMP_FontAsset font = TMP_Settings.defaultFontAsset;
                if (font == null || font.material == null)
                    return null;

                material = new Material(font.material) { name = Path.GetFileNameWithoutExtension(fileName) };
            }

            // Underlay values are re-applied on every build so tuning here always reaches the asset.
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", underlay);
            material.SetFloat("_UnderlayOffsetX", offsetX);
            material.SetFloat("_UnderlayOffsetY", offsetY);
            material.SetFloat("_UnderlayDilate", dilate);
            material.SetFloat("_UnderlaySoftness", softness);
            if (created)
                AssetDatabase.CreateAsset(material, path);
            else
                EditorUtility.SetDirty(material);
            return material;
        }

        private static Color White(float alpha) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

        private static Color Gray(float value, float alpha = 1f)
        {
            value = Mathf.Clamp01(value);
            return new Color(value, value, value, Mathf.Clamp01(alpha));
        }

        private static Color RoundedPixel(int x, int y, int w, int h)
        {
            const float radius = 14f;
            float nearestX = Mathf.Clamp(x + 0.5f, radius, w - radius);
            float nearestY = Mathf.Clamp(y + 0.5f, radius, h - radius);
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(nearestX, nearestY));
            return White(radius + 0.5f - distance);
        }

        private static Color ChamferPixel(int x, int y, int w, int h)
        {
            const float cut = 13f;
            float px = x + 0.5f;
            float py = y + 0.5f;
            float d1 = (px + py - cut) / 1.4142f;
            float d2 = ((w - px) + py - cut) / 1.4142f;
            float d3 = (px + (h - py) - cut) / 1.4142f;
            float d4 = ((w - px) + (h - py) - cut) / 1.4142f;
            float coverage = Mathf.Min(Mathf.Min(d1, d2), Mathf.Min(d3, d4)) + 0.5f;
            return White(coverage);
        }

        private static Color GlowPixel(int x, int y, int w, int h)
        {
            float dx = (x + 0.5f) / w * 2f - 1f;
            float dy = (y + 0.5f) / h * 2f - 1f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            return White(Mathf.Pow(Mathf.Clamp01(1f - radius), 2.2f));
        }

        private static Color EmberPixel(int x, int y, int w, int h)
        {
            float dx = (x + 0.5f) / w * 2f - 1f;
            float dy = (y + 0.5f) / h * 2f - 1f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            float core = 1f - Mathf.SmoothStep(0.15f, 0.32f, radius);
            float halo = Mathf.Pow(Mathf.Clamp01(1f - radius), 3f) * 0.65f;
            return White(Mathf.Max(core, halo));
        }

        private static Color StreakPixel(int x, int y, int w, int h)
        {
            float along = Mathf.Pow(x / (w - 1f), 1.4f);
            float across = 1f - Mathf.Abs((y + 0.5f) - h * 0.5f) / (h * 0.5f);
            return White(along * Mathf.Pow(Mathf.Clamp01(across), 1.3f));
        }

        private static Color VignettePixel(int x, int y, int w, int h)
        {
            float dx = (x + 0.5f) / w * 2f - 1f;
            float dy = (y + 0.5f) / h * 2f - 1f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            return new Color(0f, 0f, 0f, Mathf.Pow(Mathf.SmoothStep(0.5f, 1.42f, radius), 1.1f));
        }

        private static Color BrickPixel(int x, int y, int w, int h)
        {
            const int brickWidth = 64;
            const int brickHeight = 32;
            const int mortar = 3;
            int row = y / brickHeight;
            int shifted = x + (row % 2 == 1 ? brickWidth / 2 : 0);
            int column = (shifted / brickWidth) % (w / brickWidth);
            int localX = shifted % brickWidth;
            int localY = y % brickHeight;
            if (localX < mortar || localY < mortar)
                return Gray(0.22f + Hash(x, y) * 0.04f);

            float tone = 0.62f + Hash(column * 7 + 3, row * 13 + 5) * 0.26f;
            float speckle = (Hash(x * 3 + 11, y * 5 + 7) - 0.5f) * 0.1f;
            float bevel = localY >= brickHeight - 4 ? 0.08f : localY < mortar + 3 ? -0.1f : 0f;
            float edge = localX < mortar + 2 ? -0.05f : 0f;
            return Gray(tone + speckle + bevel + edge);
        }

        private static Color GrainPixel(int x, int y, int w, int h)
        {
            // Streaks run horizontally; integer sine periods keep the tile seamless.
            float row = Hash(0, y) * 0.6f + Hash(1, y / 2) * 0.4f;
            float wave = 0.5f + 0.5f * Mathf.Sin((x / (float)w) * Mathf.PI * 2f * 3f + y * 0.7f);
            float fine = Hash(x, y) * 0.3f;
            return White(Mathf.Clamp01(row * 0.7f + wave * 0.15f + fine) * 0.9f);
        }

        private static Color RivetPixel(int x, int y, int w, int h)
        {
            Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
            Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
            float radius = w * 0.42f;
            float distance = Vector2.Distance(point, center);
            float coverage = Mathf.Clamp01(radius + 0.5f - distance);
            float highlight = 1f - Mathf.Clamp01(Vector2.Distance(point, center + new Vector2(-4f, 4f)) / radius);
            float rim = Mathf.SmoothStep(radius - 3f, radius, distance);
            return Gray(0.55f + highlight * 0.45f - rim * 0.3f, coverage);
        }

        private static Color ArchPixel(int x, int y, int w, int h)
        {
            float radius = w * 0.5f;
            float springLine = h - radius;
            float px = x + 0.5f;
            float py = y + 0.5f;
            if (py <= springLine)
                return White(1f);

            float distance = Vector2.Distance(new Vector2(px, py), new Vector2(radius, springLine));
            return White(radius + 0.5f - distance);
        }

        private static Color RingPixel(int x, int y, int w, int h)
        {
            float dx = (x + 0.5f) / w * 2f - 1f;
            float dy = (y + 0.5f) / h * 2f - 1f;
            float distance = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.78f);
            return White(1f - Mathf.Clamp01((distance - 0.1f) / 0.05f));
        }

        private static Color StripePixel(int x, int y, int w, int h)
        {
            float phase = Mathf.Repeat(x + y + 0.5f, w);
            float half = w * 0.5f;
            float coverage = Mathf.Clamp01(Mathf.Min(phase, half - phase) + 0.5f);
            return White(phase < half ? coverage : 0f);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                n ^= n >> 16;
                return (n & 0xFFFF) / 65535f;
            }
        }
    }
}
#endif
