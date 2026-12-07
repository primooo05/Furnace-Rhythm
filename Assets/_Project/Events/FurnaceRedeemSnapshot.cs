namespace FurnaceRhythm.Events
{
    /// <summary>What the redeem-code panel shows: the outcome of the last code and which smith receives rewards.</summary>
    public sealed class FurnaceRedeemSnapshot
    {
        /// <summary>Gets or sets whether the last code was redeemed.</summary>
        public bool Success { get; set; }
        /// <summary>Gets or sets whether a code has been tried yet (false shows the idle prompt).</summary>
        public bool Attempted { get; set; }
        /// <summary>Gets or sets the main message, for example "WVLF'S CRIMSON FANG UNLOCKED".</summary>
        public string Headline { get; set; } = string.Empty;
        /// <summary>Gets or sets the explanation under the headline.</summary>
        public string Detail { get; set; } = string.Empty;
        /// <summary>Gets or sets the accent color, #RRGGBB (the hammer's spark color on success).</summary>
        public string AccentColor { get; set; } = string.Empty;
        /// <summary>Gets or sets the smith who receives rewards, or empty when there is none.</summary>
        public string TargetName { get; set; } = string.Empty;
    }
}
