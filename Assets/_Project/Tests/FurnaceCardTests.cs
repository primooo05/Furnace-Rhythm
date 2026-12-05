using System;
using System.Collections.Generic;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Phase 5: catalog, odds, selection and exactly-once rewards with persistence.</summary>
    public sealed class FurnaceCardTests
    {
        private sealed class SequenceRandom : IFurnaceRandom
        {
            private readonly double[] _values;
            private int _next;
            public SequenceRandom(params double[] values) { _values = values; }
            public int Calls => _next;
            public double NextDouble() { return _values[_next++ % _values.Length]; }
        }

        private static FurnaceCharacter Character()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new SequenceRandom(0.1), 1);
            return account.CompleteAwakening("Card Keeper", "guid-0001-aaaa", 2);
        }

        [Test]
        public void CatalogHasExactly85CardsWithTheRequiredRarityCounts()
        {
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            Assert.That(catalog.Cards.Count, Is.EqualTo(85));
            int[] expected = { 20, 20, 15, 15, 10, 5 };
            for (int index = 0; index < expected.Length; index++)
                Assert.That(catalog.OfRarity((FurnaceCardRarity)index).Count, Is.EqualTo(expected[index]), ((FurnaceCardRarity)index).ToString());
            HashSet<string> names = new HashSet<string>();
            foreach (FurnaceCardDefinition card in catalog.Cards)
            {
                Assert.That(FurnaceRaceDefinition.IsValidId(card.Id), Is.True, card.Id);
                Assert.That(names.Add(card.DisplayName), Is.True, card.DisplayName);
            }
        }

        [Test]
        public void EveryShippedTableTotals100AndFavoursTheRightRarity()
        {
            double[][] tables = FurnaceDefaultCards.StagePercentages();
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarity[] favoured = { FurnaceCardRarity.Common, FurnaceCardRarity.Common, FurnaceCardRarity.Rare, FurnaceCardRarity.Rare, FurnaceCardRarity.Legend };
            for (int stage = 0; stage < tables.Length; stage++)
            {
                FurnaceCardRarityTable table = new FurnaceCardRarityTable(tables[stage]);
                Assert.That(table.IsUsableWith(catalog), Is.True);
                int best = 0;
                for (int index = 1; index < 6; index++)
                {
                    if (tables[stage][index] > tables[stage][best])
                        best = index;
                }

                Assert.That((FurnaceCardRarity)best, Is.EqualTo(favoured[stage]), "Stage " + (stage + 1));
                Assert.That(table.PercentOf(FurnaceCardRarity.Mythic), Is.LessThan(100d), "Nothing is guaranteed.");
            }
        }

        [Test]
        public void InvalidTablesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new FurnaceCardRarityTable(new[] { 50d, 50d, 1d, 0, 0, 0 }));
            Assert.Throws<ArgumentException>(() => new FurnaceCardRarityTable(new[] { 110d, -10d, 0, 0, 0, 0 }));
            Assert.Throws<ArgumentException>(() => new FurnaceCardRarityTable(new[] { 100d, 0 }));
            Assert.Throws<ArgumentException>(() => new FurnaceCardRarityTable(new[] { double.NaN, 100d, 0, 0, 0, 0 }));
            FurnaceCardCatalog commonsOnly = new FurnaceCardCatalog(new[] { new FurnaceCardDefinition("card_a", "A", FurnaceCardRarity.Common, 0) });
            Assert.That(new FurnaceCardRarityTable(new[] { 50d, 50d, 0, 0, 0, 0 }).IsUsableWith(commonsOnly), Is.False);
        }

        [Test]
        public void RarityIsPickedAtEveryCumulativeBoundary()
        {
            FurnaceCardRarityTable table = new FurnaceCardRarityTable(new[] { 20d, 25d, 32d, 15d, 6d, 2d });
            Assert.That(table.PickRarity(0d), Is.EqualTo(FurnaceCardRarity.Common));
            Assert.That(table.PickRarity(0.1999), Is.EqualTo(FurnaceCardRarity.Common));
            Assert.That(table.PickRarity(0.20), Is.EqualTo(FurnaceCardRarity.Uncommon));
            Assert.That(table.PickRarity(0.4499), Is.EqualTo(FurnaceCardRarity.Uncommon));
            Assert.That(table.PickRarity(0.45), Is.EqualTo(FurnaceCardRarity.Rare));
            Assert.That(table.PickRarity(0.77), Is.EqualTo(FurnaceCardRarity.Epic));
            Assert.That(table.PickRarity(0.92), Is.EqualTo(FurnaceCardRarity.Legend));
            Assert.That(table.PickRarity(0.98), Is.EqualTo(FurnaceCardRarity.Mythic));
            Assert.That(table.PickRarity(1d), Is.EqualTo(FurnaceCardRarity.Mythic));
            FurnaceCardRarityTable noMythic = new FurnaceCardRarityTable(new[] { 55d, 30d, 10d, 4d, 1d, 0d });
            Assert.That(noMythic.PickRarity(0.9999999), Is.EqualTo(FurnaceCardRarity.Legend), "Zero-weight rarities are never chosen.");
        }

        [Test]
        public void CardIsChosenUniformlyWithinTheRarityAndDeterministically()
        {
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarityTable table = new FurnaceCardRarityTable(new[] { 0d, 0d, 0d, 0d, 0d, 100d });
            Assert.That(table.Pick(catalog, new SequenceRandom(0.5, 0.0)).Id, Is.EqualTo(catalog.OfRarity(FurnaceCardRarity.Mythic)[0].Id));
            Assert.That(table.Pick(catalog, new SequenceRandom(0.5, 0.99)).Id, Is.EqualTo(catalog.OfRarity(FurnaceCardRarity.Mythic)[4].Id));
            Assert.That(table.Pick(catalog, new SequenceRandom(0.3, 0.41)).Id, Is.EqualTo(table.Pick(catalog, new SequenceRandom(0.3, 0.41)).Id));
        }

        [Test]
        public void RepeatedCompletionReturnsTheSameCardWithoutRollingAgain()
        {
            FurnaceCharacter character = Character();
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarityTable table = new FurnaceCardRarityTable(FurnaceDefaultCards.StagePercentages()[0]);
            SequenceRandom random = new SequenceRandom(0.1, 0.2);
            FurnaceCardGrant first = FurnaceCardRewards.GrantOnce(character, "run-aaaa-0001", 0, catalog, table, random);
            FurnaceCardGrant again = FurnaceCardRewards.GrantOnce(character, "run-aaaa-0001", 0, catalog, table, new SequenceRandom(0.99, 0.99));
            Assert.That(first.AlreadyGranted, Is.False);
            Assert.That(first.IsNew, Is.True);
            Assert.That(again.AlreadyGranted, Is.True);
            Assert.That(again.CardId, Is.EqualTo(first.CardId));
            Assert.That(again.IsNew, Is.True, "The original New status is reported again.");
            Assert.That(character.Cards.CountOf(first.CardId), Is.EqualTo(1));
            Assert.That(random.Calls, Is.EqualTo(2));
        }

        [Test]
        public void DuplicatesAreCountedAndEachWorkpieceGrantsOnce()
        {
            FurnaceCharacter character = Character();
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarityTable table = new FurnaceCardRarityTable(FurnaceDefaultCards.StagePercentages()[0]);
            FurnaceCardGrant a = FurnaceCardRewards.GrantOnce(character, "run-aaaa-0001", 0, catalog, table, new SequenceRandom(0.1, 0.0));
            FurnaceCardGrant b = FurnaceCardRewards.GrantOnce(character, "run-aaaa-0001", 1, catalog, table, new SequenceRandom(0.1, 0.0));
            Assert.That(b.CardId, Is.EqualTo(a.CardId));
            Assert.That(b.IsNew, Is.False);
            Assert.That(character.Cards.CountOf(a.CardId), Is.EqualTo(2));
            Assert.That(character.Rewards.Entries.Count, Is.EqualTo(2));
        }

        [Test]
        public void RewardsAndRevealStateSurviveAReloadWithoutRegranting()
        {
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new SequenceRandom(0.1), 1);
            FurnaceCharacter character = account.CompleteAwakening("Card Keeper", "guid-0001-aaaa", 2);
            account.TutorialCompleted = true;
            FurnaceCardCatalog catalog = FurnaceDefaultCards.CreateCatalog();
            FurnaceCardRarityTable table = new FurnaceCardRarityTable(FurnaceDefaultCards.StagePercentages()[4]);
            FurnaceCardGrant grant = FurnaceCardRewards.GrantOnce(character, "run-bbbb-0002", 4, catalog, table, new SequenceRandom(0.95, 0.5));

            // Crash before the reveal was acknowledged.
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(account), out IReadOnlyList<string> warnings);
            Assert.That(warnings, Is.Empty);
            Assert.That(loaded.TutorialCompleted, Is.True);
            FurnaceCharacter reloaded = loaded.ActiveCharacter;
            Assert.That(reloaded.Cards.CountOf(grant.CardId), Is.EqualTo(1));
            Assert.That(reloaded.Rewards.Unrevealed().Count, Is.EqualTo(1));
            FurnaceCardGrant recovered = FurnaceCardRewards.GrantOnce(reloaded, "run-bbbb-0002", 4, catalog, table, new SequenceRandom(0.0, 0.0));
            Assert.That(recovered.AlreadyGranted, Is.True);
            Assert.That(recovered.CardId, Is.EqualTo(grant.CardId));
            Assert.That(reloaded.Cards.CountOf(grant.CardId), Is.EqualTo(1));

            Assert.That(reloaded.Rewards.MarkRevealed(recovered.Key), Is.True);
            Assert.That(reloaded.Rewards.MarkRevealed(recovered.Key), Is.False);
            FurnacePlayerAccount again = FurnaceSaveMapper.FromDocument(FurnaceSaveMapper.ToDocument(loaded), out _);
            Assert.That(again.ActiveCharacter.Rewards.Unrevealed(), Is.Empty);
        }

        [Test]
        public void TamperedCardAndRewardRecordsAreDroppedAndReported()
        {
            FurnaceCharacter character = Character();
            FurnacePlayerAccount account = FurnacePlayerAccount.CreateNew(FurnaceSlotRules.Default);
            account.BeginAwakening(FurnaceDefaultRaces.CreateRoster(), new SequenceRandom(0.1), 1);
            account.CompleteAwakening("Tamper", "guid-0001-aaaa", 2);
            FurnaceSaveDocument document = FurnaceSaveMapper.ToDocument(account);
            document.Characters[0].Cards = new[] { new FurnaceCountRecord { Key = "card_ok", Count = 2 }, new FurnaceCountRecord { Key = "BAD ID", Count = 1 },
                new FurnaceCountRecord { Key = "card_neg", Count = -4 } };
            document.Characters[0].Rewards = new[] { new FurnaceRewardRecord { Key = "k#0", CardId = "card_ok" }, new FurnaceRewardRecord { Key = "k#0", CardId = "card_ok" },
                null };
            FurnacePlayerAccount loaded = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
            Assert.That(loaded.ActiveCharacter.Cards.CountOf("card_ok"), Is.EqualTo(2));
            Assert.That(loaded.ActiveCharacter.Cards.Distinct, Is.EqualTo(1));
            Assert.That(loaded.ActiveCharacter.Rewards.Entries.Count, Is.EqualTo(1));
            Assert.That(warnings.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(character.Cards.Distinct, Is.Zero, "Another character's collection is untouched.");
        }
    }
}
