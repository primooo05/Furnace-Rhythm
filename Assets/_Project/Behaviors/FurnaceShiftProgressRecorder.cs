using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Records the active character's shift results (workpieces, score, combo, forge experience) by listening to the published shift
    /// snapshots, so the rhythm controller itself does not change. Saves when a shift completes and when the scene closes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceShiftProgressRecorder : MonoBehaviour
    {
        private const int _phasesPerWorkpiece = 3;

        private FurnaceRhythmRunState _lastState = FurnaceRhythmRunState.Ready;
        private bool _dirty;

        private void OnEnable()
        {
            FurnaceRhythmEventBus.SnapshotChanged += OnSnapshot;
        }

        private void OnDisable()
        {
            FurnaceRhythmEventBus.SnapshotChanged -= OnSnapshot;
            SaveIfDirty();
        }

        private void OnApplicationQuit()
        {
            SaveIfDirty();
        }

        private void OnSnapshot(FurnaceRhythmSnapshot snapshot)
        {
            FurnaceRhythmRunState previous = _lastState;
            _lastState = snapshot.State;
            if (snapshot.State == previous)
                return;

            // Never create an account here: playing Day 1 directly (in the editor) without a character records nothing.
            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            FurnaceCharacter character = account != null ? account.ActiveCharacter : null;
            if (character == null)
                return;

            if (snapshot.State == FurnaceRhythmRunState.OrderResult)
            {
                character.Stats.RecordWorkpiece(FurnaceCharacterStats.GradeWorkpiece(snapshot.OrderPerfect, snapshot.OrderMiss, _phasesPerWorkpiece));
                _dirty = true;
            }
            else if (snapshot.State == FurnaceRhythmRunState.ShiftResult)
            {
                character.RecordCompletedShift(Mathf.Max(0, snapshot.Score), Mathf.Max(0, snapshot.BestStreak));
                _dirty = true;
                SaveIfDirty();
            }
        }

        private void SaveIfDirty()
        {
            if (!_dirty)
                return;
            _dirty = !FurnacePlayerStore.Save();
        }
    }
}
