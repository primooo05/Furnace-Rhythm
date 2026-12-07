using System;
using System.Collections.Generic;
using System.Linq;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Redeem codes: developer hammers, the all-hammers code and the coin code, each usable once per smith.</summary>
    public sealed class FurnaceRedeemTests
    {
        // Test-only codes, so the real codes never appear in the repository (only their hashes do).
        private const string WvlfCode = "TEST-WVLF-0001";
        private const string AllCode = "TEST-ALL-0001";
        private const string CoinCode = "TEST-COIN-0001";

        private static readonly string[] DeveloperHammers = { "hammer_wvlf", "hammer_primmer", "hammer_aela", "hammer_lowis" };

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

        // The real catalog's shape with test codes: one per developer hammer, all hammers, and 50,000 coins.
        private static FurnaceRedeemCatalog Codes() => new FurnaceRedeemCatalog(new[]
        {
            new FurnaceRedeemCode(FurnaceRedeem.HashOf(WvlfCode), FurnaceRedeemRewardKind.Hammer, "hammer_wvlf"),
            new FurnaceRedeemCode(FurnaceRedeem.HashOf("TEST-PRIMMER-0001"), FurnaceRedeemRewardKind.Hammer, "hammer_primmer"),
            new FurnaceRedeemCode(FurnaceRedeem.HashOf("TEST-AELA-0001"), FurnaceRedeemRewardKind.Hammer, "hammer_aela"),
            new FurnaceRedeemCode(FurnaceRedeem.HashOf("TEST-LOWIS-0001"), FurnaceRedeemRewardKind.Hammer, "hammer_lowis"),
            new FurnaceRedeemCode(FurnaceRedeem.HashOf(AllCode), FurnaceRedeemRewardKind.AllHammers),
            new FurnaceRedeemCode(FurnaceRedeem.HashOf(CoinCode), FurnaceRedeemRewardKind.Coins, coins: 50000),
        }, FurnaceDefaultWorkshop.CreateHammers());

        [Test]
        public void CodesIgnoreCaseSpacesAndDashesAndOnlyHashesAreStored()
        {
            Assert.That(FurnaceRedeem.Normalize(" test wvlf-0001 "), Is.EqualTo("TESTWVLF0001"));
            Assert.That(FurnaceRedeem.HashOf("test wvlf 0001"), Is.EqualTo(FurnaceRedeem.HashOf(WvlfCode)));
            Assert.That(FurnaceRedeem.IsValidHash(FurnaceRedeem.HashOf(WvlfCode)));
            Assert.That(FurnaceRedeem.Normalize(new string('A', FurnaceRedeem.MaxLength + 1)), Is.Empty);
            Assert.That(FurnaceDefaultWorkshop.CreateRedeemCodes(FurnaceDefaultWorkshop.CreateHammers()).Count, Is.EqualTo(6),
                "The shipped codes build (valid hashes, known hammers).");
            Assert.That(Codes().TryFind("test-wvlf-0001", out FurnaceRedeemCode code));
            Assert.That(code.HammerId, Is.EqualTo("hammer_wvlf"));

            Assert.Throws<ArgumentException>(() => new FurnaceRedeemCode("not a hash", FurnaceRedeemRewardKind.AllHammers));
            Assert.Throws<ArgumentException>(() => new FurnaceRedeemCode(FurnaceRedeem.HashOf("X"), FurnaceRedeemRewardKind.Coins, coins: 0));
            Assert.Throws<ArgumentException>(() => new FurnaceRedeemCatalog(
                new[] { new FurnaceRedeemCode(FurnaceRedeem.HashOf("X"), FurnaceRedeemRewardKind.Hammer, "hammer_missing") },
                FurnaceDefaultWorkshop.CreateHammers()));
        }

        [Test]
        public void DeveloperHammersAreCodeOnlyAndCharmIsSold()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            List<string> sold = FurnaceShop.Offers(account, character, rules).Where(o => o.Category == FurnaceShopCategory.Hammers)
                .Select(o => o.ItemId).ToList();
            foreach (string id in DeveloperHammers)
            {
                Assert.That(sold, Does.Not.Contain(id));
                Assert.That(rules.Economy.Hammers.TryGet(id, out FurnaceHammerDefinition hammer));
                Assert.That(hammer.Rarity, Is.EqualTo(FurnaceRarity.Mythic));
            }

            Assert.That(sold, Does.Contain("hammer_charm"));
            Assert.That(FurnaceShop.Buy(account, character, rules, "hammer:hammer_wvlf", out _), Is.EqualTo(FurnacePurchaseStatus.UnknownOffer));
        }

        [Test]
        public void AHammerCodeGrantsInstantlyAndOnlyOnce()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceRedeemCatalog codes = Codes();

            Assert.That(FurnaceRedeem.Redeem(character, codes, "test-wvlf-0001", out FurnaceRedeemResult result), Is.EqualTo(FurnaceRedeemStatus.Redeemed));
            Assert.That(result.Hammers.Single().Id, Is.EqualTo("hammer_wvlf"));
            Assert.That(character.OwnsHammer("hammer_wvlf"));
            Assert.That(character.Stats.Counters[FurnaceRedeem.Counter], Is.EqualTo(1));

            // Owned now, so the shop lists it and it can be equipped.
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Assert.That(FurnaceShop.Offers(account, character, rules).Single(o => o.ItemId == "hammer_wvlf").State, Is.EqualTo(FurnaceOfferState.Owned));
            Assert.That(FurnaceShop.EquipHammer(character, rules.Economy.Hammers, "hammer_wvlf"));

            Assert.That(FurnaceRedeem.Redeem(character, codes, WvlfCode, out result), Is.EqualTo(FurnaceRedeemStatus.AlreadyRedeemed));
            Assert.That(result, Is.Null);
            Assert.That(character.Stats.Counters[FurnaceRedeem.Counter], Is.EqualTo(1));
        }

        [Test]
        public void TheAllHammersCodeGrantsEveryHammerAndLeavesDeveloperCodesUnused()
        {
            Account(out FurnaceCharacter character);
            FurnaceRedeemCatalog codes = Codes();

            Assert.That(FurnaceRedeem.Redeem(character, codes, AllCode, out FurnaceRedeemResult result), Is.EqualTo(FurnaceRedeemStatus.Redeemed));
            Assert.That(result.Hammers.Count, Is.EqualTo(codes.Hammers.Hammers.Count - 1), "Everything except the starter, which is already owned.");
            Assert.That(character.OwnedHammers.Count, Is.EqualTo(codes.Hammers.Hammers.Count));

            // A developer code now has nothing to give, so it refuses without being used up.
            string wvlfHash = FurnaceRedeem.HashOf(WvlfCode);
            Assert.That(FurnaceRedeem.Redeem(character, codes, WvlfCode, out _), Is.EqualTo(FurnaceRedeemStatus.AlreadyOwned));
            Assert.That(character.HasRedeemed(wvlfHash), Is.False);
            Assert.That(FurnaceRedeem.Redeem(character, codes, AllCode, out _), Is.EqualTo(FurnaceRedeemStatus.AlreadyRedeemed));
        }

        [Test]
        public void TheCoinCodePaysOncePerSmithAndNeverOverfillsTheWallet()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceRedeemCatalog codes = Codes();

            Assert.That(FurnaceRedeem.Redeem(character, codes, CoinCode, out FurnaceRedeemResult result), Is.EqualTo(FurnaceRedeemStatus.Redeemed));
            Assert.That(result.Coins, Is.EqualTo(50000));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(50000));
            Assert.That(FurnaceRedeem.Redeem(character, codes, CoinCode, out _), Is.EqualTo(FurnaceRedeemStatus.AlreadyRedeemed));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(50000));

            // A second smith can use the same code once.
            Assert.That(account.UnlockSlot(1));
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(), 3);
            FurnaceCharacter second = account.CompleteAwakening("Second", "guid-0002-bbbb", 4);
            Assert.That(FurnaceRedeem.Redeem(second, codes, CoinCode, out _), Is.EqualTo(FurnaceRedeemStatus.Redeemed));
            Assert.That(second.Wallet.ForgeCoins, Is.EqualTo(50000));
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(50000));

            // A full wallet refuses and keeps the code unused.
            Account(out FurnaceCharacter rich);
            Assert.That(rich.Wallet.TryAdd(FurnaceWallet.MaxBalance));
            Assert.That(FurnaceRedeem.Redeem(rich, codes, CoinCode, out _), Is.EqualTo(FurnaceRedeemStatus.WalletFull));
            Assert.That(rich.HasRedeemed(FurnaceRedeem.HashOf(CoinCode)), Is.False);
            Assert.That(rich.Wallet.ForgeCoins, Is.EqualTo(FurnaceWallet.MaxBalance));
        }

        [Test]
        public void RefusedCodesChangeNothing()
        {
            Account(out FurnaceCharacter character);
            FurnaceRedeemCatalog codes = Codes();

            Assert.That(FurnaceRedeem.Redeem(character, codes, "   ", out _), Is.EqualTo(FurnaceRedeemStatus.Empty));
            Assert.That(FurnaceRedeem.Redeem(character, codes, "NOPE-NOPE-0000", out _), Is.EqualTo(FurnaceRedeemStatus.Invalid));
            Assert.That(FurnaceRedeem.Redeem(null, codes, WvlfCode, out _), Is.EqualTo(FurnaceRedeemStatus.NoCharacter));
            Assert.That(character.OwnedHammers, Is.EqualTo(new[] { FurnaceCharacter.StarterHammerId }));
            Assert.That(character.RedeemedCodes, Is.Empty);
            Assert.That(character.Wallet.ForgeCoins, Is.EqualTo(0));
        }

        [Test]
        public void SaveVersion7KeepsUsedCodesAndDropsBadOnes()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceRedeemCatalog codes = Codes();
            Assert.That(FurnaceRedeem.Redeem(character, codes, WvlfCode, out _), Is.EqualTo(FurnaceRedeemStatus.Redeemed));
            Assert.That(FurnaceRedeem.Redeem(character, codes, CoinCode, out _), Is.EqualTo(FurnaceRedeemStatus.Redeemed));

            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            Assert.That(document.Version, Is.EqualTo(7));
            FurnaceCharacter restored = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings).Characters[0];
            Assert.That(warnings, Is.Empty);
            Assert.That(restored.OwnsHammer("hammer_wvlf"));
            Assert.That(restored.Wallet.ForgeCoins, Is.EqualTo(50000));
            Assert.That(FurnaceRedeem.Redeem(restored, codes, CoinCode, out _), Is.EqualTo(FurnaceRedeemStatus.AlreadyRedeemed),
                "Reloading the save never lets a code pay twice.");

            document.Version = 6;
            document.Characters[0].RedeemedCodes = null;
            Assert.That(FurnaceSaveMapper.FromDocument(document, out warnings).Characters[0].RedeemedCodes, Is.Empty);
            Assert.That(warnings, Is.Empty);

            document.Version = 7;
            document.Characters[0].RedeemedCodes = new[] { "bad" };
            Assert.That(FurnaceSaveMapper.FromDocument(document, out warnings).Characters[0].RedeemedCodes, Is.Empty);
            Assert.That(warnings.Count, Is.EqualTo(1));
        }
    }
}
