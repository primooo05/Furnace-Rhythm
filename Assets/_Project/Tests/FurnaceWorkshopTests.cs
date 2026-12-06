using System;
using System.Collections.Generic;
using System.Linq;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Milestones 03 and 04: materials, rocks, mining, quality, crafting and their persistence.</summary>
    public sealed class FurnaceWorkshopTests
    {
        private sealed class SequenceRandom : IFurnaceRandom
        {
            private readonly double[] _values;
            private int _next;
            public SequenceRandom(params double[] values) { _values = values; }
            public double NextDouble() { return _values[_next++ % _values.Length]; }
        }

        private static FurnacePlayerAccount Account(out FurnaceCharacter character)
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new SequenceRandom(0.1), 1);
            character = account.CompleteAwakening("Smith", "guid-0001-aaaa", 2);
            return account;
        }

        private static FurnaceRunPerformance Flawless(int phrases = 40) =>
            new FurnaceRunPerformance(phrases * 4, 0, 0, 0, phrases, phrases, phrases, 1, 5, 5);

        private static FurnaceRunPerformance Sloppy() => new FurnaceRunPerformance(10, 30, 60, 20, 30, 3, 1, 0, 5, 5);

        [Test]
        public void DefaultCatalogsHoldTheSixMaterialsAndThreeRocks()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            CollectionAssert.AreEquivalent(new[] { "Iron", "Copper", "Coal", "Silver", "Gold", "Diamond" },
                rules.Materials.Materials.Select(material => material.DisplayName));
            CollectionAssert.AreEqual(new[] { "rock_rusty", "rock_crystal", "rock_ancient" }, rules.Rocks.Rocks.Select(rock => rock.Id));
            Assert.That(rules.TryGetRecipe("rcp_diamond_edge", out FurnaceWeaponRecipe edge));
            CollectionAssert.AreEquivalent(new[] { ("mat_iron", 1), ("mat_diamond", 1) }, edge.Requirements.Select(item => (item.ItemId, item.Count)));
        }

        [Test]
        public void CatalogsRejectDuplicatesAndUnknownMaterials()
        {
            FurnaceMaterialCatalog materials = FurnaceDefaultWorkshop.CreateMaterials();
            Assert.Throws<ArgumentException>(() => new FurnaceMaterialCatalog(new[] { materials.Materials[0], materials.Materials[0] }));
            Assert.Throws<ArgumentException>(() => new FurnaceRockCatalog(new[]
            {
                new FurnaceRockDefinition("rock_x", "X", 1, 1, 1, new[] { new FurnaceDropEntry("mat_unobtainium", 1, 1, 1) }, "#000000"),
            }, materials));
            Assert.Throws<ArgumentException>(() => new FurnaceDropEntry("mat_iron", 0, 1, 1));
            Assert.Throws<ArgumentException>(() => new FurnaceDropEntry("mat_iron", 1, 3, 2));
        }

        [Test]
        public void DropRollsFollowTheWeightsAndQuantityRange()
        {
            FurnaceRockDefinition rusty = FurnaceDefaultWorkshop.CreateRules().Rocks.Rocks[0];
            rusty.Roll(new SequenceRandom(0.0, 0.0), out string first, out int firstCount);
            rusty.Roll(new SequenceRandom(0.5, 0.99), out string second, out int secondCount);
            rusty.Roll(new SequenceRandom(0.99, 0.5), out string third, out int thirdCount);
            Assert.That((first, firstCount), Is.EqualTo(("mat_coal", 1)));
            Assert.That((second, secondCount), Is.EqualTo(("mat_iron", 2)));
            Assert.That((third, thirdCount), Is.EqualTo(("mat_copper", 1)));
            Assert.That(rusty.ChanceOf(0) + rusty.ChanceOf(1) + rusty.ChanceOf(2), Is.EqualTo(1d).Within(1e-9));
        }

        [Test]
        public void ManyRollsMatchTheConfiguredOdds()
        {
            FurnaceRockDefinition crystal = FurnaceDefaultWorkshop.CreateRules().Rocks.Rocks[1];
            FurnaceSystemRandom random = new FurnaceSystemRandom(1234);
            Dictionary<string, int> hits = new Dictionary<string, int>();
            const int rolls = 20000;
            for (int index = 0; index < rolls; index++)
            {
                crystal.Roll(random, out string id, out _);
                hits.TryGetValue(id, out int count);
                hits[id] = count + 1;
            }

            for (int index = 0; index < crystal.Drops.Count; index++)
            {
                hits.TryGetValue(crystal.Drops[index].MaterialId, out int count);
                Assert.That((double)count / rolls, Is.EqualTo(crystal.ChanceOf(index)).Within(0.015), crystal.Drops[index].MaterialId);
            }
        }

        [Test]
        public void MiningUsesExactlyOneRockAndAddsEveryDrop()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            character.Inventory.Add("rock_ancient", 2);
            FurnaceMiningResult result = FurnaceMining.Mine(character.Inventory, rules.Rocks, "rock_ancient", new SequenceRandom(0.1, 0.1, 0.9, 0.0, 0.5, 0.0));
            Assert.That(result.Status, Is.EqualTo(FurnaceMiningStatus.Mined));
            Assert.That(character.Inventory.CountOf("rock_ancient"), Is.EqualTo(1));
            long gained = result.Drops.Sum(drop => (long)drop.Count);
            long held = rules.Materials.Materials.Sum(material => character.Inventory.CountOf(material.Id));
            Assert.That(held, Is.EqualTo(gained));
            Assert.That(gained, Is.GreaterThanOrEqualTo(3));
            Assert.That(character.Inventory.CountOf("mat_diamond"), Is.EqualTo(1));
        }

        [Test]
        public void MiningWithoutTheRockChangesNothing()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Assert.That(FurnaceMining.Mine(character.Inventory, rules.Rocks, "rock_rusty", new SequenceRandom(0.5)).Status, Is.EqualTo(FurnaceMiningStatus.NoRock));
            Assert.That(FurnaceMining.Mine(character.Inventory, rules.Rocks, "rock_nope", new SequenceRandom(0.5)).Status,
                Is.EqualTo(FurnaceMiningStatus.UnknownRock));
            Assert.That(character.Inventory.Items.Count, Is.EqualTo(0));
        }

        [Test]
        public void StarterKitIsGivenOnce()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            Assert.That(FurnaceCrafting.GrantStarterKit(character, rules), Is.True);
            Assert.That(FurnaceCrafting.GrantStarterKit(character, rules), Is.False);
            Assert.That(character.Inventory.CountOf("rock_rusty"), Is.EqualTo(3));
        }

        [Test]
        public void QualityRewardsSkillAndPunishesWrongActions()
        {
            FurnaceQualityRules quality = FurnaceDefaultWorkshop.CreateQuality();
            Assert.That(quality.Quality(Flawless()), Is.EqualTo(100));
            Assert.That(quality.Quality(new FurnaceRunPerformance(0, 0, 0, 0, 0, 0, 0, 0, 0, 5)), Is.EqualTo(0));
            int sloppy = quality.Quality(Sloppy());
            Assert.That(sloppy, Is.LessThan(35));
            FurnaceRunPerformance good = new FurnaceRunPerformance(0, 160, 0, 0, 40, 40, 40, 1, 5, 5);
            Assert.That(quality.Quality(good), Is.LessThan(100).And.GreaterThan(80));
            FurnaceRunPerformance wrong = new FurnaceRunPerformance(100, 0, 0, 60, 40, 25, 10, 1, 5, 5);
            FurnaceRunPerformance missed = new FurnaceRunPerformance(100, 0, 60, 0, 40, 25, 10, 1, 5, 5);
            Assert.That(quality.Quality(wrong), Is.LessThan(quality.Quality(missed)));
        }

        [Test]
        public void RarityFollowsThresholdsAndIsCappedByMaterials()
        {
            FurnaceQualityRules quality = FurnaceDefaultWorkshop.CreateQuality();
            Assert.That(quality.TierFor(0), Is.EqualTo(FurnaceRarity.Common));
            Assert.That(quality.TierFor(55), Is.EqualTo(FurnaceRarity.Rare));
            Assert.That(quality.TierFor(100), Is.EqualTo(FurnaceRarity.Mythic));
            Assert.That(quality.RarityFor(100, FurnaceRarity.Common), Is.EqualTo(FurnaceRarity.Rare), "iron caps at two tiers above Common");
            Assert.That(quality.RarityFor(100, FurnaceRarity.Legendary), Is.EqualTo(FurnaceRarity.Mythic));
            Assert.That(quality.RarityFor(10, FurnaceRarity.Legendary), Is.EqualTo(FurnaceRarity.Common), "rare materials never replace skill");
        }

        [Test]
        public void CraftingNeverStartsWithoutMaterialsAndConsumesNothing()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            character.Inventory.Add("mat_iron", 1);
            Assert.That(FurnaceCrafting.Begin(character, rules, "rcp_diamond_edge", "craft01", 5), Is.EqualTo(FurnaceCraftCheck.MissingMaterials));
            Assert.That(character.Inventory.CountOf("mat_iron"), Is.EqualTo(1));
            Assert.That(character.PendingCraft, Is.Null);
            Assert.That(FurnaceCrafting.Check(character, rules, "rcp_missing"), Is.EqualTo(FurnaceCraftCheck.UnknownRecipe));
        }

        [Test]
        public void DiamondEdgeSwordIsCraftedOnceAndKeepsItsMaterials()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            character.Inventory.Add("mat_iron", 1);
            character.Inventory.Add("mat_diamond", 1);
            Assert.That(FurnaceCrafting.Begin(character, rules, "rcp_diamond_edge", "craft01", 5), Is.EqualTo(FurnaceCraftCheck.Ready));
            Assert.That(character.Inventory.CountOf("mat_diamond"), Is.EqualTo(0));
            Assert.That(FurnaceCrafting.Check(character, rules, "rcp_iron_dagger"), Is.EqualTo(FurnaceCraftCheck.CraftInProgress));

            FurnaceCraftResult result = FurnaceCrafting.Complete(character, rules, "craft01", Flawless(), 9);
            Assert.That(result.Status, Is.EqualTo(FurnaceCraftStatus.Created));
            Assert.That(result.Weapon.Rarity, Is.EqualTo(FurnaceRarity.Mythic));
            Assert.That(result.Weapon.Element, Is.EqualTo("Prismatic"));
            Assert.That(result.Weapon.Stats.Damage, Is.EqualTo((int)Math.Round((14 + 4 + 14) * 1.4)));
            Assert.That(character.PendingCraft, Is.Null);

            FurnaceCraftResult again = FurnaceCrafting.Complete(character, rules, "craft01", Flawless(), 10);
            Assert.That(again.Status, Is.EqualTo(FurnaceCraftStatus.AlreadyCreated));
            Assert.That(character.Weapons.Weapons.Count, Is.EqualTo(1));
            Assert.That(character.Stats.Counters[FurnaceCrafting.CraftedCounter], Is.EqualTo(1));
        }

        [Test]
        public void BetterRhythmMakesBetterWeaponsFromTheSameMaterials()
        {
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            rules.TryGetRecipe("rcp_iron_longsword", out FurnaceWeaponRecipe recipe);
            FurnaceWeapon poor = FurnaceCrafting.Forge(rules, recipe, "w1", recipe.Requirements, rules.Quality.Quality(Sloppy()), 1);
            FurnaceWeapon fine = FurnaceCrafting.Forge(rules, recipe, "w2", recipe.Requirements, rules.Quality.Quality(Flawless()), 1);
            Assert.That(fine.Stats.Damage, Is.GreaterThan(poor.Stats.Damage));
            Assert.That(fine.Stats.Durability, Is.GreaterThan(poor.Stats.Durability));
            Assert.That(fine.Stats.Weight, Is.EqualTo(poor.Stats.Weight), "weight comes from materials only");
            Assert.That(fine.Rarity, Is.GreaterThan(poor.Rarity));
        }

        [Test]
        public void CancellingRefundsExactlyWhatWasUsed()
        {
            Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            character.Inventory.Add("mat_iron", 5);
            character.Inventory.Add("mat_coal", 1);
            FurnaceCrafting.Begin(character, rules, "rcp_iron_longsword", "craft02", 1);
            Assert.That(character.Inventory.CountOf("mat_iron"), Is.EqualTo(2));
            Assert.That(FurnaceCrafting.Cancel(character, rules), Is.True);
            Assert.That(FurnaceCrafting.Cancel(character, rules), Is.False);
            Assert.That(character.Inventory.CountOf("mat_iron"), Is.EqualTo(5));
            Assert.That(character.Inventory.CountOf("mat_coal"), Is.EqualTo(1));
            Assert.That(FurnaceCrafting.Complete(character, rules, "craft02", Flawless(), 2).Status, Is.EqualTo(FurnaceCraftStatus.NotPending));
            Assert.That(character.Weapons.Weapons.Count, Is.EqualTo(0));
        }

        [Test]
        public void FailureRuleIsConfigurable()
        {
            FurnaceMaterialCatalog materials = FurnaceDefaultWorkshop.CreateMaterials();
            FurnaceWorkshopRules strict = new FurnaceWorkshopRules(FurnaceDefaultWorkshop.CreateRocks(materials), FurnaceDefaultWorkshop.CreateRecipes(),
                FurnaceDefaultWorkshop.CreateQuality(), null, null, true, true, 50);
            Account(out FurnaceCharacter character);
            character.Inventory.Add("mat_iron", 2);
            FurnaceCrafting.Begin(character, strict, "rcp_iron_dagger", "craft03", 1);
            FurnaceCraftResult result = FurnaceCrafting.Complete(character, strict, "craft03", Sloppy(), 2);
            Assert.That(result.Status, Is.EqualTo(FurnaceCraftStatus.Failed));
            Assert.That(result.Refunded, Is.True);
            Assert.That(character.Inventory.CountOf("mat_iron"), Is.EqualTo(2));
            Assert.That(character.PendingCraft, Is.Null);
        }

        [Test]
        public void WeaponsPendingCraftAndStarterKitSurviveASave()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceWorkshopRules rules = FurnaceDefaultWorkshop.CreateRules();
            FurnaceCrafting.GrantStarterKit(character, rules);
            character.Inventory.Add("mat_diamond", 1);
            FurnaceCrafting.Begin(character, rules, "rcp_diamond_edge", "craft04", 7);
            FurnaceCrafting.Complete(character, rules, "craft04", Flawless(), 8);
            character.Inventory.Add("mat_iron", 2);
            FurnaceCrafting.Begin(character, rules, "rcp_iron_dagger", "craft05", 9);

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(account), out IReadOnlyList<string> warnings);
            CollectionAssert.IsEmpty(warnings);
            FurnaceCharacter restored = loaded.Characters[0];
            Assert.That(restored.StarterKitGranted, Is.True);
            Assert.That(restored.Weapons.TryGet("craft04", out FurnaceWeapon sword));
            Assert.That(sword.Rarity, Is.EqualTo(FurnaceRarity.Mythic));
            Assert.That(sword.Stats, Is.EqualTo(character.Weapons.Weapons[0].Stats));
            Assert.That(restored.PendingCraft.CraftId, Is.EqualTo("craft05"));
            Assert.That(restored.Inventory.CountOf("mat_iron"), Is.EqualTo(character.Inventory.CountOf("mat_iron")));

            FurnaceCrafting.Cancel(restored, rules);
            Assert.That(restored.Inventory.CountOf("mat_iron"), Is.EqualTo(character.Inventory.CountOf("mat_iron") + 2));
        }

        [Test]
        public void OlderSavesLoadWithAnEmptyWorkshop()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            character.Inventory.Add("mat_iron", 3);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Version = 3;
            document.Characters[0].Weapons = null;
            document.Characters[0].PendingCraft = null;
            document.Characters[0].HasPendingCraft = false;
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            CollectionAssert.IsEmpty(warnings);
            Assert.That(loaded.Characters[0].Weapons.Weapons.Count, Is.EqualTo(0));
            Assert.That(loaded.Characters[0].PendingCraft, Is.Null);
            Assert.That(loaded.Characters[0].StarterKitGranted, Is.False);
            Assert.That(loaded.Characters[0].Inventory.CountOf("mat_iron"), Is.EqualTo(3));
        }

        [Test]
        public void CorruptWeaponEntriesAreDroppedWithAWarning()
        {
            FurnacePlayerAccount account = Account(out FurnaceCharacter character);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Characters[0].Weapons = new[] { new FurnaceWeaponRecord { Id = "BAD ID", RecipeId = "rcp_iron_dagger", Name = "x", Rarity = 9 } };
            document.Characters[0].HasPendingCraft = true;
            document.Characters[0].PendingCraft = new FurnacePendingCraftRecord { CraftId = "", RecipeId = "rcp_iron_dagger" };
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(warnings.Count, Is.EqualTo(2));
            Assert.That(loaded.Characters[0].Weapons.Weapons.Count, Is.EqualTo(0));
            Assert.That(loaded.Characters[0].PendingCraft, Is.Null);
        }
    }
}
