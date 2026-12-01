using System.Reflection;
using UnityEngine;
public static class RaceProbe
{
    public static string Scoring()
    {
        var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        if (c == null) return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " no controller";
        object shift = null;
        foreach (var f in c.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
            if (f.FieldType == typeof(FurnaceRhythm.Domain.FurnaceShift)) shift = f.GetValue(c);
        var s = ((FurnaceRhythm.Domain.FurnaceShift)shift).Scoring;
        var rec = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceShiftProgressRecorder>();
        return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " masterwork=" + s.MasterworkPoints + " cap=" + s.ComboCap
            + " goodHammer=" + s.HitPoints(false, 1, 1) + " perfectHammer=" + s.HitPoints(true, 1, 1) + " recorder=" + (rec != null);
    }
}
