using System;
using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>
    /// Guards the balance rules: every race has a real upside and a real downside in today's shift, and no race
    /// moves the expected shift score far from the no-race baseline at any skill level.
    /// </summary>
    public sealed class FurnaceRaceBalanceTests
    {
        private const double Band = 0.08;

        [Test]
        public void DefaultScoringMatchesTheOriginalRules()
        {
            FurnaceShiftScoring scoring = FurnaceShiftScoring.Default;
            Assert.That(scoring.HitPoints(true, 0, 1), Is.EqualTo(100));
            Assert.That(scoring.HitPoints(false, 2, 1), Is.EqualTo(60));
            Assert.That(scoring.HitPoints(true, 1, 6), Is.EqualTo(150));
            Assert.That(scoring.HitPoints(true, 1, 40), Is.EqualTo(150));
            Assert.That(scoring.ComboShields, Is.EqualTo(0));
            Assert.That(scoring.MissPoints, Is.EqualTo(0));
            Assert.That(scoring.MasterworkPoints, Is.EqualTo(0));
        }

        [Test]
        public void EveryRaceHasAnActiveBonusAndADrawback()
        {
            foreach (FurnaceRaceDefinition race in FurnaceDefaultRaces.CreateRoster().Races)
            {
                bool bonus = false, drawback = false;
                foreach (FurnaceRaceModifier modifier in race.Modifiers)
                {
                    if (FurnaceModifierTypes.IsActiveInShift(modifier.Type) && modifier.IsBonus) bonus = true;
                    if (modifier.Value < 0f) drawback = true;
                }
                Assert.That(bonus, Is.True, race.Id + " needs a bonus that works in this build");
                Assert.That(drawback, Is.True, race.Id + " needs a drawback");
            }
        }

        [Test]
        public void NoRaceChangesTimingWindows()
        {
            // Races only reach the shift through FurnaceShiftScoring, which has no window or speed inputs.
            FurnaceShift shift = new FurnaceShift(FurnaceShiftSettings.Default);
            FurnaceShiftSnapshot before = shift.Snapshot;
            FurnaceDefaultRaces.CreateRoster().TryGet("gearwright", out FurnaceRaceDefinition race);
            shift.UseScoring(FurnaceShiftScoring.FromModifiers(FurnaceRaceModifiers.For(race)));
            Assert.That(shift.Snapshot.PerfectWindow, Is.EqualTo(before.PerfectWindow));
            Assert.That(shift.Snapshot.GoodWindow, Is.EqualTo(before.GoodWindow));
        }

        [TestCase(0.30, 0.45)]
        [TestCase(0.55, 0.35)]
        [TestCase(0.85, 0.13)]
        public void EveryRaceStaysWithinTheBalanceBand(double perfect, double good)
        {
            double baseline = ExpectedScore(FurnaceShiftScoring.Default, perfect, good);
            foreach (FurnaceRaceDefinition race in FurnaceDefaultRaces.CreateRoster().Races)
            {
                double score = ExpectedScore(FurnaceShiftScoring.FromModifiers(FurnaceRaceModifiers.For(race)), perfect, good);
                Assert.That(score / baseline - 1d, Is.InRange(-Band, Band), race.Id);
            }
        }

        // Same scoring path as FurnaceShift, fed a seeded stream of grades for 15 strikes.
        private static double ExpectedScore(FurnaceShiftScoring scoring, double perfect, double good)
        {
            Random random = new Random(7);
            const int shifts = 6000;
            long total = 0;
            for (int s = 0; s < shifts; s++)
            {
                int streak = 0, shields = scoring.ComboShields;
                for (int order = 0; order < 5; order++)
                {
                    int perfects = 0;
                    for (int phase = 0; phase < 3; phase++)
                    {
                        double roll = random.NextDouble();
                        if (roll >= perfect + good)
                        {
                            if (shields > 0) shields--; else streak = 0;
                            total += scoring.MissPoints;
                            continue;
                        }
                        bool isPerfect = roll < perfect;
                        streak++;
                        total += scoring.HitPoints(isPerfect, phase, streak);
                        if (isPerfect) perfects++;
                    }
                    if (perfects == 3) total += scoring.MasterworkPoints;
                }
            }
            return total / (double)shifts;
        }
    }
}
