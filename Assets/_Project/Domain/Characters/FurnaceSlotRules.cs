using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>The configured character slots, in order. The count is the account's capacity.</summary>
    public sealed class FurnaceSlotRules
    {
        /// <summary>Hard upper limit on slots, whatever the configuration says.</summary>
        public const int MaxCapacity = 8;

        private readonly FurnaceSlotDefinition[] _definitions;

        /// <summary>Creates slot rules.</summary>
        /// <param name="definitions">One definition per slot. The first must unlock by default so onboarding always has a slot.</param>
        /// <exception cref="ArgumentNullException">The list is null.</exception>
        /// <exception cref="ArgumentException">The list is empty, too long, or its first slot is not a default slot.</exception>
        public FurnaceSlotRules(IEnumerable<FurnaceSlotDefinition> definitions)
        {
            if (definitions == null)
                throw new ArgumentNullException(nameof(definitions));

            List<FurnaceSlotDefinition> list = new List<FurnaceSlotDefinition>(definitions);
            if (list.Count == 0 || list.Count > MaxCapacity)
                throw new ArgumentException("Configure between 1 and " + MaxCapacity + " slots.", nameof(definitions));
            if (list[0].Unlock != FurnaceSlotUnlock.Default)
                throw new ArgumentException("The first slot must unlock by default.", nameof(definitions));

            _definitions = list.ToArray();
        }

        /// <summary>Gets the shipped rules: one open slot and two locked slots reserved for later purchase.</summary>
        public static FurnaceSlotRules Default => new FurnaceSlotRules(new[]
        {
            new FurnaceSlotDefinition(FurnaceSlotUnlock.Default, 0),
            new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, 2500),
            new FurnaceSlotDefinition(FurnaceSlotUnlock.Purchase, 7500),
        });

        /// <summary>Gets the number of slots.</summary>
        public int Capacity => _definitions.Length;

        /// <summary>Gets the slot definitions.</summary>
        public IReadOnlyList<FurnaceSlotDefinition> Definitions => _definitions;
    }
}
