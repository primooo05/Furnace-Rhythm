using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Describes each <see cref="FurnaceModifierType"/>: its unit, safe range, and whether this build applies it yet.</summary>
    public static class FurnaceModifierTypes
    {
        /// <summary>Largest allowed percentage change in either direction.</summary>
        public const float MaxPercent = 50f;
        /// <summary>Largest allowed flat point bonus.</summary>
        public const float MaxPoints = 200f;
        /// <summary>Largest allowed number of charges per shift.</summary>
        public const float MaxCharges = 3f;
        /// <summary>Largest allowed number of extra steps.</summary>
        public const float MaxSteps = 3f;

        /// <summary>Gets how a modifier's value is read.</summary>
        /// <param name="type">The modifier.</param>
        /// <returns>The unit.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The type is not defined.</exception>
        public static FurnaceModifierUnit UnitOf(FurnaceModifierType type)
        {
            switch (type)
            {
                case FurnaceModifierType.ComboCap: return FurnaceModifierUnit.Steps;
                case FurnaceModifierType.ComboShield: return FurnaceModifierUnit.Charges;
                case FurnaceModifierType.MissPoints:
                case FurnaceModifierType.MasterworkPoints: return FurnaceModifierUnit.Points;
                default:
                    if (!Enum.IsDefined(typeof(FurnaceModifierType), type))
                        throw new ArgumentOutOfRangeException(nameof(type));
                    return FurnaceModifierUnit.Percent;
            }
        }

        /// <summary>Gets whether the modifier applies in the rhythm shift; the others apply in the workshop (see FurnaceMining, FurnaceCrafting, FurnaceArmory, FurnaceCoinRules).</summary>
        /// <param name="type">The modifier.</param>
        /// <returns>True for shift modifiers.</returns>
        public static bool IsActiveInShift(FurnaceModifierType type)
        {
            return (int)type < (int)FurnaceModifierType.OreDiscovery;
        }

        /// <summary>Clamps a value into the safe range for its unit, so a mistyped asset cannot produce extreme swings.</summary>
        /// <param name="type">The modifier.</param>
        /// <param name="value">Raw value; non-finite values become zero.</param>
        /// <returns>The clamped value. Charges and steps are rounded to whole numbers; points cannot be negative.</returns>
        public static float Clamp(FurnaceModifierType type, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 0f;

            switch (UnitOf(type))
            {
                case FurnaceModifierUnit.Points: return Math.Max(0f, Math.Min(MaxPoints, value));
                case FurnaceModifierUnit.Charges: return (float)Math.Round(Math.Max(0f, Math.Min(MaxCharges, value)));
                case FurnaceModifierUnit.Steps: return (float)Math.Round(Math.Max(0f, Math.Min(MaxSteps, value)));
                default: return Math.Max(-MaxPercent, Math.Min(MaxPercent, value));
            }
        }
    }
}
