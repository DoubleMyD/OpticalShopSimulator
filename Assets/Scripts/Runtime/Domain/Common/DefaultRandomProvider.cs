using System;

namespace OpticalShop.Domain.Common
{
    /// <summary>
    /// Default <see cref="IRandomProvider"/> backed by an instance-scoped <see cref="System.Random"/>.
    /// </summary>
    public class DefaultRandomProvider : IRandomProvider
    {
        private readonly System.Random _random;

        public DefaultRandomProvider(int? seed = null)
        {
            _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }

        public double NextDouble()
        {
            return _random.NextDouble();
        }

        public float Range(float minInclusive, float maxInclusive)
        {
            if (minInclusive > maxInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(minInclusive), "minInclusive must be <= maxInclusive.");
            }

            if (minInclusive == maxInclusive)
            {
                return minInclusive;
            }

            double value = minInclusive + (_random.NextDouble() * ((double)maxInclusive - minInclusive));
            return (float)Math.Min(maxInclusive, Math.Max(minInclusive, value));
        }
    }
}
