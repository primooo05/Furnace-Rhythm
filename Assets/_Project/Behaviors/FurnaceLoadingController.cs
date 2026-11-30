using System.Collections;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Performs the real asynchronous scene load behind the loading screen and publishes its progress.
    /// It never reports completion before Unity has finished loading the target, and it fails visibly
    /// instead of waiting forever when the target is missing or loading stalls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceLoadingController : MonoBehaviour
    {
        // Unity reports 0.9 once a scene is fully loaded and only waiting for activation.
        private const float _loadedThreshold = 0.9f;

        [Header("Scenes")]
        [SerializeField] private string mainMenuScene = "FurnaceRhythmMainMenu";
        [SerializeField] private string gameplayScene = "FurnaceRhythmDay1";

        [Header("Timing")]
        [Tooltip("Shortest time the loading screen stays up, so the intro reads even when loading is instant.")]
        [SerializeField, Min(0f)] private float minimumDisplaySeconds = 2.6f;
        [Tooltip("Seconds without any progress before loading is reported as failed.")]
        [SerializeField, Min(1f)] private float stallTimeoutSeconds = 20f;
        [Tooltip("Delay between reporting Ready and activating the scene; covers the view's fade-out.")]
        [SerializeField, Min(0f)] private float activationDelaySeconds = 0.7f;

        private string _targetScene;
        private AsyncOperation _operation;
        private Coroutine _routine;
        private float _startTime;
        private FurnaceLoadingState _state;

        private void Start()
        {
            _targetScene = FurnaceSceneLoader.ClaimPendingTarget(out string requested) ? requested : mainMenuScene;
            _startTime = Time.unscaledTime;
            BeginLoad();
        }

        private void OnDestroy()
        {
            // The loading scene is unloaded when the target activates, which ends the transition.
            FurnaceSceneLoader.CompleteTransition();
        }

        /// <summary>Retries after a failure. Ignored while loading is still running.</summary>
        public void Retry()
        {
            if (_state != FurnaceLoadingState.Failed)
                return;

            BeginLoad();
        }

        /// <summary>
        /// Leaves a failed load: falls back to the main menu when gameplay failed, or quits when the
        /// menu itself could not load.
        /// </summary>
        public void Abandon()
        {
            if (_state != FurnaceLoadingState.Failed)
                return;

            if (CanReturnToMenu())
            {
                _targetScene = mainMenuScene;
                // A stalled gameplay operation cannot be cancelled; dropping it lets the menu load queue behind it.
                _operation = null;
                BeginLoad();
                return;
            }

            FurnaceApplication.Quit();
        }

        /// <summary>Assigns scene names before the scene is saved by the editor builder.</summary>
        /// <param name="menuScene">Main menu scene name.</param>
        /// <param name="shiftScene">Gameplay scene name.</param>
        public void SetScenes(string menuScene, string shiftScene)
        {
            mainMenuScene = menuScene;
            gameplayScene = shiftScene;
        }

        private void BeginLoad()
        {
            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(LoadRoutine());
        }

        private IEnumerator LoadRoutine()
        {
            Publish(FurnaceLoadingState.Loading, CurrentProgress(), string.Empty);

            // Let the loading screen render one frame before the load starts competing for the main thread.
            yield return null;

            if (string.IsNullOrWhiteSpace(_targetScene) || !Application.CanStreamedLevelBeLoaded(_targetScene))
            {
                Fail("The scene '" + _targetScene + "' is not in the build.");
                yield break;
            }

            if (_operation == null)
            {
                _operation = SceneManager.LoadSceneAsync(_targetScene, LoadSceneMode.Single);
                if (_operation == null)
                {
                    Fail("Unity refused to start loading '" + _targetScene + "'.");
                    yield break;
                }

                _operation.allowSceneActivation = false;
            }

            float lastProgress = -1f;
            float stalledSeconds = 0f;
            while (_operation.progress < _loadedThreshold)
            {
                float progress = CurrentProgress();
                if (progress > lastProgress + 0.0001f)
                {
                    lastProgress = progress;
                    stalledSeconds = 0f;
                }
                else
                {
                    stalledSeconds += Time.unscaledDeltaTime;
                    if (stalledSeconds >= stallTimeoutSeconds)
                    {
                        Fail("The forge stopped responding while loading.");
                        yield break;
                    }
                }

                Publish(FurnaceLoadingState.Loading, progress, string.Empty);
                yield return null;
            }

            // Loading is complete; hold at the real 100% while the intro's minimum time elapses.
            while (Time.unscaledTime - _startTime < minimumDisplaySeconds)
            {
                Publish(FurnaceLoadingState.Loading, 1f, string.Empty);
                yield return null;
            }

            Publish(FurnaceLoadingState.Ready, 1f, string.Empty);
            float readyTime = Time.unscaledTime;
            while (Time.unscaledTime - readyTime < activationDelaySeconds)
                yield return null;

            _routine = null;
            _operation.allowSceneActivation = true;
        }

        private float CurrentProgress()
        {
            return _operation == null ? 0f : Mathf.Clamp01(_operation.progress / _loadedThreshold);
        }

        private bool CanReturnToMenu()
        {
            return !string.IsNullOrEmpty(mainMenuScene) && _targetScene != mainMenuScene &&
                   Application.CanStreamedLevelBeLoaded(mainMenuScene);
        }

        private void Fail(string reason)
        {
            _routine = null;
            // A stalled operation is kept so Retry resumes waiting instead of queuing a duplicate load.
            if (_operation != null && _operation.isDone)
                _operation = null;

            Debug.LogWarning("Furnace Rhythm loading failed: " + reason);
            Publish(FurnaceLoadingState.Failed, CurrentProgress(), reason);
        }

        private void Publish(FurnaceLoadingState state, float progress, string reason)
        {
            _state = state;
            FurnaceLoadingEventBus.Publish(new FurnaceLoadingSnapshot(
                state, progress, reason, CanReturnToMenu(), _targetScene == gameplayScene));
        }
    }
}
