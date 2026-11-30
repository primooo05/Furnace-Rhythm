using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>One stat change granted by a race, for example +15% Heat phase points.</summary>
    public readonly struct FurnaceRaceModifier
    {
        /// <summary>Creates a modifier.</summary>
        /// <param name="type">The stat changed.</param>
        /// <param name="value">Signed value in the type's unit (see <see cref="FurnaceModifierTypes.UnitOf"/>).</param>
        /// <exception cref="ArgumentOutOfRangeException">The type is undefined or the value is not finite.</exception>
        public FurnaceRaceModifier(FurnaceModifierType type, float value)
        {
            if (!Enum.IsDefined(typeof(FurnaceModifierType), type))
                throw new ArgumentOutOfRangeException(nameof(type));
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "A modifier value must be finite.");

            Type = type;
            Value = value;
        }

        /// <summary>Gets the stat changed.</summary>
        public FurnaceModifierType Type { get; }

        /// <summary>Gets the signed value in the type's unit.</summary>
        public float Value { get; }

        /// <summary>Gets whether this is a benefit (positive) rather than a drawback.</summary>
        public bool IsBonus => Value > 0f;
    }
}
