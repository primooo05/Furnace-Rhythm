using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Converts between <see cref="FurnacePlayerAccount"/> and its save document. Loading treats the document as
    /// untrusted: bad fields are repaired or dropped and reported, characters are never silently discarded when
    /// they can be kept, and a document from a newer build is refused rather than downgraded.
    /// </summary>
    public static class FurnaceSaveMapper
    {
        /// <summary>
        /// The save format this build writes. Version 2 added forge experience; version 3 added collectible cards, the
        /// reward ledger and tutorial completion; version 4 weapons and the pending craft; version 5 Forge Coins;
        /// version 6 owned hammers and the coins each reward paid, version 7 used redeem codes. Older versions load with those empty.
        /// </summary>
        public const int CurrentVersion = 7;
        /// <summary>Race ID used when a saved race ID is malformed.</summary>
        public const string UnknownRaceId = "unknown";

        /// <summary>Builds the save document for an account.</summary>
        /// <param name="account">The account.</param>
        /// <returns>A new document.</returns>
        /// <exception cref="ArgumentNullException">The account is null.</exception>
        public static FurnaceSaveDocument ToDocument(FurnacePlayerAccount account)
        {
            if (account == null)
                throw new ArgumentNullException(nameof(account));

            FurnaceSaveDocument document = new FurnaceSaveDocument
            {
                Version = CurrentVersion,
                ActiveCharacterId = account.ActiveCharacterId,
                HasPending = account.PendingAwakening != null,
                TutorialCompleted = account.TutorialCompleted,
                Pending = new FurnacePendingRecord(),
                Slots = new FurnaceSlotRecord[account.Slots.Count],
                Characters = new FurnaceCharacterRecord[account.Characters.Count],
            };

            if (account.PendingAwakening != null)
            {
                document.Pending.RaceId = account.PendingAwakening.RaceId;
                document.Pending.RolledUtcTicks = account.PendingAwakening.RolledUtcTicks;
                document.Pending.RevealCount = account.PendingAwakening.RevealCount;
            }

            for (int index = 0; index < account.Slots.Count; index++)
            {
                FurnaceCharacterSlot slot = account.Slots[index];
                document.Slots[index] = new FurnaceSlotRecord { Index = slot.Index, Unlocked = slot.IsUnlocked, CharacterId = slot.CharacterId };
            }

            for (int index = 0; index < account.Characters.Count; index++)
            {
                FurnaceCharacter character = account.Characters[index];
                FurnaceCharacterStats stats = character.Stats;
                document.Characters[index] = new FurnaceCharacterRecord
                {
                    Id = character.Id,
                    Name = character.Name,
                    RaceId = character.RaceId,
                    CreatedUtcTicks = character.CreatedUtcTicks,
                    WeaponId = character.EquippedWeaponId,
                    HammerId = character.EquippedHammerId,
                    Experience = character.Progression.Experience,
                    Stats = new FurnaceStatsRecord
                    {
                        Sessions = stats.TotalSessions,
                        WeaponsForged = stats.TotalWeaponsForged,
                        Workpieces = stats.TotalWorkpieces,
                        HighestQuality = (int)stats.HighestQuality,
                        BestScore = stats.BestShiftScore,
                        HighestCombo = stats.HighestCombo,
                    },
                    Inventory = ToRecords(character.Inventory.Items),
                    Counters = ToRecords(stats.Counters),
                    Cards = ToRecords(character.Cards.Counts),
                    Rewards = RewardsToRecords(character.Rewards),
                    Weapons = WeaponsToRecords(character.Weapons),
                    HasPendingCraft = character.PendingCraft != null,
                    PendingCraft = PendingToRecord(character.PendingCraft),
                    StarterKitGranted = character.StarterKitGranted,
                    ForgeCoins = character.Wallet.ForgeCoins,
                    Hammers = new List<string>(character.OwnedHammers).ToArray(),
                    RedeemedCodes = new List<string>(character.RedeemedCodes).ToArray(),
                };
            }

            return document;
        }

        /// <summary>Rebuilds an account from an untrusted document.</summary>
        /// <param name="document">The document read from storage.</param>
        /// <param name="warnings">Problems that were repaired, for logging. Empty when the document was clean.</param>
        /// <returns>The account.</returns>
        /// <exception cref="ArgumentNullException">The document is null.</exception>
        /// <exception cref="FormatException">The document is from a newer build, or has an invalid version.</exception>
        public static FurnacePlayerAccount FromDocument(FurnaceSaveDocument document, out IReadOnlyList<string> warnings)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            if (document.Version < 1 || document.Version > CurrentVersion)
                throw new FormatException("Save version " + document.Version + " is not supported by this build.");

            List<string> problems = new List<string>();
            warnings = problems;

            // Characters first: slots may only point at characters that survived validation.
            List<FurnaceCharacter> characters = new List<FurnaceCharacter>();
            HashSet<string> characterIds = new HashSet<string>(StringComparer.Ordinal);
            FurnaceCharacterRecord[] records = document.Characters ?? new FurnaceCharacterRecord[0];
            foreach (FurnaceCharacterRecord record in records)
            {
                FurnaceCharacter character = RestoreCharacter(record, problems);
                if (character == null)
                    continue;
                if (!characterIds.Add(character.Id))
                {
                    problems.Add("Dropped a duplicate character ID.");
                    continue;
                }

                characters.Add(character);
                if (characters.Count >= FurnaceSlotRules.MaxCapacity)
                    break;
            }

            List<FurnaceCharacterSlot> slots = new List<FurnaceCharacterSlot>();
            HashSet<string> placed = new HashSet<string>(StringComparer.Ordinal);
            FurnaceSlotRecord[] slotRecords = document.Slots ?? new FurnaceSlotRecord[0];
            for (int index = 0; index < slotRecords.Length && index < FurnaceSlotRules.MaxCapacity; index++)
            {
                FurnaceSlotRecord record = slotRecords[index];
                bool unlocked = record != null && record.Unlocked;
                string occupant = record != null ? record.CharacterId ?? string.Empty : string.Empty;
                if (occupant.Length > 0 && (!characterIds.Contains(occupant) || placed.Contains(occupant)))
                {
                    problems.Add("Cleared a slot that pointed at a missing or repeated character.");
                    occupant = string.Empty;
                }

                if (occupant.Length > 0)
                {
                    placed.Add(occupant);
                    // A slot holding a character is owned, whatever the unlocked flag says.
                    unlocked = true;
                }

                // Slot definitions come from configuration (ApplyRules); default to a purchase slot until then.
                FurnaceSlotDefinition definition = index == 0
                    ? new FurnaceSlotDefinition(FurnaceSlotUnlock.Default, 0)
                    : new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, 0);
                slots.Add(new FurnaceCharacterSlot(index, unlocked || index == 0, occupant, definition));
            }

            if (slots.Count == 0)
                slots.Add(new FurnaceCharacterSlot(0, true, string.Empty, new FurnaceSlotDefinition(FurnaceSlotUnlock.Default, 0)));

            // Characters with no slot are kept: put them in a free slot, adding owned slots if needed.
            foreach (FurnaceCharacter character in characters)
            {
                if (placed.Contains(character.Id))
                    continue;

                problems.Add("Re-seated a character that had no slot.");
                FurnaceCharacterSlot free = null;
                foreach (FurnaceCharacterSlot slot in slots)
                {
                    if (!slot.IsOccupied)
                    {
                        free = slot;
                        break;
                    }
                }

                if (free == null)
                {
                    free = new FurnaceCharacterSlot(slots.Count, true, string.Empty, new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, 0));
                    slots.Add(free);
                }

                free.IsUnlocked = true;
                free.CharacterId = character.Id;
                placed.Add(character.Id);
            }

            string active = document.ActiveCharacterId ?? string.Empty;
            if (!characterIds.Contains(active))
            {
                if (active.Length > 0)
                    problems.Add("The active character was missing; selected the first character instead.");
                active = characters.Count > 0 ? characters[0].Id : string.Empty;
            }

            FurnacePendingAwakening pending = null;
            if (document.HasPending && document.Pending != null)
            {
                if (FurnaceRaceDefinition.IsValidId(document.Pending.RaceId))
                    pending = new FurnacePendingAwakening(document.Pending.RaceId, Math.Max(0L, document.Pending.RolledUtcTicks),
                        document.Pending.RevealCount);
                else
                    problems.Add("Discarded a pending awakening with an invalid race.");
            }

            FurnacePlayerAccount account = FurnacePlayerAccount.Restore(slots, characters, active, pending);
            account.TutorialCompleted = document.TutorialCompleted;
            return account;
        }

        private static FurnaceCharacter RestoreCharacter(FurnaceCharacterRecord record, List<string> problems)
        {
            if (record == null || !FurnaceCharacter.IsValidCharacterId(record.Id))
            {
                problems.Add("Dropped a character with no valid ID.");
                return null;
            }

            string raceId = record.RaceId;
            if (!FurnaceRaceDefinition.IsValidId(raceId))
            {
                problems.Add("A character had an invalid race ID; it was kept as an unknown race.");
                raceId = UnknownRaceId;
            }

            FurnaceStatsRecord saved = record.Stats ?? new FurnaceStatsRecord();
            FurnaceCharacterStats stats = FurnaceCharacterStats.Restore(saved.Sessions, saved.WeaponsForged, saved.Workpieces,
                saved.HighestQuality, saved.BestScore, saved.HighestCombo, FromRecords(record.Counters));

            FurnaceInventory inventory = new FurnaceInventory();
            foreach (KeyValuePair<string, long> item in FromRecords(record.Inventory))
            {
                if (FurnaceRaceDefinition.IsValidId(item.Key) && item.Value > 0 && inventory.Items.Count < FurnaceInventory.MaxDistinctItems)
                    inventory.Add(item.Key, item.Value);
                else
                    problems.Add("Dropped an invalid inventory entry.");
            }

            if (record.Experience < 0)
                problems.Add("A character had negative experience; it was reset to zero.");
            FurnaceCharacter character = new FurnaceCharacter(record.Id, record.Name, raceId, Math.Max(0L, record.CreatedUtcTicks), stats, inventory,
                FurnaceCharacterProgression.Restore(record.Experience));
            foreach (KeyValuePair<string, long> card in FromRecords(record.Cards))
            {
                if (FurnaceRaceDefinition.IsValidId(card.Key) && card.Value > 0 && card.Value <= int.MaxValue)
                    character.Cards.Restore(card.Key, (int)card.Value);
                else
                    problems.Add("Dropped an invalid card entry.");
            }

            HashSet<string> rewardKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (FurnaceRewardRecord reward in record.Rewards ?? new FurnaceRewardRecord[0])
            {
                if (reward == null || string.IsNullOrEmpty(reward.Key) || reward.Key.Length > 80 || !FurnaceRaceDefinition.IsValidId(reward.CardId) ||
                    !rewardKeys.Add(reward.Key))
                {
                    problems.Add("Dropped an invalid reward record.");
                    continue;
                }

                character.Rewards.Add(new FurnaceRewardEntry(reward.Key, reward.CardId, reward.IsNew, reward.Revealed,
                    Math.Max(0L, Math.Min(FurnaceCoinRules.MaxReward * 2, reward.Coins))));
            }

            RestoreWorkshop(record, character, problems);
            character.EquipWeapon(FurnaceRaceDefinition.IsValidId(record.WeaponId) ? record.WeaponId : string.Empty);
            foreach (string hammer in record.Hammers ?? new string[0])
            {
                if (!character.AddHammer(hammer) && !character.OwnsHammer(hammer))
                    problems.Add("Dropped an invalid hammer.");
            }

            foreach (string code in record.RedeemedCodes ?? new string[0])
            {
                if (!character.MarkRedeemed(code) && !character.HasRedeemed(code))
                    problems.Add("Dropped an invalid redeem code record.");
            }

            string equippedHammer = FurnaceRaceDefinition.IsValidId(record.HammerId) ? record.HammerId : FurnaceCharacter.StarterHammerId;
            if (!character.OwnsHammer(equippedHammer))
            {
                problems.Add("A character had a hammer equipped that it does not own; the starter hammer is equipped instead.");
                equippedHammer = FurnaceCharacter.StarterHammerId;
            }

            character.EquipHammer(equippedHammer);
            return character;
        }

        private static void RestoreWorkshop(FurnaceCharacterRecord record, FurnaceCharacter character, List<string> problems)
        {
            foreach (FurnaceWeaponRecord saved in record.Weapons ?? new FurnaceWeaponRecord[0])
            {
                FurnaceWeapon weapon = RestoreWeapon(saved);
                if (weapon == null || !character.Weapons.TryAdd(weapon))
                    problems.Add("Dropped an invalid or repeated weapon.");
            }

            if (record.HasPendingCraft)
            {
                FurnacePendingCraft pending = null;
                try
                {
                    FurnacePendingCraftRecord saved = record.PendingCraft;
                    if (saved != null && !character.Weapons.TryGet(saved.CraftId, out _))
                        pending = new FurnacePendingCraft(saved.CraftId, saved.RecipeId, CountsFrom(saved.Consumed), saved.StartedUtcTicks);
                }
                catch (ArgumentException)
                {
                    pending = null;
                }

                if (pending != null)
                    character.SetPendingCraft(pending);
                else
                    problems.Add("Dropped an invalid pending craft.");
            }

            if (record.StarterKitGranted)
                character.MarkStarterKitGranted();
            if (record.ForgeCoins < 0 || record.ForgeCoins > FurnaceWallet.MaxBalance)
                problems.Add("A character had an invalid Forge Coin balance; it was clamped.");
            character.RestoreWallet(record.ForgeCoins);
        }

        private static FurnaceWeapon RestoreWeapon(FurnaceWeaponRecord saved)
        {
            if (saved == null || !Enum.IsDefined(typeof(FurnaceRarity), saved.Rarity))
                return null;
            try
            {
                return new FurnaceWeapon(saved.Id, saved.RecipeId, saved.Name, saved.WeaponType, (FurnaceRarity)saved.Rarity, saved.Quality,
                    new FurnaceWeaponStats(saved.Damage, saved.Durability, saved.Weight), saved.Element, saved.Tint, CountsFrom(saved.Materials),
                    saved.CreatedUtcTicks);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static List<FurnaceItemCount> CountsFrom(FurnaceCountRecord[] records)
        {
            List<FurnaceItemCount> counts = new List<FurnaceItemCount>();
            foreach (FurnaceCountRecord record in records ?? new FurnaceCountRecord[0])
            {
                if (record == null || record.Count < 1 || record.Count > int.MaxValue || !FurnaceRaceDefinition.IsValidId(record.Key))
                    throw new ArgumentException("Invalid item count.");
                counts.Add(new FurnaceItemCount(record.Key, (int)record.Count));
            }

            return counts;
        }

        private static FurnaceCountRecord[] CountsTo(IReadOnlyList<FurnaceItemCount> counts)
        {
            FurnaceCountRecord[] records = new FurnaceCountRecord[counts.Count];
            for (int index = 0; index < records.Length; index++)
                records[index] = new FurnaceCountRecord { Key = counts[index].ItemId, Count = counts[index].Count };
            return records;
        }

        private static FurnaceWeaponRecord[] WeaponsToRecords(FurnaceWeaponCollection weapons)
        {
            FurnaceWeaponRecord[] records = new FurnaceWeaponRecord[weapons.Weapons.Count];
            for (int index = 0; index < records.Length; index++)
            {
                FurnaceWeapon weapon = weapons.Weapons[index];
                records[index] = new FurnaceWeaponRecord
                {
                    Id = weapon.Id, RecipeId = weapon.RecipeId, Name = weapon.DisplayName, WeaponType = weapon.WeaponType, Rarity = (int)weapon.Rarity,
                    Quality = weapon.Quality, Damage = weapon.Stats.Damage, Durability = weapon.Stats.Durability, Weight = weapon.Stats.Weight,
                    Element = weapon.Element, Tint = weapon.Tint, Materials = CountsTo(weapon.Materials), CreatedUtcTicks = weapon.CreatedUtcTicks,
                };
            }

            return records;
        }

        private static FurnacePendingCraftRecord PendingToRecord(FurnacePendingCraft pending)
        {
            if (pending == null)
                return new FurnacePendingCraftRecord { CraftId = string.Empty, RecipeId = string.Empty, Consumed = new FurnaceCountRecord[0] };
            return new FurnacePendingCraftRecord
            {
                CraftId = pending.CraftId, RecipeId = pending.RecipeId, Consumed = CountsTo(pending.Consumed), StartedUtcTicks = pending.StartedUtcTicks,
            };
        }

        private static FurnaceRewardRecord[] RewardsToRecords(FurnaceRewardLedger ledger)
        {
            FurnaceRewardRecord[] records = new FurnaceRewardRecord[ledger.Entries.Count];
            for (int index = 0; index < records.Length; index++)
            {
                FurnaceRewardEntry entry = ledger.Entries[index];
                records[index] = new FurnaceRewardRecord { Key = entry.Key, CardId = entry.CardId, IsNew = entry.IsNew, Revealed = entry.Revealed, Coins = entry.Coins };
            }

            return records;
        }

        private static FurnaceCountRecord[] ToRecords(IReadOnlyDictionary<string, int> values)
        {
            FurnaceCountRecord[] records = new FurnaceCountRecord[values.Count];
            int index = 0;
            foreach (KeyValuePair<string, int> pair in values)
                records[index++] = new FurnaceCountRecord { Key = pair.Key, Count = pair.Value };
            return records;
        }

        private static FurnaceCountRecord[] ToRecords(IReadOnlyDictionary<string, long> values)
        {
            FurnaceCountRecord[] records = new FurnaceCountRecord[values.Count];
            int index = 0;
            foreach (KeyValuePair<string, long> pair in values)
                records[index++] = new FurnaceCountRecord { Key = pair.Key, Count = pair.Value };
            return records;
        }

        private static IEnumerable<KeyValuePair<string, long>> FromRecords(FurnaceCountRecord[] records)
        {
            if (records == null)
                yield break;

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (FurnaceCountRecord record in records)
            {
                if (record == null || record.Key == null || !seen.Add(record.Key))
                    continue;
                yield return new KeyValuePair<string, long>(record.Key, record.Count);
            }
        }
    }
}
