namespace OpticalShop.Domain.Common
{
    /// <summary>
    /// Domain-scoped random number provider enabling deterministic, seeded streams
    /// across gameplay rules, use cases, and automated simulations (WF-006).
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>Returns a random integer in [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);

        /// <summary>Returns a random double in [0.0, 1.0).</summary>
        double NextDouble();

        /// <summary>Returns a random float in [minInclusive, maxInclusive].</summary>
        float Range(float minInclusive, float maxInclusive);
    }
}
