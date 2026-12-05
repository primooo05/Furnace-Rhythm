using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The four forging commands. They are game actions, not keys: input bindings map onto them in the Behaviors layer.
    /// Configuration stores these by name, so never rename or renumber a member.
    /// </summary>
    public enum FurnaceForgeAction
    {
        /// <summary>Pump the bellows and bring the metal to heat.</summary>
        Heat = 0,
        /// <summary>Hammer blow on the anvil.</summary>
        Strike = 1,
        /// <summary>Turn the workpiece with the tongs.</summary>
        Turn = 2,
        /// <summary>Plunge the workpiece into the quench.</summary>
        Quench = 3
    }

    /// <summary>Helpers for <see cref="FurnaceForgeAction"/>.</summary>
    public static class FurnaceForgeActions
    {
        /// <summary>Number of actions.</summary>
        public const int Count = 4;

        /// <summary>Checks that a value is one of the four actions.</summary>
        /// <param name="action">Candidate.</param>
        /// <returns>True when defined.</returns>
        public static bool IsDefined(FurnaceForgeAction action)
        {
            return action >= FurnaceForgeAction.Heat && action <= FurnaceForgeAction.Quench;
        }

        /// <summary>Parses an action name, ignoring case.</summary>
        /// <param name="name">Action name.</param>
        /// <param name="action">The action.</param>
        /// <returns>True when the name is a known action.</returns>
        public static bool TryParse(string name, out FurnaceForgeAction action)
        {
            action = FurnaceForgeAction.Heat;
            if (string.IsNullOrWhiteSpace(name))
                return false;
            return Enum.TryParse(name.Trim(), true, out action) && IsDefined(action) && !int.TryParse(name, out _);
        }
    }
}
