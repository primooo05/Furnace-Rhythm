using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// The "leave the forge?" dialog shown when the player presses Escape during a shift. The shift stays
    /// paused while it is open. RESUME (or Escape again) closes it; MAIN MENU leaves. It only raises
    /// commands; the behavior layer owns the pause and the scene change.
    /// </summary>
    internal sealed class FurnaceLeaveConfirmPanel
    {
        private GameObject _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private Button _stay;
        private Button _leave;
        private bool _visible;
        private float _age;

        /// <summary>Gets whether the dialog is showing.</summary>
        public bool Visible => _visible;

        /// <summary>Builds the hidden dialog.</summary>
        /// <param name="parent">Full-screen rect.</param>
        /// <param name="art">Sprite source.</param>
        public void Build(RectTransform parent, FurnaceRhythmArtSource art)
        {
            RectTransform root = FurnaceUi.Stretch(FurnaceUi.Rect(parent, "Leave Confirm"));
            _root = root.gameObject;
            _group = _root.AddComponent<CanvasGroup>();
            Image scrim = FurnaceUi.Image(root, "Scrim", null, FurnaceUi.WithAlpha(new Color32(0x0A, 0x13, 0x17, 0xFF), 0.72f));
            scrim.raycastTarget = true;
            FurnaceUi.Stretch(scrim.rectTransform, -60f);

            _panel = FurnaceUi.Panel(root, "Dialog", art, FurnaceUi.Surface, out Image surface);
            FurnaceUi.Center(_panel, new Vector2(0f, 20f), new Vector2(860f, 330f));
            Transform s = surface.transform;

            Image stripe = FurnaceUi.Image(s, "Warning Stripe", null, FurnaceRhythmPalette.FactoryCoral);
            FurnaceUi.Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(800f, 4f));
            TextMeshProUGUI caption = FurnaceUi.Text(s, "Caption", "SHIFT PAUSED", 16f, FurnaceUi.Caption);
            caption.characterSpacing = 10f;
            FurnaceUi.Place(caption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(600f, 24f));
            TextMeshProUGUI title = FurnaceUi.Text(s, "Title", "LEAVE THE FORGE?", 50f, FurnaceRhythmPalette.IndustrialCream,
                TextAlignmentOptions.Center, art.TitleMaterial);
            title.characterSpacing = 6f;
            FurnaceUi.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -94f), new Vector2(800f, 60f));
            TextMeshProUGUI body = FurnaceUi.Text(s, "Body", "This shift's score and workpieces will be lost.", 22f, FurnaceUi.Caption, TextAlignmentOptions.Center);
            body.fontStyle = FontStyles.Normal;
            FurnaceUi.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -146f), new Vector2(800f, 30f));

            RectTransform buttons = FurnaceUi.Place(FurnaceUi.Rect(s, "Buttons"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f),
                new Vector2(780f, 72f));
            _stay = FurnaceShiftResultsPanel.BuildButton(buttons, art, "Resume", "RESUME", "ESC", FurnaceRhythmPalette.SafetyOrange,
                new Vector2(-196f, 0f), FurnaceRhythmCommand.CancelLeave, FurnaceUiCue.Confirm);
            _leave = FurnaceShiftResultsPanel.BuildButton(buttons, art, "Leave", "MAIN MENU", null, FurnaceRhythmPalette.FactoryCoral,
                new Vector2(196f, 0f), FurnaceRhythmCommand.ReturnToMenu, FurnaceUiCue.Back);
            _stay.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _leave, selectOnLeft = _leave };
            _leave.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _stay, selectOnRight = _stay };

            _group.alpha = 0f;
            _root.SetActive(false);
        }

        /// <summary>Opens the dialog with RESUME selected, so a stray Enter never leaves the shift.</summary>
        public void Show()
        {
            if (_visible)
                return;
            _visible = true;
            _age = 0f;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            FurnaceButtonFeedback.SelectSilently(_stay);
        }

        /// <summary>Closes the dialog.</summary>
        public void Hide()
        {
            if (!_visible)
                return;
            _visible = false;
            _age = 0f;
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Advances the open and close animation.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            if (_root == null || !_root.activeSelf)
                return;

            _age += deltaTime;
            // Fast in and out: a dialog the player asked for should never feel like it is in the way.
            float t = FurnaceUi.EaseOut(Mathf.Clamp01(_age / (_visible ? 0.14f : 0.1f)));
            float shown = _visible ? t : 1f - t;
            _group.alpha = shown;
            _group.interactable = _visible;
            _group.blocksRaycasts = _visible;
            _panel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, shown);
            if (!_visible && t >= 1f)
                _root.SetActive(false);
        }
    }
}
