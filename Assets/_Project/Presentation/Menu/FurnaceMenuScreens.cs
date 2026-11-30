using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Switches between the main menu's side panels (shop, settings, credits) and keeps keyboard
    /// focus sensible. Panel visibility is display state only, so this stays in the view layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceMenuScreens : MonoBehaviour
    {
        [SerializeField] private FurnaceMenuTransition[] panels = new FurnaceMenuTransition[0];
        [Tooltip("Control focused when each panel opens, matched by index.")]
        [SerializeField] private Selectable[] panelFocus = new Selectable[0];
        [Tooltip("Control focused when no panel is open.")]
        [SerializeField] private Selectable defaultFocus;
        [Tooltip("Seconds before the default control is focused, so the intro finishes first.")]
        [SerializeField, Min(0f)] private float initialFocusDelay = 0.9f;

        private int _openIndex = -1;
        private GameObject _returnFocus;
        private float _focusAt;
        private bool _locked;

        /// <summary>Configures panels before the scene is saved by the editor builder.</summary>
        /// <param name="menuPanels">Side panels.</param>
        /// <param name="focus">First control for each panel.</param>
        /// <param name="menuDefault">Control focused with no panel open.</param>
        public void Configure(FurnaceMenuTransition[] menuPanels, Selectable[] focus, Selectable menuDefault)
        {
            panels = menuPanels;
            panelFocus = focus;
            defaultFocus = menuDefault;
        }

        private void Start()
        {
            foreach (FurnaceMenuTransition panel in panels)
            {
                if (panel != null)
                    panel.HideImmediate();
            }

            _focusAt = Time.unscaledTime + initialFocusDelay;
        }

        private void Update()
        {
            if (_locked || Time.unscaledTime < _focusAt)
                return;

            // Keep something focused so arrow keys and gamepads always have a starting point.
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy)
                FurnaceButtonFeedback.SelectSilently(CurrentFocus());
        }

        /// <summary>Opens a panel, or closes it if it is already open.</summary>
        /// <param name="index">Panel index.</param>
        public void TogglePanel(int index)
        {
            if (_locked || index < 0 || index >= panels.Length || panels[index] == null)
                return;

            if (_openIndex == index)
            {
                CloseActive();
                return;
            }

            if (_openIndex < 0)
                _returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            else
                panels[_openIndex].Hide();

            _openIndex = index;
            panels[index].Show();
            FurnaceButtonFeedback.SelectSilently(CurrentFocus());
        }

        /// <summary>Closes the open panel and returns focus to the button that opened it.</summary>
        public void CloseActive()
        {
            if (_locked || _openIndex < 0)
                return;

            panels[_openIndex].Hide();
            _openIndex = -1;
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Back);

            Selectable returnTo = _returnFocus != null ? _returnFocus.GetComponent<Selectable>() : null;
            FurnaceButtonFeedback.SelectSilently(returnTo != null && returnTo.IsActive() ? returnTo : defaultFocus);
            _returnFocus = null;
        }

        /// <summary>Handles the back input: closes the open panel if there is one.</summary>
        public void Back()
        {
            CloseActive();
        }

        /// <summary>Stops all menu navigation while the menu fades out.</summary>
        public void Lock()
        {
            _locked = true;
            FurnaceButtonFeedback.SelectSilently(null);
        }

        /// <summary>Re-enables navigation after a departure was cancelled.</summary>
        public void Unlock()
        {
            _locked = false;
        }

        private Selectable CurrentFocus()
        {
            if (_openIndex >= 0 && _openIndex < panelFocus.Length && panelFocus[_openIndex] != null)
                return panelFocus[_openIndex];
            return defaultFocus;
        }
    }
}
