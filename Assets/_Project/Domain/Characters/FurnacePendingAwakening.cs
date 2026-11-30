namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// A race that has been rolled and saved but not yet claimed. It exists so that closing the game during the
    /// reveal brings back the same result instead of rolling again.
    /// </summary>
    public sealed class FurnacePendingAwakening
    {
        internal FurnacePendingAwakening(string raceId, long rolledUtcTicks, int revealCount)
        {
            RaceId = raceId;
            RolledUtcTicks = rolledUtcTicks;
            RevealCount = revealCount < 0 ? 0 : revealCount;
        }

        /// <summary>Gets the rolled race.</summary>
        public string RaceId { get; }
        /// <summary>Gets when the roll happened, as UTC ticks.</summary>
        public long RolledUtcTicks { get; }
        /// <summary>Gets how many times the reveal has played to the end.</summary>
        public int RevealCount { get; internal set; }
        /// <summary>Gets whether the reveal may be skipped: only once it has been seen in full.</summary>
        public bool CanSkipReveal => RevealCount > 0;
    }
}
