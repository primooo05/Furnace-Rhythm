using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Shows loading progress, rotating forge messages, and the failure panel. The bar eases toward
    /// the real progress but never ahead of it, so it cannot claim completion early.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceLoadingView : MonoBehaviour
    {
        [Header("Progress bar")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform fillHead;
        [SerializeField] private TMP_Text percentLabel;
        [Tooltip("Maximum fill speed per second; the bar may lag real progress but never lead it.")]
        [SerializeField, Min(0.05f)] private float maxFillPerSecond = 0.55f;

        [Header("Messages")]
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private CanvasGroup statusGroup;
        [SerializeField, Min(0.5f)] private float messageSeconds = 1.6f;
        [SerializeField] private string[] menuMessages =
        {
            "Heating the forge...",
            "Preparing the anvil...",
            "Tempering the steel..."
        };
        [SerializeField] private string[] shiftMessages =
        {
            "Preparing your shift...",
            "Heating the forge...",
            "Preparing the anvil...",
            "Tempering the steel..."
        };
        [SerializeField] private string readyMessage = "The forge is ready.";

        [Header("Failure")]
        [SerializeField] private FurnaceMenuTransition errorPanel;
        [SerializeField] private TMP_Text errorReason;
        [SerializeField] private TMP_Text abandonLabel;
        [SerializeField] private Selectable retryButton;
        [SerializeField] private FurnaceMenuTransition loadingGroup;

        [Header("Screen fade")]
        [SerializeField] private FurnaceMenuTransition fadeOverlay;

        private float _displayed;
        private float _target;
        private FurnaceLoadingState _state = FurnaceLoadingState.Loading;
        private bool _isShift;
        private int _messageIndex;
        private float _messageTimer;
        private float _messageFade = 1f;
        private string _pendingMessage;

        /// <summary>Assigns the progress parts before the scene is saved by the editor builder.</summary>
        /// <param name="barFill">Fill rect stretched from the left by progress.</param>
        /// <param name="barHead">Glow that rides the leading edge.</param>
        /// <param name="percent">Percentage label.</param>
        /// <param name="status">Status message label.</param>
        /// <param name="statusFade">Group used to cross-fade messages.</param>
        public void ConfigureProgress(RectTransform barFill, RectTransform barHead, TMP_Text percent, TMP_Text status,
            CanvasGroup statusFade)
        {
            fill = barFill;
            fillHead = barHead;
            percentLabel = percent;
            statusLabel = status;
            statusGroup = statusFade;
        }

        /// <summary>Assigns the failure and fade parts before the scene is saved by the editor builder.</summary>
        /// <param name="failurePanel">Panel shown on failure.</param>
        /// <param name="reason">Failure reason label.</param>
        /// <param name="abandon">Label on the leave button.</param>
        /// <param name="retry">Retry button focused on failure.</param>
        /// <param name="progressGroup">Progress group hidden on failure.</param>
        /// <param name="fade">Full-screen fade overlay.</param>
        public void ConfigureFailure(FurnaceMenuTransition failurePanel, TMP_Text reason, TMP_Text abandon, Selectable retry,
            FurnaceMenuTransition progressGroup, FurnaceMenuTransition fade)
        {
            errorPanel = failurePanel;
            errorReason = reason;
            abandonLabel = abandon;
            retryButton = retry;
            loadingGroup = progressGroup;
            fadeOverlay = fade;
        }

        private void OnEnable()
        {
            FurnaceLoadingEventBus.LoadingChanged += OnLoadingChanged;
        }

        private void OnDisable()
        {
            FurnaceLoadingEventBus.LoadingChanged -= OnLoadingChanged;
        }

        private void Start()
        {
            if (errorPanel != null)
                errorPanel.HideImmediate();
            SetFill(0f);
            ShowMessage(CurrentMessages()[0], true);
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            _displayed = Mathf.Min(_target, Mathf.MoveTowards(_displayed, _target, maxFillPerSecond * deltaTime));
            SetFill(_displayed);
            UpdateMessages(deltaTime);
        }

        private void OnLoadingChanged(FurnaceLoadingSnapshot snapshot)
        {
            FurnaceLoadingState previous = _state;
            _state = snapshot.State;
            _isShift = snapshot.IsLoadingGameplay;
            _target = snapshot.Progress;

            if (_state == FurnaceLoadingState.Failed && previous != FurnaceLoadingState.Failed)
                ShowFailure(snapshot);
            else if (_state != FurnaceLoadingState.Failed && previous == FurnaceLoadingState.Failed)
                HideFailure();

            if (_state == FurnaceLoadingState.Ready && previous != FurnaceLoadingState.Ready)
            {
                ShowMessage(readyMessage, false);
                if (fadeOverlay != null)
                    fadeOverlay.Show();
            }
        }

        private void ShowFailure(FurnaceLoadingSnapshot snapshot)
        {
            if (errorReason != null)
                errorReason.text = snapshot.FailureReason;
            if (abandonLabel != null)
                abandonLabel.text = snapshot.CanReturnToMenu ? "MAIN MENU" : "QUIT";
            if (loadingGroup != null)
                loadingGroup.Hide();
            if (errorPanel != null)
                errorPanel.Show();
            FurnaceButtonFeedback.SelectSilently(retryButton);
        }

        private void HideFailure()
        {
            if (errorPanel != null)
                errorPanel.Hide();
            if (loadingGroup != null)
                loadingGroup.Show();
            FurnaceButtonFeedback.SelectSilently(null);
        }

        private void SetFill(float progress)
        {
            if (fill != null)
            {
                fill.anchorMax = new Vector2(progress, 1f);
                // A sliced sprite collapses oddly below its border width, so hide it until it has room.
                Image image = fill.GetComponent<Image>();
                if (image != null)
                    image.enabled = progress > 0.015f;
            }

            if (fillHead != null)
            {
                fillHead.anchorMin = new Vector2(progress, 0.5f);
                fillHead.anchorMax = new Vector2(progress, 0.5f);
            }

            if (percentLabel != null)
                percentLabel.text = Mathf.FloorToInt(progress * 100f) + "%";
        }

        private void UpdateMessages(float deltaTime)
        {
            if (statusGroup != null)
            {
                // Fade out, swap the text at the midpoint, then fade back in.
                if (_pendingMessage != null)
                {
                    _messageFade = Mathf.MoveTowards(_messageFade, 0f, deltaTime * 5f);
                    if (_messageFade <= 0f)
                    {
                        statusLabel.text = _pendingMessage;
                        _pendingMessage = null;
                    }
                }
                else
                {
                    _messageFade = Mathf.MoveTowards(_messageFade, 1f, deltaTime * 5f);
                }

                statusGroup.alpha = _messageFade;
            }

            if (_state != FurnaceLoadingState.Loading)
                return;

            _messageTimer += deltaTime;
            if (_messageTimer < messageSeconds)
                return;

            _messageTimer = 0f;
            string[] messages = CurrentMessages();
            _messageIndex = (_messageIndex + 1) % messages.Length;
            ShowMessage(messages[_messageIndex], false);
        }

        private void ShowMessage(string message, bool immediate)
        {
            if (statusLabel == null)
                return;

            if (immediate || statusGroup == null)
            {
                statusLabel.text = message;
                _pendingMessage = null;
                return;
            }

            _pendingMessage = message;
        }

        private string[] CurrentMessages()
        {
            string[] messages = _isShift ? shiftMessages : menuMessages;
            return messages != null && messages.Length > 0 ? messages : new[] { "Loading..." };
        }
    }
}
