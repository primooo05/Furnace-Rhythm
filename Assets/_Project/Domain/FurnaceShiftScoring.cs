using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Points rules for a shift. <see cref="Default"/> reproduces the original scoring (Perfect 100, Good 60,
    /// +10 per combo step up to +50); race passives adjust it through <see cref="FromModifiers"/>.
    /// Scoring never touches timing windows, so a race cannot make the rhythm easier or harder to read.
    /// </summary>
    public readonly struct FurnaceShiftScoring
    {
        /// <summary>Base points for a Perfect strike.</summary>
        public const int PerfectBasePoints = 100;
        /// <summary>Base points for a Good strike.</summary>
        public const int GoodBasePoints = 60;
        /// <summary>Bonus points per combo step.</summary>
        public const int ComboStepPoints = 10;
        /// <summary>Combo steps that earn a bonus before it stops growing.</summary>
        public const int BaseComboCap = 5;

        private readonly float _perfect;
        private readonly float _good;
        private readonly float _heat;
        private readonly float _hammer;
        private readonly float _quench;
        private readonly float _combo;

        private FurnaceShiftScoring(float perfect, float good, float heat, float hammer, float quench, float combo, int comboCap,
            int shields, int missPoints, int masterworkPoints)
        {
            _perfect = perfect;
            _good = good;
            _heat = heat;
            _hammer = hammer;
            _quench = quench;
            _combo = combo;
            ComboCap = comboCap;
            ComboShields = shields;
            MissPoints = missPoints;
            MasterworkPoints = masterworkPoints;
        }

        /// <summary>Gets the original scoring with no race changes.</summary>
        public static FurnaceShiftScoring Default => FromModifiers(FurnaceRaceModifiers.None);

        /// <summary>Gets the combo steps that earn a bonus.</summary>
        public int ComboCap { get; }
        /// <summary>Gets the misses per shift that keep the combo alive.</summary>
        public int ComboShields { get; }
        /// <summary>Gets the points still awarded for a Miss.</summary>
        public int MissPoints { get; }
        /// <summary>Gets the bonus for a workpiece struck Perfect in all three phases.</summary>
        public int MasterworkPoints { get; }

        /// <summary>Builds scoring from a race's modifiers.</summary>
        /// <param name="modifiers">Clamped race modifiers.</param>
        /// <returns>The adjusted scoring.</returns>
        /// <exception cref="ArgumentNullException">The modifiers are null.</exception>
        public static FurnaceShiftScoring FromModifiers(FurnaceRaceModifiers modifiers)
        {
            if (modifiers == null)
                throw new ArgumentNullException(nameof(modifiers));

            // A default(FurnaceShiftScoring) has zero multipliers; the cached multipliers here are never zero
            // because percentages are clamped to +/-50.
            return new FurnaceShiftScoring(
                modifiers.Multiplier(FurnaceModifierType.PerfectStrikePoints),
                modifiers.Multiplier(FurnaceModifierType.GoodStrikePoints),
                modifiers.Multiplier(FurnaceModifierType.HeatPhasePoints),
                modifiers.Multiplier(FurnaceModifierType.HammerPhasePoints),
                modifiers.Multiplier(FurnaceModifierType.QuenchPhasePoints),
                modifiers.Multiplier(FurnaceModifierType.ComboBonus),
                BaseComboCap + modifiers.Whole(FurnaceModifierType.ComboCap),
                modifiers.Whole(FurnaceModifierType.ComboShield),
                modifiers.Whole(FurnaceModifierType.MissPoints),
                modifiers.Whole(FurnaceModifierType.MasterworkPoints));
        }

        /// <summary>Gets the points for a successful strike.</summary>
        /// <param name="perfect">True for Perfect, false for Good.</param>
        /// <param name="phaseIndex">0 Heat, 1 Hammer, 2 Quench.</param>
        /// <param name="streak">Consecutive hits including this one; at least 1.</param>
        /// <returns>Strike points plus combo bonus, each rounded to a whole number.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The phase or streak is out of range.</exception>
        public int HitPoints(bool perfect, int phaseIndex, int streak)
        {
            if (phaseIndex < 0 || phaseIndex > 2)
                throw new ArgumentOutOfRangeException(nameof(phaseIndex));
            if (streak < 1)
                throw new ArgumentOutOfRangeException(nameof(streak));

            float phase = phaseIndex == 0 ? _heat : phaseIndex == 1 ? _hammer : _quench;
            float strike = (perfect ? PerfectBasePoints * _perfect : GoodBasePoints * _good) * phase;
            int steps = Math.Min(streak - 1, ComboCap);
            float combo = steps * ComboStepPoints * _combo;
            return checked((int)Math.Round(strike, MidpointRounding.AwayFromZero) + (int)Math.Round(combo, MidpointRounding.AwayFromZero));
        }
    }
}
