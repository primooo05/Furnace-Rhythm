using System.Reflection;
using System.Threading.Tasks;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;

/// <summary>Raises results-screen commands and reports what happened (agent tooling, not shipped).</summary>
public static class Commands
{
    public static async Task<string> Replay()
    {
        FurnaceShift shift = Shift();
        string before = shift.Snapshot.State.ToString();
        FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.Replay);
        await Delay(0.2f);
        return before + " -> " + shift.Snapshot.State + " score " + shift.Snapshot.Score;
    }

    public static async Task<string> Menu()
    {
        FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.ReturnToMenu);
        await Delay(2.5f);
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    }

    private static FurnaceShift Shift()
    {
        var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        return (FurnaceShift)c.GetType().GetField("_shift", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    }

    private static async Task Delay(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            await Task.Yield();
    }
}
