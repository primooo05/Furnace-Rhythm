using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Handles Escape (or the gamepad Start button) in Day 1. During a shift it asks first: it raises
    /// <see cref="FurnaceRhythmCommand.RequestLeave"/>, the view shows a confirmation, and only a confirmed
    /// <see cref="FurnaceRhythmCommand.ReturnToMenu"/> loads the menu through the loading screen. Escape again
    /// cancels. On the results screen nothing can be lost, so Escape leaves straight away.
    /// It never touches the shift itself.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceReturnToMenuController : MonoBehaviour
    {
        [SerializeField] private string loadingScene = "FurnaceRhythmLoading";
        [SerializeField] private string mainMenuScene = "FurnaceRhythmMainMenu";

        private bool _confirming;
        private FurnaceRhythmRunState _state = FurnaceRhythmRunState.Ready;

        private void OnEnable()
        {
            FurnaceRhythmEventBus.CommandRequested += OnCommandRequested;
            FurnaceRhythmEventBus.SnapshotChanged += OnSnapshotChanged;
        }

        private void OnDisable()
        {
            FurnaceRhythmEventBus.CommandRequested -= OnCommandRequested;
            FurnaceRhythmEventBus.SnapshotChanged -= OnSnapshotChanged;
        }

        private void OnSnapshotChanged(FurnaceRhythmSnapshot snapshot)
        {
            _state = snapshot.State;
        }

        private void OnCommandRequested(FurnaceRhythmCommand command)
        {
            switch (command)
            {
                case FurnaceRhythmCommand.RequestLeave:
                    _confirming = true;
                    break;
                case FurnaceRhythmCommand.CancelLeave:
                    _confirming = false;
                    break;
                case FurnaceRhythmCommand.ReturnToMenu:
                    _confirming = false;
                    ReturnToMenu();
                    break;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool back = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                        (gamepad != null && gamepad.startButton.wasPressedThisFrame);
            if (!back || FurnaceSceneLoader.IsTransitioning)
                return;

            if (_confirming)
                FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.CancelLeave);
            else if (_state == FurnaceRhythmRunState.ShiftResult)
                FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.ReturnToMenu);
            else
                FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.RequestLeave);
        }

        /// <summary>Leaves the shift for the main menu. Ignored while a transition is already running.</summary>
        public void ReturnToMenu()
        {
            if (FurnaceSceneLoader.IsTransitioning)
                return;

            // Without the front-end in the build (for example when testing Day 1 alone), stay in the shift.
            if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
            {
                Debug.LogWarning("Furnace Rhythm cannot return to the menu: '" + mainMenuScene + "' is not in Build Settings.");
                return;
            }

            FurnaceSceneLoader.TryLoadThroughLoadingScreen(mainMenuScene, loadingScene);
        }

        /// <summary>Assigns scene names before the scene is saved by the editor builder.</summary>
        /// <param name="loading">Loading screen scene name.</param>
        /// <param name="mainMenu">Main menu scene name.</param>
        public void SetScenes(string loading, string mainMenu)
        {
            loadingScene = loading;
            mainMenuScene = mainMenu;
        }
    }
}
