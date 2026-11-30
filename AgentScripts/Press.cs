using System.Reflection;
using UnityEngine;
var c = Object.FindAnyObjectByType<FurnaceRhythm.Behaviors.FurnaceRhythmController>();
var f = c.GetType().GetField("_shift", BindingFlags.NonPublic|BindingFlags.Instance);
var shift = (FurnaceRhythm.Domain.FurnaceShift)f.GetValue(c);
shift.PressAction();
return shift.Snapshot.State.ToString() + " " + shift.Snapshot.Progress;
