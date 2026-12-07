using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// A hammer skin. Its look (spark color, head tint, strike pitch) is cosmetic. Its only gameplay effect is a small bonus
    /// to Forge Coins earned from forge shifts; no hammer changes timing windows, scoring or craft quality.
    /// </summary>
    public sealed class FurnaceHammerDefinition
    {
        /// <summary>Largest coin bonus a hammer may give, in percent.</summary>
        public const int MaxCoinBonusPercent = 10;

        /// <summary>Creates a hammer.</summary>
        /// <param name="id">Item ID: 1–32 lowercase letters, digits, '_' or '-'.</param>
        /// <param name="displayName">Name shown to the player.</param>
        /// <param name="rarity">Rarity.</param>
        /// <param name="price">Shop price in Forge Coins; 0 means it cannot be bought.</param>
        /// <param name="requiredRank">Forge rank needed to buy it, 1–50.</param>
        /// <param name="effect">Short description of its visual effect.</param>
        /// <param name="sparkColor">Strike spark color, #RRGGBB.</param>
        /// <param name="headTint">Hammer head tint, #RRGGBB.</param>
        /// <param name="strikePitch">Pitch of its strike sound, 0.8–1.25.</param>
        /// <param name="coinBonusPercent">Extra Forge Coins from shifts, 0–<see cref="MaxCoinBonusPercent"/> percent.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceHammerDefinition(string id, string displayName, FurnaceRarity rarity, long price, int requiredRank, string effect,
            string sparkColor, string headTint, double strikePitch, int coinBonusPercent)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("Hammer ID '" + id + "' must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 40)
                throw new ArgumentException("Hammer '" + id + "' needs a name of at most 40 characters.", nameof(displayName));
            if (!Enum.IsDefined(typeof(FurnaceRarity), rarity))
                throw new ArgumentException("Hammer '" + id + "' has an unknown rarity.", nameof(rarity));
            if (price < 0 || price > FurnaceWallet.MaxBalance)
                throw new ArgumentException("Hammer '" + id + "' has an invalid price.", nameof(price));
            if (requiredRank < 1 || requiredRank > FurnaceCharacterProgression.MaxRank)
                throw new ArgumentException("Hammer '" + id + "' needs a rank of 1-" + FurnaceCharacterProgression.MaxRank + ".", nameof(requiredRank));
            if (double.IsNaN(strikePitch) || strikePitch < 0.8d || strikePitch > 1.25d)
                throw new ArgumentException("Hammer '" + id + "' needs a strike pitch of 0.8-1.25.", nameof(strikePitch));
            if (coinBonusPercent < 0 || coinBonusPercent > MaxCoinBonusPercent)
                throw new ArgumentException("Hammer '" + id + "' can give at most a " + MaxCoinBonusPercent + "% coin bonus.", nameof(coinBonusPercent));

            Id = id;
            DisplayName = displayName.Trim();
            Rarity = rarity;
            Price = price;
            RequiredRank = requiredRank;
            Effect = effect == null ? string.Empty : effect.Trim();
            SparkColor = FurnaceTint.Sanitize(sparkColor);
            HeadTint = FurnaceTint.Sanitize(headTint);
            StrikePitch = strikePitch;
            CoinBonusPercent = coinBonusPercent;
        }

        /// <summary>Gets the item ID.</summary>
        public string Id { get; }
        /// <summary>Gets the name.</summary>
        public string DisplayName { get; }
        /// <summary>Gets the rarity.</summary>
        public FurnaceRarity Rarity { get; }
        /// <summary>Gets the shop price; 0 when it cannot be bought.</summary>
        public long Price { get; }
        /// <summary>Gets the forge rank needed to buy it.</summary>
        public int RequiredRank { get; }
        /// <summary>Gets the description of its visual effect.</summary>
        public string Effect { get; }
        /// <summary>Gets the spark color, #RRGGBB.</summary>
        public string SparkColor { get; }
        /// <summary>Gets the head tint, #RRGGBB.</summary>
        public string HeadTint { get; }
        /// <summary>Gets the strike sound pitch.</summary>
        public double StrikePitch { get; }
        /// <summary>Gets the extra Forge Coins from shifts, in percent. The only gameplay effect a hammer has.</summary>
        public int CoinBonusPercent { get; }
    }

    /// <summary>The hammer skins. Always contains the starter hammer, which is free.</summary>
    public sealed class FurnaceHammerCatalog
    {
        private readonly List<FurnaceHammerDefinition> _hammers = new List<FurnaceHammerDefinition>();

        /// <summary>Creates the catalog.</summary>
        /// <param name="hammers">Hammers with unique IDs, including <see cref="FurnaceCharacter.StarterHammerId"/>.</param>
        /// <exception cref="ArgumentException">An ID repeats, a hammer is missing, or the starter hammer is absent or for sale.</exception>
        public FurnaceHammerCatalog(IEnumerable<FurnaceHammerDefinition> hammers)
        {
            if (hammers == null)
                throw new ArgumentNullException(nameof(hammers));
            foreach (FurnaceHammerDefinition hammer in hammers)
            {
                if (hammer == null)
                    throw new ArgumentException("A hammer is missing.", nameof(hammers));
                if (_hammers.Exists(existing => existing.Id == hammer.Id))
                    throw new ArgumentException("Duplicate hammer ID '" + hammer.Id + "'.", nameof(hammers));
                _hammers.Add(hammer);
            }

            if (!TryGet(FurnaceCharacter.StarterHammerId, out FurnaceHammerDefinition starter))
                throw new ArgumentException("The hammers must include the starter hammer '" + FurnaceCharacter.StarterHammerId + "'.", nameof(hammers));
            if (starter.Price != 0)
                throw new ArgumentException("The starter hammer is owned by everyone and cannot have a price.", nameof(hammers));
            if (_hammers.Count > FurnaceCharacter.MaxHammers)
                throw new ArgumentException("At most " + FurnaceCharacter.MaxHammers + " hammers.", nameof(hammers));
        }

        /// <summary>Gets the hammers in display order.</summary>
        public IReadOnlyList<FurnaceHammerDefinition> Hammers => _hammers;

        /// <summary>Finds a hammer.</summary>
        /// <param name="id">Hammer ID.</param>
        /// <param name="hammer">The hammer, or null.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out FurnaceHammerDefinition hammer)
        {
            hammer = id == null ? null : _hammers.Find(candidate => candidate.Id == id);
            return hammer != null;
        }

        /// <summary>Gets the hammer a character shows: the equipped one, or the starter hammer when it is unknown.</summary>
        /// <param name="character">The character, or null.</param>
        /// <returns>The hammer.</returns>
        public FurnaceHammerDefinition EquippedOf(FurnaceCharacter character)
        {
            if (character != null && TryGet(character.EquippedHammerId, out FurnaceHammerDefinition hammer))
                return hammer;
            TryGet(FurnaceCharacter.StarterHammerId, out FurnaceHammerDefinition starter);
            return starter;
        }
    }

    /// <summary>Forge Coins earned in forge shifts. Every amount is configurable.</summary>
    public sealed class FurnaceCoinRules
    {
        /// <summary>Largest amount any single reward may be.</summary>
        public const long MaxReward = 100_000L;

        /// <summary>Creates rules.</summary>
        /// <param name="masterwork">Coins for a workpiece with no failed phrase and every position Perfect.</param>
        /// <param name="fine">Coins for a workpiece with no failed phrase.</param>
        /// <param name="rework">Coins for a workpiece that needed rework.</param>
        /// <param name="runBonus">Extra coins for finishing the whole shift, added to the last workpiece.</param>
        /// <exception cref="ArgumentException">An amount is negative or too large.</exception>
        public FurnaceCoinRules(long masterwork, long fine, long rework, long runBonus)
        {
            if (!Valid(masterwork) || !Valid(fine) || !Valid(rework) || !Valid(runBonus))
                throw new ArgumentException("Coin rewards must be 0-" + MaxReward + ".");
            Masterwork = masterwork;
            Fine = fine;
            Rework = rework;
            RunBonus = runBonus;
        }

        /// <summary>Gets the coins for a Masterwork workpiece.</summary>
        public long Masterwork { get; }
        /// <summary>Gets the coins for a Fine workpiece.</summary>
        public long Fine { get; }
        /// <summary>Gets the coins for a workpiece that needed rework.</summary>
        public long Rework { get; }
        /// <summary>Gets the bonus for finishing the shift.</summary>
        public long RunBonus { get; }

        /// <summary>Computes a workpiece's coins.</summary>
        /// <param name="quality">The workpiece's quality.</param>
        /// <param name="finishesRun">Whether this is the shift's last workpiece, which adds the run bonus.</param>
        /// <param name="bonusPercent">The equipped hammer's coin bonus, 0–<see cref="FurnaceHammerDefinition.MaxCoinBonusPercent"/>.</param>
        /// <param name="earlierInRun">
        /// Coins (before any bonus) already paid by earlier workpieces of this shift. The bonus is worked out on the shift's running
        /// total and rounded down there, so over a whole shift it pays exactly the percentage of the total instead of losing
        /// every fraction to per-workpiece rounding.
        /// </param>
        /// <returns>The coins, 0 or more.</returns>
        public long ForWorkpiece(FurnaceWorkQuality quality, bool finishesRun, int bonusPercent, long earlierInRun = 0L) =>
            ForWorkpiece(quality, finishesRun, bonusPercent, earlierInRun, 0);

        /// <summary>Largest race Forge Coin Gain applied, in percent either way.</summary>
        public const int MaxRacePercent = 50;

        /// <summary>
        /// Coins for a workpiece with both bonuses: the hammer's (capped at <see cref="FurnaceHammerDefinition.MaxCoinBonusPercent"/>) and the
        /// race's Forge Coin Gain (capped at ±<see cref="MaxRacePercent"/>). They add up, and the total is worked out on the shift's running total.
        /// </summary>
        /// <param name="quality">Workpiece quality.</param>
        /// <param name="finishesRun">Whether it is the shift's last workpiece.</param>
        /// <param name="bonusPercent">Hammer bonus in percent.</param>
        /// <param name="earlierInRun">Base coins of the shift's earlier workpieces.</param>
        /// <param name="racePercent">Race Forge Coin Gain in percent.</param>
        /// <returns>Coins to pay, never negative.</returns>
        public long ForWorkpiece(FurnaceWorkQuality quality, bool finishesRun, int bonusPercent, long earlierInRun, int racePercent)
        {
            long amount = quality == FurnaceWorkQuality.Masterwork ? Masterwork
                : quality == FurnaceWorkQuality.Fine ? Fine
                : quality == FurnaceWorkQuality.NeedsRework ? Rework
                : 0L;
            if (finishesRun)
                amount += RunBonus;
            int bonus = Math.Max(0, Math.Min(FurnaceHammerDefinition.MaxCoinBonusPercent, bonusPercent)) +
                        Math.Max(-MaxRacePercent, Math.Min(MaxRacePercent, racePercent));
            long before = Math.Max(0L, earlierInRun);
            return Math.Max(0L, amount + FloorDiv((before + amount) * bonus, 100) - FloorDiv(before * bonus, 100));
        }

        private static long FloorDiv(long value, long divisor) => value >= 0 ? value / divisor : -((-value + divisor - 1) / divisor);

        private static bool Valid(long amount) => amount >= 0 && amount <= MaxReward;
    }

    /// <summary>A material the shop sells, and its price per unit.</summary>
    public readonly struct FurnaceMaterialOffer
    {
        /// <summary>Creates an offer.</summary>
        /// <param name="materialId">Material ID.</param>
        /// <param name="price">Price per unit, more than 0.</param>
        public FurnaceMaterialOffer(string materialId, long price)
        {
            MaterialId = materialId ?? string.Empty;
            Price = price;
        }

        /// <summary>Gets the material ID.</summary>
        public string MaterialId { get; }
        /// <summary>Gets the price per unit.</summary>
        public long Price { get; }
    }

    /// <summary>Validated economy data: coin rewards, hammer skins, and what the shop sells.</summary>
    public sealed class FurnaceEconomyRules
    {
        private readonly List<FurnaceMaterialOffer> _materialOffers = new List<FurnaceMaterialOffer>();

        /// <summary>Creates rules.</summary>
        /// <param name="coins">Coin rewards.</param>
        /// <param name="hammers">Hammer skins.</param>
        /// <param name="materialOffers">Materials for sale, each once, using catalog materials.</param>
        /// <param name="materials">Material catalog the offers are checked against.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceEconomyRules(FurnaceCoinRules coins, FurnaceHammerCatalog hammers, IEnumerable<FurnaceMaterialOffer> materialOffers,
            FurnaceMaterialCatalog materials)
        {
            Coins = coins ?? throw new ArgumentNullException(nameof(coins));
            Hammers = hammers ?? throw new ArgumentNullException(nameof(hammers));
            if (materials == null)
                throw new ArgumentNullException(nameof(materials));
            foreach (FurnaceMaterialOffer offer in materialOffers ?? Array.Empty<FurnaceMaterialOffer>())
            {
                if (!materials.TryGet(offer.MaterialId, out _))
                    throw new ArgumentException("The shop sells unknown material '" + offer.MaterialId + "'.", nameof(materialOffers));
                if (offer.Price < 1 || offer.Price > FurnaceWallet.MaxBalance)
                    throw new ArgumentException("Material '" + offer.MaterialId + "' needs a shop price of at least 1.", nameof(materialOffers));
                if (_materialOffers.Exists(existing => existing.MaterialId == offer.MaterialId))
                    throw new ArgumentException("The shop sells material '" + offer.MaterialId + "' twice.", nameof(materialOffers));
                _materialOffers.Add(offer);
            }
        }

        /// <summary>Gets the coin rewards.</summary>
        public FurnaceCoinRules Coins { get; }

        /// <summary>Gets the hammer skins.</summary>
        public FurnaceHammerCatalog Hammers { get; }

        /// <summary>Gets the materials for sale.</summary>
        public IReadOnlyList<FurnaceMaterialOffer> MaterialOffers => _materialOffers;
    }

    /// <summary>Shop categories.</summary>
    public enum FurnaceShopCategory
    {
        /// <summary>Ore rocks.</summary>
        Rocks = 0,
        /// <summary>Materials.</summary>
        Materials = 1,
        /// <summary>Hammer skins.</summary>
        Hammers = 2,
        /// <summary>Character slots.</summary>
        Slots = 3,
    }

    /// <summary>Whether an offer can be bought right now.</summary>
    public enum FurnaceOfferState
    {
        /// <summary>It can be bought.</summary>
        Available = 0,
        /// <summary>There are not enough Forge Coins.</summary>
        CannotAfford = 1,
        /// <summary>The forge rank is too low.</summary>
        RankTooLow = 2,
        /// <summary>A hammer that is already owned.</summary>
        Owned = 3,
        /// <summary>A character slot that is already unlocked.</summary>
        Unlocked = 4,
    }

    /// <summary>One thing the shop offers, priced and checked for the character viewing it.</summary>
    public sealed class FurnaceShopOffer
    {
        internal FurnaceShopOffer(string id, FurnaceShopCategory category, string itemId, string name, int quantity, long price, int requiredRank,
            FurnaceOfferState state)
        {
            Id = id;
            Category = category;
            ItemId = itemId;
            Name = name;
            Quantity = quantity;
            Price = price;
            RequiredRank = requiredRank;
            State = state;
        }

        /// <summary>Gets the offer ID, for example "rock:rock_rusty", "hammer:hammer_frost" or "slot:1".</summary>
        public string Id { get; }
        /// <summary>Gets the category.</summary>
        public FurnaceShopCategory Category { get; }
        /// <summary>Gets the item granted: a rock, material or hammer ID, or the slot index for a slot.</summary>
        public string ItemId { get; }
        /// <summary>Gets the display name.</summary>
        public string Name { get; }
        /// <summary>Gets how many are granted per purchase.</summary>
        public int Quantity { get; }
        /// <summary>Gets the price in Forge Coins.</summary>
        public long Price { get; }
        /// <summary>Gets the forge rank needed.</summary>
        public int RequiredRank { get; }
        /// <summary>Gets whether it can be bought now.</summary>
        public FurnaceOfferState State { get; }
    }

    /// <summary>What a purchase did.</summary>
    public enum FurnacePurchaseStatus
    {
        /// <summary>Bought: the coins were spent and the item granted.</summary>
        Bought = 0,
        /// <summary>No such offer; nothing changed.</summary>
        UnknownOffer = 1,
        /// <summary>Not enough Forge Coins; nothing changed.</summary>
        CannotAfford = 2,
        /// <summary>The forge rank is too low; nothing changed.</summary>
        RankTooLow = 3,
        /// <summary>The hammer is already owned or the slot already unlocked; nothing changed.</summary>
        AlreadyOwned = 4,
        /// <summary>The item cannot be stored; nothing changed.</summary>
        InventoryFull = 5,
    }

    /// <summary>
    /// The shop. It is the only code that spends Forge Coins. A purchase checks everything first, then spends and grants in
    /// one step, so it either fully happens or changes nothing. Coins are never spent without the item, and never go negative.
    /// </summary>
    public static class FurnaceShop
    {
        /// <summary>Counter of purchases.</summary>
        public const string PurchaseCounter = "purchases";
        /// <summary>Counter of Forge Coins spent.</summary>
        public const string SpentCounter = "coins_spent";
        /// <summary>Most of one stackable item a character can hold.</summary>
        public const long MaxStack = 9_999L;

        /// <summary>Lists every offer for a character, in category order.</summary>
        /// <param name="account">The account, for character slots; may be null, which hides slots.</param>
        /// <param name="character">The buyer.</param>
        /// <param name="workshop">Workshop rules: rocks, materials and economy.</param>
        /// <returns>The offers.</returns>
        public static List<FurnaceShopOffer> Offers(FurnacePlayerAccount account, FurnaceCharacter character, FurnaceWorkshopRules workshop)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (workshop == null)
                throw new ArgumentNullException(nameof(workshop));

            List<FurnaceShopOffer> offers = new List<FurnaceShopOffer>();
            foreach (FurnaceRockDefinition rock in workshop.Rocks.Rocks)
            {
                if (rock.Price > 0)
                    offers.Add(Item("rock:" + rock.Id, FurnaceShopCategory.Rocks, rock.Id, rock.DisplayName, rock.Price, character));
            }

            foreach (FurnaceMaterialOffer offer in workshop.Economy.MaterialOffers)
                offers.Add(Item("mat:" + offer.MaterialId, FurnaceShopCategory.Materials, offer.MaterialId, workshop.NameOf(offer.MaterialId), offer.Price,
                    character));

            foreach (FurnaceHammerDefinition hammer in workshop.Economy.Hammers.Hammers)
            {
                if (hammer.Price <= 0 && !character.OwnsHammer(hammer.Id))
                    continue;
                FurnaceOfferState state = character.OwnsHammer(hammer.Id) ? FurnaceOfferState.Owned
                    : character.Progression.Rank < hammer.RequiredRank ? FurnaceOfferState.RankTooLow
                    : character.Wallet.ForgeCoins < hammer.Price ? FurnaceOfferState.CannotAfford
                    : FurnaceOfferState.Available;
                offers.Add(new FurnaceShopOffer("hammer:" + hammer.Id, FurnaceShopCategory.Hammers, hammer.Id, hammer.DisplayName, 1, hammer.Price,
                    hammer.RequiredRank, state));
            }

            if (account != null)
            {
                foreach (FurnaceCharacterSlot slot in account.Slots)
                {
                    if (slot.Definition.Unlock != FurnaceSlotUnlock.Purchase || slot.Definition.Cost <= 0)
                        continue;
                    FurnaceOfferState state = slot.IsUnlocked ? FurnaceOfferState.Unlocked
                        : character.Wallet.ForgeCoins < slot.Definition.Cost ? FurnaceOfferState.CannotAfford
                        : FurnaceOfferState.Available;
                    offers.Add(new FurnaceShopOffer("slot:" + slot.Index, FurnaceShopCategory.Slots, slot.Index.ToString(),
                        "Character Slot " + (slot.Index + 1), 1, slot.Definition.Cost, 1, state));
                }
            }

            return offers;
        }

        /// <summary>Buys an offer with the character's Forge Coins.</summary>
        /// <param name="account">The account, for character slots; may be null when buying anything else.</param>
        /// <param name="character">The buyer.</param>
        /// <param name="workshop">Workshop rules.</param>
        /// <param name="offerId">Offer ID from <see cref="Offers"/>.</param>
        /// <param name="bought">The offer as it stood when bought, or null.</param>
        /// <returns>What happened. Anything but <see cref="FurnacePurchaseStatus.Bought"/> changed nothing.</returns>
        public static FurnacePurchaseStatus Buy(FurnacePlayerAccount account, FurnaceCharacter character, FurnaceWorkshopRules workshop, string offerId,
            out FurnaceShopOffer bought)
        {
            bought = null;
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (workshop == null)
                throw new ArgumentNullException(nameof(workshop));

            // Prices and states are recomputed here from the rules and the save, never taken from the caller.
            FurnaceShopOffer offer = Offers(account, character, workshop).Find(candidate => candidate.Id == offerId);
            if (offer == null)
                return FurnacePurchaseStatus.UnknownOffer;
            switch (offer.State)
            {
                case FurnaceOfferState.Owned:
                case FurnaceOfferState.Unlocked:
                    return FurnacePurchaseStatus.AlreadyOwned;
                case FurnaceOfferState.RankTooLow:
                    return FurnacePurchaseStatus.RankTooLow;
                case FurnaceOfferState.CannotAfford:
                    return FurnacePurchaseStatus.CannotAfford;
            }

            if (!CanGrant(account, character, offer))
                return FurnacePurchaseStatus.InventoryFull;
            if (!character.Wallet.TrySpend(offer.Price))
                return FurnacePurchaseStatus.CannotAfford;

            switch (offer.Category)
            {
                case FurnaceShopCategory.Rocks:
                case FurnaceShopCategory.Materials:
                    character.Inventory.Add(offer.ItemId, offer.Quantity);
                    break;
                case FurnaceShopCategory.Hammers:
                    character.AddHammer(offer.ItemId);
                    break;
                case FurnaceShopCategory.Slots:
                    account.UnlockSlot(int.Parse(offer.ItemId));
                    break;
            }

            character.Stats.AddToCounter(PurchaseCounter, 1);
            character.Stats.AddToCounter(SpentCounter, offer.Price);
            bought = offer;
            return FurnacePurchaseStatus.Bought;
        }

        /// <summary>Equips an owned hammer.</summary>
        /// <param name="character">The character.</param>
        /// <param name="hammers">Hammer catalog.</param>
        /// <param name="hammerId">Hammer ID.</param>
        /// <returns>False when the hammer is unknown or not owned; nothing changes then.</returns>
        public static bool EquipHammer(FurnaceCharacter character, FurnaceHammerCatalog hammers, string hammerId)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (hammers == null)
                throw new ArgumentNullException(nameof(hammers));
            if (!hammers.TryGet(hammerId, out _) || !character.OwnsHammer(hammerId))
                return false;
            character.EquipHammer(hammerId);
            return true;
        }

        private static FurnaceShopOffer Item(string id, FurnaceShopCategory category, string itemId, string name, long price, FurnaceCharacter character)
        {
            FurnaceOfferState state = character.Wallet.ForgeCoins < price ? FurnaceOfferState.CannotAfford : FurnaceOfferState.Available;
            return new FurnaceShopOffer(id, category, itemId, name, 1, price, 1, state);
        }

        private static bool CanGrant(FurnacePlayerAccount account, FurnaceCharacter character, FurnaceShopOffer offer)
        {
            switch (offer.Category)
            {
                case FurnaceShopCategory.Rocks:
                case FurnaceShopCategory.Materials:
                    long held = character.Inventory.CountOf(offer.ItemId);
                    return held + offer.Quantity <= MaxStack && (held > 0 || character.Inventory.Items.Count < FurnaceInventory.MaxDistinctItems);
                case FurnaceShopCategory.Hammers:
                    return character.OwnedHammers.Count < FurnaceCharacter.MaxHammers;
                case FurnaceShopCategory.Slots:
                    return account != null;
                default:
                    return false;
            }
        }
    }
}
