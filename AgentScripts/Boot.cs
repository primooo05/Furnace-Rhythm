using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Opens a scene in the editor and records which scenes Play Mode passes through (agent tooling, not shipped).</summary>
public static class Boot
{
    private static string _trace = "";

    public static string Open(string path)
    {
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "active scene has unsaved changes; not switching";
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        return "opened " + path;
    }

    public static void Hook()
    {
        _trace = "";
        SceneManager.activeSceneChanged -= OnChanged;
        SceneManager.activeSceneChanged += OnChanged;
    }

    public static async Task<string> Trace(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            await Task.Yield();
        return "now=" + SceneManager.GetActiveScene().name + " trace=" + _trace;
    }

    private static void OnChanged(Scene from, Scene to)
    {
        _trace += to.name + "@" + Time.realtimeSinceStartup.ToString("0.0") + " > ";
    }
}
