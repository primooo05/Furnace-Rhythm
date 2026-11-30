#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Draws the placeholder race portraits and rarity frames in code. Every portrait shares the same 256x256
    /// head-and-shoulders framing but has its own silhouette, head features and colour identity; rarity frames are
    /// separate grey-metal sprites tinted at runtime, so rarity never recolours a portrait. Files are written only when
    /// missing, so painted replacements saved under the same names are kept.
    /// </summary>
    public static class FurnaceRacePortraitGenerator
    {
        /// <summary>Folder for race portraits.</summary>
        public const string PortraitFolder = "Assets/_Project/Art/Characters/Races";
        /// <summary>Folder for rarity frames and reveal effects.</summary>
        public const string FrameFolder = "Assets/_Project/Art/UI/Rarity";

        private const int Size = 256;
        private const int FrameSize = 288;

        /// <summary>Generates a missing portrait and imports it.</summary>
        /// <param name="raceId">Race ID, or "unknown" for the silhouette.</param>
        /// <returns>The sprite, or null if the race has no painter.</returns>
        public static Sprite EnsurePortrait(string raceId)
        {
            EnsureFolder("Assets/_Project/Art", "Characters");
            EnsureFolder("Assets/_Project/Art/Characters", "Races");
            string path = PortraitFolder + "/char_race_" + raceId + "_portrait.png";
            if (!File.Exists(Absolute(path)))
            {
                Action<Painter> paint = PainterFor(raceId);
                if (paint == null)
                    return null;
                Painter painter = new Painter(Size);
                paint(painter);
                Write(path, painter);
            }

            return Import(path, false);
        }

        /// <summary>Generates a missing rarity frame and imports it.</summary>
        /// <param name="tier">0 Common to 5 Mythic.</param>
        /// <returns>The frame sprite.</returns>
        public static Sprite EnsureFrame(int tier)
        {
            EnsureFolder("Assets/_Project/Art/UI", "Rarity");
            string[] names = { "common", "uncommon", "rare", "epic", "legendary", "mythic" };
            string path = FrameFolder + "/ui_frame_rarity_" + names[Mathf.Clamp(tier, 0, 5)] + ".png";
            if (!File.Exists(Absolute(path)))
            {
                Painter painter = new Painter(FrameSize);
                PaintFrame(painter, Mathf.Clamp(tier, 0, 5));
                Write(path, painter);
            }

            return Import(path, true);
        }

        /// <summary>Generates the rotating light-ray texture used by top-tier reveals.</summary>
        /// <returns>The ray sprite.</returns>
        public static Sprite EnsureRays()
        {
            EnsureFolder("Assets/_Project/Art/UI", "Rarity");
            string path = FrameFolder + "/ui_reveal_rays.png";
            if (!File.Exists(Absolute(path)))
            {
                Painter painter = new Painter(Size);
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        Vector2 d = new Vector2(x - 127.5f, y - 127.5f);
                        float r = d.magnitude / 128f;
                        float angle = Mathf.Atan2(d.y, d.x);
                        float ray = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle * 9f)), 6f);
                        float falloff = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 4f);
                        painter.Pixels[y * Size + x] = new Color(1f, 1f, 1f, ray * falloff * falloff);
                    }
                }

                Write(path, painter);
            }

            return Import(path, true);
        }

        // ------------------------------------------------------------------ Portraits

        private static Action<Painter> PainterFor(string raceId)
        {
            switch (raceId)
            {
                case "hearthkin": return Hearthkin;
                case "cinderborn": return Cinderborn;
                case "gearwright": return Gearwright;
                case "hammerjaw": return Hammerjaw;
                case "deepdelver": return Deepdelver;
                case "gildhand": return Gildhand;
                case "rimeborn": return Rimeborn;
                case "bellowsong": return Bellowsong;
                case "starforged": return Starforged;
                case "kilnspirit": return Kilnspirit;
                case "unknown": return Unknown;
                default: return null;
            }
        }

        private static readonly Color Ink = Hex("120C0A");

        private static void Hearthkin(Painter p)
        {
            p.Background(Hex("D08440"), Hex("4A2414"));
            p.Fill(Ellipse(128, 18, 116, 78), Hex("8A5A3A"));
            p.Fill(Box(128, 30, 54, 60, 10), Hex("5A4030"));
            p.Fill(Capsule(86, 90, 104, 0, 7), Hex("3A2A20"), 0f);
            p.Fill(Capsule(170, 90, 152, 0, 7), Hex("3A2A20"), 0f);
            p.Fill(Box(128, 86, 20, 18, 6), Hex("D8A47C"));
            p.Fill(Circle(72, 136, 13), Hex("D8A47C"));
            p.Fill(Circle(184, 136, 13), Hex("D8A47C"));
            p.Fill(Circle(128, 140, 58), Hex("E8B88E"));
            p.Fill(Max(Circle(128, 140, 60), Ellipse(128, 196, 80, 46)), Hex("6B3F22"), 0f);
            p.Fill(Sub(Ellipse(128, 104, 50, 40), Ellipse(128, 128, 60, 16)), Hex("7A4A28"));
            Eyes(p, 106, 150, 150, 150, 6.5f, Ink);
            p.Fill(Capsule(97, 164, 114, 166, 3), Hex("6B3F22"), 0f);
            p.Fill(Capsule(142, 166, 159, 164, 3), Hex("6B3F22"), 0f);
            p.Fill(Ellipse(128, 134, 10, 12), Hex("D89A70"), 0f);
            p.Fill(Circle(98, 128, 8), Hex("F09A80", 0.45f), 0f);
            p.Fill(Circle(158, 128, 8), Hex("F09A80", 0.45f), 0f);
            p.Fill(Capsule(116, 116, 140, 116, 3), Hex("4A2414"), 0f);
        }

        private static void Cinderborn(Painter p)
        {
            p.Background(Hex("9A2A14"), Hex("1A0806"));
            // Flame hair behind the head.
            p.Fill(Poly(70, 150, 84, 236, 100, 176, 118, 250, 134, 182, 156, 244, 166, 176, 190, 226, 186, 150), Hex("FF7A1E"));
            p.Fill(Poly(90, 160, 104, 214, 120, 180, 134, 226, 148, 182, 164, 212, 170, 160), Hex("FFD25A"), 0f);
            p.Fill(Ellipse(128, 16, 112, 72), Hex("2A1A16"));
            p.Fill(Poly(70, 60, 128, 34, 186, 60, 172, 80, 128, 62, 84, 80), Hex("E06A20"));
            p.Fill(Box(128, 86, 18, 18, 5), Hex("3A2826"));
            p.Fill(Poly(80, 140, 96, 92, 128, 74, 160, 92, 176, 140, 164, 186, 128, 200, 92, 186), Hex("3E2C2A"));
            // Glowing cracks.
            p.Fill(Capsule(98, 120, 110, 100, 2.2f), Hex("FF8A30"), 0f);
            p.Fill(Capsule(110, 100, 104, 86, 2f), Hex("FF8A30"), 0f);
            p.Fill(Capsule(158, 168, 146, 150, 2f), Hex("FF8A30"), 0f);
            p.Fill(Capsule(146, 150, 152, 132, 1.8f), Hex("FF8A30"), 0f);
            p.Fill(Poly(98, 150, 120, 146, 118, 140, 100, 140), Hex("FFE27A"), 2f);
            p.Fill(Poly(158, 150, 136, 146, 138, 140, 156, 140), Hex("FFE27A"), 2f);
            p.Fill(Capsule(112, 110, 144, 110, 2.5f), Hex("FF8A30"), 0f);
        }

        private static void Gearwright(Painter p)
        {
            p.Background(Hex("2F7A7A"), Hex("0E2628"));
            p.Fill(Ellipse(128, 14, 104, 74), Hex("3E4A56"));
            p.Fill(Poly(96, 88, 128, 60, 160, 88, 150, 20, 106, 20), Hex("2C3540"));
            p.Fill(Circle(128, 52, 5), Hex("D8B050"));
            p.Fill(Circle(128, 34, 5), Hex("D8B050"));
            p.Fill(Box(128, 92, 15, 18, 5), Hex("CDB494"));
            p.Fill(Ellipse(128, 146, 46, 66), Hex("DCC4A2"));
            p.Fill(Max(Ellipse(128, 150, 48, 68), Poly(70, 168, 186, 214, 186, 240, 70, 240)), Hex("2B2B33"), 0f);
            // Goggles pushed up on the forehead.
            p.Fill(Box(128, 176, 52, 7, 3), Hex("4A3A2A"));
            p.Fill(Circle(108, 178, 15), Hex("C89A3A"));
            p.Fill(Circle(148, 178, 15), Hex("C89A3A"));
            p.Fill(Circle(108, 178, 9), Hex("8FE0EC"), 0f);
            p.Fill(Circle(148, 178, 9), Hex("8FE0EC"), 0f);
            Eyes(p, 110, 144, 146, 144, 4.5f, Ink);
            // Monocle.
            p.Fill(Ring(146, 144, 11, 2f), Hex("D8B050"), 0f);
            p.Fill(Capsule(156, 136, 166, 100, 1.2f), Hex("D8B050"), 0f);
            p.Fill(Capsule(118, 108, 138, 110, 2f), Hex("7A5A48"), 0f);
            p.Fill(Poly(124, 136, 128, 120, 132, 136), Hex("C4A888"), 0f);
        }

        private static void Hammerjaw(Painter p)
        {
            p.Background(Hex("56626C"), Hex("161C22"));
            p.Fill(Ellipse(128, 22, 128, 92), Hex("4C5A48"));
            p.Fill(Circle(44, 76, 34), Hex("6A747C"));
            p.Fill(Circle(212, 76, 34), Hex("6A747C"));
            p.Fill(Box(128, 120, 74, 58, 26), Hex("7C8C6E"));
            p.Fill(Box(128, 178, 48, 28, 18), Hex("7C8C6E"));
            // Iron jaw plate and tusks.
            p.Fill(Box(128, 88, 70, 22, 8), Hex("8A9298"));
            p.Fill(Circle(78, 88, 4), Hex("C8CCCC"), 0f);
            p.Fill(Circle(178, 88, 4), Hex("C8CCCC"), 0f);
            p.Fill(Poly(98, 108, 106, 132, 112, 108), Hex("F2ECD8"));
            p.Fill(Poly(144, 108, 150, 132, 158, 108), Hex("F2ECD8"));
            Eyes(p, 110, 164, 146, 164, 4f, Ink);
            p.Fill(Box(128, 174, 40, 5, 2), Hex("3A4232"), 0f);
            p.Fill(Ellipse(128, 146, 13, 9), Hex("6A7A5C"), 0f);
        }

        private static void Deepdelver(Painter p)
        {
            p.Background(Hex("6A4A2A"), Hex("120A06"));
            p.Fill(Ellipse(128, 14, 104, 66), Hex("4C3A2A"));
            p.Fill(Box(128, 80, 16, 14, 5), Hex("94704C"));
            // Big pointed ears.
            p.Fill(Poly(84, 134, 36, 168, 88, 150), Hex("A07850"));
            p.Fill(Poly(172, 134, 220, 168, 168, 150), Hex("A07850"));
            p.Fill(Circle(128, 128, 50), Hex("A88056"));
            // Mining helmet with lamp.
            p.Fill(Sub(Ellipse(128, 160, 60, 50), Box(128, 120, 80, 36, 0)), Hex("C8A23A"));
            p.Fill(Box(128, 158, 64, 6, 3), Hex("8A6A20"), 0f);
            p.Fill(Circle(128, 190, 26), Hex("FFF6B0", 0.25f), 0f);
            p.Fill(Circle(128, 184, 12), Hex("FFF2A0"));
            // Large dark eyes with lamp glints.
            Eyes(p, 110, 132, 146, 132, 8f, Hex("1A1210"));
            p.Fill(Circle(113, 135, 2.5f), Hex("FFF2C0"), 0f);
            p.Fill(Circle(149, 135, 2.5f), Hex("FFF2C0"), 0f);
            // Braided beard.
            p.Fill(Ellipse(128, 98, 30, 18), Hex("D8D0C0"));
            p.Fill(Capsule(116, 92, 112, 50, 6), Hex("D8D0C0"));
            p.Fill(Capsule(140, 92, 144, 50, 6), Hex("D8D0C0"));
            p.Fill(Circle(112, 52, 5), Hex("C8A23A"), 0f);
            p.Fill(Circle(144, 52, 5), Hex("C8A23A"), 0f);
        }

        private static void Gildhand(Painter p)
        {
            p.Background(Hex("6A2244"), Hex("1A0812"));
            p.Fill(Ellipse(128, 12, 108, 72), Hex("3A1840"));
            p.Fill(Poly(80, 76, 128, 40, 176, 76, 164, 82, 128, 56, 92, 82), Hex("E8B84A"));
            p.Fill(Box(128, 90, 14, 20, 5), Hex("D8B898"));
            p.Fill(Ellipse(128, 150, 42, 62), Hex("ECCCAA"));
            p.Fill(Max(Ellipse(128, 156, 46, 66), Poly(70, 172, 186, 172, 186, 240, 70, 240)), Hex("1E1426"), 0f);
            // Gold circlet with a gem, and earrings.
            p.Fill(Box(128, 176, 44, 5, 2), Hex("E8B84A"), 0f);
            p.Fill(Poly(128, 192, 120, 180, 128, 170, 136, 180), Hex("4ADCC0"));
            p.Fill(Circle(86, 128, 6), Hex("E8B84A"));
            p.Fill(Circle(170, 128, 6), Hex("E8B84A"));
            p.Fill(Poly(104, 152, 120, 150, 120, 146, 104, 146), Ink, 0f);
            p.Fill(Poly(152, 152, 136, 150, 136, 146, 152, 146), Ink, 0f);
            p.Fill(Capsule(114, 112, 142, 116, 2f), Hex("8A3A4A"), 0f);
            p.Fill(Poly(124, 140, 128, 122, 132, 140), Hex("D4AE8E"), 0f);
        }

        private static void Rimeborn(Painter p)
        {
            p.Background(Hex("7AB8D8"), Hex("162A3A"));
            p.Fill(Ellipse(80, 96, 34, 80), Hex("EEF6FF"));
            p.Fill(Ellipse(176, 96, 34, 80), Hex("EEF6FF"));
            p.Fill(Ellipse(128, 16, 110, 70), Hex("2E4E66"));
            p.Fill(Ellipse(128, 70, 96, 18), Hex("E0F0FA"));
            p.Fill(Box(128, 90, 14, 18, 5), Hex("BCD8E6"));
            p.Fill(Ellipse(128, 146, 44, 58), Hex("D2E8F2"));
            // Ice crown.
            p.Fill(Poly(86, 182, 94, 236, 108, 192, 128, 248, 148, 192, 162, 236, 170, 182, 128, 196), Hex("A8E8FF"));
            p.Fill(Max(Ellipse(128, 160, 48, 50), Poly(72, 176, 184, 176, 184, 240, 72, 240)), Hex("F4FAFF"), 0f);
            Eyes(p, 110, 148, 146, 148, 5f, Hex("2A90C0"));
            p.Fill(Capsule(118, 116, 138, 116, 2f), Hex("6A98B0"), 0f);
            p.Fill(Poly(76, 60, 70, 40, 84, 54), Hex("E0F0FA"), 0f);
        }

        private static void Bellowsong(Painter p)
        {
            p.Background(Hex("C8962E"), Hex("2E1E08"));
            p.Fill(Ellipse(128, 14, 106, 70), Hex("2E5A66"));
            p.Fill(Box(128, 40, 100, 6, 2), Hex("E8C060"), 0f);
            p.Fill(Box(128, 60, 100, 6, 2), Hex("E8C060"), 0f);
            p.Fill(Box(128, 84, 16, 14, 5), Hex("6E9450"));
            // Pleated bellows ears.
            p.Fill(Poly(78, 150, 30, 176, 30, 112), Hex("9A6A3A"));
            p.Fill(Poly(178, 150, 226, 176, 226, 112), Hex("9A6A3A"));
            p.Fill(Capsule(40, 120, 40, 168, 2f), Hex("5A3A1A"), 0f);
            p.Fill(Capsule(216, 120, 216, 168, 2f), Hex("5A3A1A"), 0f);
            p.Fill(Circle(128, 136, 54), Hex("82AA5C"));
            // Curled horns.
            p.Fill(Sub(Ring(90, 196, 22, 8), Box(108, 180, 20, 18, 0)), Hex("E8DCC0"));
            p.Fill(Sub(Ring(166, 196, 22, 8), Box(148, 180, 20, 18, 0)), Hex("E8DCC0"));
            Eyes(p, 108, 146, 148, 146, 7f, Ink);
            p.Fill(Circle(110, 149, 2.4f), Color.white, 0f);
            p.Fill(Circle(150, 149, 2.4f), Color.white, 0f);
            // Wide singing mouth.
            p.Fill(Sub(Ellipse(128, 112, 26, 16), Ellipse(128, 124, 30, 10)), Hex("3A1A14"));
            p.Fill(Circle(96, 124, 8), Hex("E89A60", 0.4f), 0f);
            p.Fill(Circle(160, 124, 8), Hex("E89A60", 0.4f), 0f);
        }

        private static void Starforged(Painter p)
        {
            p.Background(Hex("1E2A5A"), Hex("05060E"));
            uint seed = 7;
            for (int i = 0; i < 40; i++)
            {
                float x = Next(ref seed) * 256f, y = Next(ref seed) * 256f;
                p.Fill(Circle(x, y, 0.8f + Next(ref seed) * 1.4f), new Color(1f, 1f, 1f, 0.5f + Next(ref seed) * 0.5f), 0f);
            }

            p.Fill(Ellipse(128, 16, 110, 72), Hex("2A2E5C"));
            p.Fill(Poly(46, 70, 70, 112, 104, 74, 80, 46), Hex("9FB4FF"));
            p.Fill(Poly(210, 70, 186, 112, 152, 74, 176, 46), Hex("9FB4FF"));
            p.Fill(Box(128, 88, 16, 18, 5), Hex("343A78"));
            p.Fill(Ellipse(128, 144, 46, 58), Hex("3E4488"));
            // Meteor-shard crest.
            p.Fill(Poly(128, 248, 104, 186, 118, 194, 128, 176, 138, 194, 152, 186), Hex("C8D6FF"));
            p.Fill(Poly(128, 232, 116, 192, 128, 184, 140, 192), Hex("FFFFFF"), 0f);
            for (int i = 0; i < 10; i++)
            {
                float x = 92f + Next(ref seed) * 72f, y = 100f + Next(ref seed) * 90f;
                p.Fill(Circle(x, y, 1.2f), new Color(0.85f, 0.9f, 1f, 0.9f), 0f);
            }

            p.Fill(Ellipse(110, 146, 9, 4.5f), Hex("F4F8FF"), 2f);
            p.Fill(Ellipse(146, 146, 9, 4.5f), Hex("F4F8FF"), 2f);
            p.Fill(Circle(128, 146, 26), new Color(0.75f, 0.82f, 1f, 0.12f), 0f);
            p.Fill(Capsule(118, 112, 138, 112, 2f), Hex("1A1E44"), 0f);
        }

        private static void Kilnspirit(Painter p)
        {
            p.Background(Hex("3A1A0E"), Hex("060302"));
            p.Fill(Circle(128, 128, 120), new Color(1f, 0.45f, 0.15f, 0.18f), 0f);
            // A body made of flame, no solid shoulders.
            p.Fill(Poly(40, 0, 62, 70, 52, 40, 90, 96, 128, 70, 166, 96, 204, 40, 194, 70, 216, 0), Hex("FF6A20"));
            p.Fill(Poly(70, 0, 96, 60, 128, 44, 160, 60, 186, 0), Hex("FFB040"), 0f);
            // Teardrop flame head.
            p.Fill(Min(Circle(128, 128, 54), Poly(80, 146, 128, 252, 176, 146)), Hex("FF8A2A"));
            p.Fill(Min(Circle(128, 124, 36), Poly(98, 136, 128, 214, 158, 136)), Hex("FFD070"), 0f);
            p.Fill(Circle(128, 112, 18), Hex("FFF4D8"), 0f);
            // Cracked kiln-clay mask over half the face.
            p.Fill(Max(Circle(128, 128, 48), Poly(128, 60, 200, 60, 200, 200, 128, 200, 136, 150, 124, 120)), Hex("D8C8B0"));
            p.Fill(Capsule(150, 172, 160, 140, 1.5f), Hex("6A5040"), 0f);
            p.Fill(Capsule(160, 140, 152, 116, 1.5f), Hex("6A5040"), 0f);
            // Hollow eyes.
            p.Fill(Ellipse(108, 138, 9, 12), Hex("2A0A04"), 0f);
            p.Fill(Ellipse(148, 138, 9, 12), Hex("2A0A04"), 0f);
            p.Fill(Circle(108, 136, 3), Hex("FFE6A0"), 0f);
            p.Fill(Circle(148, 136, 3), Hex("FFE6A0"), 0f);
        }

        private static void Unknown(Painter p)
        {
            p.Background(Hex("22343A"), Hex("080E10"));
            p.Fill(Ellipse(128, 18, 112, 76), Hex("0E181C"), 0f);
            p.Fill(Box(128, 86, 18, 18, 6), Hex("0E181C"), 0f);
            p.Fill(Circle(128, 140, 58), Hex("0E181C"), 0f);
            p.Fill(Ring(128, 128, 112, 1.5f), new Color(1f, 0.6f, 0.25f, 0.35f), 0f);
        }

        private static void Eyes(Painter p, float lx, float ly, float rx, float ry, float r, Color color)
        {
            p.Fill(Ellipse(lx, ly, r, r * 1.15f), color, 0f);
            p.Fill(Ellipse(rx, ry, r, r * 1.15f), color, 0f);
        }

        // ------------------------------------------------------------------ Frames

        private static void PaintFrame(Painter p, int tier)
        {
            const float c = 143.5f;
            float outer = 140f, inner = 124f - (tier >= 4 ? 2f : 0f);
            Func<Vector2, float> band = Sub(Box(c, c, outer, outer, 10), Box(c, c, inner, inner, 4));
            p.Metal(band, 0.78f, 0f);
            p.Metal(Sub(Box(c, c, outer - 3f, outer - 3f, 8), Box(c, c, outer - 5f, outer - 5f, 7)), 1f, 0f);
            if (tier >= 2)
                p.Metal(Sub(Box(c, c, inner + 3f, inner + 3f, 5), Box(c, c, inner + 1.5f, inner + 1.5f, 4)), 1f, 0f);

            float[] corners = { -1f, 1f };
            foreach (float sx in corners)
            {
                foreach (float sy in corners)
                {
                    float x = c + sx * 132f, y = c + sy * 132f;
                    if (tier == 0)
                        p.Metal(Circle(x, y, 5f), 1f, 1.5f);
                    if (tier >= 1)
                    {
                        // Corner brackets.
                        p.Metal(Capsule(x, y, x - sx * 34f, y, 4f), 0.95f, 1.5f);
                        p.Metal(Capsule(x, y, x, y - sy * 34f, 4f), 0.95f, 1.5f);
                    }

                    if (tier >= 2)
                        p.Metal(Poly(x, y + 10f, x + 10f, y, x, y - 10f, x - 10f, y), 1f, 1.5f);
                    if (tier >= 5)
                        p.Metal(Circle(x, y, 6f), 0.6f, 1f);
                }
            }

            if (tier >= 3)
            {
                // Side spikes at the middle of each edge.
                p.Metal(Poly(c - 14f, 284f, c, 287f, c + 14f, 284f, c, 266f), 1f, 1.5f);
                p.Metal(Poly(c - 14f, 4f, c, 1f, c + 14f, 4f, c, 22f), 1f, 1.5f);
                p.Metal(Poly(4f, c - 14f, 1f, c, 4f, c + 14f, 22f, c), 1f, 1.5f);
                p.Metal(Poly(284f, c - 14f, 287f, c, 284f, c + 14f, 266f, c), 1f, 1.5f);
            }

            if (tier >= 4)
            {
                // Crest on the top edge.
                p.Metal(Poly(c - 44f, 276f, c - 24f, 287f, c, 280f, c + 24f, 287f, c + 44f, 276f, c, 262f), 1f, 1.5f);
                p.Metal(Circle(c, 276f, 6f), 0.55f, 1f);
            }

            if (tier >= 5)
            {
                // Flame tongues licking out of the band.
                for (int i = 0; i < 16; i++)
                {
                    float t = i / 16f;
                    float x = 18f + t * 252f;
                    float h = 8f + 6f * Mathf.Sin(i * 1.7f);
                    p.Metal(Poly(x - 6f, 276f, x + 2f, 276f + h, x + 6f, 276f), 0.9f, 1f);
                    p.Metal(Poly(x - 6f, 12f, x - 2f, 12f - h, x + 6f, 12f), 0.9f, 1f);
                }
            }
        }

        // ------------------------------------------------------------------ Rasterizer

        private sealed class Painter
        {
            public readonly int Dimension;
            public readonly Color[] Pixels;

            public Painter(int size)
            {
                Dimension = size;
                Pixels = new Color[size * size];
            }

            public void Background(Color centre, Color edge)
            {
                for (int y = 0; y < Dimension; y++)
                {
                    for (int x = 0; x < Dimension; x++)
                    {
                        float r = new Vector2(x - Dimension * 0.5f, y - Dimension * 0.62f).magnitude / (Dimension * 0.78f);
                        Pixels[y * Dimension + x] = Color.Lerp(centre, edge, Mathf.SmoothStep(0f, 1f, r));
                    }
                }
            }

            // Draws a shape with a dark outline and top-lit shading.
            public void Fill(Func<Vector2, float> sdf, Color color, float outline = 3f)
            {
                for (int y = 0; y < Dimension; y++)
                {
                    for (int x = 0; x < Dimension; x++)
                    {
                        Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
                        float d = sdf(point);
                        if (d > outline + 1f)
                            continue;

                        int index = y * Dimension + x;
                        if (outline > 0f)
                            Blend(index, Ink, Mathf.Clamp01(outline + 0.5f - d) * color.a);
                        float shade = Mathf.Lerp(0.8f, 1.12f, y / (float)Dimension);
                        // A thin highlight just inside the top edge gives each shape a painted rim.
                        float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 4f) / 2.5f) * 0.12f;
                        Color lit = new Color(color.r * shade + rim, color.g * shade + rim, color.b * shade + rim, color.a);
                        Blend(index, lit, Mathf.Clamp01(0.5f - d) * color.a);
                    }
                }
            }

            // Draws grey bevelled metal (tinted at runtime) with a dark edge.
            public void Metal(Func<Vector2, float> sdf, float brightness, float outline)
            {
                for (int y = 0; y < Dimension; y++)
                {
                    for (int x = 0; x < Dimension; x++)
                    {
                        Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
                        float d = sdf(point);
                        if (d > outline + 1f)
                            continue;

                        int index = y * Dimension + x;
                        if (outline > 0f)
                            Blend(index, new Color(0.08f, 0.08f, 0.08f, 1f), Mathf.Clamp01(outline + 0.5f - d));
                        float bevel = Mathf.Clamp01(-d / 6f);
                        float light = (0.55f + 0.35f * (x + y) / (2f * Dimension)) * brightness * (0.75f + 0.25f * bevel);
                        Blend(index, new Color(light, light, light, 1f), Mathf.Clamp01(0.5f - d));
                    }
                }
            }

            private void Blend(int index, Color color, float alpha)
            {
                if (alpha <= 0f)
                    return;
                Color under = Pixels[index];
                float outAlpha = alpha + under.a * (1f - alpha);
                if (outAlpha <= 0f)
                    return;
                Color mixed = (color * alpha + under * under.a * (1f - alpha)) / outAlpha;
                mixed.a = outAlpha;
                Pixels[index] = mixed;
            }
        }

        private static Func<Vector2, float> Circle(float x, float y, float r)
        {
            Vector2 c = new Vector2(x, y);
            return p => (p - c).magnitude - r;
        }

        private static Func<Vector2, float> Ring(float x, float y, float r, float width)
        {
            Vector2 c = new Vector2(x, y);
            return p => Mathf.Abs((p - c).magnitude - r) - width;
        }

        private static Func<Vector2, float> Ellipse(float x, float y, float rx, float ry)
        {
            Vector2 c = new Vector2(x, y);
            float scale = Mathf.Min(rx, ry);
            return p =>
            {
                Vector2 q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
                return (q.magnitude - 1f) * scale;
            };
        }

        private static Func<Vector2, float> Box(float x, float y, float hx, float hy, float round)
        {
            return p =>
            {
                Vector2 d = new Vector2(Mathf.Abs(p.x - x) - hx + round, Mathf.Abs(p.y - y) - hy + round);
                return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
            };
        }

        private static Func<Vector2, float> Capsule(float ax, float ay, float bx, float by, float r)
        {
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by);
            return p =>
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-5f, Vector2.Dot(ba, ba)));
                return (pa - ba * h).magnitude - r;
            };
        }

        // Exact signed distance to a polygon (works for concave shapes).
        private static Func<Vector2, float> Poly(params float[] xy)
        {
            Vector2[] v = new Vector2[xy.Length / 2];
            for (int i = 0; i < v.Length; i++)
                v[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return p =>
            {
                float d = Vector2.Dot(p - v[0], p - v[0]);
                float s = 1f;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
                {
                    Vector2 e = v[j] - v[i], w = p - v[i];
                    Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-5f, Vector2.Dot(e, e)));
                    d = Mathf.Min(d, Vector2.Dot(b, b));
                    bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                        s = -s;
                }

                return s * Mathf.Sqrt(d);
            };
        }

        private static Func<Vector2, float> Min(Func<Vector2, float> a, Func<Vector2, float> b)
        {
            return p => Mathf.Min(a(p), b(p));
        }

        private static Func<Vector2, float> Max(Func<Vector2, float> a, Func<Vector2, float> b)
        {
            return p => Mathf.Max(a(p), b(p));
        }

        private static Func<Vector2, float> Sub(Func<Vector2, float> a, Func<Vector2, float> b)
        {
            return p => Mathf.Max(a(p), -b(p));
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            color.a = alpha;
            return color;
        }

        private static float Next(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return (state >> 8) / 16777216f;
        }

        // ------------------------------------------------------------------ Files

        private static void Write(string path, Painter painter)
        {
            Texture2D texture = new Texture2D(painter.Dimension, painter.Dimension, TextureFormat.RGBA32, false);
            texture.SetPixels(painter.Pixels);
            texture.Apply(false, false);
            File.WriteAllBytes(Absolute(path), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Sprite Import(string path, bool uiFolder)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;

            // Portraits sit outside Art/UI, so the art-folder preset already imports them as sprites; frames need explicit settings.
            if (uiFolder && (importer.textureType != TextureImporterType.Sprite || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static string Absolute(string assetPath)
        {
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
        }
    }
}
#endif
