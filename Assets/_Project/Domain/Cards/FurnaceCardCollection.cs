using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>Cards owned by one character, with duplicate counts.</summary>
    public sealed class FurnaceCardCollection
    {
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Gets owned card IDs and counts.</summary>
        public IReadOnlyDictionary<string, int> Counts => _counts;
        /// <summary>Gets how many distinct cards are owned.</summary>
        public int Distinct => _counts.Count;

        /// <summary>Gets how many copies of a card are owned.</summary>
        /// <param name="cardId">Card ID.</param>
        /// <returns>The count, or zero.</returns>
        public int CountOf(string cardId) => cardId != null && _counts.TryGetValue(cardId, out int count) ? count : 0;

        /// <summary>Adds one copy.</summary>
        /// <param name="cardId">Card ID.</param>
        /// <returns>True when this was the first copy.</returns>
        /// <exception cref="ArgumentException">The ID is invalid.</exception>
        public bool Add(string cardId)
        {
            if (!FurnaceRaceDefinition.IsValidId(cardId))
                throw new ArgumentException("Invalid card ID.", nameof(cardId));
            _counts.TryGetValue(cardId, out int count);
            _counts[cardId] = checked(count + 1);
            return count == 0;
        }

        // Used by the save mapper with validated values.
        internal void Restore(string cardId, int count)
        {
            if (FurnaceRaceDefinition.IsValidId(cardId) && count > 0)
                _counts[cardId] = count;
        }
    }

    /// <summary>The card, and any Forge Coins, granted for one completed workpiece.</summary>
    public sealed class FurnaceRewardEntry
    {
        internal FurnaceRewardEntry(string key, string cardId, bool isNew, bool revealed, long coins = 0L)
        {
            Key = key;
            CardId = cardId;
            IsNew = isNew;
            Revealed = revealed;
            Coins = Math.Max(0L, coins);
        }

        /// <summary>Gets the Forge Coins this completion paid; 0 for entries saved before coins existed.</summary>
        public long Coins { get; }

        /// <summary>Gets the completion key: run ID and workpiece index.</summary>
        public string Key { get; }
        /// <summary>Gets the granted card.</summary>
        public string CardId { get; }
        /// <summary>Gets whether it was the first copy when granted.</summary>
        public bool IsNew { get; }
        /// <summary>Gets whether the player has acknowledged the reveal.</summary>
        public bool Revealed { get; internal set; }
    }

    /// <summary>
    /// Remembers which workpiece completions already granted a card, so a repeated completion event, a retry or a
    /// reload returns the recorded card instead of rolling again. Saved together with the collection.
    /// </summary>
    public sealed class FurnaceRewardLedger
    {
        /// <summary>Most entries kept; the oldest acknowledged entries are dropped first. Their runs can never be replayed.</summary>
        public const int Capacity = 500;

        private readonly List<FurnaceRewardEntry> _entries = new List<FurnaceRewardEntry>();

        /// <summary>Gets the entries, oldest first.</summary>
        public IReadOnlyList<FurnaceRewardEntry> Entries => _entries;

        /// <summary>Builds the completion key.</summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="workpieceIndex">Workpiece index.</param>
        /// <returns>The key.</returns>
        public static string KeyFor(string runId, int workpieceIndex) => runId + "#" + workpieceIndex;

        /// <summary>Finds a completion.</summary>
        /// <param name="key">Completion key.</param>
        /// <param name="entry">The entry, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string key, out FurnaceRewardEntry entry)
        {
            entry = _entries.Find(candidate => candidate.Key == key);
            return entry != null;
        }

        /// <summary>Gets grants the player has not acknowledged yet, for example after a crash mid-reveal.</summary>
        /// <returns>The unrevealed entries.</returns>
        public List<FurnaceRewardEntry> Unrevealed() => _entries.FindAll(entry => !entry.Revealed);

        /// <summary>Marks a reveal acknowledged.</summary>
        /// <param name="key">Completion key.</param>
        /// <returns>True when an unrevealed entry was updated.</returns>
        public bool MarkRevealed(string key)
        {
            if (!TryGet(key, out FurnaceRewardEntry entry) || entry.Revealed)
                return false;
            entry.Revealed = true;
            return true;
        }

        internal void Add(FurnaceRewardEntry entry)
        {
            _entries.Add(entry);
            while (_entries.Count > Capacity)
            {
                int oldest = _entries.FindIndex(candidate => candidate.Revealed);
                if (oldest < 0)
                    break;
                _entries.RemoveAt(oldest);
            }
        }
    }

    /// <summary>The card a completion granted.</summary>
    public readonly struct FurnaceCardGrant
    {
        internal FurnaceCardGrant(FurnaceRewardEntry entry, bool alreadyGranted)
        {
            Key = entry.Key;
            CardId = entry.CardId;
            Coins = entry.Coins;
            IsNew = entry.IsNew;
            AlreadyGranted = alreadyGranted;
        }

        /// <summary>Gets the completion key.</summary>
        public string Key { get; }
        /// <summary>Gets the card.</summary>
        public string CardId { get; }
        /// <summary>Gets the Forge Coins paid with it.</summary>
        public long Coins { get; }
        /// <summary>Gets whether it was a new card when first granted.</summary>
        public bool IsNew { get; }
        /// <summary>Gets whether this call found an earlier grant instead of rolling.</summary>
        public bool AlreadyGranted { get; }
    }

    /// <summary>Grants collectible rewards exactly once per completed workpiece.</summary>
    public static class FurnaceCardRewards
    {
        /// <summary>Counter of Forge Coins earned from forge shifts.</summary>
        public const string CoinsCounter = "coins_from_shifts";

        /// <summary>
        /// Grants the card for a completed workpiece, or returns the one already granted for it. The card is added to the
        /// collection and recorded in the ledger together, so saving the character saves both or neither.
        /// </summary>
        /// <param name="character">The character earning it.</param>
        /// <param name="runId">Run ID; 8 to 64 letters, digits or '-'.</param>
        /// <param name="workpieceIndex">Workpiece index, not negative.</param>
        /// <param name="catalog">Card catalog.</param>
        /// <param name="table">Odds for this stage.</param>
        /// <param name="random">Random source.</param>
        /// <param name="coins">
        /// Forge Coins this completion earns. They are added to the wallet and recorded in the same ledger entry as the card,
        /// so a repeated completion never pays twice. Coins that would overflow the wallet are not paid.
        /// </param>
        /// <returns>The grant.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The run ID or index is invalid, or the table cannot be used with the catalog.</exception>
        public static FurnaceCardGrant GrantOnce(FurnaceCharacter character, string runId, int workpieceIndex, FurnaceCardCatalog catalog,
            FurnaceCardRarityTable table, IFurnaceRandom random, long coins = 0L)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (!FurnaceCharacter.IsValidCharacterId(runId))
                throw new ArgumentException("A run ID must be 8-64 letters, digits or '-'.", nameof(runId));
            if (workpieceIndex < 0)
                throw new ArgumentException("The workpiece index cannot be negative.", nameof(workpieceIndex));

            string key = FurnaceRewardLedger.KeyFor(runId, workpieceIndex);
            if (character.Rewards.TryGet(key, out FurnaceRewardEntry existing))
                return new FurnaceCardGrant(existing, true);

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));
            if (table == null)
                throw new ArgumentNullException(nameof(table));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (!table.IsUsableWith(catalog))
                throw new ArgumentException("The rarity table gives odds to a rarity with no cards.", nameof(table));

            FurnaceCardDefinition card = table.Pick(catalog, random);
            bool isNew = character.Cards.Add(card.Id);
            long paid = coins > 0 && character.Wallet.TryAdd(coins) ? coins : 0L;
            FurnaceRewardEntry entry = new FurnaceRewardEntry(key, card.Id, isNew, false, paid);
            character.Rewards.Add(entry);
            if (paid > 0)
                character.Stats.AddToCounter(CoinsCounter, paid);
            return new FurnaceCardGrant(entry, false);
        }
    }
}
