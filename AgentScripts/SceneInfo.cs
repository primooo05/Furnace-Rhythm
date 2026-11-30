using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Reports the open scene, play start scene and build list (agent tooling, not shipped).</summary>
public static class SceneInfo
{
    public static string Get()
    {
        string start = EditorSceneManager.playModeStartScene == null ? "none" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene);
        string build = "";
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            build += scene.path + (scene.enabled ? "" : " (off)") + "; ";
        string mainMenu = "";
        var loader = UnityEngine.Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceLoadingController>();
        if (loader != null)
        {
            var so = new SerializedObject(loader);
            var it = so.GetIterator();
            while (it.NextVisible(true))
                if (it.propertyType == SerializedPropertyType.String)
                    mainMenu += it.name + "=" + it.stringValue + " ";
        }

        return "open=" + EditorSceneManager.GetActiveScene().path + " | start=" + start + " | build=" + build + " | loader: " + mainMenu;
    }
}
