namespace FurnaceRhythm.Domain
{
    /// <summary>A source of random numbers, so rolls can be made deterministic in tests.</summary>
    public interface IFurnaceRandom
    {
        /// <summary>Returns a uniformly distributed value.</summary>
        /// <returns>A value from zero (inclusive) to one (exclusive).</returns>
        double NextDouble();
    }
}
