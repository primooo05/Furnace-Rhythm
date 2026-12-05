using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The shipped forging run: five workpieces with gently rising tempo, longer phrases of work and faster cues.
    /// Cue speed follows the original arrow design (1.0× to 3.0×) but only moves cues; tempo rises separately and slowly
    /// so the judgment timeline stays playable.
    /// </summary>
    public static class FurnaceDefaultForge
    {
        /// <summary>Stage tempos.</summary>
        public static readonly double[] StageBpm = { 92d, 98d, 104d, 110d, 116d };
        /// <summary>Stage cue speed multipliers.</summary>
        public static readonly double[] StageCueSpeed = { 1.0d, 1.5d, 2.0d, 2.5d, 3.0d };

        /// <summary>Gets the shipped rhythm recipes, one per stage, each harder than the last.</summary>
        /// <returns>Five recipes.</returns>
        public static List<FurnaceRhythmRecipe> CreateRecipes()
        {
            FurnaceForgeAction h = FurnaceForgeAction.Heat, s = FurnaceForgeAction.Strike, t = FurnaceForgeAction.Turn, q = FurnaceForgeAction.Quench;
            return new List<FurnaceRhythmRecipe>
            {
                new FurnaceRhythmRecipe("billet_draw", "Billet Draw", new[] { h, s, s, q }, 300),
                new FurnaceRhythmRecipe("edge_fold", "Edge Fold", new[] { h, s, t, s }, 400),
                new FurnaceRhythmRecipe("tang_set", "Tang Set", new[] { s, t, s, q }, 400),
                new FurnaceRhythmRecipe("spine_temper", "Spine Temper", new[] { h, t, s, q }, 500),
                new FurnaceRhythmRecipe("masterwork_seal", "Masterwork Seal", new[] { t, s, h, q }, 500),
            };
        }

        /// <summary>Gets the shipped rules.</summary>
        /// <returns>Validated rules.</returns>
        public static FurnaceForgeRules CreateRules()
        {
            List<FurnaceRhythmRecipe> recipes = CreateRecipes();
            double[][] odds = FurnaceDefaultCards.StagePercentages();
            List<FurnaceForgeStageRules> stages = new List<FurnaceForgeStageRules>();
            for (int index = 0; index < recipes.Count; index++)
                stages.Add(new FurnaceForgeStageRules(StageBpm[index], StageCueSpeed[index], recipes[index], new FurnaceCardRarityTable(odds[index])));
            return new FurnaceForgeRules(stages, FurnaceTimingWindows.Default, 0.25d, 100, 0, 5, 1.5d, 0.6d);
        }

        /// <summary>Gets the tutorial rules: one slow workpiece of two successful phrases using all four actions, no rewards.</summary>
        /// <returns>Validated rules.</returns>
        public static FurnaceForgeRules CreateTutorialRules()
        {
            FurnaceRhythmRecipe recipe = new FurnaceRhythmRecipe("tutorial_cycle", "First Forging",
                new[] { FurnaceForgeAction.Heat, FurnaceForgeAction.Strike, FurnaceForgeAction.Turn, FurnaceForgeAction.Quench }, 200);
            FurnaceCardRarityTable none = new FurnaceCardRarityTable(new[] { 100d, 0d, 0d, 0d, 0d, 0d });
            return new FurnaceForgeRules(new[] { new FurnaceForgeStageRules(80d, 1d, recipe, none) }, FurnaceTimingWindows.Default, 0.25d, 100, 0,
                5, 1.5d, 0.8d);
        }
    }
}
