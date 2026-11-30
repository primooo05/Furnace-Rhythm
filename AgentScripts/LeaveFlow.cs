using System.Reflection;
using System.Threading.Tasks;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>Walks boot, menu, shift, Escape, cancel, Escape, leave, and reports each step (agent tooling, not shipped).</summary>
public static class LeaveFlow
{
    public static async Task<string> Run(string folder)
    {
        string log = "boot scene " + SceneManager.GetActiveScene().name;
        await WaitUntil(() => SceneManager.GetActiveScene().name == "FurnaceRhythmMainMenu", 15f);
        log += " | menu " + SceneManager.GetActiveScene().name;
        await Delay(1f);
        Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceMainMenuController>().Play();
        await WaitUntil(() => SceneManager.GetActiveScene().name == "FurnaceRhythmDay1", 15f);
        await Delay(1f);
        FurnaceShift shift = Shift();
        log += " | day1 state " + shift.Snapshot.State;
        shift.PressAction();
        await Delay(0.5f);
        string cmds = "";
        System.Action<FurnaceRhythmCommand> spy = c => cmds += c + "@" + Time.frameCount + " ";
        FurnaceRhythmEventBus.CommandRequested += spy;
        var ctrl = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        var pausedField = ctrl.GetType().GetField("_paused", BindingFlags.NonPublic | BindingFlags.Instance);

        await PressEscape();
        await Delay(0.3f);
        float before = shift.Snapshot.Progress;
        ScreenCapture.CaptureScreenshot(folder + "/leave_dialog.png");
        await Delay(0.6f);
        log += " | cmds " + cmds + " paused=" + pausedField.GetValue(ctrl) + " frame " + Time.frameCount;
        log += " | esc: paused progress " + before.ToString("0.000") + " -> " + shift.Snapshot.Progress.ToString("0.000") + " state " + shift.Snapshot.State;

        await PressEscape();
        await Delay(0.3f);
        float resumed = shift.Snapshot.Progress;
        await Delay(0.2f);
        log += " | esc again: resumed " + resumed.ToString("0.000") + " -> " + shift.Snapshot.Progress.ToString("0.000") + " state " + shift.Snapshot.State;

        await PressEscape();
        await Delay(0.3f);
        FurnaceRhythmEventBus.RequestCommand(FurnaceRhythmCommand.ReturnToMenu);
        await WaitUntil(() => SceneManager.GetActiveScene().name == "FurnaceRhythmMainMenu", 15f);
        FurnaceRhythmEventBus.CommandRequested -= spy;
        log += " | all cmds " + cmds;
        log += " | confirmed: " + SceneManager.GetActiveScene().name;
        return log;
    }

    private static async Task PressEscape()
    {
        Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        await Delay(0.2f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Delay(0.05f);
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

    private static async Task WaitUntil(System.Func<bool> condition, float timeout)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition() && Time.realtimeSinceStartup - start < timeout)
            await Task.Yield();
    }
}
