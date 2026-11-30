using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>Configuration for one character slot: how it unlocks and what it would cost.</summary>
    public readonly struct FurnaceSlotDefinition
    {
        /// <summary>Creates a slot definition.</summary>
        /// <param name="unlock">Unlock method.</param>
        /// <param name="cost">Future price in Forge Coins; not negative, ignored for default slots.</param>
        /// <exception cref="ArgumentOutOfRangeException">The method is undefined or the cost is negative.</exception>
        public FurnaceSlotDefinition(FurnaceSlotUnlock unlock, long cost)
        {
            if (!Enum.IsDefined(typeof(FurnaceSlotUnlock), unlock))
                throw new ArgumentOutOfRangeException(nameof(unlock));
            if (cost < 0)
                throw new ArgumentOutOfRangeException(nameof(cost));

            Unlock = unlock;
            Cost = unlock == FurnaceSlotUnlock.Default ? 0L : cost;
        }

        /// <summary>Gets how the slot unlocks.</summary>
        public FurnaceSlotUnlock Unlock { get; }
        /// <summary>Gets the future price in Forge Coins.</summary>
        public long Cost { get; }
    }
}
