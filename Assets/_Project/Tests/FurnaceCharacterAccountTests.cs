using System;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Onboarding, slots, character independence, and stats.</summary>
    public sealed class FurnaceCharacterAccountTests
    {
        private sealed class FixedRandom : IFurnaceRandom
        {
            private readonly double _value;
            public int Calls;
            public FixedRandom(double value) { _value = value; }
            public double NextDouble() { Calls++; return _value; }
        }

        private static readonly FurnaceRaceRoster Roster = FurnaceDefaultRaces.CreateRoster();

        [Test]
        public void NewAccountHasOneUnlockedEmptySlotAndLockedPurchaseSlots()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            Assert.That(account.HasCharacter, Is.False);
            Assert.That(account.Slots.Count, Is.EqualTo(3));
            Assert.That(account.Slots[0].IsUnlocked, Is.True);
            Assert.That(account.Slots[1].IsUnlocked, Is.False);
            Assert.That(account.Slots[1].Definition.Unlock, Is.EqualTo(FurnaceSlotUnlock.Purchase));
            Assert.That(account.Slots[2].Definition.Cost, Is.EqualTo(7500));
        }

        [Test]
        public void OnboardingCreatesExactlyOneCharacterWithTheRolledRace()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            FurnacePendingAwakening pending = account.BeginAwakening(Roster, new FixedRandom(0.999), 100);
            Assert.That(pending.RaceId, Is.EqualTo("kilnspirit"));

            FurnaceCharacter character = account.CompleteAwakening("  Brann   Ironhand!! ", "guid-0001-aaaa", 200);
            Assert.That(account.Characters.Count, Is.EqualTo(1));
            Assert.That(character.RaceId, Is.EqualTo("kilnspirit"));
            Assert.That(character.Name, Is.EqualTo("Brann Ironhand"));
            Assert.That(account.ActiveCharacter, Is.SameAs(character));
            Assert.That(account.Slots[0].CharacterId, Is.EqualTo("guid-0001-aaaa"));
            Assert.That(account.PendingAwakening, Is.Null);
            Assert.That(character.EquippedHammerId, Is.EqualTo(FurnaceCharacter.StarterHammerId));
        }

        [Test]
        public void RepeatedAwakeningReturnsTheSameRollWithoutRollingAgain()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            FixedRandom random = new FixedRandom(0.5);
            FurnacePendingAwakening first = account.BeginAwakening(Roster, random, 1);
            FurnacePendingAwakening second = account.BeginAwakening(Roster, new FixedRandom(0.99), 2);
            Assert.That(second, Is.SameAs(first));
            Assert.That(random.Calls, Is.EqualTo(1));
        }

        [Test]
        public void CannotCreateWithoutARollOrTwiceIntoTheOnlySlot()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            Assert.Throws<InvalidOperationException>(() => account.CompleteAwakening("A", "guid-0001-aaaa", 0));
            account.BeginAwakening(Roster, new FixedRandom(0.1), 0);
            account.CompleteAwakening("A", "guid-0001-aaaa", 0);
            Assert.Throws<InvalidOperationException>(() => account.CompleteAwakening("B", "guid-0002-bbbb", 0));
            Assert.Throws<InvalidOperationException>(() => account.BeginAwakening(Roster, new FixedRandom(0.1), 0));
        }

        [Test]
        public void RevealBecomesSkippableOnlyAfterItWasShown()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            FurnacePendingAwakening pending = account.BeginAwakening(Roster, new FixedRandom(0.1), 0);
            Assert.That(pending.CanSkipReveal, Is.False);
            account.MarkRevealShown();
            Assert.That(pending.CanSkipReveal, Is.True);
        }

        [Test]
        public void SlotsAreIndependentAndSwitchingDoesNotMixData()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(Roster, new FixedRandom(0.1), 0);
            FurnaceCharacter first = account.CompleteAwakening("First", "guid-0001-aaaa", 0);
            Assert.That(account.UnlockSlot(1), Is.True);
            Assert.That(account.UnlockSlot(1), Is.False);
            account.BeginAwakening(Roster, new FixedRandom(0.8), 0);
            FurnaceCharacter second = account.CompleteAwakening("Second", "guid-0002-bbbb", 0);

            first.Inventory.Add("ore_iron", 5);
            first.EquipWeapon("sword_iron");
            first.Stats.RecordShift(1500, 9);
            second.EquipHammer("hammer_heavy");

            account.SetActiveCharacter(first.Id);
            Assert.That(account.ActiveCharacter.Inventory.CountOf("ore_iron"), Is.EqualTo(5));
            account.SetActiveCharacter(second.Id);
            Assert.That(account.ActiveCharacter, Is.SameAs(second));
            Assert.That(second.Inventory.CountOf("ore_iron"), Is.EqualTo(0));
            Assert.That(second.EquippedWeaponId, Is.Empty);
            Assert.That(second.Stats.BestShiftScore, Is.EqualTo(0));
            Assert.That(first.EquippedHammerId, Is.EqualTo(FurnaceCharacter.StarterHammerId));
            Assert.That(account.SlotOf(second.Id).Index, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => account.SetActiveCharacter("guid-9999-zzzz"));
        }

        [Test]
        public void AddingSlotsToTheConfigurationKeepsExistingCharacters()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(new FurnaceSlotRules(new[]
            {
                new FurnaceSlotDefinition(FurnaceSlotUnlock.Default, 0),
            }));
            account.BeginAwakening(Roster, new FixedRandom(0.1), 0);
            account.CompleteAwakening("Keeper", "guid-0001-aaaa", 0);

            account.ApplyRules(FurnaceSlotRules.Default);
            Assert.That(account.Slots.Count, Is.EqualTo(3));
            Assert.That(account.Slots[0].CharacterId, Is.EqualTo("guid-0001-aaaa"));
            Assert.That(account.Slots[2].IsUnlocked, Is.False);

            account.ApplyRules(new FurnaceSlotRules(new[] { new FurnaceSlotDefinition(FurnaceSlotUnlock.Default, 0) }));
            Assert.That(account.Slots.Count, Is.EqualTo(3), "Slots are never removed");
        }

        [Test]
        public void SlotRulesRequireAnOpenFirstSlotAndABoundedCapacity()
        {
            Assert.Throws<ArgumentException>(() => new FurnaceSlotRules(new FurnaceSlotDefinition[0]));
            Assert.Throws<ArgumentException>(() => new FurnaceSlotRules(new[] { new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, 5) }));
            Assert.Throws<ArgumentException>(() => new FurnaceSlotRules(new FurnaceSlotDefinition[FurnaceSlotRules.MaxCapacity + 1]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, -1));
        }

        [Test]
        public void StatsRecordWorkpiecesShiftsAndBests()
        {
            FurnaceCharacterStats stats = new FurnaceCharacterStats();
            stats.RecordWorkpiece(FurnaceWorkQuality.NeedsRework);
            stats.RecordWorkpiece(FurnaceWorkQuality.Fine);
            stats.RecordWorkpiece(FurnaceWorkQuality.Masterwork);
            stats.RecordWorkpiece(FurnaceWorkQuality.Fine);
            stats.RecordShift(1200, 7);
            stats.RecordShift(900, 11);
            Assert.That(stats.TotalWorkpieces, Is.EqualTo(4));
            Assert.That(stats.TotalWeaponsForged, Is.EqualTo(3));
            Assert.That(stats.HighestQuality, Is.EqualTo(FurnaceWorkQuality.Masterwork));
            Assert.That(stats.TotalSessions, Is.EqualTo(2));
            Assert.That(stats.BestShiftScore, Is.EqualTo(1200));
            Assert.That(stats.HighestCombo, Is.EqualTo(11));
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.RecordShift(-1, 0));
            stats.AddToCounter("ore_mined", 3);
            Assert.That(stats.Counters["ore_mined"], Is.EqualTo(3));
        }

        [TestCase(3, 0, FurnaceWorkQuality.Masterwork)]
        [TestCase(1, 0, FurnaceWorkQuality.Fine)]
        [TestCase(2, 1, FurnaceWorkQuality.NeedsRework)]
        [TestCase(4, 0, FurnaceWorkQuality.None)]
        public void WorkpiecesAreGradedFromPhaseResults(int perfect, int miss, FurnaceWorkQuality expected)
        {
            Assert.That(FurnaceCharacterStats.GradeWorkpiece(perfect, miss, 3), Is.EqualTo(expected));
        }

        [TestCase(null, "Apprentice")]
        [TestCase("", "Apprentice")]
        [TestCase("x", "Apprentice")]
        [TestCase("<b>Ann</b>", "bAnnb")]
        [TestCase("O'Malley-Smith the Great", "O'Malley-Smith t")]
        public void NamesAreSanitized(string raw, string expected)
        {
            Assert.That(FurnaceCharacterName.Sanitize(raw), Is.EqualTo(expected));
        }

        [Test]
        public void InventoryRejectsBadInputAndInsufficientRemoval()
        {
            FurnaceInventory inventory = new FurnaceInventory();
            inventory.Add("ore_iron", 2);
            Assert.That(inventory.TryRemove("ore_iron", 3), Is.False);
            Assert.That(inventory.TryRemove("ore_iron", 2), Is.True);
            Assert.That(inventory.Items.Count, Is.EqualTo(0));
            Assert.Throws<ArgumentException>(() => inventory.Add("Bad Id", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Add("ore_iron", 0));
        }
    }
}
