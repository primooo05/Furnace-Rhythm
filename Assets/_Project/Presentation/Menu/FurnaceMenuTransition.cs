using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Fades, slides, and scales a UI group in and out. Hidden groups stop blocking input and are
    /// deactivated, so keyboard navigation can never land on an invisible control.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FurnaceMenuTransition : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.28f;
        [Tooltip("Offset applied while hidden, in reference pixels.")]
        [SerializeField] private Vector2 hiddenOffset = new Vector2(0f, -24f);
        [SerializeField, Range(0.5f, 1.5f)] private float hiddenScale = 0.97f;
        [SerializeField] private bool startVisible;
        [Tooltip("When set, the group starts hidden and shows itself after this delay (intro stagger).")]
        [SerializeField] private bool showOnStart;
        [SerializeField, Min(0f)] private float showDelay;
        [Tooltip("When set, the group starts visible and hides itself on start (fade-from-black overlays).")]
        [SerializeField] private bool hideOnStart;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _restPosition;
        private float _visibility;
        private float _target;
        private float _delay;
        private bool _initialized;

        /// <summary>Gets whether the group is showing or animating toward visible.</summary>
        public bool IsVisible => _target > 0.5f;

        /// <summary>Configures the transition before the scene is saved by the editor builder.</summary>
        /// <param name="seconds">Animation length.</param>
        /// <param name="offset">Offset while hidden.</param>
        /// <param name="scale">Scale while hidden.</param>
        /// <param name="visibleAtStart">Whether the group begins visible.</param>
        /// <param name="revealOnStart">Whether the group reveals itself on start after <paramref name="delay"/>.</param>
        /// <param name="delay">Reveal delay.</param>
        /// <param name="concealOnStart">Whether the group starts visible and hides itself on start.</param>
        public void Configure(float seconds, Vector2 offset, float scale, bool visibleAtStart, bool revealOnStart, float delay,
            bool concealOnStart)
        {
            duration = Mathf.Max(0.01f, seconds);
            hiddenOffset = offset;
            hiddenScale = scale;
            startVisible = visibleAtStart;
            showOnStart = revealOnStart;
            showDelay = Mathf.Max(0f, delay);
            hideOnStart = concealOnStart;
        }

        private void Awake()
        {
            Initialize();
        }

        private void Start()
        {
            if (showOnStart)
            {
                _delay = showDelay;
                _target = 1f;
            }
            else if (hideOnStart)
            {
                _delay = showDelay;
                _target = 0f;
            }
        }

        /// <summary>Animates the group in.</summary>
        public void Show()
        {
            Initialize();
            gameObject.SetActive(true);
            _delay = 0f;
            _target = 1f;
            _group.blocksRaycasts = true;
        }

        /// <summary>Animates the group out, then deactivates it.</summary>
        public void Hide()
        {
            Initialize();
            if (!gameObject.activeSelf)
                return;

            _delay = 0f;
            _target = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }

        /// <summary>Shows the group instantly.</summary>
        public void ShowImmediate()
        {
            Show();
            _visibility = 1f;
            ApplyVisibility();
        }

        /// <summary>Hides the group instantly.</summary>
        public void HideImmediate()
        {
            Initialize();
            _target = 0f;
            _visibility = 0f;
            ApplyVisibility();
            gameObject.SetActive(false);
        }

        private void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;
            _group = GetComponent<CanvasGroup>();
            _rect = transform as RectTransform;
            _restPosition = _rect != null ? _rect.anchoredPosition : Vector2.zero;
            bool visible = startVisible || hideOnStart;
            _visibility = visible ? 1f : 0f;
            _target = _visibility;
            ApplyVisibility();
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.unscaledDeltaTime;
                return;
            }

            if (!Mathf.Approximately(_visibility, _target))
            {
                _visibility = Mathf.MoveTowards(_visibility, _target, Time.unscaledDeltaTime / duration);
                ApplyVisibility();
            }
            else if (_target <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyVisibility()
        {
            // Ease-out on the way in and ease-in on the way out keeps both directions crisp.
            float eased = _target > 0.5f ? 1f - Mathf.Pow(1f - _visibility, 3f) : _visibility * _visibility;
            _group.alpha = eased;
            _group.interactable = _target > 0.5f && _visibility > 0.6f;
            _group.blocksRaycasts = _target > 0.5f;
            if (_rect != null)
            {
                _rect.anchoredPosition = _restPosition + hiddenOffset * (1f - eased);
                float scale = Mathf.LerpUnclamped(hiddenScale, 1f, eased);
                _rect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
