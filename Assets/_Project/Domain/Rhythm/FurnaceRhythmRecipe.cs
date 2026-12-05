using System;
using System.Collections.Generic;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// A rhythm command recipe: the four-action phrase the player must enter, and how much successful forging finishes
    /// the workpiece. Not to be confused with material weapon recipes, which decide what is crafted.
    /// </summary>
    public sealed class FurnaceRhythmRecipe
    {
        /// <summary>Actions in every phrase.</summary>
        public const int PhraseLength = 4;

        private readonly FurnaceForgeAction[] _phrase;

        /// <summary>Creates a validated recipe.</summary>
        /// <param name="id">Stable ID: 1 to 32 lowercase letters, digits, '_' or '-'.</param>
        /// <param name="displayName">Name shown to the player; not empty.</param>
        /// <param name="phrase">Exactly four defined actions.</param>
        /// <param name="requiredProgress">Progress that completes the workpiece, 1 to 100,000.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceRhythmRecipe(string id, string displayName, IReadOnlyList<FurnaceForgeAction> phrase, int requiredProgress)
        {
            if (!FurnaceRaceDefinition.IsValidId(id))
                throw new ArgumentException("A recipe ID must be 1-32 lowercase letters, digits, '_' or '-'.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A recipe needs a display name.", nameof(displayName));
            if (phrase == null || phrase.Count != PhraseLength)
                throw new ArgumentException("A recipe phrase must have exactly " + PhraseLength + " actions.", nameof(phrase));
            if (requiredProgress < 1 || requiredProgress > 100000)
                throw new ArgumentException("Required progress must be between 1 and 100,000.", nameof(requiredProgress));

            _phrase = new FurnaceForgeAction[PhraseLength];
            for (int index = 0; index < PhraseLength; index++)
            {
                if (!FurnaceForgeActions.IsDefined(phrase[index]))
                    throw new ArgumentException("Recipe '" + id + "' uses an unknown action.", nameof(phrase));
                _phrase[index] = phrase[index];
            }

            Id = id;
            DisplayName = displayName.Trim();
            RequiredProgress = requiredProgress;
        }

        /// <summary>Gets the stable ID.</summary>
        public string Id { get; }
        /// <summary>Gets the display name.</summary>
        public string DisplayName { get; }
        /// <summary>Gets the required phrase.</summary>
        public IReadOnlyList<FurnaceForgeAction> Phrase => _phrase;
        /// <summary>Gets the progress that completes the workpiece.</summary>
        public int RequiredProgress { get; }

        /// <summary>Builds a recipe from configuration text, reporting problems instead of throwing.</summary>
        /// <param name="id">Recipe ID.</param>
        /// <param name="displayName">Display name.</param>
        /// <param name="actionNames">Action names, for example "Heat".</param>
        /// <param name="requiredProgress">Required progress.</param>
        /// <param name="recipe">The recipe, or null.</param>
        /// <param name="error">Why it was rejected, or empty.</param>
        /// <returns>True when valid.</returns>
        public static bool TryCreate(string id, string displayName, IReadOnlyList<string> actionNames, int requiredProgress,
            out FurnaceRhythmRecipe recipe, out string error)
        {
            recipe = null;
            error = string.Empty;
            if (actionNames == null || actionNames.Count == 0)
            {
                error = "Recipe '" + id + "' is empty.";
                return false;
            }

            List<FurnaceForgeAction> actions = new List<FurnaceForgeAction>();
            foreach (string name in actionNames)
            {
                if (!FurnaceForgeActions.TryParse(name, out FurnaceForgeAction action))
                {
                    error = "Recipe '" + id + "' uses unknown action '" + name + "'.";
                    return false;
                }

                actions.Add(action);
            }

            try
            {
                recipe = new FurnaceRhythmRecipe(id, displayName, actions, requiredProgress);
                return true;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
