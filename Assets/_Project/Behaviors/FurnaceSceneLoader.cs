using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// The single route for runtime scene changes (RULES R-7.3). Every transition goes through the
    /// loading scene, which performs the real asynchronous load of the requested target.
    /// Static because the request must survive the scene change it triggers; it holds only the
    /// pending target name and a busy flag, never game state.
    /// </summary>
    public static class FurnaceSceneLoader
    {
        private static string _pendingTarget;
        private static bool _transitionInProgress;

        /// <summary>Gets whether a scene transition is already underway.</summary>
        public static bool IsTransitioning => _transitionInProgress;

        /// <summary>Opens the loading scene, which then loads <paramref name="targetScene"/>.</summary>
        /// <param name="targetScene">Scene to load after the loading screen. Must be in Build Settings.</param>
        /// <param name="loadingScene">The loading screen scene. Must be in Build Settings.</param>
        /// <returns>False when a transition is already running or a scene is unavailable.</returns>
        /// <exception cref="ArgumentException">A scene name is null or empty.</exception>
        public static bool TryLoadThroughLoadingScreen(string targetScene, string loadingScene)
        {
            if (string.IsNullOrWhiteSpace(targetScene))
                throw new ArgumentException("A target scene name is required.", nameof(targetScene));
            if (string.IsNullOrWhiteSpace(loadingScene))
                throw new ArgumentException("A loading scene name is required.", nameof(loadingScene));

            // Repeated clicks or key presses during a transition are ignored rather than queued.
            if (_transitionInProgress)
                return false;

            if (!Application.CanStreamedLevelBeLoaded(loadingScene))
            {
                Debug.LogError("Furnace Rhythm cannot open the loading scene '" + loadingScene + "'. Add it to Build Settings.");
                return false;
            }

            _pendingTarget = targetScene;
            _transitionInProgress = true;
            // The loading scene is tiny, so a synchronous load keeps the hand-off simple; the heavy
            // target load happens asynchronously inside it.
            SceneManager.LoadScene(loadingScene, LoadSceneMode.Single);
            return true;
        }

        /// <summary>Called by the loading screen to take ownership of the requested target.</summary>
        /// <param name="targetScene">The requested scene, or null when the game booted straight into the loading scene.</param>
        /// <returns>True when a target was requested by another scene.</returns>
        public static bool ClaimPendingTarget(out string targetScene)
        {
            targetScene = _pendingTarget;
            _pendingTarget = null;
            _transitionInProgress = true;
            return !string.IsNullOrEmpty(targetScene);
        }

        /// <summary>Marks the current transition as finished so new requests are accepted.</summary>
        public static void CompleteTransition()
        {
            _transitionInProgress = false;
        }

        // Clears static state when Enter Play Mode Options skip the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _pendingTarget = null;
            _transitionInProgress = false;
        }
    }
}
