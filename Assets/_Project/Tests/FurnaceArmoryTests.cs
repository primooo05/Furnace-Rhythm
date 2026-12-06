using System.Collections.Generic;
using System.Linq;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Milestone 05: weapon inventory, equipment, selling, Forge Coins and their persistence.</summary>
    public sealed class FurnaceArmoryTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            public double NextDouble() => 0.1;
        }

        private static FurnacePlayerAccount Account(out FurnaceCharacter character)
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(), 1);
            character = account.CompleteAwakening("Smith", "guid-0001-aaaa", 2);
            return account;
        }

        private static FurnaceWeapon Add(FurnaceCharacter character, string id, string recipeId, int quality, long ticks)
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            rules.TryGetRecipe(recipeId, out FurnaceWeaponRecipe recipe);
            FurnaceWeapon weapon = FurnaceCrafting.Forge(rules, recipe, id, recipe.Requirements, quality, ticks);
            Assert.That(character.Weapons.TryAdd(weapon));
            return weapon;
        }

        [Test]
        public void WalletNeverGoesNegativeOrOverflows()
        {
            FurnaceWallet wallet = new FurnaceWallet();
            Assert.That(wallet.TrySpend(1), Is.False);
            Assert.That(wallet.TryAdd(-5), Is.False);
            Assert.That(wallet.TryAdd(10), Is.True);
            Assert.That(wallet.TrySpend(11), Is.False);
            Assert.That(wallet.TrySpend(4), Is.True);
            Assert.That(wallet.ForgeCoins, Is.EqualTo(6));
            Assert.That(wallet.TryAdd(FurnaceWallet.MaxBalance), Is.False);
            Assert.That(FurnaceWallet.Restore(-50).ForgeCoins, Is.EqualTo(0));
        }

        [Test]
        public void OnlyOwnedWeaponsCanBeEquippedAndOnlyOneAtATime()
        {
            Account(out FurnaceCharacter character);
            Add(character, "w1", "rcp_iron_dagger", 50, 1);
            Add(character, "w2", "rcp_iron_longsword", 50, 2);
            Assert.That(FurnaceArmory.Equip(character, "nope"), Is.False);
            Assert.That(character.EquippedWeaponId, Is.Empty);
            Assert.That(FurnaceArmory.Equip(character, "w1"));
            Assert.That(FurnaceArmory.Equip(character, "w2"));
            Assert.That(FurnaceArmory.IsEquipped(character, "w1"), Is.False);
            Assert.That(FurnaceArmory.Equipped(character).Id, Is.EqualTo("w2"));
            Assert.That(FurnaceArmory.Unequip(character));
            Assert.That(FurnaceArmory.Unequip(character), Is.False);
            Assert.That(FurnaceArmory.Equipped(character), Is.Null);
        }

        [Test]
        public void PriceFollowsMaterialsRarityAndQuality()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Account(out FurnaceCharacter character);
            FurnaceWeapon dagger = Add(character, "w1", "rcp_iron_dagger", 50, 1);
            FurnaceWeapon edge = Add(character, "w2", "rcp_diamond_edge", 100, 2);
            Assert.That(rules.Sell.PriceOf(dagger, rules.Materials), Is.EqualTo(13), "2 iron × 5 × uncommon 1.25 (quality 50) × quality factor 1.0 = 12.5");
            Assert.That(edge.Rarity, Is.EqualTo(FurnaceRarity.Mythic));
            Assert.That(rules.Sell.PriceOf(edge, rules.Materials), Is.EqualTo(844), "(5 + 120) × 4.5 × 1.5");
            FurnaceWeapon poor = Add(character, "w3", "rcp_diamond_edge", 0, 3);
            Assert.That(rules.Sell.PriceOf(poor, rules.Materials), Is.LessThan(rules.Sell.PriceOf(edge, rules.Materials)));
        }

        [Test]
        public void SellingPaysOnceAndRemovesTheWeapon()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Account(out FurnaceCharacter character);
            Add(character, "w1", "rcp_iron_dagger", 50, 1);
            Assert.That(FurnaceArmory.Sell(character, "w1", rules.Sell, rules.Materials, false, out long price), Is.EqualTo(FurnaceSellStatus.Sold));
            Assert.That(price, Is.EqualTo(13));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(13));
            Assert.That(character.Weapons.Weapons.Count, Is.EqualTo(0));
            Assert.That(FurnaceArmory.Sell(character, "w1", rules.Sell, rules.Materials, true, out long again), Is.EqualTo(FurnaceSellStatus.NotOwned));
            Assert.That(again, Is.EqualTo(0));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(13));
            Assert.That(character.Stats.Counters[FurnaceArmory.SoldCounter], Is.EqualTo(1));
        }

        [Test]
        public void SellingTheEquippedWeaponNeedsConfirmationAndUnequipsIt()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Account(out FurnaceCharacter character);
            Add(character, "w1", "rcp_iron_dagger", 50, 1);
            FurnaceArmory.Equip(character, "w1");
            Assert.That(FurnaceArmory.Sell(character, "w1", rules.Sell, rules.Materials, false, out _),
                Is.EqualTo(FurnaceSellStatus.EquippedNeedsConfirmation));
            Assert.That(character.Weapons.Weapons.Count, Is.EqualTo(1));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(0));
            Assert.That(FurnaceArmory.Sell(character, "w1", rules.Sell, rules.Materials, true, out _), Is.EqualTo(FurnaceSellStatus.Sold));
            Assert.That(character.EquippedWeaponId, Is.Empty);
        }

        [Test]
        public void SortOrdersAreStableAndNewestFirstByDefault()
        {
            Account(out FurnaceCharacter character);
            Add(character, "w1", "rcp_iron_dagger", 90, 1);
            Add(character, "w2", "rcp_diamond_edge", 40, 2);
            Add(character, "w3", "rcp_iron_longsword", 90, 3);
            CollectionAssert.AreEqual(new[] { "w3", "w2", "w1" }, FurnaceArmory.Sorted(character.Weapons, FurnaceWeaponSort.Newest).Select(w => w.Id));
            CollectionAssert.AreEqual(new[] { "w3", "w1", "w2" }, FurnaceArmory.Sorted(character.Weapons, FurnaceWeaponSort.Quality).Select(w => w.Id));
            Assert.That(FurnaceArmory.Sorted(character.Weapons, FurnaceWeaponSort.Damage)[0].Id, Is.EqualTo("w2").Or.EqualTo("w3"));
            List<FurnaceWeapon> byRarity = FurnaceArmory.Sorted(character.Weapons, FurnaceWeaponSort.Rarity);
            for (int index = 1; index < byRarity.Count; index++)
                Assert.That(byRarity[index - 1].Rarity, Is.GreaterThanOrEqualTo(byRarity[index].Rarity));
        }

        [Test]
        public void CoinsEquippedWeaponAndCollectionSurviveASave()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceWeapon kept = Add(character, "w1", "rcp_diamond_edge", 100, 1);
            Add(character, "w2", "rcp_iron_dagger", 50, 2);
            FurnaceArmory.Equip(character, "w1");
            FurnaceArmory.Sell(character, "w2", rules.Sell, rules.Materials, false, out _);

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(account), out IReadOnlyList<string> warnings);
            CollectionAssert.IsEmpty(warnings);
            FurnaceCharacter restored = loaded.Characters[0];
            Assert.That(restored.Wallet.ForgeCoins, Is.EqualTo(13));
            Assert.That(FurnaceArmory.Equipped(restored).Id, Is.EqualTo("w1"));
            Assert.That(restored.Weapons.Weapons.Count, Is.EqualTo(1));
            Assert.That(restored.Weapons.Weapons[0].Rarity, Is.EqualTo(kept.Rarity));
            CollectionAssert.AreEqual(kept.Materials.Select(m => (m.ItemId, m.Count)), restored.Weapons.Weapons[0].Materials.Select(m => (m.ItemId, m.Count)));
        }

        [Test]
        public void OlderSavesStartWithNoCoinsAndBadBalancesAreClamped()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            character.Wallet.TryAdd(25);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Version = 4;
            document.Characters[0].ForgeCoins = 0;
            Assert.That(FurnaceSaveMapper.FromDocument(document, out _).Characters[0].Wallet.ForgeCoins, Is.EqualTo(0));

            document.Characters[0].ForgeCoins = -40;
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(loaded.Characters[0].Wallet.ForgeCoins, Is.EqualTo(0));
            Assert.That(warnings.Count, Is.EqualTo(1));
        }
    }
}
