using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Character slot layout and capacity. Adding an entry adds a slot to every save on next load; entries are never
    /// removed from saves that already use them. Purchase slots stay locked: this build has no way to buy them.
    /// </summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Character Slots", fileName = "FurnaceCharacterSlots")]
    public sealed class FurnaceCharacterSlotConfig : ScriptableObject
    {
        /// <summary>One configured slot.</summary>
        [Serializable]
        public struct Entry
        {
            [Tooltip("Off: unlocked for everyone. On: locked until a future purchase flow unlocks it.")]
            [SerializeField] private bool requiresPurchase;
            [Tooltip("Future price in Forge Coins. Informational only in this build.")]
            [SerializeField, Min(0)] private long forgeCoinCost;

            /// <summary>Creates an entry.</summary>
            /// <param name="purchase">Whether the slot must be bought later.</param>
            /// <param name="cost">Future price.</param>
            public Entry(bool purchase, long cost)
            {
                requiresPurchase = purchase;
                forgeCoinCost = Math.Max(0L, cost);
            }

            /// <summary>Gets whether the slot must be bought.</summary>
            public bool RequiresPurchase => requiresPurchase;
            /// <summary>Gets the future price.</summary>
            public long ForgeCoinCost => Math.Max(0L, forgeCoinCost);
        }

        [Tooltip("Slots in order. The first slot is always treated as unlocked so onboarding has somewhere to go. At most 8.")]
        [SerializeField] private Entry[] slots =
        {
            new Entry(false, 0),
            new Entry(true, 2500),
            new Entry(true, 7500),
        };

        /// <summary>Gets the configured slots.</summary>
        public Entry[] Slots => slots ?? Array.Empty<Entry>();
    }
}
