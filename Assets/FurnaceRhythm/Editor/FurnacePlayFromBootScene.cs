#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Makes the editor Play button start at the loading screen, whichever scene is open, so a session
    /// always runs Loading, then Main Menu, then Day 1, as a build does. Turn it off from
    /// <c>Furnace Rhythm/Play From Loading Screen</c> to play the open scene directly (for example to test
    /// Day 1 alone). The choice is stored per user in EditorPrefs.
    /// </summary>
    [InitializeOnLoad]
    public static class FurnacePlayFromBootScene
    {
        private const string _menuPath = "Furnace Rhythm/Play From Loading Screen";
        private const string _prefKey = "FurnaceRhythm.PlayFromLoadingScreen";
        private const string _bootScenePath = "Assets/_Project/Scenes/FurnaceRhythmLoading.unity";

        static FurnacePlayFromBootScene()
        {
            // Applied after load, because the asset database may not be ready while the domain is still loading.
            EditorApplication.delayCall += Apply;
        }

        /// <summary>Gets or sets whether Play starts from the loading screen.</summary>
        public static bool Enabled
        {
            get => EditorPrefs.GetBool(_prefKey, true);
            set
            {
                EditorPrefs.SetBool(_prefKey, value);
                Apply();
            }
        }

        [MenuItem(_menuPath, false, 200)]
        private static void Toggle()
        {
            Enabled = !Enabled;
        }

        [MenuItem(_menuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(_menuPath, Enabled);
            return true;
        }

        private static void Apply()
        {
            SceneAsset boot = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(_bootScenePath) : null;
            EditorSceneManager.playModeStartScene = boot;
        }
    }
}
#endif
