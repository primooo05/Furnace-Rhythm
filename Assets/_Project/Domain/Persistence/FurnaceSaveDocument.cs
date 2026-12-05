using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The on-disk shape of the player's progress, made of plain public fields so any JSON serializer
    /// (including Unity's <c>JsonUtility</c>) can read and write it. It carries no rules: everything read
    /// back is untrusted until <see cref="FurnaceSaveMapper"/> validates it.
    /// </summary>
    [Serializable]
    public sealed class FurnaceSaveDocument
    {
        /// <summary>Format version; see <see cref="FurnaceSaveMapper.CurrentVersion"/>.</summary>
        public int Version;
        /// <summary>ID of the active character.</summary>
        public string ActiveCharacterId;
        /// <summary>Whether <see cref="Pending"/> holds a rolled, unclaimed race.</summary>
        public bool HasPending;
        /// <summary>The rolled, unclaimed race.</summary>
        public FurnacePendingRecord Pending;
        /// <summary>Character slots in order.</summary>
        public FurnaceSlotRecord[] Slots;
        /// <summary>Whether the forging tutorial was completed (save version 3).</summary>
        public bool TutorialCompleted;
        /// <summary>Owned characters.</summary>
        public FurnaceCharacterRecord[] Characters;
    }
}
