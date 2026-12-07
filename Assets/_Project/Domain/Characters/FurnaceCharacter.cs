using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// One smith. Everything that belongs to a character (race, equipment, inventory, stats) lives here,
    /// so switching the active character can never mix two characters' data.
    /// </summary>
    public sealed class FurnaceCharacter
    {
        /// <summary>Hammer every new character starts with.</summary>
        public const string StarterHammerId = "hammer_apprentice";

        /// <summary>Creates a character.</summary>
        /// <param name="id">Stable unique ID (a GUID string), 8 to 64 characters of letters, digits or '-'.</param>
        /// <param name="name">Display name; cleaned by <see cref="FurnaceCharacterName.Sanitize"/>.</param>
        /// <param name="raceId">The race this character awakened as.</param>
        /// <param name="createdUtcTicks">Creation time as UTC ticks; not negative.</param>
        /// <param name="stats">Existing stats, or null for new stats.</param>
        /// <param name="inventory">Existing inventory, or null for an empty one.</param>
        /// <param name="progression">Existing progression, or null for rank 1 with no experience.</param>
        /// <exception cref="ArgumentException">The ID or race ID is invalid.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The creation time is negative.</exception>
        public FurnaceCharacter(string id, string name, string raceId, long createdUtcTicks, FurnaceCharacterStats stats = null,
            FurnaceInventory inventory = null, FurnaceCharacterProgression progression = null)
        {
            if (!IsValidCharacterId(id))
                throw new ArgumentException("A character ID must be 8-64 letters, digits or '-'.", nameof(id));
            if (!FurnaceRaceDefinition.IsValidId(raceId))
                throw new ArgumentException("The race ID is invalid.", nameof(raceId));
            if (createdUtcTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(createdUtcTicks));

            Id = id;
            Name = FurnaceCharacterName.Sanitize(name);
            RaceId = raceId;
            CreatedUtcTicks = createdUtcTicks;
            Stats = stats ?? new FurnaceCharacterStats();
            Inventory = inventory ?? new FurnaceInventory();
            Progression = progression ?? new FurnaceCharacterProgression();
            Cards = new FurnaceCardCollection();
            Rewards = new FurnaceRewardLedger();
            Weapons = new FurnaceWeaponCollection();
            Wallet = new FurnaceWallet();
            EquippedWeaponId = string.Empty;
            EquippedHammerId = StarterHammerId;
            _hammers.Add(StarterHammerId);
        }

        /// <summary>Most hammers a character can own.</summary>
        public const int MaxHammers = 64;

        private readonly List<string> _hammers = new List<string>();

        /// <summary>Gets the IDs of owned hammers, in the order they were obtained. The starter hammer is always owned.</summary>
        public IReadOnlyList<string> OwnedHammers => _hammers;

        /// <summary>Gets whether a hammer is owned.</summary>
        /// <param name="hammerId">Hammer ID.</param>
        /// <returns>True when owned.</returns>
        public bool OwnsHammer(string hammerId) => hammerId != null && _hammers.Contains(hammerId);

        // Only the shop, redeem codes and the save mapper grant hammers, so ownership always comes from a validated transaction.
        internal bool AddHammer(string hammerId)
        {
            if (!FurnaceRaceDefinition.IsValidId(hammerId) || _hammers.Contains(hammerId) || _hammers.Count >= MaxHammers)
                return false;
            _hammers.Add(hammerId);
            return true;
        }

        /// <summary>Most redeem codes one character can use.</summary>
        public const int MaxRedeemedCodes = 256;

        private readonly List<string> _redeemedCodes = new List<string>();

        /// <summary>Gets the hashes of redeem codes this character has used, in order.</summary>
        public IReadOnlyList<string> RedeemedCodes => _redeemedCodes;

        /// <summary>Gets whether this character has used a code.</summary>
        /// <param name="codeHash">Code hash.</param>
        /// <returns>True when used.</returns>
        public bool HasRedeemed(string codeHash) => codeHash != null && _redeemedCodes.Contains(codeHash);

        // Only code redemption (and the save mapper) mark codes, together with the reward.
        internal bool MarkRedeemed(string codeHash)
        {
            if (!FurnaceRedeem.IsValidHash(codeHash) || _redeemedCodes.Contains(codeHash) || _redeemedCodes.Count >= MaxRedeemedCodes)
                return false;
            _redeemedCodes.Add(codeHash);
            return true;
        }

        /// <summary>Gets the stable unique ID.</summary>
        public string Id { get; }
        /// <summary>Gets the display name.</summary>
        public string Name { get; private set; }
        /// <summary>Gets the race ID. Races cannot be rerolled in this build.</summary>
        public string RaceId { get; }
        /// <summary>Gets the creation time as UTC ticks.</summary>
        public long CreatedUtcTicks { get; }
        /// <summary>Gets the equipped weapon's item ID, or empty when none.</summary>
        public string EquippedWeaponId { get; private set; }
        /// <summary>Gets the equipped hammer's item ID, or empty when none.</summary>
        public string EquippedHammerId { get; private set; }
        /// <summary>Gets lifetime stats.</summary>
        public FurnaceCharacterStats Stats { get; }
        /// <summary>Gets owned items.</summary>
        public FurnaceInventory Inventory { get; }
        /// <summary>Gets collectible cards. A separate collection from weapons and items.</summary>
        public FurnaceCardCollection Cards { get; }
        /// <summary>Gets the record of workpiece completions that granted a card, which prevents granting twice.</summary>
        public FurnaceRewardLedger Rewards { get; }
        /// <summary>Gets forge experience and rank.</summary>
        public FurnaceCharacterProgression Progression { get; }
        /// <summary>Gets crafted weapons. Separate from cards and from stacked inventory items.</summary>
        public FurnaceWeaponCollection Weapons { get; }
        /// <summary>Gets the character's Forge Coins.</summary>
        public FurnaceWallet Wallet { get; private set; }
        /// <summary>Gets the craft whose materials are used up and whose run has not finished, or null.</summary>
        public FurnacePendingCraft PendingCraft { get; private set; }
        /// <summary>Gets whether the one-time workshop starter kit was given.</summary>
        public bool StarterKitGranted { get; private set; }

        internal void SetPendingCraft(FurnacePendingCraft craft)
        {
            PendingCraft = craft;
        }

        internal void RestoreWallet(long balance)
        {
            Wallet = FurnaceWallet.Restore(balance);
        }

        internal void MarkStarterKitGranted()
        {
            StarterKitGranted = true;
        }

        /// <summary>Records a completed shift: lifetime stats and the experience it earns.</summary>
        /// <param name="score">Final score; not negative.</param>
        /// <param name="bestCombo">Longest combo in the shift; not negative.</param>
        /// <returns>The number of forge ranks gained.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A value is negative.</exception>
        public int RecordCompletedShift(int score, int bestCombo)
        {
            Stats.RecordShift(score, bestCombo);
            return Progression.AddExperience(FurnaceCharacterProgression.ExperienceForShift(score));
        }

        /// <summary>Renames the character.</summary>
        /// <param name="name">Untrusted name; cleaned before use.</param>
        public void Rename(string name)
        {
            Name = FurnaceCharacterName.Sanitize(name);
        }

        /// <summary>Equips a weapon by item ID.</summary>
        /// <param name="itemId">Item ID, or null/empty to unequip.</param>
        /// <exception cref="ArgumentException">The ID is not a valid item ID.</exception>
        public void EquipWeapon(string itemId)
        {
            EquippedWeaponId = ValidateItem(itemId);
        }

        /// <summary>Equips a hammer by item ID.</summary>
        /// <param name="itemId">Item ID, or null/empty to unequip.</param>
        /// <exception cref="ArgumentException">The ID is not a valid item ID.</exception>
        public void EquipHammer(string itemId)
        {
            EquippedHammerId = ValidateItem(itemId);
        }

        /// <summary>Checks a character ID's format.</summary>
        /// <param name="id">Candidate ID.</param>
        /// <returns>True for 8 to 64 letters, digits or '-'.</returns>
        public static bool IsValidCharacterId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length < 8 || id.Length > 64)
                return false;

            foreach (char character in id)
            {
                bool ok = (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') ||
                          (character >= '0' && character <= '9') || character == '-';
                if (!ok)
                    return false;
            }

            return true;
        }

        private static string ValidateItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return string.Empty;
            if (!FurnaceRaceDefinition.IsValidId(itemId))
                throw new ArgumentException("An item ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(itemId));
            return itemId;
        }
    }
}
