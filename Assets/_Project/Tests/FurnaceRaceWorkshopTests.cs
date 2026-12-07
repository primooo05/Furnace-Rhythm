using System.Collections.Generic;
using System.Linq;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>
    /// Milestone 07: a smith's race applies to the workshop as well as the rhythm shift: mining power, ore discovery, rare ore,
    /// material yield, weapon quality, sell value and Forge Coin gain.
    /// </summary>
    public sealed class FurnaceRaceWorkshopTests
    {
        private sealed class QueueRandom : IFurnaceRandom
        {
            private readonly Queue<double> _values;
            private readonly double _fallback;

            public QueueRandom(double fallback, params double[] values)
            {
                _values = new Queue<double>(values);
                _fallback = fallback;
            }

            public double NextDouble() => _values.Count > 0 ? _values.Dequeue() : _fallback;
        }

        private static FurnaceRaceModifiers Mods(FurnaceModifierType type, float value) =>
            FurnaceRaceModifiers.For(new FurnaceRaceDefinition("test", "Test", FurnaceRarity.Common, 1f, "Test",
                new[] { new FurnaceRaceModifier(type, value) }));

        private static FurnaceRaceModifiers RaceOf(string id) =>
            FurnaceRaceModifiers.For(FurnaceDefaultRaces.CreateDefinitions().Single(race => race.Id == id));

        [Test]
        public void MiningPowerChangesTheStrikesNeededButNeverBelowOne()
        {
            FurnaceRockCatalog rocks = FurnaceDefaultWorkshop.CreateRules().Rocks;
            rocks.TryGet("rock_ancient", out FurnaceRockDefinition ancient);
            rocks.TryGet("rock_crystal", out FurnaceRockDefinition crystal);

            Assert.That(FurnaceMining.HitsFor(ancient, null), Is.EqualTo(ancient.HitsToBreak));
            Assert.That(FurnaceMining.HitsFor(ancient, RaceOf("hammerjaw")), Is.EqualTo(6), "7 strikes / 1.15 = 6.1 → 6");
            Assert.That(FurnaceMining.HitsFor(crystal, RaceOf("hammerjaw")), Is.EqualTo(4), "5 / 1.15 = 4.3 → 4");
            Assert.That(FurnaceMining.HitsFor(ancient, RaceOf("gearwright")), Is.EqualTo(7), "7 / 0.95 = 7.4 → 7");
            Assert.That(FurnaceMining.HitsFor(crystal, Mods(FurnaceModifierType.MiningPower, 50f)), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void ARaceWithoutWorkshopModifiersMinesExactlyAsBefore()
        {
            FurnaceRockCatalog rocks = FurnaceDefaultWorkshop.CreateRules().Rocks;
            FurnaceInventory plain = new FurnaceInventory();
            FurnaceInventory raced = new FurnaceInventory();
            plain.Add("rock_crystal", 3);
            raced.Add("rock_crystal", 3);
            for (int i = 0; i < 3; i++)
            {
                FurnaceMiningResult a = FurnaceMining.Mine(plain, rocks, "rock_crystal", new FurnaceSystemRandom(40 + i));
                FurnaceMiningResult b = FurnaceMining.Mine(raced, rocks, "rock_crystal", new FurnaceSystemRandom(40 + i), RaceOf("hearthkin"));
                Assert.That(b.Drops.Select(d => d.ItemId + d.Count), Is.EqualTo(a.Drops.Select(d => d.ItemId + d.Count)));
            }
        }

        [Test]
        public void OreDiscoveryCanAddOneBonusDraw()
        {
            FurnaceRockCatalog rocks = FurnaceDefaultWorkshop.CreateRules().Rocks;
            rocks.TryGet("rock_rusty", out FurnaceRockDefinition rusty);
            FurnaceInventory inventory = new FurnaceInventory();
            inventory.Add("rock_rusty", 2);

            // 0.05 < 12%: a bonus draw. Every later number picks the first drop (coal) at its lowest quantity.
            FurnaceMiningResult lucky = FurnaceMining.Mine(inventory, rocks, "rock_rusty", new QueueRandom(0d, 0.05d), RaceOf("deepdelver"));
            Assert.That(lucky.Drops.Sum(d => d.Count), Is.EqualTo(rusty.Rolls + 1));

            // 0.5 ≥ 12%: no bonus draw.
            FurnaceMiningResult plain = FurnaceMining.Mine(inventory, rocks, "rock_rusty", new QueueRandom(0d, 0.5d), RaceOf("deepdelver"));
            Assert.That(plain.Drops.Sum(d => d.Count), Is.EqualTo(rusty.Rolls));
            Assert.That(inventory.CountOf("rock_rusty"), Is.EqualTo(0));
        }

        [Test]
        public void RareOreChanceMakesRareMaterialsMoreLikely()
        {
            FurnaceRockCatalog rocks = FurnaceDefaultWorkshop.CreateRules().Rocks;
            rocks.TryGet("rock_crystal", out FurnaceRockDefinition crystal);
            int Rare(double weight)
            {
                FurnaceSystemRandom random = new FurnaceSystemRandom(7);
                int count = 0;
                for (int i = 0; i < 20000; i++)
                {
                    crystal.Roll(random, rocks.Materials, weight, out string id, out _);
                    rocks.Materials.TryGet(id, out FurnaceMaterialDefinition material);
                    if (material.Rarity >= FurnaceRarity.Rare)
                        count++;
                }

                return count;
            }

            int normal = Rare(1d);
            int boosted = Rare(1.5d);
            Assert.That(normal, Is.GreaterThan(0));
            Assert.That(boosted, Is.GreaterThan(normal * 1.15), "A 50% heavier rare weight finds clearly more rare material.");
        }

        [Test]
        public void MaterialYieldScalesDropsAndRoundsAFractionByChance()
        {
            FurnaceRockCatalog rocks = FurnaceDefaultWorkshop.CreateRules().Rocks;
            FurnaceInventory inventory = new FurnaceInventory();
            inventory.Add("rock_rusty", 2);

            // Two coal draws of 1 → 2 coal; +8% → 2.16: a draw of 0.1 adds one more, 0.9 does not.
            FurnaceMiningResult up = FurnaceMining.Mine(inventory, rocks, "rock_rusty", new QueueRandom(0d, 0d, 0d, 0d, 0d, 0.1d), RaceOf("kilnspirit"));
            Assert.That(up.Drops.Single().Count, Is.EqualTo(3));
            FurnaceMiningResult same = FurnaceMining.Mine(inventory, rocks, "rock_rusty", new QueueRandom(0d, 0d, 0d, 0d, 0d, 0.9d), RaceOf("kilnspirit"));
            Assert.That(same.Drops.Single().Count, Is.EqualTo(2));

            // A yield penalty never takes a drop below 1.
            FurnaceInventory other = new FurnaceInventory();
            other.Add("rock_rusty", 1);
            FurnaceMiningResult down = FurnaceMining.Mine(other, rocks, "rock_rusty", new QueueRandom(0.99d, 0d, 0d, 0d, 0d),
                Mods(FurnaceModifierType.MaterialYield, -50f));
            Assert.That(down.Drops.All(d => d.Count >= 1));
        }

        [Test]
        public void WeaponQualityAndSellValueFollowTheRace()
        {
            Assert.That(FurnaceCrafting.QualityFor(80, null), Is.EqualTo(80));
            Assert.That(FurnaceCrafting.QualityFor(80, RaceOf("gearwright")), Is.EqualTo(84));
            Assert.That(FurnaceCrafting.QualityFor(80, RaceOf("deepdelver")), Is.EqualTo(76));
            Assert.That(FurnaceCrafting.QualityFor(98, RaceOf("starforged")), Is.EqualTo(100), "Quality never passes 100.");

            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            FurnaceWeaponRecipe recipe = rules.Recipes.First();
            FurnaceWeapon weapon = FurnaceCrafting.Forge(rules, recipe, "wpn-test", recipe.Requirements, 90, 1);
            long basePrice = rules.Sell.PriceOf(weapon, rules.Materials);
            long gild = rules.Sell.PriceOf(weapon, rules.Materials, RaceOf("gildhand"));
            Assert.That(gild, Is.EqualTo((long)System.Math.Round(basePrice * 1.12d, System.MidpointRounding.AwayFromZero)).Within(1));
            Assert.That(rules.Sell.PriceOf(weapon, rules.Materials, RaceOf("hammerjaw")), Is.LessThan(basePrice));
        }

        [Test]
        public void SellingPaysTheRacePriceExactly()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new QueueRandom(0.1d), 1);
            FurnaceCharacter smith = account.CompleteAwakening("Smith", "guid-0001-aaaa", 2);
            FurnaceWeaponRecipe recipe = rules.Recipes.First();
            FurnaceWeapon weapon = FurnaceCrafting.Forge(rules, recipe, "wpn-test", recipe.Requirements, 90, 1);
            Assert.That(smith.Weapons.TryAdd(weapon));

            long expected = rules.Sell.PriceOf(weapon, rules.Materials, RaceOf("gildhand"));
            Assert.That(FurnaceArmory.Sell(smith, "wpn-test", rules.Sell, rules.Materials, false, RaceOf("gildhand"), out long price),
                Is.EqualTo(FurnaceSellStatus.Sold));
            Assert.That(price, Is.EqualTo(expected));
            Assert.That(smith.Wallet.ForgeCoins, Is.EqualTo(expected));
        }

        [Test]
        public void ForgeCoinGainAddsToTheHammerBonusOnTheShiftTotal()
        {
            FurnaceCoinRules coins = new FurnaceCoinRules(14, 9, 3, 25);
            // 84 base coins over a shift; hammer 3% + race 8% = 11% → 84 × 1.11 = 93.24 → 93.
            long earlier = 0, paid = 0;
            foreach ((FurnaceWorkQuality quality, bool last) in new[] { (FurnaceWorkQuality.NeedsRework, false), (FurnaceWorkQuality.Masterwork, false),
                         (FurnaceWorkQuality.Masterwork, false), (FurnaceWorkQuality.Masterwork, false), (FurnaceWorkQuality.Masterwork, true) })
            {
                paid += coins.ForWorkpiece(quality, last, 3, earlier, 8);
                earlier += coins.ForWorkpiece(quality, last, 0);
            }

            Assert.That(paid, Is.EqualTo(93));
            // A penalty lowers coins but never below zero, and the race part is capped.
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Masterwork, false, 0, 0, -10), Is.EqualTo(12));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Masterwork, false, 0, 0, -500), Is.EqualTo(7));
            Assert.That(coins.ForWorkpiece(FurnaceWorkQuality.Masterwork, false, 0, 0, 500), Is.EqualTo(21));
        }
        [Test]
        public void NoRaceCanProfitFromBuyingMaterialsToCraftAndSell()
        {
            // The strongest sell race still sells a quality-100 weapon of bought materials for less than the materials cost.
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Dictionary<string, long> buyPrice = rules.Economy.MaterialOffers.ToDictionary(offer => offer.MaterialId, offer => offer.Price);
            int checkedPairs = 0;
            foreach (FurnaceRaceDefinition race in FurnaceDefaultRaces.CreateDefinitions())
            {
                FurnaceRaceModifiers modifiers = FurnaceRaceModifiers.For(race);
                foreach (FurnaceWeaponRecipe recipe in rules.Recipes)
                {
                    if (!recipe.Requirements.All(need => buyPrice.ContainsKey(need.ItemId)))
                        continue;
                    long cost = recipe.Requirements.Sum(need => buyPrice[need.ItemId] * need.Count);
                    int quality = FurnaceCrafting.QualityFor(100, modifiers);
                    FurnaceWeapon best = FurnaceCrafting.Forge(rules, recipe, "probe", recipe.Requirements, quality, 1);
                    Assert.That(rules.Sell.PriceOf(best, rules.Materials, modifiers), Is.LessThan(cost), race.Id + " / " + recipe.Id);
                    checkedPairs++;
                }
            }

            Assert.That(checkedPairs, Is.GreaterThan(10));
        }
    }
}
