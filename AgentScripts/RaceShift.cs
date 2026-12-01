using System;
using System.Reflection;
using System.Threading.Tasks;
using FurnaceRhythm.Domain;
using UnityEngine;

/// <summary>Plays one whole shift with perfect presses (one deliberate Good) to check stats recording. Agent tooling.</summary>
public static class RaceShift
{
    private static FurnaceShift Shift()
    {
        var c = UnityEngine.Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        return (FurnaceShift)c.GetType().GetField("_shift", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    }

    private static async Task Until(Func<bool> condition, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartup > end) throw new TimeoutException("wait");
            await Task.Yield();
        }
    }

    public static async Task<string> Play()
    {
        FurnaceShift shift = Shift();
        if (shift.Snapshot.State == FurnaceShiftState.Ready) shift.PressAction();
        int presses = 0;
        while (shift.Snapshot.State != FurnaceShiftState.ShiftResult)
        {
            await Until(() => shift.Snapshot.State == FurnaceShiftState.ShiftResult ||
                              (shift.Snapshot.State == FurnaceShiftState.Playing && shift.Snapshot.Progress < 0.25f), 30f);
            if (shift.Snapshot.State == FurnaceShiftState.ShiftResult) break;
            float target = shift.Snapshot.Settings.TargetCenter + (presses == 4 ? 0.06f : 0f);
            await Until(() => shift.Snapshot.State != FurnaceShiftState.Playing || shift.Snapshot.Progress >= target, 30f);
            if (shift.Snapshot.State == FurnaceShiftState.Playing) { shift.PressAction(); presses++; }
        }
        return "presses=" + presses + " score=" + shift.Snapshot.Score;
    }
}
