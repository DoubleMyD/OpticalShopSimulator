namespace OpticalShop.Domain.Common
{
    /// <summary>
    /// Explicit simulation-time contract for pure C# domain models driven by
    /// caller-supplied deltaTime rather than engine frame globals or coroutines (WF-006).
    /// </summary>
    public interface ISimulationTickable
    {
        void Tick(float deltaTime);
    }
}
