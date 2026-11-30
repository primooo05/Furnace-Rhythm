using System.Reflection;
using UnityEngine;
// Waits for the next Playing beat to reach the requested offset from the target center, then presses.
var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
var f = c.GetType().GetField("_shift", BindingFlags.NonPublic|BindingFlags.Instance);
var shift = (FurnaceRhythm.Domain.FurnaceShift)f.GetValue(c);
float offset = float.Parse(System.Environment.GetEnvironmentVariable("FR_OFFSET") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
if (shift.Snapshot.State == FurnaceRhythm.Domain.FurnaceShiftState.Ready || shift.Snapshot.State == FurnaceRhythm.Domain.FurnaceShiftState.ShiftResult) { shift.PressAction(); }
await Wait.Until(() => shift.Snapshot.State == FurnaceRhythm.Domain.FurnaceShiftState.Playing && shift.Snapshot.Progress < 0.3f);
float target = shift.Snapshot.Settings.TargetCenter + offset;
await Wait.Until(() => shift.Snapshot.State == FurnaceRhythm.Domain.FurnaceShiftState.Playing && shift.Snapshot.Progress >= target);
shift.PressAction();
var s = shift.Snapshot;
return s.State + " " + s.LastGrade + " p" + s.PhaseIndex + " o" + s.OrderIndex + " score " + s.Score;
