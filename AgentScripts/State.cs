using System.Reflection;
using UnityEngine;
var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
var f = c.GetType().GetField("_shift", BindingFlags.NonPublic|BindingFlags.Instance);
var shift = (FurnaceRhythm.Domain.FurnaceShift)f.GetValue(c);
var s = shift.Snapshot;
return s.State + " p" + s.PhaseIndex + " o" + s.OrderIndex + " prog " + s.Progress + " score " + s.Score + " t " + Time.unscaledTime + " playing " + Application.isPlaying + " paused " + UnityEditor.EditorApplication.isPaused;
