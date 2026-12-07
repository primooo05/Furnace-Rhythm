using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>A character's Forge Coins. The balance can never go negative or overflow.</summary>
    public sealed class FurnaceWallet
    {
        /// <summary>Largest balance.</summary>
        public const long MaxBalance = 1_000_000_000_000L;

        /// <summary>Gets the balance.</summary>
        public long ForgeCoins { get; private set; }

        /// <summary>Adds coins.</summary>
        /// <param name="amount">Amount, more than 0.</param>
        /// <returns>False when the amount is not positive or the balance would exceed the maximum; nothing changes then.</returns>
        public bool TryAdd(long amount)
        {
            if (amount <= 0 || ForgeCoins > MaxBalance - amount)
                return false;
            ForgeCoins += amount;
            return true;
        }

        /// <summary>Spends coins.</summary>
        /// <param name="amount">Amount, more than 0.</param>
        /// <returns>False when the amount is not positive or the balance is too low; nothing changes then.</returns>
        public bool TrySpend(long amount)
        {
            if (amount <= 0 || amount > ForgeCoins)
                return false;
            ForgeCoins -= amount;
            return true;
        }

        /// <summary>Rebuilds a wallet from a saved balance.</summary>
        /// <param name="balance">Saved balance; clamped to 0..<see cref="MaxBalance"/>.</param>
        /// <returns>The wallet.</returns>
        public static FurnaceWallet Restore(long balance)
        {
            return new FurnaceWallet { ForgeCoins = Math.Max(0L, Math.Min(MaxBalance, balance)) };
        }
    }

    /// <summary>How much a weapon sells for. Every number is configurable.</summary>
    public sealed class FurnaceSellRules
    {
        private readonly double[] _rarityMultipliers;

        /// <summary>Creates rules.</summary>
        /// <param name="rarityMultipliers">Six multipliers for Common to Mythic, each 0–100.</param>
        /// <param name="minQualityFactor">Multiplier at quality 0, 0–10.</param>
        /// <param name="maxQualityFactor">Multiplier at quality 100, at least the minimum, at most 10.</param>
        /// <param name="minimumPrice">Lowest price, 0 or more.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceSellRules(double[] rarityMultipliers, double minQualityFactor, double maxQualityFactor, int minimumPrice)
        {
            if (rarityMultipliers == null || rarityMultipliers.Length != 6)
                throw new ArgumentException("Sell multipliers need six values.", nameof(rarityMultipliers));
            foreach (double value in rarityMultipliers)
            {
                if (double.IsNaN(value) || value < 0d || value > 100d)
                    throw new ArgumentException("Sell multipliers must be 0-100.", nameof(rarityMultipliers));
            }

            if (double.IsNaN(minQualityFactor) || double.IsNaN(maxQualityFactor) || minQualityFactor < 0d || maxQualityFactor < minQualityFactor ||
                maxQualityFactor > 10d)
                throw new ArgumentException("Quality factors must be 0-10 with min ≤ max.", nameof(minQualityFactor));
            if (minimumPrice < 0)
                throw new ArgumentException("The minimum price cannot be negative.", nameof(minimumPrice));
            _rarityMultipliers = (double[])rarityMultipliers.Clone();
            MinQualityFactor = minQualityFactor;
            MaxQualityFactor = maxQualityFactor;
            MinimumPrice = minimumPrice;
        }

        /// <summary>Gets the multiplier at quality 0.</summary>
        public double MinQualityFactor { get; }

        /// <summary>Gets the multiplier at quality 100.</summary>
        public double MaxQualityFactor { get; }

        /// <summary>Gets the lowest price.</summary>
        public int MinimumPrice { get; }

        /// <summary>Gets the multiplier for a rarity.</summary>
        /// <param name="rarity">Rarity.</param>
        /// <returns>The multiplier.</returns>
        public double MultiplierOf(FurnaceRarity rarity) => _rarityMultipliers[(int)rarity];

        /// <summary>Prices a weapon: the value of its materials × the rarity multiplier × the quality factor, rounded, at least the minimum.</summary>
        /// <param name="weapon">The weapon.</param>
        /// <param name="materials">Material catalog for values; unknown materials are worth 0.</param>
        /// <returns>The price in Forge Coins.</returns>
        public long PriceOf(FurnaceWeapon weapon, FurnaceMaterialCatalog materials) => PriceOf(weapon, materials, null);

        /// <summary>Prices a weapon for a smith: the base price with the race's Weapon Sell Value applied, at least the minimum.</summary>
        /// <param name="weapon">The weapon.</param>
        /// <param name="materials">Material catalog for values.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <returns>The price in Forge Coins.</returns>
        public long PriceOf(FurnaceWeapon weapon, FurnaceMaterialCatalog materials, FurnaceRaceModifiers modifiers)
        {
            if (weapon == null)
                throw new ArgumentNullException(nameof(weapon));
            double value = 0d;
            foreach (FurnaceItemCount item in weapon.Materials)
            {
                if (materials != null && materials.TryGet(item.ItemId, out FurnaceMaterialDefinition material))
                    value += (double)material.BaseValue * item.Count;
            }

            double quality = MinQualityFactor + (MaxQualityFactor - MinQualityFactor) * weapon.Quality / 100d;
            double race = modifiers != null ? modifiers.Multiplier(FurnaceModifierType.WeaponSellValue) : 1d;
            double price = Math.Round(value * MultiplierOf(weapon.Rarity) * quality * race, MidpointRounding.AwayFromZero);
            return Math.Max(MinimumPrice, (long)Math.Min(price, FurnaceWallet.MaxBalance));
        }
    }

    /// <summary>Orders for listing weapons.</summary>
    public enum FurnaceWeaponSort
    {
        /// <summary>Most recently crafted first.</summary>
        Newest = 0,
        /// <summary>Rarest first, then quality.</summary>
        Rarity = 1,
        /// <summary>Highest quality first.</summary>
        Quality = 2,
        /// <summary>Highest damage first.</summary>
        Damage = 3,
    }

    /// <summary>What a sale did.</summary>
    public enum FurnaceSellStatus
    {
        /// <summary>The weapon was sold.</summary>
        Sold = 0,
        /// <summary>No such weapon is owned; nothing changed.</summary>
        NotOwned = 1,
        /// <summary>The weapon is equipped and the sale was not confirmed for that; nothing changed.</summary>
        EquippedNeedsConfirmation = 2,
        /// <summary>The coins would exceed the maximum balance; nothing changed.</summary>
        WalletFull = 3,
    }

    /// <summary>Weapon ownership rules: equipping, unequipping and selling. The equipped weapon is one ID on the character, so it can never be equipped twice.</summary>
    public static class FurnaceArmory
    {
        /// <summary>Stats counter of weapons sold.</summary>
        public const string SoldCounter = "weapons_sold";

        /// <summary>Stats counter of Forge Coins earned from selling.</summary>
        public const string SaleCoinsCounter = "coins_from_sales";

        /// <summary>Gets whether this weapon is the equipped one.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="weaponId">Weapon ID.</param>
        /// <returns>True when equipped.</returns>
        public static bool IsEquipped(FurnaceCharacter character, string weaponId)
        {
            return character != null && !string.IsNullOrEmpty(weaponId) && character.EquippedWeaponId == weaponId;
        }

        /// <summary>Gets the equipped crafted weapon, or null when none (or the equipped item is not a crafted weapon).</summary>
        /// <param name="character">The smith.</param>
        /// <returns>The weapon or null.</returns>
        public static FurnaceWeapon Equipped(FurnaceCharacter character)
        {
            return character != null && character.Weapons.TryGet(character.EquippedWeaponId, out FurnaceWeapon weapon) ? weapon : null;
        }

        /// <summary>Equips an owned weapon, replacing any other.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="weaponId">Weapon ID.</param>
        /// <returns>False when the weapon is not owned; nothing changes then.</returns>
        public static bool Equip(FurnaceCharacter character, string weaponId)
        {
            if (character == null || !character.Weapons.TryGet(weaponId, out _))
                return false;
            character.EquipWeapon(weaponId);
            return true;
        }

        /// <summary>Unequips the weapon.</summary>
        /// <param name="character">The smith.</param>
        /// <returns>True when something was equipped.</returns>
        public static bool Unequip(FurnaceCharacter character)
        {
            if (character == null || string.IsNullOrEmpty(character.EquippedWeaponId))
                return false;
            character.EquipWeapon(string.Empty);
            return true;
        }

        /// <summary>Sells a weapon: removes it, unequips it if needed, and adds its price. All or nothing; a weapon can only be sold once.</summary>
        /// <param name="character">The smith.</param>
        /// <param name="weaponId">Weapon ID.</param>
        /// <param name="rules">Sell rules.</param>
        /// <param name="materials">Material catalog for prices.</param>
        /// <param name="confirmedEquipped">Whether the player confirmed selling an equipped weapon.</param>
        /// <param name="price">The price paid, or 0.</param>
        /// <returns>The status.</returns>
        public static FurnaceSellStatus Sell(FurnaceCharacter character, string weaponId, FurnaceSellRules rules, FurnaceMaterialCatalog materials,
            bool confirmedEquipped, out long price) => Sell(character, weaponId, rules, materials, confirmedEquipped, null, out price);

        /// <summary>Sells a weapon at the smith's price (race Weapon Sell Value applied).</summary>
        /// <param name="character">The smith.</param>
        /// <param name="weaponId">Weapon ID.</param>
        /// <param name="rules">Sell rules.</param>
        /// <param name="materials">Material catalog for prices.</param>
        /// <param name="confirmedEquipped">Whether the player confirmed selling an equipped weapon.</param>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        /// <param name="price">The price paid, or 0.</param>
        /// <returns>The status.</returns>
        public static FurnaceSellStatus Sell(FurnaceCharacter character, string weaponId, FurnaceSellRules rules, FurnaceMaterialCatalog materials,
            bool confirmedEquipped, FurnaceRaceModifiers modifiers, out long price)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            price = 0;
            if (character == null || !character.Weapons.TryGet(weaponId, out FurnaceWeapon weapon))
                return FurnaceSellStatus.NotOwned;
            bool equipped = IsEquipped(character, weaponId);
            if (equipped && !confirmedEquipped)
                return FurnaceSellStatus.EquippedNeedsConfirmation;
            long value = rules.PriceOf(weapon, materials, modifiers);
            if (value > 0 && character.Wallet.ForgeCoins > FurnaceWallet.MaxBalance - value)
                return FurnaceSellStatus.WalletFull;

            character.Weapons.Remove(weaponId);
            if (equipped)
                character.EquipWeapon(string.Empty);
            if (value > 0)
                character.Wallet.TryAdd(value);
            character.Stats.AddToCounter(SoldCounter, 1);
            if (value > 0)
                character.Stats.AddToCounter(SaleCoinsCounter, value);
            price = value;
            return FurnaceSellStatus.Sold;
        }

        /// <summary>Lists weapons in a sort order. Ties keep crafting order, newest first.</summary>
        /// <param name="weapons">Collection.</param>
        /// <param name="sort">Order.</param>
        /// <returns>A new list.</returns>
        public static List<FurnaceWeapon> Sorted(FurnaceWeaponCollection weapons, FurnaceWeaponSort sort)
        {
            List<FurnaceWeapon> list = new List<FurnaceWeapon>(weapons.Weapons);
            list.Reverse();
            Comparison<FurnaceWeapon> compare;
            switch (sort)
            {
                case FurnaceWeaponSort.Rarity:
                    compare = (a, b) => a.Rarity != b.Rarity ? b.Rarity.CompareTo(a.Rarity) : b.Quality.CompareTo(a.Quality);
                    break;
                case FurnaceWeaponSort.Quality:
                    compare = (a, b) => b.Quality.CompareTo(a.Quality);
                    break;
                case FurnaceWeaponSort.Damage:
                    compare = (a, b) => b.Stats.Damage.CompareTo(a.Stats.Damage);
                    break;
                default:
                    return list;
            }

            // A stable sort, so equal weapons stay newest first.
            List<KeyValuePair<int, FurnaceWeapon>> indexed = new List<KeyValuePair<int, FurnaceWeapon>>();
            for (int index = 0; index < list.Count; index++)
                indexed.Add(new KeyValuePair<int, FurnaceWeapon>(index, list[index]));
            indexed.Sort((a, b) =>
            {
                int result = compare(a.Value, b.Value);
                return result != 0 ? result : a.Key.CompareTo(b.Key);
            });
            for (int index = 0; index < list.Count; index++)
                list[index] = indexed[index].Value;
            return list;
        }
    }
}
