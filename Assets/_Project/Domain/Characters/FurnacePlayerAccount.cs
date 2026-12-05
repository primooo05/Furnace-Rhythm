using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Everything one player owns: character slots, the characters in them, which one is active, and a race
    /// that was rolled but not yet claimed. Slot management lives here; per-character progress lives on
    /// <see cref="FurnaceCharacter"/>.
    /// </summary>
    public sealed class FurnacePlayerAccount
    {
        private readonly List<FurnaceCharacterSlot> _slots = new List<FurnaceCharacterSlot>();
        private readonly List<FurnaceCharacter> _characters = new List<FurnaceCharacter>();

        private FurnacePlayerAccount()
        {
        }

        /// <summary>Gets the slots in order.</summary>
        public IReadOnlyList<FurnaceCharacterSlot> Slots => _slots;
        /// <summary>Gets every owned character.</summary>
        public IReadOnlyList<FurnaceCharacter> Characters => _characters;
        /// <summary>Gets the active character's ID, or empty when there is none.</summary>
        public string ActiveCharacterId { get; private set; } = string.Empty;
        /// <summary>Gets the race rolled but not yet claimed, or null.</summary>
        public FurnacePendingAwakening PendingAwakening { get; private set; }
        /// <summary>Gets or sets whether the forging tutorial has been completed. It can be replayed at any time.</summary>
        public bool TutorialCompleted { get; set; }
        /// <summary>Gets whether the player has finished onboarding (owns at least one character).</summary>
        public bool HasCharacter => _characters.Count > 0;

        /// <summary>Gets the active character, or null.</summary>
        public FurnaceCharacter ActiveCharacter => TryGetCharacter(ActiveCharacterId, out FurnaceCharacter character) ? character : null;

        /// <summary>Creates an empty account with the configured slots.</summary>
        /// <param name="rules">Slot configuration.</param>
        /// <returns>A new account with no characters.</returns>
        /// <exception cref="ArgumentNullException">The rules are null.</exception>
        public static FurnacePlayerAccount CreateNew(FurnaceSlotRules rules)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));

            FurnacePlayerAccount account = new FurnacePlayerAccount();
            account.ApplyRules(rules);
            return account;
        }

        /// <summary>Finds a character by ID.</summary>
        /// <param name="id">Character ID.</param>
        /// <param name="character">The character, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGetCharacter(string id, out FurnaceCharacter character)
        {
            character = null;
            if (string.IsNullOrEmpty(id))
                return false;

            foreach (FurnaceCharacter candidate in _characters)
            {
                if (candidate.Id == id)
                {
                    character = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Brings the slots in line with the current configuration. New slots are appended; existing slots keep their
        /// state, and a slot is never removed, so a save from a build with more slots keeps every character.
        /// </summary>
        /// <param name="rules">Slot configuration.</param>
        /// <exception cref="ArgumentNullException">The rules are null.</exception>
        public void ApplyRules(FurnaceSlotRules rules)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));

            for (int index = 0; index < rules.Capacity; index++)
            {
                FurnaceSlotDefinition definition = rules.Definitions[index];
                if (index < _slots.Count)
                {
                    _slots[index].Definition = definition;
                    if (definition.Unlock == FurnaceSlotUnlock.Default)
                        _slots[index].IsUnlocked = true;
                }
                else
                {
                    _slots.Add(new FurnaceCharacterSlot(index, definition.Unlock == FurnaceSlotUnlock.Default, string.Empty, definition));
                }
            }
        }

        /// <summary>
        /// Rolls the race for a new character and stores it as pending. Calling again before the race is claimed
        /// returns the same pending result, so a race is rolled exactly once per character.
        /// </summary>
        /// <param name="roster">Races to roll from.</param>
        /// <param name="random">Random source.</param>
        /// <param name="nowUtcTicks">Current time as UTC ticks.</param>
        /// <returns>The pending awakening.</returns>
        /// <exception cref="ArgumentNullException">The roster or random source is null.</exception>
        /// <exception cref="InvalidOperationException">No unlocked slot is free.</exception>
        public FurnacePendingAwakening BeginAwakening(FurnaceRaceRoster roster, IFurnaceRandom random, long nowUtcTicks)
        {
            if (roster == null)
                throw new ArgumentNullException(nameof(roster));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (PendingAwakening != null)
                return PendingAwakening;
            if (FindFreeSlot() == null)
                throw new InvalidOperationException("Every unlocked slot already holds a character.");

            FurnaceRaceDefinition race = FurnaceRaceRoller.Roll(roster, random);
            PendingAwakening = new FurnacePendingAwakening(race.Id, Math.Max(0L, nowUtcTicks), 0);
            return PendingAwakening;
        }

        /// <summary>Records that the reveal of the pending race played to the end, which allows skipping it next time.</summary>
        public void MarkRevealShown()
        {
            if (PendingAwakening != null)
                PendingAwakening.RevealCount = PendingAwakening.RevealCount + 1;
        }

        /// <summary>Claims the pending race: creates the character in the first free unlocked slot and makes it active.</summary>
        /// <param name="name">Untrusted character name; cleaned before use.</param>
        /// <param name="newId">Unique ID for the character, normally a GUID string.</param>
        /// <param name="nowUtcTicks">Creation time as UTC ticks.</param>
        /// <returns>The new character.</returns>
        /// <exception cref="InvalidOperationException">No race is pending, or no unlocked slot is free.</exception>
        /// <exception cref="ArgumentException">The ID is invalid or already used.</exception>
        public FurnaceCharacter CompleteAwakening(string name, string newId, long nowUtcTicks)
        {
            if (PendingAwakening == null)
                throw new InvalidOperationException("Roll a race with BeginAwakening before creating the character.");
            if (TryGetCharacter(newId, out _))
                throw new ArgumentException("A character with this ID already exists.", nameof(newId));

            FurnaceCharacterSlot slot = FindFreeSlot();
            if (slot == null)
                throw new InvalidOperationException("Every unlocked slot already holds a character.");

            FurnaceCharacter character = new FurnaceCharacter(newId, name, PendingAwakening.RaceId, Math.Max(0L, nowUtcTicks));
            _characters.Add(character);
            slot.CharacterId = character.Id;
            ActiveCharacterId = character.Id;
            PendingAwakening = null;
            return character;
        }

        /// <summary>Makes another owned character active.</summary>
        /// <param name="characterId">Character ID.</param>
        /// <exception cref="ArgumentException">No owned character has this ID.</exception>
        public void SetActiveCharacter(string characterId)
        {
            if (!TryGetCharacter(characterId, out _))
                throw new ArgumentException("No character with this ID is owned.", nameof(characterId));
            ActiveCharacterId = characterId;
        }

        /// <summary>Unlocks a slot. Reserved for a future purchase flow; nothing in this build calls it.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>True when the slot was locked and is now unlocked.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The index is outside the slots.</exception>
        public bool UnlockSlot(int index)
        {
            if (index < 0 || index >= _slots.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (_slots[index].IsUnlocked)
                return false;

            _slots[index].IsUnlocked = true;
            return true;
        }

        /// <summary>Gets the slot holding a character.</summary>
        /// <param name="characterId">Character ID.</param>
        /// <returns>The slot, or null.</returns>
        public FurnaceCharacterSlot SlotOf(string characterId)
        {
            if (string.IsNullOrEmpty(characterId))
                return null;

            foreach (FurnaceCharacterSlot slot in _slots)
            {
                if (slot.CharacterId == characterId)
                    return slot;
            }

            return null;
        }

        // Used by the save mapper, which has already validated every value.
        internal static FurnacePlayerAccount Restore(IList<FurnaceCharacterSlot> slots, IList<FurnaceCharacter> characters,
            string activeCharacterId, FurnacePendingAwakening pending)
        {
            FurnacePlayerAccount account = new FurnacePlayerAccount();
            account._slots.AddRange(slots);
            account._characters.AddRange(characters);
            account.ActiveCharacterId = activeCharacterId ?? string.Empty;
            account.PendingAwakening = pending;
            return account;
        }

        private FurnaceCharacterSlot FindFreeSlot()
        {
            foreach (FurnaceCharacterSlot slot in _slots)
            {
                if (slot.IsUnlocked && !slot.IsOccupied)
                    return slot;
            }

            return null;
        }
    }
}
