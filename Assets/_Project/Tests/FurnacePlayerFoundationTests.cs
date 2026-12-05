using System.Collections.Generic;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Milestone 01: progression, per-character race modifiers, isolation, and save compatibility.</summary>
    public sealed class FurnacePlayerFoundationTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            private readonly double _value;
            public FixedRandom(double value) { _value = value; }
            public double NextDouble() { return _value; }
        }

        private static readonly FurnaceRaceRoster Roster = FurnaceDefaultRaces.CreateRoster();

        private static FurnaceCharacter Create(FurnacePlayerAccount account, double roll, string name, string id)
        {
            account.BeginAwakening(Roster, new FixedRandom(roll), 1);
            return account.CompleteAwakening(name, id, 2);
        }

        [Test]
        public void NewCharacterStartsAtRankOneWithNoExperience()
        {
            FurnaceCharacter character = Create(FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default), 0.1, "Ash", "guid-0001-aaaa");
            Assert.That(character.Progression.Rank, Is.EqualTo(1));
            Assert.That(character.Progression.Experience, Is.Zero);
            Assert.That(character.Progression.ExperienceToNextRank, Is.EqualTo(FurnaceCharacterProgression.ExperienceStep));
        }

        [TestCase(0, 1)]
        [TestCase(249, 1)]
        [TestCase(250, 2)]
        [TestCase(749, 2)]
        [TestCase(750, 3)]
        [TestCase(1500, 4)]
        [TestCase(long.MaxValue, FurnaceCharacterProgression.MaxRank)]
        public void RankFollowsTheExperienceCurve(long experience, int expectedRank)
        {
            Assert.That(FurnaceCharacterProgression.RankFor(experience), Is.EqualTo(expectedRank));
        }

        [Test]
        public void CompletedShiftRecordsStatsAndExperienceTogether()
        {
            FurnaceCharacter character = Create(FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default), 0.1, "Ash", "guid-0001-aaaa");
            int ranks = character.RecordCompletedShift(2400, 8);

            Assert.That(character.Stats.TotalSessions, Is.EqualTo(1));
            Assert.That(character.Stats.BestShiftScore, Is.EqualTo(2400));
            Assert.That(character.Progression.Experience, Is.EqualTo(FurnaceCharacterProgression.ShiftCompletionExperience + 240));
            Assert.That(ranks, Is.EqualTo(1));
            Assert.That(character.Progression.Rank, Is.EqualTo(2));
            Assert.That(character.Progression.ExperienceIntoRank, Is.EqualTo(0));
        }

        [Test]
        public void ExperienceRejectsNegativeAndSaturatesInsteadOfOverflowing()
        {
            FurnaceCharacterProgression progression = FurnaceCharacterProgression.Restore(long.MaxValue - 5);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => progression.AddExperience(-1));
            progression.AddExperience(100);
            Assert.That(progression.Experience, Is.EqualTo(long.MaxValue));
            Assert.That(progression.ExperienceToNextRank, Is.Zero);
            Assert.That(FurnaceCharacterProgression.Restore(-50).Experience, Is.Zero);
        }

        [Test]
        public void TwoCharactersKeepIndependentProgressionInventoryAndRace()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            FurnaceCharacter first = Create(account, 0.0, "First", "guid-0001-aaaa");
            account.UnlockSlot(1);
            FurnaceCharacter second = Create(account, 0.999, "Second", "guid-0002-bbbb");

            first.RecordCompletedShift(3000, 10);
            first.Inventory.Add("ore_iron", 3);
            second.EquipWeapon("blade_test");

            Assert.That(first.RaceId, Is.Not.EqualTo(second.RaceId));
            Assert.That(second.Progression.Experience, Is.Zero);
            Assert.That(second.Stats.TotalSessions, Is.Zero);
            Assert.That(second.Inventory.CountOf("ore_iron"), Is.Zero);
            Assert.That(first.EquippedWeaponId, Is.Empty);
            Assert.That(account.ActiveCharacter, Is.SameAs(second));

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(account), out _);
            loaded.TryGetCharacter("guid-0001-aaaa", out FurnaceCharacter loadedFirst);
            loaded.TryGetCharacter("guid-0002-bbbb", out FurnaceCharacter loadedSecond);
            Assert.That(loadedFirst.Progression.Experience, Is.EqualTo(first.Progression.Experience));
            Assert.That(loadedFirst.Inventory.CountOf("ore_iron"), Is.EqualTo(3));
            Assert.That(loadedSecond.Progression.Experience, Is.Zero);
            Assert.That(loadedSecond.EquippedWeaponId, Is.EqualTo("blade_test"));
            Assert.That(loaded.ActiveCharacterId, Is.EqualTo("guid-0002-bbbb"));
        }

        [Test]
        public void VersionOneSaveLoadsWithNoExperienceAndIsRewrittenAsCurrentVersion()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            Create(account, 0.5, "Old", "guid-0001-aaaa").RecordCompletedShift(900, 4);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Version = 1;
            document.Characters[0].Experience = 0;

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(warnings, Is.Empty);
            Assert.That(loaded.ActiveCharacter.Stats.TotalSessions, Is.EqualTo(1));
            Assert.That(loaded.ActiveCharacter.Progression.Rank, Is.EqualTo(1));
            Assert.That(FurnaceSaveMapper.ToDocument(loaded).Version, Is.EqualTo(FurnaceSaveMapper.CurrentVersion));
        }

        [Test]
        public void NegativeSavedExperienceIsRepairedAndReported()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            Create(account, 0.5, "Tamper", "guid-0001-aaaa");
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Characters[0].Experience = -999;

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(loaded.ActiveCharacter.Progression.Experience, Is.Zero);
            Assert.That(warnings, Is.Not.Empty);
        }

        [Test]
        public void CharacterModifiersComeFromTheRaceAndChangeScoring()
        {
            FurnaceCharacter character = Create(FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default), 0.999, "Kiln", "guid-0001-aaaa");
            FurnaceRaceModifiers modifiers = FurnaceRaceModifiers.ForCharacter(character, Roster);
            Roster.TryGet(character.RaceId, out FurnaceRaceDefinition race);

            foreach (FurnaceRaceModifier modifier in race.Modifiers)
                Assert.That(modifiers.Value(modifier.Type), Is.EqualTo(FurnaceModifierTypes.Clamp(modifier.Type, modifier.Value)));

            // The Mythic race scores on a Miss and changes Perfect points: both reach the shift's scoring rules.
            FurnaceShiftScoring scoring = FurnaceShiftScoring.FromModifiers(modifiers);
            Assert.That(scoring.MissPoints, Is.GreaterThan(0));
            Assert.That(scoring.HitPoints(true, 1, 1), Is.Not.EqualTo(FurnaceShiftScoring.Default.HitPoints(true, 1, 1)));
        }

        [Test]
        public void MissingCharacterOrUnknownRaceGivesNoModifiers()
        {
            Assert.That(FurnaceRaceModifiers.ForCharacter(null, Roster), Is.SameAs(FurnaceRaceModifiers.None));
            FurnaceCharacter stranger = new FurnaceCharacter("guid-0009-zzzz", "Stranger", FurnaceSaveMapper.UnknownRaceId, 1);
            Assert.That(FurnaceRaceModifiers.ForCharacter(stranger, Roster), Is.SameAs(FurnaceRaceModifiers.None));
        }
    }
}
