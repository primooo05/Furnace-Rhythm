using System;
using System.Collections;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Handles main menu actions that leave the menu (start a shift, quit) and forwards the back input.
    /// Panel navigation is presentation-only and lives in the view layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceMainMenuController : MonoBehaviour
    {
        [Header("Scenes")]
        [SerializeField] private string loadingScene = "FurnaceRhythmLoading";
        [SerializeField] private string gameplayScene = "FurnaceRhythmDay1";
        [Tooltip("Character screen: onboarding for new players, profile for existing ones.")]
        [SerializeField] private string characterScene = "FurnaceRhythmCharacter";
        [Tooltip("Forge scene: SHOP opens its workshop shop directly.")]
        [SerializeField] private string forgeScene = "FurnaceRhythmForge";

        [Header("Departure")]
        [Tooltip("Seconds to let the menu fade out before the scene changes.")]
        [SerializeField, Min(0f)] private float departureDelaySeconds = 0.45f;
        [SerializeField] private GameObject quitButton;

        [Header("Wiring")]
        [Tooltip("Raised once when the menu starts leaving (used to fade the screen).")]
        [SerializeField] private UnityEvent departureStarted = new UnityEvent();
        [Tooltip("Raised when the departure was refused, so the view can fade back in.")]
        [SerializeField] private UnityEvent departureCancelled = new UnityEvent();
        [Tooltip("Raised when Escape or the gamepad back button is pressed.")]
        [SerializeField] private UnityEvent backRequested = new UnityEvent();

        private bool _departing;

        /// <summary>Gets the event raised when the menu starts leaving.</summary>
        public UnityEvent DepartureStarted => departureStarted;

        /// <summary>Gets the event raised when a departure could not complete.</summary>
        public UnityEvent DepartureCancelled => departureCancelled;

        /// <summary>Gets the event raised when the back input is pressed.</summary>
        public UnityEvent BackRequested => backRequested;

        private void Start()
        {
            if (quitButton != null && !FurnaceApplication.CanQuit)
                quitButton.SetActive(false);
            FurnaceMenuSmith.Publish();
        }

        private void Update()
        {
            if (_departing)
                return;

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
                backRequested.Invoke();
        }

        /// <summary>
        /// Starts the way to a forging shift through the loading screen. Both paths go through the character screen:
        /// a new player gets the one-time race awakening and naming, and a returning player picks a smith from their
        /// slots before BEGIN SHIFT. Repeated calls are ignored.
        /// </summary>
        public void Play()
        {
            if (_departing || FurnaceSceneLoader.IsTransitioning)
                return;

            string target = string.IsNullOrEmpty(characterScene) ? gameplayScene : characterScene;
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Ignite);
            StartCoroutine(Depart(() => FurnaceSceneLoader.TryLoadThroughLoadingScreen(target, loadingScene)));
        }

        /// <summary>Opens the character profile (or the awakening, for a player with no character yet).</summary>
        public void OpenProfile()
        {
            if (_departing || FurnaceSceneLoader.IsTransitioning || string.IsNullOrEmpty(characterScene))
                return;

            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Confirm);
            StartCoroutine(Depart(() => FurnaceSceneLoader.TryLoadThroughLoadingScreen(characterScene, loadingScene)));
        }

        /// <summary>
        /// Opens the forge shop for the active smith. A player with no smith yet goes to the character screen to awaken one first,
        /// since purchases belong to a smith.
        /// </summary>
        public void OpenShop()
        {
            if (_departing || FurnaceSceneLoader.IsTransitioning)
                return;

            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            bool hasSmith = account != null && account.ActiveCharacter != null && !string.IsNullOrEmpty(forgeScene);
            string target = hasSmith ? forgeScene : characterScene;
            if (string.IsNullOrEmpty(target))
                return;

            if (hasSmith)
                FurnaceForgeEntry.Request(FurnaceForgeEntryPage.Shop);
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Confirm);
            StartCoroutine(Depart(() =>
            {
                bool started = FurnaceSceneLoader.TryLoadThroughLoadingScreen(target, loadingScene);
                if (!started)
                    FurnaceForgeEntry.Take();
                return started;
            }));
        }

        /// <summary>Assigns the forge scene before the scene is saved by the editor builder.</summary>
        /// <param name="forge">Forge scene name.</param>
        public void SetForgeScene(string forge)
        {
            forgeScene = forge;
        }

        /// <summary>Assigns the character screen scene before the scene is saved by the editor builder.</summary>
        /// <param name="character">Character scene name.</param>
        public void SetCharacterScene(string character)
        {
            characterScene = character;
        }

        /// <summary>Closes the game where the platform allows it.</summary>
        public void Quit()
        {
            if (_departing || !FurnaceApplication.CanQuit)
                return;

            StartCoroutine(Depart(() =>
            {
                FurnaceApplication.Quit();
                // In the Editor, leaving Play Mode takes effect after this frame; keep the menu locked.
                return true;
            }));
        }

        /// <summary>Assigns scene names before the scene is saved by the editor builder.</summary>
        /// <param name="loading">Loading screen scene name.</param>
        /// <param name="gameplay">Gameplay scene name.</param>
        /// <param name="quit">Quit button hidden on platforms that cannot quit.</param>
        public void Configure(string loading, string gameplay, GameObject quit)
        {
            loadingScene = loading;
            gameplayScene = gameplay;
            quitButton = quit;
        }

        private IEnumerator Depart(Func<bool> leave)
        {
            _departing = true;
            departureStarted.Invoke();

            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < departureDelaySeconds)
                yield return null;

            // If the transition was refused (for example a missing scene), let the player try again.
            if (!leave())
            {
                _departing = false;
                departureCancelled.Invoke();
            }
        }
    }
}
