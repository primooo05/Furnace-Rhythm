using System;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Race passives applied to a real <see cref="FurnaceShift"/>.</summary>
    public sealed class FurnaceShiftRaceScoringTests
    {
        private static FurnaceShift ShiftFor(string raceId)
        {
            FurnaceShift shift = new FurnaceShift(new FurnaceShiftSettings(1f, 0.5f, 0.1f, 0.25f, 0.2f, 0.3f));
            FurnaceDefaultRaces.CreateRoster().TryGet(raceId, out FurnaceRaceDefinition race);
            shift.UseScoring(FurnaceShiftScoring.FromModifiers(FurnaceRaceModifiers.For(race)));
            return shift;
        }

        private static void Perfect(FurnaceShift shift)
        {
            shift.Advance(0.5f);
            shift.PressAction();
            shift.Advance(0.2f);
        }

        private static void Miss(FurnaceShift shift)
        {
            // Let the marker run past the Good window so the beat resolves as a miss.
            shift.Advance(0.8f);
            shift.Advance(0.2f);
        }

        [Test]
        public void ScoringCannotChangeOnceTheShiftStarted()
        {
            FurnaceShift shift = new FurnaceShift(FurnaceShiftSettings.Default);
            shift.PressAction();
            Assert.Throws<InvalidOperationException>(() => shift.UseScoring(FurnaceShiftScoring.Default));
        }

        [Test]
        public void DefaultScoringStillGivesTheOriginalPerfectShiftScore()
        {
            FurnaceShift shift = new FurnaceShift(new FurnaceShiftSettings(1f, 0.5f, 0.1f, 0.25f, 0.2f, 0.3f));
            shift.PressAction();
            for (int i = 0; i < 15; i++)
            {
                Perfect(shift);
                if (i % 3 == 2) shift.Advance(0.3f);
            }
            Assert.That(shift.Snapshot.State, Is.EqualTo(FurnaceShiftState.ShiftResult));
            Assert.That(shift.Snapshot.Score, Is.EqualTo(2100));
        }

        [Test]
        public void MasterworkBonusIsAddedPerFlawlessWorkpiece()
        {
            FurnaceShift shift = ShiftFor("gildhand");
            shift.PressAction();
            for (int i = 0; i < 15; i++)
            {
                Perfect(shift);
                if (i % 3 == 2) shift.Advance(0.3f);
            }
            Assert.That(shift.Snapshot.Score, Is.EqualTo(2100 + 5 * 30));
        }

        [Test]
        public void HeatGiftedRaceScoresMoreInHeatAndLessInQuench()
        {
            FurnaceShift shift = ShiftFor("cinderborn");
            shift.PressAction();
            Perfect(shift);
            Assert.That(shift.Snapshot.Score, Is.EqualTo(115), "Heat +15%");
            Perfect(shift);
            Assert.That(shift.Snapshot.Score, Is.EqualTo(115 + 110), "Hammer unchanged, +10 combo");
            Perfect(shift);
            Assert.That(shift.Snapshot.Score, Is.EqualTo(115 + 110 + 90 + 20), "Quench -10%, +20 combo");
        }

        [Test]
        public void ComboShieldKeepsTheComboThroughOneMiss()
        {
            FurnaceShift shift = ShiftFor("deepdelver");
            shift.PressAction();
            Perfect(shift);
            Perfect(shift);
            Miss(shift);
            Assert.That(shift.Snapshot.CurrentStreak, Is.EqualTo(2));
            shift.Advance(0.3f);
            Perfect(shift);
            Miss(shift);
            Assert.That(shift.Snapshot.CurrentStreak, Is.EqualTo(0), "Only one shield per shift");
        }

        [Test]
        public void KilnspiritStillScoresOnAMissAndOthersDoNot()
        {
            FurnaceShift kiln = ShiftFor("kilnspirit");
            kiln.PressAction();
            Miss(kiln);
            Assert.That(kiln.Snapshot.Score, Is.EqualTo(30));
            Assert.That(kiln.Snapshot.TotalMiss, Is.EqualTo(1));

            FurnaceShift other = ShiftFor("hearthkin");
            other.PressAction();
            Miss(other);
            Assert.That(other.Snapshot.Score, Is.EqualTo(0));
        }

        [Test]
        public void ComboCapBonusLetsTheComboKeepGrowing()
        {
            FurnaceShiftScoring scoring = FurnaceShiftScoring.FromModifiers(
                FurnaceRaceModifiers.For(new FurnaceRaceDefinition("x", "X", FurnaceRarity.Epic, 1f, "",
                    new[] { new FurnaceRaceModifier(FurnaceModifierType.ComboCap, 1f) })));
            Assert.That(scoring.HitPoints(true, 0, 7), Is.EqualTo(160));
            Assert.That(scoring.HitPoints(true, 0, 30), Is.EqualTo(160));
        }
    }
}
