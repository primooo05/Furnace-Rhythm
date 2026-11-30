#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using FurnaceRhythm.Config;
using UnityEditor;
using UnityEngine;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Derives the gameplay stage art from the concept anvil and draws the phase glyphs, then fills the
    /// <see cref="FurnaceRhythmArt"/> asset the presenter reads. Like the menu generator, files are only
    /// written when missing, so painted replacements saved under the same names are kept.
    /// </summary>
    public static class FurnaceGameplayArtGenerator
    {
        private const string _folder = "Assets/_Project/Art/Gameplay";
        private const string _conceptPath = "Assets/_Project/Art/hot_billet_anvil_concept.png";
        private const string _anvilFile = "env_anvil_base.png";
        private const string _billetFile = "env_billet_hot.png";
        private const string _billetColdFile = "env_billet_cold.png";
        private const string _artAssetPath = "Assets/_Project/Config/FurnaceRhythmArt.asset";

        // Search box for the billet in the concept image (pixels, bottom-up), measured from the art.
        private static readonly RectInt _billetSearch = new RectInt(390, 420, 316, 160);

        private static readonly Color _outline = new Color32(0x0F, 0x1A, 0x1F, 0xFF);

        /// <summary>Creates any missing gameplay art and returns the populated art definition.</summary>
        /// <param name="menuArt">Shared UI sprites from <see cref="FurnaceMenuArtGenerator"/>.</param>
        /// <returns>The art asset, or null if the concept image is missing or could not be split.</returns>
        public static FurnaceRhythmArt EnsureArt(FurnaceMenuArt menuArt)
        {
            if (menuArt == null)
                throw new ArgumentNullException(nameof(menuArt));

            if (!AssetDatabase.IsValidFolder(_folder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Gameplay");

            Rect billetRect;
            if (!EnsureStageSprites(out billetRect))
                return null;

            Sprite heat = EnsureIcon("ui_icon_heat.png", FlameCoverage, FlameTone);
            Sprite hammer = EnsureIcon("ui_icon_hammer.png", HammerCoverage, HammerTone);
            Sprite quench = EnsureIcon("ui_icon_quench.png", DropCoverage, DropTone);
            Sprite anvil = AssetDatabase.LoadAssetAtPath<Sprite>(_folder + "/" + _anvilFile);
            Sprite billet = AssetDatabase.LoadAssetAtPath<Sprite>(_folder + "/" + _billetFile);
            Sprite billetCold = AssetDatabase.LoadAssetAtPath<Sprite>(_folder + "/" + _billetColdFile);
            if (anvil == null || billet == null || billetCold == null || heat == null || hammer == null || quench == null)
            {
                Debug.LogError("Furnace Rhythm could not import the gameplay art in " + _folder + ".");
                return null;
            }

            FurnaceRhythmArt art = AssetDatabase.LoadAssetAtPath<FurnaceRhythmArt>(_artAssetPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<FurnaceRhythmArt>();
                AssetDatabase.CreateAsset(art, _artAssetPath);
            }

            art.Assign(new FurnaceRhythmArt.Sprites
            {
                AnvilBase = anvil,
                Billet = billet,
                BilletCold = billetCold,
                BilletRect = billetRect,
                Glow = menuArt.Glow,
                Ember = menuArt.Ember,
                Streak = menuArt.Streak,
                Ring = menuArt.Ring,
                Chamfer = menuArt.Chamfer,
                Rounded = menuArt.Rounded,
                Vignette = menuArt.Vignette,
                FadeVertical = menuArt.FadeVertical,
                FadeHorizontal = menuArt.FadeHorizontal,
                Rivet = menuArt.Rivet,
                Grain = menuArt.Grain,
                IconHeat = heat,
                IconHammer = hammer,
                IconQuench = quench,
                TitleMaterial = menuArt.TitleMaterial,
            });
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return art;
        }

        // ------------------------------------------------------------------ Anvil / billet split

        private static bool EnsureStageSprites(out Rect billetRect)
        {
            billetRect = default;
            string root = Directory.GetParent(Application.dataPath).FullName;
            string conceptAbsolute = Path.Combine(root, _conceptPath);
            if (!File.Exists(conceptAbsolute))
            {
                Debug.LogError("Furnace Rhythm concept art is missing at " + _conceptPath + ".");
                return false;
            }

            // Read the PNG directly so the concept's own import settings never need to allow CPU reads.
            Texture2D concept = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!concept.LoadImage(File.ReadAllBytes(conceptAbsolute)))
                {
                    Debug.LogError("Furnace Rhythm could not decode " + _conceptPath + ".");
                    return false;
                }

                int width = concept.width;
                int height = concept.height;
                Color[] pixels = concept.GetPixels();
                List<Vector2> hull = FindBilletHull(pixels, width, height);
                if (hull.Count < 3)
                {
                    Debug.LogError("Furnace Rhythm could not find the billet outline in " + _conceptPath + ".");
                    return false;
                }

                RectInt bounds = HullBounds(hull, width, height, 3);
                billetRect = new Rect(bounds.x / (float)width, bounds.y / (float)height,
                    bounds.width / (float)width, bounds.height / (float)height);

                string anvilAbsolute = Path.Combine(root, _folder, _anvilFile);
                string billetAbsolute = Path.Combine(root, _folder, _billetFile);
                string coldAbsolute = Path.Combine(root, _folder, _billetColdFile);
                if (!File.Exists(anvilAbsolute) || !File.Exists(billetAbsolute) || !File.Exists(coldAbsolute))
                {
                    float[] coverage = HullCoverage(hull, width, height, bounds);
                    WriteBillet(pixels, width, bounds, coverage, billetAbsolute, false);
                    WriteBillet(pixels, width, bounds, coverage, coldAbsolute, true);
                    AssetDatabase.ImportAsset(_folder + "/" + _billetColdFile, ImportAssetOptions.ForceSynchronousImport);
                    WriteAnvil(pixels, width, height, bounds, coverage, anvilAbsolute);
                    AssetDatabase.ImportAsset(_folder + "/" + _billetFile, ImportAssetOptions.ForceSynchronousImport);
                    AssetDatabase.ImportAsset(_folder + "/" + _anvilFile, ImportAssetOptions.ForceSynchronousImport);
                }

                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(concept);
            }
        }

        private static List<Vector2> FindBilletHull(Color[] pixels, int width, int height)
        {
            // The billet is the only shape in the search box with a dark-red outline; its convex hull is the bar.
            List<Vector2> points = new List<Vector2>();
            for (int y = _billetSearch.yMin; y < Mathf.Min(_billetSearch.yMax, height); y++)
            {
                for (int x = _billetSearch.xMin; x < Mathf.Min(_billetSearch.xMax, width); x++)
                {
                    Color c = pixels[y * width + x];
                    float luminance = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    if (c.a > 0.5f && luminance < 0.42f && c.r > c.g + 0.08f && c.r > c.b + 0.05f)
                        points.Add(new Vector2(x, y));
                }
            }

            return ConvexHull(points);
        }

        private static List<Vector2> ConvexHull(List<Vector2> points)
        {
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            List<Vector2> hull = new List<Vector2>();
            if (points.Count < 3)
                return hull;

            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 p = pass == 0 ? points[i] : points[points.Count - 1 - i];
                    while (hull.Count >= start + 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f)
                        hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }

                hull.RemoveAt(hull.Count - 1);
            }

            return hull;
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b)
        {
            return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        }

        private static RectInt HullBounds(List<Vector2> hull, int width, int height, int padding)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector2 p in hull)
            {
                minX = Mathf.Min(minX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x);
                maxY = Mathf.Max(maxY, p.y);
            }

            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - padding);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - padding);
            int x1 = Mathf.Min(width, Mathf.CeilToInt(maxX) + padding + 1);
            int y1 = Mathf.Min(height, Mathf.CeilToInt(maxY) + padding + 1);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private static float[] HullCoverage(List<Vector2> hull, int width, int height, RectInt bounds)
        {
            // Signed distance to the hull edges gives an anti-aliased mask grown by a pixel to keep the outline.
            float[] coverage = new float[bounds.width * bounds.height];
            for (int y = 0; y < bounds.height; y++)
            {
                for (int x = 0; x < bounds.width; x++)
                {
                    Vector2 p = new Vector2(bounds.x + x + 0.5f, bounds.y + y + 0.5f);
                    float inside = float.MaxValue;
                    for (int i = 0; i < hull.Count; i++)
                    {
                        Vector2 a = hull[i];
                        Vector2 b = hull[(i + 1) % hull.Count];
                        Vector2 edge = (b - a).normalized;
                        Vector2 normal = new Vector2(-edge.y, edge.x);
                        inside = Mathf.Min(inside, Vector2.Dot(p - a, normal));
                    }

                    coverage[y * bounds.width + x] = Mathf.Clamp01(inside + 1.5f);
                }
            }

            return coverage;
        }

        private static void WriteBillet(Color[] pixels, int width, RectInt bounds, float[] coverage, string path, bool quenched)
        {
            Texture2D texture = new Texture2D(bounds.width, bounds.height, TextureFormat.RGBA32, false);
            Color[] output = new Color[bounds.width * bounds.height];
            for (int y = 0; y < bounds.height; y++)
            {
                for (int x = 0; x < bounds.width; x++)
                {
                    Color c = pixels[(bounds.y + y) * width + bounds.x + x];
                    if (quenched)
                    {
                        // Map the hot bar's brightness onto a cool steel ramp; the dark outline stays dark.
                        float luminance = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                        float t = Mathf.Pow(Mathf.Clamp01((luminance - 0.18f) / 0.62f), 0.85f);
                        c = Color.Lerp(new Color(0.12f, 0.16f, 0.19f), new Color(0.66f, 0.74f, 0.76f), t);
                    }

                    c.a = coverage[y * bounds.width + x];
                    output[y * bounds.width + x] = c;
                }
            }

            texture.SetPixels(output);
            texture.Apply(false, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WriteAnvil(Color[] source, int width, int height, RectInt bounds, float[] coverage, string path)
        {
            Color[] pixels = (Color[])source.Clone();

            // Remove the bar: diffuse the surrounding anvil top into the masked pixels.
            RectInt work = new RectInt(Mathf.Max(0, bounds.x - 2), Mathf.Max(0, bounds.y - 2),
                Mathf.Min(width, bounds.xMax + 2) - Mathf.Max(0, bounds.x - 2), Mathf.Min(height, bounds.yMax + 2) - Mathf.Max(0, bounds.y - 2));
            bool[] unknown = new bool[width * height];
            for (int y = 0; y < bounds.height; y++)
            {
                for (int x = 0; x < bounds.width; x++)
                {
                    if (coverage[y * bounds.width + x] > 0.02f)
                        unknown[(bounds.y + y) * width + bounds.x + x] = true;
                }
            }

            // Grow the hole slightly so the baked outline does not survive at the rim.
            bool[] grown = (bool[])unknown.Clone();
            for (int y = work.yMin + 1; y < work.yMax - 1; y++)
            {
                for (int x = work.xMin + 1; x < work.xMax - 1; x++)
                {
                    int i = y * width + x;
                    if (unknown[i - 1] || unknown[i + 1] || unknown[i - width] || unknown[i + width])
                        grown[i] = true;
                }
            }

            for (int i = 0; i < grown.Length; i++)
            {
                if (grown[i])
                    pixels[i] = new Color(0.62f, 0.6f, 0.55f, 1f);
            }

            for (int iteration = 0; iteration < 420; iteration++)
            {
                for (int y = work.yMin + 1; y < work.yMax - 1; y++)
                {
                    for (int x = work.xMin + 1; x < work.xMax - 1; x++)
                    {
                        int i = y * width + x;
                        if (!grown[i])
                            continue;

                        Color sum = Color.clear;
                        float count = 0f;
                        int[] neighbours = { i - 1, i + 1, i - width, i + width };
                        foreach (int n in neighbours)
                        {
                            // Transparent background above the anvil must not bleed in.
                            if (pixels[n].a < 0.5f)
                                continue;
                            sum += pixels[n];
                            count += 1f;
                        }

                        if (count > 0f)
                            pixels[i] = sum / count;
                    }
                }
            }

            // Pixels above the anvil top edge were transparent before the bar covered them.
            for (int i = 0; i < grown.Length; i++)
            {
                if (grown[i])
                    pixels[i].a = 1f;
            }

            ClearAboveAnvilEdge(pixels, grown, width, work);

            // Neutralize the baked orange spill around the bar so the runtime light can drive it instead.
            RectInt spill = new RectInt(Mathf.Max(0, bounds.x - 48), Mathf.Max(0, bounds.y - 56),
                Mathf.Min(width, bounds.xMax + 48) - Mathf.Max(0, bounds.x - 48), Mathf.Min(height, bounds.yMax + 30) - Mathf.Max(0, bounds.y - 56));
            for (int y = spill.yMin; y < spill.yMax; y++)
            {
                for (int x = spill.xMin; x < spill.xMax; x++)
                {
                    int i = y * width + x;
                    Color c = pixels[i];
                    float warmth = Mathf.Clamp01((c.r - c.b - 0.16f) / 0.26f);
                    if (warmth <= 0f)
                        continue;
                    float luminance = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    Color neutral = new Color(luminance * 1.04f, luminance, luminance * 0.92f, c.a);
                    pixels[i] = Color.Lerp(c, neutral, warmth * 0.85f);
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void ClearAboveAnvilEdge(Color[] pixels, bool[] hole, int width, RectInt work)
        {
            // The anvil's back edge runs straight behind the bar. Fit it from the columns either side, then
            // make hole pixels above it transparent again and redraw the dark rim the bar used to cover.
            float sumX = 0f, sumY = 0f, sumXX = 0f, sumXY = 0f;
            int count = 0;
            int height = pixels.Length / width;
            for (int x = work.xMin - 60; x < work.xMax + 22; x++)
            {
                if ((x >= work.xMin - 8 && x < work.xMax + 2) || x < 0 || x >= width)
                    continue;
                for (int y = height - 1; y >= 0; y--)
                {
                    if (pixels[y * width + x].a <= 0.5f)
                        continue;
                    sumX += x;
                    sumY += y;
                    sumXX += x * (float)x;
                    sumXY += x * (float)y;
                    count++;
                    break;
                }
            }

            if (count < 2)
                return;
            float slope = (count * sumXY - sumX * sumY) / (count * sumXX - sumX * sumX);
            float intercept = (sumY - slope * sumX) / count;
            Color rim = new Color(0.13f, 0.17f, 0.19f, 1f);
            const float rimThickness = 4f;

            for (int y = work.yMin; y < work.yMax; y++)
            {
                for (int x = work.xMin; x < work.xMax; x++)
                {
                    int i = y * width + x;
                    if (!hole[i])
                        continue;
                    float above = y + 0.5f - (slope * (x + 0.5f) + intercept);
                    if (above > 0.5f)
                    {
                        pixels[i] = new Color(rim.r, rim.g, rim.b, Mathf.Clamp01(1f - (above - 0.5f)));
                    }
                    else if (above > -rimThickness)
                    {
                        pixels[i] = Color.Lerp(pixels[i], rim, Mathf.Clamp01(above + rimThickness));
                    }
                }
            }
        }

        // ------------------------------------------------------------------ Phase glyphs

        private static Sprite EnsureIcon(string fileName, Func<Vector2, bool> inside, Func<Vector2, float> tone)
        {
            string path = _folder + "/" + fileName;
            string absolute = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
            if (!File.Exists(absolute))
            {
                const int size = 128;
                const int samples = 3;
                const float outlinePixels = 7f;
                float[] coverage = new float[size * size];
                float[] shade = new float[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float hits = 0f;
                        float toneSum = 0f;
                        for (int sy = 0; sy < samples; sy++)
                        {
                            for (int sx = 0; sx < samples; sx++)
                            {
                                Vector2 p = new Vector2((x + (sx + 0.5f) / samples) / size * 2f - 1f,
                                    (y + (sy + 0.5f) / samples) / size * 2f - 1f);
                                if (!inside(p))
                                    continue;
                                hits += 1f;
                                toneSum += tone(p);
                            }
                        }

                        coverage[y * size + x] = hits / (samples * samples);
                        shade[y * size + x] = hits > 0f ? toneSum / hits : 1f;
                    }
                }

                // Dilate the coverage by a disc to get a dark outline that survives tinting.
                float[] outline = new float[size * size];
                int radius = Mathf.CeilToInt(outlinePixels);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float best = 0f;
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int yy = y + dy;
                            if (yy < 0 || yy >= size)
                                continue;
                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                int xx = x + dx;
                                if (xx < 0 || xx >= size)
                                    continue;
                                float falloff = Mathf.Clamp01(outlinePixels + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                                best = Mathf.Max(best, coverage[yy * size + xx] * falloff);
                            }
                        }

                        outline[y * size + x] = best;
                    }
                }

                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color body = new Color(shade[i], shade[i], shade[i], 1f);
                    Color c = Color.Lerp(_outline, body, coverage[i]);
                    c.a = Mathf.Max(outline[i], coverage[i]);
                    pixels[i] = c;
                }

                texture.SetPixels(pixels);
                texture.Apply(false, false);
                File.WriteAllBytes(absolute, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool FlameCoverage(Vector2 p)
        {
            // A tall central tongue with two shorter licks, so it never reads as a water drop.
            return Tongue(p, new Vector2(0.02f, -0.78f), 1.66f, 0.46f, 0.16f) ||
                   Tongue(p, new Vector2(-0.3f, -0.74f), 1.0f, 0.3f, -0.3f) ||
                   Tongue(p, new Vector2(0.32f, -0.74f), 1.16f, 0.28f, 0.26f) ||
                   (p.y > -0.8f && p.y < -0.42f && Mathf.Abs(p.x) < 0.56f - (p.y + 0.42f) * -0.6f);
        }

        private static float FlameTone(Vector2 p)
        {
            // A lighter inner tongue keeps the glyph readable when tinted.
            return Tongue(p, new Vector2(0.02f, -0.62f), 0.98f, 0.22f, 0.1f) ? 1f : 0.72f;
        }

        private static bool Tongue(Vector2 p, Vector2 basePoint, float height, float halfWidth, float lean)
        {
            float t = (p.y - basePoint.y) / height;
            if (t < 0f || t > 1f)
                return false;
            float width = halfWidth * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f)), 1.2f);
            return Mathf.Abs(p.x - basePoint.x - lean * t * t) < width;
        }

        private static bool HammerCoverage(Vector2 p)
        {
            Vector2 r = Rotate(p, 38f);
            bool head = Mathf.Abs(r.x) < 0.56f && Mathf.Abs(r.y - 0.42f) < 0.2f;
            bool handle = Mathf.Abs(r.x) < 0.11f && r.y > -0.82f && r.y < 0.3f;
            return head || handle;
        }

        private static float HammerTone(Vector2 p)
        {
            Vector2 r = Rotate(p, 38f);
            if (Mathf.Abs(r.y - 0.42f) < 0.2f && Mathf.Abs(r.x) < 0.56f)
                return r.y > 0.5f ? 1f : 0.82f;
            return 0.66f;
        }

        private static bool DropCoverage(Vector2 p)
        {
            // Water drop: circle at the bottom with a point at the top.
            Vector2 center = new Vector2(0f, -0.25f);
            const float radius = 0.5f;
            if ((p - center).magnitude < radius)
                return true;
            if (p.y < center.y || p.y > 0.86f)
                return false;
            float t = (p.y - center.y) / (0.86f - center.y);
            float halfWidth = radius * Mathf.Pow(1f - t, 1.25f) * Mathf.Sqrt(Mathf.Max(0f, 1f - (t * 0.2f)));
            return Mathf.Abs(p.x) < halfWidth;
        }

        private static float DropTone(Vector2 p)
        {
            Vector2 highlight = new Vector2(-0.2f, -0.12f);
            return (p - highlight).magnitude < 0.15f ? 1f : 0.8f;
        }

        private static Vector2 Rotate(Vector2 p, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
        }
    }
}
#endif
