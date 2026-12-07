using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// The main menu's redeem-code panel. It sends the typed code to the redeem controller and shows the outcome it publishes;
    /// it never grants anything itself.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRedeemView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField codeField;
        [SerializeField] private TMP_Text headline;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private TMP_Text target;
        [SerializeField] private Image accent;

        private static readonly Color Idle = new Color(0.36f, 0.85f, 0.92f);
        private static readonly Color Refused = new Color(1f, 0.45f, 0.42f);

        /// <summary>Assigns the controls before the scene is saved by the editor builder.</summary>
        /// <param name="field">Code input.</param>
        /// <param name="headlineText">Outcome headline.</param>
        /// <param name="detailText">Outcome detail.</param>
        /// <param name="targetText">Receiving smith.</param>
        /// <param name="accentImage">Bar tinted by the outcome.</param>
        public void Configure(TMP_InputField field, TMP_Text headlineText, TMP_Text detailText, TMP_Text targetText, Image accentImage)
        {
            codeField = field;
            headline = headlineText;
            detail = detailText;
            target = targetText;
            accent = accentImage;
        }

        /// <summary>Submits the typed code (wired to the REDEEM button and the field's Enter key).</summary>
        public void Submit()
        {
            if (codeField != null)
                FurnaceMenuEventBus.RequestRedeem(codeField.text);
        }

        /// <summary>Submits a code from the field's Enter key.</summary>
        /// <param name="code">Typed code.</param>
        public void SubmitText(string code)
        {
            FurnaceMenuEventBus.RequestRedeem(code);
        }

        private void OnEnable()
        {
            FurnaceMenuEventBus.RedeemChanged += Show;
            if (FurnaceMenuEventBus.CurrentRedeem != null)
                Show(FurnaceMenuEventBus.CurrentRedeem);
        }

        private void OnDisable()
        {
            FurnaceMenuEventBus.RedeemChanged -= Show;
        }

        private void Show(FurnaceRedeemSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            Color color = !snapshot.Attempted ? Idle
                : snapshot.Success && ColorUtility.TryParseHtmlString(snapshot.AccentColor, out Color parsed) ? parsed
                : snapshot.Success ? Idle : Refused;

            if (headline != null)
            {
                headline.text = snapshot.Headline;
                headline.color = snapshot.Attempted ? color : Color.white;
            }

            if (detail != null)
                detail.text = snapshot.Detail;
            if (target != null)
                target.text = string.IsNullOrEmpty(snapshot.TargetName) ? "NO SMITH YET" : "REDEEMING FOR  " + snapshot.TargetName.ToUpperInvariant();
            if (accent != null)
                accent.color = color;
            if (snapshot.Success && codeField != null)
                codeField.SetTextWithoutNotify(string.Empty);
        }
    }
}
