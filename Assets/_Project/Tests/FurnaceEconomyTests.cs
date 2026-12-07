using System;
using System.Collections.Generic;
using System.Linq;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Milestone 06: Forge Coin rewards, the shop, hammer skins, character slot purchases, and their persistence.</summary>
    public sealed class FurnaceEconomyTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            public double NextDouble() => 0.1;
        }

        private static FurnacePlayerAccount Account(out FurnaceCharacter character, long coins = 0)
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(), 1);
            character = account.CompleteAwakening("Smith", "guid-0001-aaaa", 2);
            if (coins > 0)
                Assert.That(character.Wallet.TryAdd(coins));
            return account;
        }

        private static void ReachRank(FurnaceCharacter character, int rank)
        {
            character.Progression.AddExperience(FurnaceCharacterProgression.ExperienceForRank(rank));
            Assert.That(character.Progression.Rank, Is.GreaterThanOrEqualTo(rank));
        }

        private static FurnaceHammerDefinition Hammer(string id, long price = 100, int bonus = 0, double pitch = 1d) =>
            new FurnaceHammerDefinition(id, "Test " + id, FurnaceRarity.Rare, price, 1, "Sparks", "#FFFFFF", "#000000", pitch, bonus);

        [Test]
        public void HammerCatalogNeedsAFreeStarterAndValidValues()
        {
            Assert.Throws<ArgumentException>(() => new FurnaceHammerCatalog(new[] { Hammer("hammer_x") }));
            Assert.Throws<ArgumentException>(() => new FurnaceHammerCatalog(new[] { Hammer(FurnaceCharacter.StarterHammerId, 5) }));
            Assert.Throws<ArgumentException>(() => new FurnaceHammerCatalog(new[] { Hammer(FurnaceCharacter.StarterHammerId, 0), Hammer("hammer_x"), Hammer("hammer_x") }));
            Assert.Throws<ArgumentException>(() => Hammer("hammer_x", 100, FurnaceHammerDefinition.MaxCoinBonusPercent + 1));
            Assert.Throws<ArgumentException>(() => Hammer("hammer_x", 100, 0, 2d));
            Assert.Throws<ArgumentException>(() => Hammer("Bad ID"));

            FurnaceHammerCatalog catalog = FurnaceDefaultWorkshop.CreateHammers();
            Assert.That(catalog.Hammers.Count, Is.EqualTo(10));
            Assert.That(catalog.EquippedOf(null).Id, Is.EqualTo(FurnaceCharacter.StarterHammerId));
        }

        [Test]
        public void WorkpieceCoinsFollowQualityRunBonusAndHammerBonus()
        {
            FurnaceCoinRules coins = new FurnaceCoinRules(14, 9, 3, 25);
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Masterwork, false, 0), Is.EqualTo(14));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Fine, false, 0), Is.EqualTo(9));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.NeedsRework, false, 0), Is.EqualTo(3));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.None, false, 0), Is.EqualTo(0));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Fine, true, 0), Is.EqualTo(34));
            // 34 × 5% = 1.7, rounded down to 1.
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Fine, true, 5), Is.EqualTo(35));
            // Over a shift the bonus is the percentage of the running total: 3 + 14 + 14 + 14 + 39 = 84 base, 84 × 3% = 2.52 → 2,
            // where rounding each workpiece on its own would have paid 0.
            long earlier = 0, paid = 0;
            foreach ((FurnaceWorkQuality quality, bool last) in new[] { (FurnaceWorkQuality.NeedsRework, false), (FurnaceWorkQuality.Masterwork, false),
                         (FurnaceWorkQuality.Masterwork, false), (FurnaceWorkQuality.Masterwork, false), (FurnaceWorkQuality.Masterwork, true) })
            {
                paid += coins.ForWorkpiece(quality, last, 3, earlier);
                earlier += coins.ForWorkpiece(quality, last, 0);
            }

            Assert.That(earlier, Is.EqualTo(84));
            Assert.That(paid, Is.EqualTo(86));
            // The bonus is capped even if a caller asks for more.
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Masterwork, false, 500), Is.EqualTo(15));
            Assert.Throws<ArgumentException>(() => new FurnaceCoinRules(-1, 0, 0, 0));
        }

        [Test]
        public void WorkpieceCoinsArePaidExactlyOnce()
        {
            Account(out FurnaceCharacter character);
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarityTable table = FurnaceDefaultForge.CreateRules().Stages[0].CardTable;
            FurnaceCardGrant first = FurnaceCardRewards.GrantOnce(character, "run-000001", 0, catalog, table, new FixedRandom(), 34);
            FurnaceCardGrant again = FurnaceCardRewards.GrantOnce(character, "run-000001", 0, catalog, table, new FixedRandom(), 34);
            Assert.That(first.Coins, Is.EqualTo(34));
            Assert.That(again.AlreadyGranted);
            Assert.That(again.Coins, Is.EqualTo(34));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(34));
            Assert.That(character.Stats.Counters[FurnaceCardRewards.CoinsCounter], Is.EqualTo(34));

            // A wallet that cannot take the coins records the grant with nothing paid, and never goes over the maximum.
            Assert.That(character.Wallet.TryAdd(FurnaceWallet.MaxBalance - 34));
            FurnaceCardGrant full = FurnaceCardRewards.GrantOnce(character, "run-000001", 1, catalog, table, new FixedRandom(), 10);
            Assert.That(full.Coins, Is.EqualTo(0));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(FurnaceWallet.MaxBalance));
        }

        [Test]
        public void ShopListsRocksMaterialsHammersAndSlotsWithTheirState()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 50);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            List<FurnaceShopOffer> offers = FurnaceShop.Offers(account, character, rules);

            FurnaceShopOffer rusty = offers.Single(offer => offer.Id == "rock:rock_rusty");
            Assert.That(rusty.Price, Is.EqualTo(10));
            Assert.That(rusty.State, Is.EqualTo(FurnaceOfferState.Available));
            Assert.That(offers.Single(offer => offer.Id == "rock:rock_ancient").State, Is.EqualTo(FurnaceOfferState.CannotAfford));
            Assert.That(offers.Count(offer => offer.Category == FurnaceShopCategory.Materials), Is.EqualTo(3));
            Assert.That(offers.Single(offer => offer.Id == "hammer:" + FurnaceCharacter.StarterHammerId).State, Is.EqualTo(FurnaceOfferState.Owned));
            Assert.That(offers.Single(offer => offer.Id == "hammer:hammer_cinderbite").State, Is.EqualTo(FurnaceOfferState.RankTooLow));
            // Slot prices come from the slot rules, not from a second price list.
            Assert.That(offers.Single(offer => offer.Id == "slot:1").Price, Is.EqualTo(2500));
            Assert.That(offers.Single(offer => offer.Id == "slot:2").Price, Is.EqualTo(7500));
            Assert.That(offers.Any(offer => offer.Id == "slot:0"), Is.False);
        }

        [Test]
        public void BuyingSpendsCoinsAndGrantsTheItemTogether()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 25);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            long rocks = character.Inventory.CountOf("rock_rusty");

            Assert.That(FurnaceShop.Buy(account, character, rules, "rock:rock_rusty", out FurnaceShopOffer bought), Is.EqualTo(FurnacePurchaseStatus.Bought));
            Assert.That(bought.Price, Is.EqualTo(10));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(15));
            Assert.That(character.Inventory.CountOf("rock_rusty"), Is.EqualTo(rocks + 1));
            Assert.That(character.Stats.Counters[FurnaceShop.SpentCounter], Is.EqualTo(10));
            Assert.That(character.Stats.Counters[FurnaceShop.PurchaseCounter], Is.EqualTo(1));

            Assert.That(FurnaceShop.Buy(account, character, rules, "mat:mat_iron", out _), Is.EqualTo(FurnacePurchaseStatus.Bought));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(0), "Spending exactly the balance leaves 0, never less.");

            // Refusals change nothing.
            Assert.That(FurnaceShop.Buy(account, character, rules, "rock:rock_rusty", out bought), Is.EqualTo(FurnacePurchaseStatus.CannotAfford));
            Assert.That(bought, Is.Null);
            Assert.That(FurnaceShop.Buy(account, character, rules, "rock:nothing", out _), Is.EqualTo(FurnacePurchaseStatus.UnknownOffer));
            Assert.That(FurnaceShop.Buy(account, character, rules, null, out _), Is.EqualTo(FurnacePurchaseStatus.UnknownOffer));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(0));
            Assert.That(character.Inventory.CountOf("rock_rusty"), Is.EqualTo(rocks + 1));
            Assert.That(character.Stats.Counters[FurnaceShop.PurchaseCounter], Is.EqualTo(2));
        }

        [Test]
        public void AFullStackRefusesThePurchaseWithoutSpending()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 100);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            character.Inventory.Add("mat_coal", FurnaceShop.MaxStack - character.Inventory.CountOf("mat_coal"));
            Assert.That(FurnaceShop.Buy(account, character, rules, "mat:mat_coal", out _), Is.EqualTo(FurnacePurchaseStatus.InventoryFull));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(100));
            Assert.That(character.Inventory.CountOf("mat_coal"), Is.EqualTo(FurnaceShop.MaxStack));
        }

        [Test]
        public void HammersNeedTheRankAreBoughtOnceAndOnlyOwnedOnesEquip()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 1000);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            FurnaceHammerCatalog hammers = rules.Economy.Hammers;

            Assert.That(FurnaceShop.EquipHammer(character, hammers, "hammer_cinderbite"), Is.False);
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:hammer_cinderbite", out _), Is.EqualTo(FurnacePurchaseStatus.RankTooLow));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(1000));

            ReachRank(character, 2);
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:hammer_cinderbite", out _), Is.EqualTo(FurnacePurchaseStatus.Bought));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(550));
            Assert.That(character.OwnsHammer("hammer_cinderbite"));
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:hammer_cinderbite", out _), Is.EqualTo(FurnacePurchaseStatus.AlreadyOwned));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(550), "A hammer can never be paid for twice.");
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:" + FurnaceCharacter.StarterHammerId, out _),
                Is.EqualTo(FurnacePurchaseStatus.AlreadyOwned));

            Assert.That(FurnaceShop.EquipHammer(character, hammers, "hammer_cinderbite"));
            Assert.That(character.EquippedHammerId, Is.EqualTo("hammer_cinderbite"));
            Assert.That(hammers.EquippedOf(character).SparkColor, Is.EqualTo("#FF6A3D"));
            Assert.That(FurnaceShop.EquipHammer(character, hammers, "hammer_unknown"), Is.False);
            Assert.That(character.EquippedHammerId, Is.EqualTo("hammer_cinderbite"));
        }

        [Test]
        public void ABoughtSlotUnlocksOnceAndHoldsANewSmith()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 3000);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Assert.That(FurnaceShop.Buy(account, character, rules, "slot:2", out _), Is.EqualTo(FurnacePurchaseStatus.CannotAfford));
            Assert.That(FurnaceShop.Buy(account, character, rules, "slot:1", out _), Is.EqualTo(FurnacePurchaseStatus.Bought));
            Assert.That(account.Slots[1].IsUnlocked);
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(500));
            Assert.That(FurnaceShop.Buy(account, character, rules, "slot:1", out _), Is.EqualTo(FurnacePurchaseStatus.AlreadyOwned));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(500));
            Assert.That(FurnaceShop.Buy(null, character, rules, "slot:1", out _), Is.EqualTo(FurnacePurchaseStatus.UnknownOffer));

            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(), 3);
            FurnaceCharacter second = account.CompleteAwakening("Second", "guid-0002-bbbb", 4);
            Assert.That(account.Slots[1].CharacterId, Is.EqualTo(second.Id));
            Assert.That(account.ActiveCharacterId, Is.EqualTo(second.Id));
            Assert.That(second.Wallet.ForgeCoins, Is.EqualTo(0), "Coins belong to the character that earned them.");
        }

        [Test]
        public void SaveVersion6KeepsHammersAndRewardCoins()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character, 2000);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            ReachRank(character, 3);
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:hammer_frostline", out _), Is.EqualTo(FurnacePurchaseStatus.Bought));
            Assert.That(FurnaceShop.EquipHammer(character, rules.Economy.Hammers, "hammer_frostline"));
            Assert.That(FurnaceShop.Buy(account, character, rules, "slot:1", out _), Is.EqualTo(FurnacePurchaseStatus.CannotAfford));
            FurnaceCardRewards.GrantOnce(character, "run-000002", 4, FurnaceDefaultCards.CreateCatalog(), FurnaceDefaultForge.CreateRules().Stages[0].CardTable,
                new FixedRandom(), 37);

            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            Assert.That(document.Version, Is.EqualTo(FurnaceSaveMapper.CurrentVersion));
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            FurnaceCharacter restored = loaded.Characters[0];
            Assert.That(warnings, Is.Empty);
            Assert.That(restored.OwnedHammers, Is.EquivalentTo(new[] { FurnaceCharacter.StarterHammerId, "hammer_frostline" }));
            Assert.That(restored.EquippedHammerId, Is.EqualTo("hammer_frostline"));
            Assert.That(restored.Wallet.ForgeCoins, Is.EqualTo(2000 - 1200 + 37));
            Assert.That(restored.Rewards.Entries.Single().Coins, Is.EqualTo(37));
            // The restored ledger still blocks a second payment.
            FurnaceCardGrant again = FurnaceCardRewards.GrantOnce(restored, "run-000002", 4, FurnaceDefaultCards.CreateCatalog(),
                FurnaceDefaultForge.CreateRules().Stages[0].CardTable, new FixedRandom(), 37);
            Assert.That(again.AlreadyGranted);
            Assert.That(restored.Wallet.ForgeCoins, Is.EqualTo(2000 - 1200 + 37));
        }

        [Test]
        public void OlderSavesOwnTheStarterHammerAndBadHammerDataIsReported()
        {
            FurnacePlayerAccount account = Account(out _);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Version = 5;
            document.Characters[0].Hammers = null;
            document.Characters[0].Rewards = new[] { new FurnaceRewardRecord { Key = "old#0", CardId = "card_001", IsNew = true, Revealed = true } };
            FurnaceCharacter old = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings).Characters[0];
            Assert.That(warnings, Is.Empty);
            Assert.That(old.OwnedHammers, Is.EqualTo(new[] { FurnaceCharacter.StarterHammerId }));
            Assert.That(old.EquippedHammerId, Is.EqualTo(FurnaceCharacter.StarterHammerId));
            Assert.That(old.Rewards.Entries.Single().Coins, Is.EqualTo(0));

            document.Version = 6;
            document.Characters[0].Hammers = new[] { "Bad Id" };
            document.Characters[0].HammerId = "hammer_starfall";
            FurnaceCharacter bad = FurnaceSaveMapper.FromDocument(document, out warnings).Characters[0];
            Assert.That(warnings.Count, Is.EqualTo(2));
            Assert.That(bad.EquippedHammerId, Is.EqualTo(FurnaceCharacter.StarterHammerId));
            Assert.That(bad.OwnsHammer("hammer_starfall"), Is.False);
        }

        [Test]
        public void BuyingMaterialsToCraftAndSellNeverProfitsWithoutSkill()
        {
            // Balance check: weapons made only from bought materials sell for less than the materials cost, even at quality 100,
            // so coins cannot be farmed by buying and selling. Rocks are the skill-based route.
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Dictionary<string, long> buyPrice = rules.Economy.MaterialOffers.ToDictionary(offer => offer.MaterialId, offer => offer.Price);
            int checkedRecipes = 0;
            foreach (FurnaceWeaponRecipe recipe in rules.Recipes)
            {
                if (!recipe.Requirements.All(need => buyPrice.ContainsKey(need.ItemId)))
                    continue;
                long cost = recipe.Requirements.Sum(need => buyPrice[need.ItemId] * need.Count);
                FurnaceWeapon best = FurnaceCrafting.Forge(rules, recipe, "probe" + checkedRecipes, recipe.Requirements, 100, 1);
                Assert.That(rules.Sell.PriceOf(best, rules.Materials), Is.LessThan(cost), recipe.Id);
                checkedRecipes++;
            }

            Assert.That(checkedRecipes, Is.GreaterThanOrEqualTo(2));

            // Each rock's expected material value is within 25% of its price: a rock is a fair trade, and the profit comes from
            // the quality, which only rhythm decides.
            foreach (FurnaceRockDefinition rock in rules.Rocks.Rocks)
            {
                double weightTotal = rock.Drops.Sum(drop => drop.Weight);
                double perDraw = rock.Drops.Sum(drop =>
                {
                    rules.Materials.TryGet(drop.MaterialId, out FurnaceMaterialDefinition material);
                    return drop.Weight / weightTotal * (drop.MinQuantity + drop.MaxQuantity) / 2d * material.BaseValue;
                });
                double expected = perDraw * rock.Rolls;
                Assert.That(expected / rock.Price, Is.InRange(0.75d, 1.25d), rock.Id + " expected value " + expected.ToString("F1"));
            }
        }
    }
}
