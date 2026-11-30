using System;
using System.Collections.Generic;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Round trips and untrusted-save handling for the player account.</summary>
    public sealed class FurnaceSaveMapperTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            private readonly double _value;
            public FixedRandom(double value) { _value = value; }
            public double NextDouble() { return _value; }
        }

        private static FurnacePlayerAccount OnboardedAccount()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(0.6), 10);
            FurnaceCharacter character = account.CompleteAwakening("Tova", "guid-0001-aaaa", 1234567);
            character.Stats.RecordWorkpiece(FurnaceWorkQuality.Masterwork);
            character.Stats.RecordShift(1800, 12);
            character.Inventory.Add("ore_copper", 4);
            character.EquipWeapon("blade_bronze");
            return account;
        }

        [Test]
        public void RoundTripKeepsEverything()
        {
            FurnacePlayerAccount original = OnboardedAccount();
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(original), out IReadOnlyList<string> warnings);

            Assert.That(warnings, Is.Empty);
            Assert.That(loaded.HasCharacter, Is.True);
            FurnaceCharacter a = original.ActiveCharacter, b = loaded.ActiveCharacter;
            Assert.That(b.Id, Is.EqualTo(a.Id));
            Assert.That(b.Name, Is.EqualTo("Tova"));
            Assert.That(b.RaceId, Is.EqualTo(a.RaceId));
            Assert.That(b.CreatedUtcTicks, Is.EqualTo(1234567));
            Assert.That(b.EquippedWeaponId, Is.EqualTo("blade_bronze"));
            Assert.That(b.EquippedHammerId, Is.EqualTo(FurnaceCharacter.StarterHammerId));
            Assert.That(b.Stats.BestShiftScore, Is.EqualTo(1800));
            Assert.That(b.Stats.HighestCombo, Is.EqualTo(12));
            Assert.That(b.Stats.HighestQuality, Is.EqualTo(FurnaceWorkQuality.Masterwork));
            Assert.That(b.Inventory.CountOf("ore_copper"), Is.EqualTo(4));
            Assert.That(loaded.Slots.Count, Is.EqualTo(3));
            Assert.That(loaded.Slots[1].IsUnlocked, Is.False);
        }

        [Test]
        public void PendingAwakeningSurvivesARestartSoTheRaceIsNotRerolled()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            string rolled = account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(0.97), 5).RaceId;
            account.MarkRevealShown();

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(account), out _);
            Assert.That(loaded.PendingAwakening.RaceId, Is.EqualTo(rolled));
            Assert.That(loaded.PendingAwakening.CanSkipReveal, Is.True);
            Assert.That(loaded.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new FixedRandom(0.0), 6).RaceId, Is.EqualTo(rolled));
        }

        [Test]
        public void NewerOrInvalidVersionsAreRefused()
        {
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(OnboardedAccount());
            document.Version = FurnaceSaveMapper.CurrentVersion + 1;
            Assert.Throws<FormatException>(() => FurnaceSaveMapper.FromDocument(document, out _));
            document.Version = 0;
            Assert.Throws<FormatException>(() => FurnaceSaveMapper.FromDocument(document, out _));
        }

        [Test]
        public void TamperedFieldsAreRepairedNotTrusted()
        {
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(OnboardedAccount());
            FurnaceCharacterRecord record = document.Characters[0];
            record.Name = "<color=red>X";
            record.RaceId = "NOT VALID";
            record.Stats.BestScore = -50;
            record.Stats.HighestQuality = 99;
            record.Stats.WeaponsForged = 1000;
            record.WeaponId = "../../etc";
            record.Inventory = new[] { new FurnaceCountRecord { Key = "ore_copper", Count = -5 } };
            document.ActiveCharacterId = "guid-missing-1";

            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            FurnaceCharacter character = loaded.ActiveCharacter;
            Assert.That(warnings, Is.Not.Empty);
            Assert.That(character, Is.Not.Null, "The first character becomes active");
            Assert.That(character.Name, Is.EqualTo("colorredX"));
            Assert.That(character.RaceId, Is.EqualTo(FurnaceSaveMapper.UnknownRaceId));
            Assert.That(character.Stats.BestShiftScore, Is.EqualTo(0));
            Assert.That(character.Stats.HighestQuality, Is.EqualTo(FurnaceWorkQuality.None));
            Assert.That(character.Stats.TotalWeaponsForged, Is.LessThanOrEqualTo(character.Stats.TotalWorkpieces));
            Assert.That(character.EquippedWeaponId, Is.Empty);
            Assert.That(character.Inventory.Items.Count, Is.EqualTo(0));
        }

        [Test]
        public void CharactersWithoutASlotAreKeptAndReseated()
        {
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(OnboardedAccount());
            document.Slots = null;
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(loaded.Characters.Count, Is.EqualTo(1));
            Assert.That(loaded.SlotOf("guid-0001-aaaa"), Is.Not.Null);
            Assert.That(warnings, Is.Not.Empty);
        }

        [Test]
        public void DuplicateCharactersAndBadSlotPointersAreDropped()
        {
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(OnboardedAccount());
            document.Characters = new[] { document.Characters[0], document.Characters[0], null };
            document.Slots[1].CharacterId = "guid-0001-aaaa";
            document.Slots[2].CharacterId = "guid-ghost-zz";
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out _);
            Assert.That(loaded.Characters.Count, Is.EqualTo(1));
            Assert.That(loaded.Slots[1].IsOccupied, Is.False);
            Assert.That(loaded.Slots[2].IsOccupied, Is.False);
        }

        [Test]
        public void EmptyDocumentGivesAFreshAccount()
        {
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(new FurnaceSaveDocument { Version = 1 }, out _);
            Assert.That(loaded.HasCharacter, Is.False);
            Assert.That(loaded.Slots.Count, Is.EqualTo(1));
            Assert.That(loaded.Slots[0].IsUnlocked, Is.True);
        }
    }
}
