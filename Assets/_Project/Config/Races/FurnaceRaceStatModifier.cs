using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>One configured stat change on a race asset.</summary>
    [Serializable]
    public struct FurnaceRaceStatModifier
    {
        [Tooltip("The stat changed.")]
        [SerializeField] private FurnaceRaceStat stat;
        [Tooltip("Percent for most stats; flat points for Miss/Masterwork; a whole count for Combo Cap and Combo Shield. Clamped to safe limits at runtime.")]
        [SerializeField] private float value;

        /// <summary>Creates a modifier entry.</summary>
        /// <param name="raceStat">The stat.</param>
        /// <param name="amount">Signed value in the stat's unit.</param>
        public FurnaceRaceStatModifier(FurnaceRaceStat raceStat, float amount)
        {
            stat = raceStat;
            value = amount;
        }

        /// <summary>Gets the stat.</summary>
        public FurnaceRaceStat Stat => stat;
        /// <summary>Gets the signed value.</summary>
        public float Value => value;
    }
}
