using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Adds forge-styled hover, focus, press, and disabled feedback to a uGUI selectable. Pointer
    /// hover also moves keyboard focus, so mouse and keyboard always agree on the highlighted control.
    /// The background tint for each state comes from the selectable's own color transition.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        private static bool _silentSelection;

        [SerializeField] private Selectable target;
        [Tooltip("Moves and scales with the highlight; usually the button's content root.")]
        [SerializeField] private RectTransform content;
        [Tooltip("Accent bar that grows in on highlight (optional).")]
        [SerializeField] private RectTransform accent;
        [Tooltip("Soft glow faded in on highlight (optional).")]
        [SerializeField] private Graphic glow;
        [SerializeField] private TMP_Text label;

        [Header("Label colors")]
        [SerializeField] private Color labelNormal = Color.white;
        [SerializeField] private Color labelHighlighted = Color.white;
        [SerializeField] private Color labelDisabled = new Color(1f, 1f, 1f, 0.35f);

        [Header("Motion")]
        [SerializeField] private float highlightScale = 0.035f;
        [SerializeField] private float pressScale = 0.05f;
        [SerializeField] private float highlightSlide = 14f;
        [SerializeField] private float accentWidth = 8f;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.5f;
        [Tooltip("Higher is snappier. Kept fast so navigation never feels sluggish.")]
        [SerializeField, Min(1f)] private float response = 18f;

        [Header("Sound")]
        [SerializeField] private bool playClickCue = true;
        [SerializeField] private FurnaceUiCue clickCue = FurnaceUiCue.Confirm;

        private bool _selected;
        private bool _pressed;
        private float _highlight;
        private float _press;
        private Vector2 _contentRestPosition;

        /// <summary>Selects a control without playing the focus sound (for programmatic focus changes).</summary>
        /// <param name="selectable">Control to focus, or null to clear focus.</param>
        public static void SelectSilently(Selectable selectable)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            _silentSelection = true;
            try
            {
                eventSystem.SetSelectedGameObject(selectable != null ? selectable.gameObject : null);
            }
            finally
            {
                _silentSelection = false;
            }
        }

        /// <summary>Assigns the visual parts before the scene is saved by the editor builder.</summary>
        /// <param name="selectable">The control this feedback decorates.</param>
        /// <param name="contentRoot">Content that moves on highlight.</param>
        /// <param name="accentBar">Optional accent bar.</param>
        /// <param name="glowGraphic">Optional glow.</param>
        /// <param name="labelText">Optional label tinted per state.</param>
        /// <param name="normal">Label color at rest.</param>
        /// <param name="highlighted">Label color when highlighted.</param>
        public void Configure(Selectable selectable, RectTransform contentRoot, RectTransform accentBar, Graphic glowGraphic,
            TMP_Text labelText, Color normal, Color highlighted)
        {
            target = selectable;
            content = contentRoot;
            accent = accentBar;
            glow = glowGraphic;
            label = labelText;
            labelNormal = normal;
            labelHighlighted = highlighted;
            labelDisabled = new Color(normal.r, normal.g, normal.b, normal.a * 0.35f);
        }

        /// <summary>Sets which sound plays when the control is activated.</summary>
        /// <param name="play">False when another component plays its own cue.</param>
        /// <param name="cue">Cue to play.</param>
        public void SetClickCue(bool play, FurnaceUiCue cue)
        {
            playClickCue = play;
            clickCue = cue;
        }

        /// <summary>Sets how far the content slides and grows on highlight.</summary>
        /// <param name="slide">Horizontal slide in reference pixels.</param>
        /// <param name="scale">Extra scale at full highlight.</param>
        public void SetMotion(float slide, float scale)
        {
            highlightSlide = slide;
            highlightScale = scale;
        }

        private void Awake()
        {
            if (target == null)
                target = GetComponent<Selectable>();
            if (content != null)
                _contentRestPosition = content.anchoredPosition;
            Apply(true);
        }

        private void OnDisable()
        {
            _selected = false;
            _pressed = false;
            _highlight = 0f;
            _press = 0f;
            Apply(true);
        }

        private void Update()
        {
            Apply(false);
        }

        /// <inheritdoc />
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        /// <inheritdoc />
        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
        }

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && Interactable)
                _pressed = true;
        }

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
        }

        /// <inheritdoc />
        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            if (!_silentSelection && Interactable)
                FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Hover);
        }

        /// <inheritdoc />
        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            _pressed = false;
        }

        /// <inheritdoc />
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Activated();
        }

        /// <inheritdoc />
        public void OnSubmit(BaseEventData eventData)
        {
            // Keyboard activation gets the same press kick as a click.
            _press = 1f;
            Activated();
        }

        private bool Interactable => target == null || target.IsInteractable();

        private void Activated()
        {
            if (playClickCue && Interactable)
                FurnaceMenuEventBus.RequestCue(clickCue);
        }

        private void Apply(bool immediate)
        {
            bool interactable = Interactable;
            float highlightTarget = interactable && _selected ? 1f : 0f;
            float pressTarget = interactable && _pressed ? 1f : 0f;
            float blend = immediate ? 1f : 1f - Mathf.Exp(-response * Time.unscaledDeltaTime);
            _highlight = Mathf.Lerp(_highlight, highlightTarget, blend);
            _press = Mathf.Lerp(_press, pressTarget, blend);

            if (content != null)
            {
                float scale = 1f + highlightScale * _highlight - pressScale * _press;
                content.localScale = new Vector3(scale, scale, 1f);
                content.anchoredPosition = _contentRestPosition + new Vector2(highlightSlide * _highlight, 0f);
            }

            if (accent != null)
                accent.sizeDelta = new Vector2(accentWidth * _highlight, accent.sizeDelta.y);

            if (glow != null)
            {
                Color glowColor = glow.color;
                glowColor.a = glowAlpha * _highlight * (1f + 0.4f * _press);
                glow.color = glowColor;
            }

            if (label != null)
                label.color = interactable ? Color.Lerp(labelNormal, labelHighlighted, _highlight) : labelDisabled;
        }
    }
}
