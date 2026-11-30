using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>Platform-aware application exit, shared by the menu and the loading failure screen.</summary>
    public static class FurnaceApplication
    {
        /// <summary>Gets whether this platform lets a game close itself.</summary>
        public static bool CanQuit
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                return Application.platform != RuntimePlatform.WebGLPlayer &&
                       Application.platform != RuntimePlatform.IPhonePlayer;
#endif
            }
        }

        /// <summary>Closes the game, or leaves Play Mode in the Editor.</summary>
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            if (CanQuit)
                Application.Quit();
#endif
        }
    }
}
