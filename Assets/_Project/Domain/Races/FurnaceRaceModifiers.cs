using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The single place systems ask how much a character's race changes a stat.
    /// Values are clamped to safe ranges once, here, so every consumer sees the same numbers.
    /// </summary>
    public sealed class FurnaceRaceModifiers
    {
        private readonly Dictionary<FurnaceModifierType, float> _values = new Dictionary<FurnaceModifierType, float>();

        private FurnaceRaceModifiers()
        {
        }

        /// <summary>Gets a set with no changes, used when there is no active character.</summary>
        public static FurnaceRaceModifiers None { get; } = new FurnaceRaceModifiers();

        /// <summary>Builds the modifier set for a race.</summary>
        /// <param name="race">The race, or null for no changes.</param>
        /// <returns>Clamped modifiers.</returns>
        public static FurnaceRaceModifiers For(FurnaceRaceDefinition race)
        {
            if (race == null)
                return None;

            FurnaceRaceModifiers set = new FurnaceRaceModifiers();
            foreach (FurnaceRaceModifier modifier in race.Modifiers)
                set._values[modifier.Type] = FurnaceModifierTypes.Clamp(modifier.Type, modifier.Value);
            return set;
        }

        /// <summary>
        /// Builds the modifier set for a character: the one lookup every system (scoring now; ore, materials, weapon
        /// generation and economy later) uses, so no system needs to know which race a character is.
        /// </summary>
        /// <param name="character">The character, or null.</param>
        /// <param name="roster">Races to look the character's race up in, or null.</param>
        /// <returns>The race's clamped modifiers; none when the character, roster or race is missing.</returns>
        public static FurnaceRaceModifiers ForCharacter(FurnaceCharacter character, FurnaceRaceRoster roster)
        {
            if (character == null || roster == null || !roster.TryGet(character.RaceId, out FurnaceRaceDefinition race))
                return None;
            return For(race);
        }

        /// <summary>Gets the clamped value of a modifier in its own unit.</summary>
        /// <param name="type">The stat.</param>
        /// <returns>The value, or zero when the race does not change it.</returns>
        public float Value(FurnaceModifierType type)
        {
            return _values.TryGetValue(type, out float value) ? value : 0f;
        }

        /// <summary>Gets a percentage modifier as a multiplier, for example +15 becomes 1.15.</summary>
        /// <param name="type">A percentage stat.</param>
        /// <returns>The multiplier; 1 when unchanged.</returns>
        /// <exception cref="ArgumentException">The stat is not measured in percent.</exception>
        public float Multiplier(FurnaceModifierType type)
        {
            if (FurnaceModifierTypes.UnitOf(type) != FurnaceModifierUnit.Percent)
                throw new ArgumentException(type + " is not a percentage modifier.", nameof(type));
            return 1f + Value(type) / 100f;
        }

        /// <summary>Gets a points, charges, or steps modifier as a whole number.</summary>
        /// <param name="type">A non-percentage stat.</param>
        /// <returns>The rounded value.</returns>
        /// <exception cref="ArgumentException">The stat is measured in percent.</exception>
        public int Whole(FurnaceModifierType type)
        {
            if (FurnaceModifierTypes.UnitOf(type) == FurnaceModifierUnit.Percent)
                throw new ArgumentException(type + " is a percentage modifier; use Multiplier.", nameof(type));
            return (int)Math.Round(Value(type));
        }
    }
}
