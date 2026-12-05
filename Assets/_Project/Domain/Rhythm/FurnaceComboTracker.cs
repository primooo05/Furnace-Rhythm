using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>The effect of one finalized phrase on the combo and Forge Fever.</summary>
    public readonly struct FurnaceComboStep
    {
        internal FurnaceComboStep(double progressMultiplier, bool feverActivated, bool feverEnded)
        {
            ProgressMultiplier = progressMultiplier;
            FeverActivated = feverActivated;
            FeverEnded = feverEnded;
        }

        /// <summary>Gets the progress multiplier for this phrase: the Fever bonus if Fever was already active, otherwise 1.</summary>
        public double ProgressMultiplier { get; }
        /// <summary>Gets whether this phrase switched Fever on (exactly once per activation).</summary>
        public bool FeverActivated { get; }
        /// <summary>Gets whether this phrase switched Fever off.</summary>
        public bool FeverEnded { get; }
    }

    /// <summary>
    /// Phrase combo and Forge Fever. A successful phrase adds one to the combo; a failed one resets it and ends Fever.
    /// Reaching the threshold activates Fever, and the bonus applies from the next successful phrase on, so the
    /// threshold-reaching phrase itself earns normal progress.
    /// </summary>
    public sealed class FurnaceComboTracker
    {
        /// <summary>Creates a tracker.</summary>
        /// <param name="feverThreshold">Consecutive successes that activate Fever, 1 to 50.</param>
        /// <param name="feverMultiplier">Progress multiplier while Fever is active, 1 to 5.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>
        public FurnaceComboTracker(int feverThreshold, double feverMultiplier)
        {
            if (feverThreshold < 1 || feverThreshold > 50)
                throw new ArgumentOutOfRangeException(nameof(feverThreshold));
            if (double.IsNaN(feverMultiplier) || feverMultiplier < 1d || feverMultiplier > 5d)
                throw new ArgumentOutOfRangeException(nameof(feverMultiplier));
            FeverThreshold = feverThreshold;
            FeverMultiplier = feverMultiplier;
        }

        /// <summary>Gets the activation threshold.</summary>
        public int FeverThreshold { get; }
        /// <summary>Gets the Fever progress multiplier.</summary>
        public double FeverMultiplier { get; }
        /// <summary>Gets the current phrase combo.</summary>
        public int Combo { get; private set; }
        /// <summary>Gets the best combo this run.</summary>
        public int BestCombo { get; private set; }
        /// <summary>Gets whether Fever is active.</summary>
        public bool FeverActive { get; private set; }
        /// <summary>Gets how many times Fever activated this run.</summary>
        public int FeverActivations { get; private set; }

        /// <summary>Applies one finalized phrase. Call exactly once per phrase.</summary>
        /// <param name="success">Whether the phrase succeeded.</param>
        /// <returns>The multiplier and Fever changes.</returns>
        public FurnaceComboStep Apply(bool success)
        {
            if (!success)
            {
                bool ended = FeverActive;
                Combo = 0;
                FeverActive = false;
                return new FurnaceComboStep(1d, false, ended);
            }

            double multiplier = FeverActive ? FeverMultiplier : 1d;
            Combo = Combo == int.MaxValue ? Combo : Combo + 1;
            BestCombo = Math.Max(BestCombo, Combo);
            bool activated = false;
            if (!FeverActive && Combo >= FeverThreshold)
            {
                FeverActive = true;
                FeverActivations++;
                activated = true;
            }

            return new FurnaceComboStep(multiplier, activated, false);
        }

        /// <summary>Clears everything for a new run.</summary>
        public void Reset()
        {
            Combo = 0;
            BestCombo = 0;
            FeverActive = false;
            FeverActivations = 0;
        }
    }
}
