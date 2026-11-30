using System;
using System.Collections.Generic;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Race definitions, roster validation, weighted rolls and the modifier query.</summary>
    public sealed class FurnaceRaceTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            private readonly double _value;
            public FixedRandom(double value) { _value = value; }
            public double NextDouble() { return _value; }
        }

        [Test]
        public void DefaultRosterHasTenUniqueRacesCoveringEveryRarity()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            Assert.That(roster.Races.Count, Is.EqualTo(10));
            HashSet<string> names = new HashSet<string>();
            foreach (FurnaceRaceDefinition race in roster.Races)
                Assert.That(names.Add(race.DisplayName), Is.True, race.DisplayName);
            foreach (FurnaceRarity rarity in Enum.GetValues(typeof(FurnaceRarity)))
                Assert.That(roster.ChanceOf(rarity), Is.GreaterThan(0d), rarity.ToString());
        }

        [Test]
        public void DefaultOddsMatchTheDesignTable()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            Assert.That(roster.TotalWeight, Is.EqualTo(10000d));
            Assert.That(roster.ChanceOf(FurnaceRarity.Common), Is.EqualTo(0.46).Within(1e-9));
            Assert.That(roster.ChanceOf(FurnaceRarity.Uncommon), Is.EqualTo(0.26).Within(1e-9));
            Assert.That(roster.ChanceOf(FurnaceRarity.Rare), Is.EqualTo(0.18).Within(1e-9));
            Assert.That(roster.ChanceOf(FurnaceRarity.Epic), Is.EqualTo(0.08).Within(1e-9));
            Assert.That(roster.ChanceOf(FurnaceRarity.Legendary), Is.EqualTo(0.015).Within(1e-9));
            Assert.That(roster.ChanceOf(FurnaceRarity.Mythic), Is.EqualTo(0.005).Within(1e-9));
        }

        [Test]
        public void HigherRarityNeverHasHigherOddsThanALowerTier()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            float previousMin = float.MaxValue;
            foreach (FurnaceRarity rarity in Enum.GetValues(typeof(FurnaceRarity)))
            {
                float max = 0f, min = float.MaxValue;
                foreach (FurnaceRaceDefinition race in roster.Races)
                {
                    if (race.Rarity != rarity) continue;
                    max = Math.Max(max, race.Weight);
                    min = Math.Min(min, race.Weight);
                }
                Assert.That(max, Is.LessThanOrEqualTo(previousMin), rarity.ToString());
                previousMin = min;
            }
        }

        [Test]
        public void PickMapsWeightBandsExactly()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            Assert.That(FurnaceRaceRoller.Pick(roster, 0d).Id, Is.EqualTo("hearthkin"));
            Assert.That(FurnaceRaceRoller.Pick(roster, 4599.9).Id, Is.EqualTo("hearthkin"));
            Assert.That(FurnaceRaceRoller.Pick(roster, 4600d).Id, Is.EqualTo("cinderborn"));
            Assert.That(FurnaceRaceRoller.Pick(roster, 9949.9).Id, Is.EqualTo("starforged"));
            Assert.That(FurnaceRaceRoller.Pick(roster, 9950d).Id, Is.EqualTo("kilnspirit"));
            Assert.That(FurnaceRaceRoller.Pick(roster, 99999d).Id, Is.EqualTo("kilnspirit"));
        }

        [Test]
        public void RollClampsMisbehavingRandomSources()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            Assert.That(FurnaceRaceRoller.Roll(roster, new FixedRandom(double.NaN)).Id, Is.EqualTo("hearthkin"));
            Assert.That(FurnaceRaceRoller.Roll(roster, new FixedRandom(-3d)).Id, Is.EqualTo("hearthkin"));
            Assert.That(FurnaceRaceRoller.Roll(roster, new FixedRandom(1d)).Id, Is.EqualTo("kilnspirit"));
        }

        [Test]
        public void SeededRollsFollowTheConfiguredWeights()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            FurnaceSystemRandom random = new FurnaceSystemRandom(1234);
            Dictionary<string, int> counts = new Dictionary<string, int>();
            const int rolls = 200000;
            for (int i = 0; i < rolls; i++)
            {
                string id = FurnaceRaceRoller.Roll(roster, random).Id;
                counts.TryGetValue(id, out int count);
                counts[id] = count + 1;
            }

            foreach (FurnaceRaceDefinition race in roster.Races)
            {
                counts.TryGetValue(race.Id, out int seen);
                Assert.That(seen / (double)rolls, Is.EqualTo(roster.ChanceOf(race.Id)).Within(0.004), race.Id);
            }
        }

        [Test]
        public void ZeroWeightRaceIsNeverRolled()
        {
            FurnaceRaceRoster roster = new FurnaceRaceRoster(new[]
            {
                new FurnaceRaceDefinition("alpha", "Alpha", FurnaceRarity.Common, 0f, "", new FurnaceRaceModifier[0]),
                new FurnaceRaceDefinition("beta", "Beta", FurnaceRarity.Rare, 1f, "", new FurnaceRaceModifier[0]),
            });
            Assert.That(FurnaceRaceRoller.Roll(roster, new FixedRandom(0d)).Id, Is.EqualTo("beta"));
        }

        [Test]
        public void RosterRejectsDuplicatesEmptyAndAllZeroWeights()
        {
            FurnaceRaceDefinition a = new FurnaceRaceDefinition("alpha", "Alpha", FurnaceRarity.Common, 1f, "", new FurnaceRaceModifier[0]);
            FurnaceRaceDefinition zero = new FurnaceRaceDefinition("zero", "Zero", FurnaceRarity.Common, 0f, "", new FurnaceRaceModifier[0]);
            Assert.Throws<ArgumentException>(() => new FurnaceRaceRoster(new[] { a, a }));
            Assert.Throws<ArgumentException>(() => new FurnaceRaceRoster(new FurnaceRaceDefinition[0]));
            Assert.Throws<ArgumentException>(() => new FurnaceRaceRoster(new[] { zero }));
        }

        [Test]
        public void DefinitionRejectsBadIdsWeightsAndRepeatedModifiers()
        {
            FurnaceRaceModifier[] none = new FurnaceRaceModifier[0];
            Assert.Throws<ArgumentException>(() => new FurnaceRaceDefinition("Bad Id", "X", FurnaceRarity.Common, 1f, "", none));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceRaceDefinition("x", "X", FurnaceRarity.Common, -1f, "", none));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceRaceDefinition("x", "X", FurnaceRarity.Common, float.NaN, "", none));
            Assert.Throws<ArgumentException>(() => new FurnaceRaceDefinition("x", "X", FurnaceRarity.Common, 1f, "", new[]
            {
                new FurnaceRaceModifier(FurnaceModifierType.ComboBonus, 5f),
                new FurnaceRaceModifier(FurnaceModifierType.ComboBonus, 5f),
            }));
        }

        [Test]
        public void ModifiersAreQueryableByTypeAndClampedToSafeRanges()
        {
            FurnaceRaceDefinition race = new FurnaceRaceDefinition("wild", "Wild", FurnaceRarity.Mythic, 1f, "", new[]
            {
                new FurnaceRaceModifier(FurnaceModifierType.RareOreChance, 400f),
                new FurnaceRaceModifier(FurnaceModifierType.GoodStrikePoints, -90f),
                new FurnaceRaceModifier(FurnaceModifierType.ComboShield, 9.6f),
                new FurnaceRaceModifier(FurnaceModifierType.MissPoints, -20f),
            });
            FurnaceRaceModifiers modifiers = FurnaceRaceModifiers.For(race);
            Assert.That(modifiers.Multiplier(FurnaceModifierType.RareOreChance), Is.EqualTo(1.5f).Within(1e-6));
            Assert.That(modifiers.Multiplier(FurnaceModifierType.GoodStrikePoints), Is.EqualTo(0.5f).Within(1e-6));
            Assert.That(modifiers.Whole(FurnaceModifierType.ComboShield), Is.EqualTo(3));
            Assert.That(modifiers.Whole(FurnaceModifierType.MissPoints), Is.EqualTo(0));
            Assert.That(modifiers.Multiplier(FurnaceModifierType.ForgeCoinGain), Is.EqualTo(1f));
            Assert.Throws<ArgumentException>(() => modifiers.Whole(FurnaceModifierType.OreDiscovery));
            Assert.Throws<ArgumentException>(() => modifiers.Multiplier(FurnaceModifierType.ComboCap));
        }

        [Test]
        public void FutureSystemModifiersAreStoredAndQueryable()
        {
            FurnaceRaceRoster roster = FurnaceDefaultRaces.CreateRoster();
            roster.TryGet("deepdelver", out FurnaceRaceDefinition deepdelver);
            FurnaceRaceModifiers modifiers = FurnaceRaceModifiers.For(deepdelver);
            Assert.That(modifiers.Value(FurnaceModifierType.OreDiscovery), Is.EqualTo(12f));
            Assert.That(modifiers.Value(FurnaceModifierType.RareOreChance), Is.EqualTo(8f));
            Assert.That(FurnaceModifierTypes.IsActiveInShift(FurnaceModifierType.OreDiscovery), Is.False);
            Assert.That(FurnaceModifierTypes.IsActiveInShift(FurnaceModifierType.ComboShield), Is.True);
            Assert.That(FurnaceRaceModifiers.None.Value(FurnaceModifierType.OreDiscovery), Is.EqualTo(0f));
        }

        [TestCase("hearthkin", FurnaceModifierType.GoodStrikePoints, 10f)]
        [TestCase("hearthkin", FurnaceModifierType.PerfectStrikePoints, -4f)]
        [TestCase("cinderborn", FurnaceModifierType.HeatPhasePoints, 15f)]
        [TestCase("cinderborn", FurnaceModifierType.QuenchPhasePoints, -10f)]
        [TestCase("gearwright", FurnaceModifierType.PerfectStrikePoints, 8f)]
        [TestCase("gearwright", FurnaceModifierType.GoodStrikePoints, -12f)]
        [TestCase("hammerjaw", FurnaceModifierType.HammerPhasePoints, 18f)]
        [TestCase("hammerjaw", FurnaceModifierType.HeatPhasePoints, -6f)]
        [TestCase("deepdelver", FurnaceModifierType.ComboShield, 1f)]
        [TestCase("deepdelver", FurnaceModifierType.ComboBonus, -12f)]
        [TestCase("gildhand", FurnaceModifierType.MasterworkPoints, 30f)]
        [TestCase("gildhand", FurnaceModifierType.WeaponSellValue, 12f)]
        [TestCase("rimeborn", FurnaceModifierType.QuenchPhasePoints, 18f)]
        [TestCase("rimeborn", FurnaceModifierType.HeatPhasePoints, -12f)]
        [TestCase("bellowsong", FurnaceModifierType.ComboBonus, 15f)]
        [TestCase("bellowsong", FurnaceModifierType.ComboCap, 1f)]
        [TestCase("starforged", FurnaceModifierType.GoodStrikePoints, -18f)]
        [TestCase("starforged", FurnaceModifierType.MasterworkPoints, 30f)]
        [TestCase("kilnspirit", FurnaceModifierType.MissPoints, 30f)]
        [TestCase("kilnspirit", FurnaceModifierType.PerfectStrikePoints, -8f)]
        public void EachRaceHasItsDesignedBuffsAndDrawbacks(string id, FurnaceModifierType type, float expected)
        {
            FurnaceDefaultRaces.CreateRoster().TryGet(id, out FurnaceRaceDefinition race);
            Assert.That(FurnaceRaceModifiers.For(race).Value(type), Is.EqualTo(expected));
        }

        [Test]
        public void OnlyKilnspiritScoresOnAMiss()
        {
            foreach (FurnaceRaceDefinition race in FurnaceDefaultRaces.CreateRoster().Races)
            {
                bool scores = FurnaceRaceModifiers.For(race).Whole(FurnaceModifierType.MissPoints) > 0;
                Assert.That(scores, Is.EqualTo(race.Id == "kilnspirit"), race.Id);
            }
        }
    }
}
