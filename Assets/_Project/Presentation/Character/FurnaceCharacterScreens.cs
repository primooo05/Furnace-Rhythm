using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Shows the panel for the current character-screen step and keeps keyboard focus on it. Display state only.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceCharacterScreens : MonoBehaviour
    {
        [SerializeField] private FurnaceMenuTransition introPanel;
        [SerializeField] private FurnaceMenuTransition revealPanel;
        [SerializeField] private FurnaceMenuTransition profilePanel;
        [SerializeField] private Selectable introFocus;
        [SerializeField] private Selectable resultFocus;
        [SerializeField] private Selectable profileFocus;

        private FurnaceCharacterStage _stage = FurnaceCharacterStage.None;
        private bool _locked;

        /// <summary>Assigns panels before the scene is saved by the editor builder.</summary>
        /// <param name="intro">Intro panel.</param>
        /// <param name="reveal">Awakening and result panel.</param>
        /// <param name="profile">Profile panel.</param>
        /// <param name="introDefault">Focus on the intro.</param>
        /// <param name="resultDefault">Focus on the result.</param>
        /// <param name="profileDefault">Focus on the profile.</param>
        public void Configure(FurnaceMenuTransition intro, FurnaceMenuTransition reveal, FurnaceMenuTransition profile, Selectable introDefault,
            Selectable resultDefault, Selectable profileDefault)
        {
            introPanel = intro;
            revealPanel = reveal;
            profilePanel = profile;
            introFocus = introDefault;
            resultFocus = resultDefault;
            profileFocus = profileDefault;
        }

        /// <summary>Stops focus changes while the screen fades out.</summary>
        public void Lock()
        {
            _locked = true;
        }

        /// <summary>Allows focus changes again after a refused departure.</summary>
        public void Unlock()
        {
            _locked = false;
        }

        private void Awake()
        {
            foreach (FurnaceMenuTransition panel in new[] { introPanel, revealPanel, profilePanel })
            {
                if (panel != null)
                    panel.HideImmediate();
            }
        }

        private void OnEnable()
        {
            FurnaceCharacterEventBus.StageChanged += OnStage;
            if (FurnaceCharacterEventBus.CurrentStage.HasValue)
                OnStage(FurnaceCharacterEventBus.CurrentStage.Value);
        }

        private void OnDisable()
        {
            FurnaceCharacterEventBus.StageChanged -= OnStage;
        }

        private void Update()
        {
            if (_locked)
                return;

            Selectable focus = CurrentFocus();
            EventSystem eventSystem = EventSystem.current;
            if (focus == null || eventSystem == null || !focus.gameObject.activeInHierarchy)
                return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy)
                FurnaceButtonFeedback.SelectSilently(focus);
        }

        private void OnStage(FurnaceCharacterStageSnapshot snapshot)
        {
            if (snapshot.Stage == _stage)
                return;

            _stage = snapshot.Stage;
            Toggle(introPanel, _stage == FurnaceCharacterStage.Intro);
            Toggle(revealPanel, _stage == FurnaceCharacterStage.Awakening || _stage == FurnaceCharacterStage.Result);
            Toggle(profilePanel, _stage == FurnaceCharacterStage.Profile);

            // Drop the old focus so Update moves it to the new panel's default control.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private Selectable CurrentFocus()
        {
            switch (_stage)
            {
                case FurnaceCharacterStage.Intro: return introFocus;
                case FurnaceCharacterStage.Result: return resultFocus;
                case FurnaceCharacterStage.Profile: return profileFocus;
                default: return null;
            }
        }

        private static void Toggle(FurnaceMenuTransition panel, bool visible)
        {
            if (panel == null)
                return;
            if (visible)
                panel.Show();
            else
                panel.Hide();
        }
    }
}
