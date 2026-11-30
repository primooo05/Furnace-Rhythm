using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>An <see cref="IFurnaceRandom"/> backed by <see cref="Random"/>.</summary>
    public sealed class FurnaceSystemRandom : IFurnaceRandom
    {
        private readonly Random _random;

        /// <summary>Creates a seeded random source.</summary>
        /// <param name="seed">Seed; the same seed gives the same sequence.</param>
        public FurnaceSystemRandom(int seed)
        {
            _random = new Random(seed);
        }

        /// <inheritdoc />
        public double NextDouble()
        {
            return _random.NextDouble();
        }
    }
}
