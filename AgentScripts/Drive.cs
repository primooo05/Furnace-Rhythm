using System.Reflection;
using System.Threading.Tasks;
using FurnaceRhythm.Domain;
using UnityEngine;

/// <summary>Test driver for play-testing the shift through reflection (agent tooling, not shipped).</summary>
public static class Drive
{
    private static FurnaceShift Shift()
    {
        var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        return (FurnaceShift)c.GetType().GetField("_shift", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    }

    public static string State()
    {
        var s = Shift().Snapshot;
        return s.State + " p" + s.PhaseIndex + " o" + s.OrderIndex + " prog " + s.Progress.ToString("0.00") + " score " + s.Score + " streak " + s.CurrentStreak;
    }

    public static string Start()
    {
        var shift = Shift();
        if (shift.Snapshot.State == FurnaceShiftState.Ready || shift.Snapshot.State == FurnaceShiftState.ShiftResult)
            shift.PressAction();
        return State();
    }

    /// <summary>Waits for the next live beat to reach target+offset; presses when press is true.</summary>
    public static async Task<string> At(float offset, bool press)
    {
        var shift = Shift();
        await WaitUntil(() => shift.Snapshot.State == FurnaceShiftState.Playing && shift.Snapshot.Progress < 0.25f);
        float target = shift.Snapshot.Settings.TargetCenter + offset;
        await WaitUntil(() => shift.Snapshot.State == FurnaceShiftState.Playing && shift.Snapshot.Progress >= target);
        if (press)
            shift.PressAction();
        return State() + " last " + shift.Snapshot.LastGrade;
    }

    public static async Task<string> UntilState(string state)
    {
        var shift = Shift();
        await WaitUntil(() => shift.Snapshot.State.ToString() == state);
        return State();
    }

    private static async Task WaitUntil(System.Func<bool> condition)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition() && Time.realtimeSinceStartup - start < 20f)
            await Task.Yield();
    }
}
