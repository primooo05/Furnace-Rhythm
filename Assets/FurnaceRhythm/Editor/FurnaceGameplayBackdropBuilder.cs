#if UNITY_EDITOR
using FurnaceRhythm.Presentation;
using UnityEngine;
using UnityEngine.UI;
using static FurnaceRhythm.EditorTools.FurnaceMenuUiFactory;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Bakes the Day 1 workshop backdrop into the scene: the same brick wall, furnace and chains as the main
    /// menu, recomposed around a centered stage and pushed back with a dim layer so the HUD reads first.
    /// It is decoration only; the runtime HUD canvas draws on top of it.
    /// </summary>
    public static class FurnaceGameplayBackdropBuilder
    {
        private static readonly Color Midnight = FurnaceRhythmPalette.MidnightIndustrial;
        private static readonly Color Teal = FurnaceRhythmPalette.OxidizedTeal;
        private static readonly Color Orange = FurnaceRhythmPalette.SafetyOrange;
        private static readonly Color Coral = FurnaceRhythmPalette.FactoryCoral;
        private static readonly Color Cream = FurnaceRhythmPalette.IndustrialCream;

        /// <summary>Creates the backdrop canvas under the given parent.</summary>
        /// <param name="parent">Scene UI group.</param>
        /// <param name="art">Shared menu art.</param>
        public static void Build(Transform parent, FurnaceMenuArt art)
        {
            GameObject canvasObject = new GameObject("Workshop Backdrop Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Expand matches the HUD canvas, so backdrop and stage line up at every aspect ratio.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            RectTransform backdrop = Stretch(CreateRect(canvasObject.transform, "Workshop"));
            // Oversized so the wall still fills the screen when Expand adds space at the edges.
            Stretch(CreateImage(backdrop, "Base", null, Midnight).rectTransform, -600f, -400f, -600f, -400f);
            Image wall = CreateImage(backdrop, "Brick Wall", art.Brick, Hex("2B414B", 0.55f), Image.Type.Tiled, 0.62f);
            Stretch(wall.rectTransform, -600f, -400f, -600f, -400f);

            Image coolLight = CreateImage(backdrop, "Cool Window Light", art.Glow, Alpha(Teal, 0.14f));
            Place(coolLight.rectTransform, new Vector2(0.14f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(1300f, 900f));
            Image forgeLight = CreateImage(backdrop, "Forge Wall Light", art.Glow, Alpha(Orange, 0.2f));
            Place(forgeLight.rectTransform, new Vector2(0.86f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1600f, 1200f));
            forgeLight.gameObject.AddComponent<FurnaceGlowPulse>().Configure(forgeLight, 0.2f, 0.04f, 0.2f, 0.07f, 0.015f);

            FurnaceRhythmFrontEndSceneBuilder.CeilingAndFloor(backdrop, art, 250f);
            BuildRack(backdrop, art);
            FurnaceRhythmFrontEndSceneBuilder.BuildChain(backdrop, art, 0.3f, 7);
            FurnaceRhythmFrontEndSceneBuilder.BuildChain(backdrop, art, 0.69f, 5);
            FurnaceRhythmFrontEndSceneBuilder.BuildFurnace(backdrop, art);

            RectTransform ambient = Place(CreateRect(backdrop, "Workshop Embers"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(2400f, 220f));
            ambient.gameObject.AddComponent<FurnaceEmberField>().Configure(art.Ember, 18, Alpha(Orange, 0.5f), Alpha(Coral, 0f),
                new Vector2(7f, 11f), new Vector2(20f, 60f), new Vector2(3f, 6f), 0.5f, 30f, 10f, 0.4f);

            // Push the room back: everything behind the stage is quieter than the stage and HUD.
            Image dim = CreateImage(backdrop, "Depth Dim", null, Hex("0E1A1F", 0.42f));
            Stretch(dim.rectTransform, -600f, -400f, -600f, -400f);
            Image centerShade = CreateImage(backdrop, "Stage Shade", art.Glow, new Color(0f, 0f, 0f, 0.35f));
            Place(centerShade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1500f, 1000f));
            Image vignette = CreateImage(backdrop, "Vignette", art.Vignette, new Color(0f, 0f, 0f, 0.8f));
            Stretch(vignette.rectTransform, -200f, -120f, -200f, -120f);
        }

        private static void BuildRack(RectTransform backdrop, FurnaceMenuArt art)
        {
            // A pegboard of tongs and hammers on the left wall, balancing the furnace on the right.
            Color tool = Hex("2C434C");
            Color toolHead = Hex("37515A");
            RectTransform rack = Place(CreateRect(backdrop, "Tool Rack"), new Vector2(0.13f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -250f),
                new Vector2(380f, 420f));
            RectTransform board = CreatePanel(rack, "Pegboard", art, Hex("22363E"), Hex("1A2B32"), 3f);
            Place(board, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(380f, 360f));
            AddRivets(board, art, Alpha(Cream, 0.3f), 16f, 10f);

            float[] hammerX = { -120f, -40f };
            float[] hammerLength = { 190f, 150f };
            for (int i = 0; i < hammerX.Length; i++)
            {
                Image handle = CreateImage(rack, "Hammer Handle", art.Rounded, Hex("3D3A33"), Image.Type.Sliced, 5f);
                Place(handle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(hammerX[i], -40f), new Vector2(14f, hammerLength[i]));
                Image head = CreateImage(rack, "Hammer Head", art.Chamfer, toolHead, Image.Type.Sliced, 2.5f);
                Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(hammerX[i], -36f - hammerLength[i]),
                    new Vector2(66f - i * 10f, 36f));
            }

            foreach (float angle in new[] { 6f, -6f })
            {
                Image arm = CreateImage(rack, "Tong Arm", art.Rounded, tool, Image.Type.Sliced, 6f);
                Place(arm.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(60f, -36f), new Vector2(9f, 230f));
                arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            Image coil = CreateImage(rack, "Coil", art.Ring, tool);
            Place(coil.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(135f, -40f), new Vector2(70f, 70f));
            Image shelf = CreateImage(rack, "Shelf", art.Chamfer, Hex("3A5058"), Image.Type.Sliced, 3f);
            Place(shelf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(420f, 22f));
            for (int i = 0; i < 3; i++)
            {
                Image ingot = CreateImage(rack, "Finished Bar", art.Chamfer, Hex("6E8287"), Image.Type.Sliced, 3f);
                Place(ingot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(-90f, -350f + i * 20f), new Vector2(120f, 18f));
            }
        }
    }
}
#endif
