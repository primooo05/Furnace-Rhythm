using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>The structured rhythm result of a crafting run: the counts quality is calculated from.</summary>
    public readonly struct FurnaceRunPerformance
    {
        /// <summary>Creates a result. Negative counts are raised to zero.</summary>
        /// <param name="perfect">Perfect positions.</param>
        /// <param name="good">Good positions.</param>
        /// <param name="miss">Missed positions.</param>
        /// <param name="wrong">Wrong-action positions.</param>
        /// <param name="phrases">Phrases judged.</param>
        /// <param name="successfulPhrases">Phrases that succeeded.</param>
        /// <param name="bestCombo">Longest combo.</param>
        /// <param name="feverActivations">Times Forge Fever started.</param>
        /// <param name="completedWorkpieces">Workpieces finished.</param>
        /// <param name="totalWorkpieces">Workpieces in the run, 1 or more.</param>
        public FurnaceRunPerformance(int perfect, int good, int miss, int wrong, int phrases, int successfulPhrases, int bestCombo, int feverActivations,
            int completedWorkpieces, int totalWorkpieces)
        {
            Perfect = Math.Max(0, perfect);
            Good = Math.Max(0, good);
            Miss = Math.Max(0, miss);
            Wrong = Math.Max(0, wrong);
            Phrases = Math.Max(0, phrases);
            SuccessfulPhrases = Math.Max(0, Math.Min(Phrases, successfulPhrases));
            BestCombo = Math.Max(0, bestCombo);
            FeverActivations = Math.Max(0, feverActivations);
            TotalWorkpieces = Math.Max(1, totalWorkpieces);
            CompletedWorkpieces = Math.Max(0, Math.Min(TotalWorkpieces, completedWorkpieces));
        }

        /// <summary>Gets the Perfect positions.</summary>
        public int Perfect { get; }

        /// <summary>Gets the Good positions.</summary>
        public int Good { get; }

        /// <summary>Gets the missed positions.</summary>
        public int Miss { get; }

        /// <summary>Gets the wrong-action positions.</summary>
        public int Wrong { get; }

        /// <summary>Gets the phrases judged.</summary>
        public int Phrases { get; }

        /// <summary>Gets the successful phrases.</summary>
        public int SuccessfulPhrases { get; }

        /// <summary>Gets the failed phrases.</summary>
        public int FailedPhrases => Phrases - SuccessfulPhrases;

        /// <summary>Gets the longest combo.</summary>
        public int BestCombo { get; }

        /// <summary>Gets how many times Forge Fever started.</summary>
        public int FeverActivations { get; }

        /// <summary>Gets the workpieces finished.</summary>
        public int CompletedWorkpieces { get; }

        /// <summary>Gets the workpieces in the run.</summary>
        public int TotalWorkpieces { get; }
    }

    /// <summary>
    /// Turns a rhythm result into a quality score from 0 to 100 and a rarity. Every number is configurable.
    /// Quality comes only from rhythm skill; materials can only cap the rarity, never raise it.
    /// </summary>
    public sealed class FurnaceQualityRules
    {
        private readonly int[] _thresholds;

        /// <summary>Creates rules.</summary>
        /// <param name="accuracyWeight">Weight of timing accuracy.</param>
        /// <param name="phraseWeight">Weight of the phrase success rate.</param>
        /// <param name="comboWeight">Weight of the best combo.</param>
        /// <param name="feverWeight">Weight of Forge Fever activations.</param>
        /// <param name="completionWeight">Weight of finished workpieces.</param>
        /// <param name="goodCredit">Credit for a Good position relative to a Perfect one, 0–1.</param>
        /// <param name="wrongPenalty">Points (0–100) taken off when every position was a wrong action; scaled by the share of wrong actions.</param>
        /// <param name="comboTarget">Best combo that earns the full combo score, 1 or more.</param>
        /// <param name="feverTarget">Fever activations that earn the full Fever score, 1 or more.</param>
        /// <param name="rarityThresholds">Six ascending minimum qualities (0–100) for Common to Mythic; the first must be 0.</param>
        /// <param name="materialRarityHeadroom">How many tiers above the rarest material a weapon may reach, 0–5.</param>
        /// <param name="minStatScale">Damage and durability multiplier at quality 0, more than 0.</param>
        /// <param name="maxStatScale">Damage and durability multiplier at quality 100, at least the minimum.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceQualityRules(double accuracyWeight, double phraseWeight, double comboWeight, double feverWeight, double completionWeight,
            double goodCredit, double wrongPenalty, int comboTarget, int feverTarget, int[] rarityThresholds, int materialRarityHeadroom,
            double minStatScale, double maxStatScale)
        {
            double[] weights = { accuracyWeight, phraseWeight, comboWeight, feverWeight, completionWeight };
            double total = 0d;
            foreach (double weight in weights)
            {
                if (!IsFinite(weight) || weight < 0d)
                    throw new ArgumentException("Quality weights must be zero or more.");
                total += weight;
            }

            if (total <= 0d)
                throw new ArgumentException("At least one quality weight must be more than zero.");
            if (!IsFinite(goodCredit) || goodCredit < 0d || goodCredit > 1d)
                throw new ArgumentException("Good credit must be 0-1.", nameof(goodCredit));
            if (!IsFinite(wrongPenalty) || wrongPenalty < 0d || wrongPenalty > 100d)
                throw new ArgumentException("The wrong-action penalty must be 0-100.", nameof(wrongPenalty));
            if (comboTarget < 1)
                throw new ArgumentException("The combo target must be 1 or more.", nameof(comboTarget));
            if (feverTarget < 1)
                throw new ArgumentException("The Fever target must be 1 or more.", nameof(feverTarget));
            if (rarityThresholds == null || rarityThresholds.Length != 6 || rarityThresholds[0] != 0)
                throw new ArgumentException("Rarity thresholds need six values, starting at 0.", nameof(rarityThresholds));
            for (int index = 1; index < 6; index++)
            {
                if (rarityThresholds[index] < rarityThresholds[index - 1] || rarityThresholds[index] > 100)
                    throw new ArgumentException("Rarity thresholds must ascend and stay within 0-100.", nameof(rarityThresholds));
            }

            if (materialRarityHeadroom < 0 || materialRarityHeadroom > 5)
                throw new ArgumentException("Material rarity headroom must be 0-5.", nameof(materialRarityHeadroom));
            if (!IsFinite(minStatScale) || minStatScale <= 0d || !IsFinite(maxStatScale) || maxStatScale < minStatScale || maxStatScale > 10d)
                throw new ArgumentException("Stat scales must be positive, at most 10, with min ≤ max.", nameof(minStatScale));

            AccuracyWeight = accuracyWeight / total;
            PhraseWeight = phraseWeight / total;
            ComboWeight = comboWeight / total;
            FeverWeight = feverWeight / total;
            CompletionWeight = completionWeight / total;
            GoodCredit = goodCredit;
            WrongPenalty = wrongPenalty;
            ComboTarget = comboTarget;
            FeverTarget = feverTarget;
            _thresholds = (int[])rarityThresholds.Clone();
            MaterialRarityHeadroom = materialRarityHeadroom;
            MinStatScale = minStatScale;
            MaxStatScale = maxStatScale;
        }

        /// <summary>Gets the normalized weight of timing accuracy.</summary>
        public double AccuracyWeight { get; }

        /// <summary>Gets the normalized weight of the phrase success rate.</summary>
        public double PhraseWeight { get; }

        /// <summary>Gets the normalized weight of the best combo.</summary>
        public double ComboWeight { get; }

        /// <summary>Gets the normalized weight of Fever.</summary>
        public double FeverWeight { get; }

        /// <summary>Gets the normalized weight of completion.</summary>
        public double CompletionWeight { get; }

        /// <summary>Gets the credit for a Good position.</summary>
        public double GoodCredit { get; }

        /// <summary>Gets the wrong-action penalty in points.</summary>
        public double WrongPenalty { get; }

        /// <summary>Gets the combo that earns the full combo score.</summary>
        public int ComboTarget { get; }

        /// <summary>Gets the Fever activations that earn the full Fever score.</summary>
        public int FeverTarget { get; }

        /// <summary>Gets how many tiers above the rarest material a weapon may reach.</summary>
        public int MaterialRarityHeadroom { get; }

        /// <summary>Gets the stat multiplier at quality 0.</summary>
        public double MinStatScale { get; }

        /// <summary>Gets the stat multiplier at quality 100.</summary>
        public double MaxStatScale { get; }

        /// <summary>Gets the minimum quality for a rarity.</summary>
        /// <param name="rarity">Rarity.</param>
        /// <returns>The threshold.</returns>
        public int ThresholdOf(FurnaceRarity rarity) => _thresholds[(int)rarity];

        /// <summary>Calculates quality from a rhythm result.</summary>
        /// <param name="performance">The run's rhythm result.</param>
        /// <returns>Quality from 0 to 100.</returns>
        public int Quality(FurnaceRunPerformance performance)
        {
            int positions = performance.Phrases * FurnaceRhythmRecipe.PhraseLength;
            double accuracy = positions == 0 ? 0d : Math.Min(1d, (performance.Perfect + performance.Good * GoodCredit) / positions);
            double phrases = performance.Phrases == 0 ? 0d : (double)performance.SuccessfulPhrases / performance.Phrases;
            double combo = Math.Min(1d, (double)performance.BestCombo / ComboTarget);
            double fever = Math.Min(1d, (double)performance.FeverActivations / FeverTarget);
            double completion = (double)performance.CompletedWorkpieces / performance.TotalWorkpieces;
            double wrongShare = positions == 0 ? 0d : Math.Min(1d, (double)performance.Wrong / positions);

            double score = 100d * (AccuracyWeight * accuracy + PhraseWeight * phrases + ComboWeight * combo + FeverWeight * fever +
                                   CompletionWeight * completion) - WrongPenalty * wrongShare;
            return (int)Math.Round(Math.Max(0d, Math.Min(100d, score)), MidpointRounding.AwayFromZero);
        }

        /// <summary>The highest rarity a quality earns, before any material cap.</summary>
        /// <param name="quality">Quality, 0–100.</param>
        /// <returns>The rarity tier.</returns>
        public FurnaceRarity TierFor(int quality)
        {
            FurnaceRarity tier = FurnaceRarity.Common;
            for (int index = 0; index < 6; index++)
            {
                if (quality >= _thresholds[index])
                    tier = (FurnaceRarity)index;
            }

            return tier;
        }

        /// <summary>The final rarity: the quality tier, capped at the rarest material plus the headroom.</summary>
        /// <param name="quality">Quality, 0–100.</param>
        /// <param name="rarestMaterial">Rarest material used.</param>
        /// <returns>The rarity.</returns>
        public FurnaceRarity RarityFor(int quality, FurnaceRarity rarestMaterial)
        {
            int cap = Math.Min((int)FurnaceRarity.Mythic, (int)rarestMaterial + MaterialRarityHeadroom);
            return (FurnaceRarity)Math.Min((int)TierFor(quality), cap);
        }

        /// <summary>The damage and durability multiplier for a quality.</summary>
        /// <param name="quality">Quality, 0–100.</param>
        /// <returns>The multiplier.</returns>
        public double StatScale(int quality)
        {
            double t = Math.Max(0, Math.Min(100, quality)) / 100d;
            return MinStatScale + (MaxStatScale - MinStatScale) * t;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
