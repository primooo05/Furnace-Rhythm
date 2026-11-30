using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Mirrors published settings into the settings panel. Controls send changes to the settings
    /// controller through scene wiring; this view only displays the confirmed values.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceSettingsView : MonoBehaviour
    {
        [Header("Volume")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text effectsValue;

        [Header("Display")]
        [SerializeField] private TMP_Text displayModeValue;
        [SerializeField] private TMP_Text resolutionValue;
        [SerializeField] private Selectable[] displayModeControls = new Selectable[0];
        [SerializeField] private Selectable[] resolutionControls = new Selectable[0];
        [SerializeField] private TMP_Text displayNote;

        /// <summary>Assigns the controls before the scene is saved by the editor builder.</summary>
        /// <param name="sliders">Master, music, and effects sliders.</param>
        /// <param name="values">Master, music, and effects value labels.</param>
        /// <param name="displayMode">Display mode value label.</param>
        /// <param name="resolution">Resolution value label.</param>
        /// <param name="modeControls">Controls that change the display mode.</param>
        /// <param name="sizeControls">Controls that change the resolution.</param>
        /// <param name="note">Note shown when display options are unavailable.</param>
        public void Configure(Slider[] sliders, TMP_Text[] values, TMP_Text displayMode, TMP_Text resolution,
            Selectable[] modeControls, Selectable[] sizeControls, TMP_Text note)
        {
            masterSlider = sliders[0];
            musicSlider = sliders[1];
            effectsSlider = sliders[2];
            masterValue = values[0];
            musicValue = values[1];
            effectsValue = values[2];
            displayModeValue = displayMode;
            resolutionValue = resolution;
            displayModeControls = modeControls;
            resolutionControls = sizeControls;
            displayNote = note;
        }

        private void OnEnable()
        {
            FurnaceMenuEventBus.SettingsChanged += OnSettingsChanged;
            if (FurnaceMenuEventBus.CurrentSettings.HasValue)
                OnSettingsChanged(FurnaceMenuEventBus.CurrentSettings.Value);
        }

        private void OnDisable()
        {
            FurnaceMenuEventBus.SettingsChanged -= OnSettingsChanged;
        }

        private void OnSettingsChanged(FurnaceSettingsSnapshot snapshot)
        {
            SetVolume(masterSlider, masterValue, snapshot.MasterVolume);
            SetVolume(musicSlider, musicValue, snapshot.MusicVolume);
            SetVolume(effectsSlider, effectsValue, snapshot.EffectsVolume);

            if (displayModeValue != null)
                displayModeValue.text = snapshot.DisplayModeSupported
                    ? (snapshot.Fullscreen ? "FULLSCREEN" : "WINDOWED")
                    : "EDITOR WINDOW";
            if (resolutionValue != null)
                resolutionValue.text = snapshot.ResolutionLabel;

            SetInteractable(displayModeControls, snapshot.DisplayModeSupported);
            SetInteractable(resolutionControls, snapshot.ResolutionSupported);
            if (displayNote != null)
                displayNote.gameObject.SetActive(!snapshot.DisplayModeSupported);
        }

        private static void SetVolume(Slider slider, TMP_Text label, float value)
        {
            if (slider != null)
                slider.SetValueWithoutNotify(value);
            if (label != null)
                label.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        private static void SetInteractable(Selectable[] controls, bool interactable)
        {
            if (controls == null)
                return;

            foreach (Selectable control in controls)
            {
                if (control != null)
                    control.interactable = interactable;
            }
        }
    }
}
