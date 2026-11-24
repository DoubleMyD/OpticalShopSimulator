namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Decoupled random number provider allowing deterministic test doubles
    /// for probability rolls (catch rates, attack generation).
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>Returns a random floating-point number between 0.0 and 1.0.</summary>
        float NextFloat();

        /// <summary>Returns a random integer within [minValue, maxValue).</summary>
        int NextInt(int minValue, int maxValue);
    }

    /// <summary>
    /// Default standard library implementation.
    /// </summary>
    public class DefaultRandomProvider : IRandomProvider
    {
        private readonly System.Random _random;

        public DefaultRandomProvider(int? seed = null)
        {
            _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public float NextFloat() => (float)_random.NextDouble();
        public int NextInt(int minValue, int maxValue) => _random.Next(minValue, maxValue);
    }
}
