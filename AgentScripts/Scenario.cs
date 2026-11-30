using System.Reflection;
using System.Threading.Tasks;
using FurnaceRhythm.Domain;
using UnityEngine;

/// <summary>Plays one scripted shift in-process and saves Game view screenshots (agent tooling, not shipped).</summary>
public static class Scenario
{
    private static FurnaceShift _shift;
    private static string _folder;
    private static readonly System.Text.StringBuilder _log = new System.Text.StringBuilder();

    public static async Task<string> Run(string folder)
    {
        _folder = folder;
        _log.Clear();
        var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        _shift = (FurnaceShift)c.GetType().GetField("_shift", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
        await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.Ready || _shift.Snapshot.State == FurnaceShiftState.ShiftResult);
        await Delay(0.4f);
        Shot("00_ready");
        _shift.PressAction();

        // P = perfect, G = good (late), E = early miss, L = no press (late miss)
        string[] plan = { "PPP", "GPG", "PEP", "LGP", "PPP" };
        for (int order = 0; order < plan.Length; order++)
        {
            for (int phase = 0; phase < 3; phase++)
            {
                char g = plan[order][phase];
                await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.Playing && _shift.Snapshot.PhaseIndex == phase && _shift.Snapshot.OrderIndex == order);
                float target = _shift.Snapshot.TravelTarget;
                if (order == 0)
                {
                    await WaitUntil(() => _shift.Snapshot.Progress >= _shift.Snapshot.TravelTarget - 0.16f);
                    Shot($"{order}{phase}_a_approach");
                    await WaitUntil(() => _shift.Snapshot.Progress >= _shift.Snapshot.TravelTarget - 0.03f);
                    Shot($"{order}{phase}_b_inperfect");
                }

                float offset = g == 'P' ? 0f : g == 'G' ? 0.085f : g == 'E' ? -0.2f : 2f;
                if (g == 'L')
                {
                    await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.Resolving);
                }
                else
                {
                    await WaitUntil(() => _shift.Snapshot.Progress >= _shift.Snapshot.TravelTarget + offset);
                    _shift.PressAction();
                }

                _log.Append(order).Append(phase).Append(":").Append(_shift.Snapshot.LastGrade).Append(" g").Append(_shift.Snapshot.GoodWindow.ToString("0.000")).Append(" b").Append(_shift.Snapshot.BeatDurationSeconds.ToString("0.00")).Append(_shift.Snapshot.MarkerReversed ? " <" : " >").Append(" ");
                if (order == 0 || order == 1 && phase != 1 || order == 2 && phase == 1 || order == 3 && phase == 0)
                {
                    await Delay(0.07f);
                    Shot($"{order}{phase}_c_hit_{g}");
                    if (order == 0)
                    {
                        await Delay(0.2f);
                        Shot($"{order}{phase}_d_after_{g}");
                    }
                }
            }

            await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.OrderResult);
            if (order <= 3)
            {
                await Delay(0.3f);
                Shot($"{order}9_order_result");
            }
        }

        await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.ShiftResult);
        await Delay(0.5f);
        Shot("90_results_reveal");
        await Delay(1.6f);
        Shot("91_results_final");
        var s = _shift.Snapshot;
        return _log + " | score " + s.Score + " P" + s.TotalPerfect + " G" + s.TotalGood + " M" + s.TotalMiss + " best " + s.BestStreak + " rank " + s.ShiftRank;
    }

    public static async Task<string> Bounce(string folder)
    {
        _folder = folder;
        var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
        _shift = (FurnaceShift)c.GetType().GetField("_shift", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
        await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.Ready || _shift.Snapshot.State == FurnaceShiftState.ShiftResult);
        _shift.PressAction();
        string log = "";
        for (int beat = 0; beat < 15; beat++)
        {
            await WaitUntil(() => _shift.Snapshot.State == FurnaceShiftState.Playing);
            if (_shift.Snapshot.Bounces == 0)
            {
                await WaitUntil(() => _shift.Snapshot.Progress >= _shift.Snapshot.TravelTarget);
                _shift.PressAction();
                await WaitUntil(() => _shift.Snapshot.State != FurnaceShiftState.Playing && _shift.Snapshot.State != FurnaceShiftState.Resolving);
                continue;
            }

            await WaitUntil(() => _shift.Snapshot.Progress >= 0.93f);
            Shot("b1_near_end");
            await WaitUntil(() => _shift.Snapshot.MarkerReturning);
            await Delay(0.06f);
            Shot("b2_bounced");
            await WaitUntil(() => _shift.Snapshot.Progress <= _shift.Snapshot.TravelTarget + 0.03f);
            Shot("b3_return_near");
            await WaitUntil(() => _shift.Snapshot.Progress <= _shift.Snapshot.TravelTarget);
            _shift.PressAction();
            log = "bounce beat " + beat + " grade " + _shift.Snapshot.LastGrade + " reversed " + _shift.Snapshot.MarkerReversed;
            await Delay(0.07f);
            Shot("b4_return_hit");
            break;
        }

        return log;
    }

    private static void Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(_folder + "/" + name + ".png");
    }

    private static async Task Delay(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            await Task.Yield();
    }

    private static async Task WaitUntil(System.Func<bool> condition)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition() && Time.realtimeSinceStartup - start < 25f)
            await Task.Yield();
    }
}
