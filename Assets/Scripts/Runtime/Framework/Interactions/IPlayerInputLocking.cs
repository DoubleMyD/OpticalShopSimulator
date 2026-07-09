namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Abstracts input enable/disable for effects like teleportation that need to freeze player control temporarily.
    /// </summary>
    public interface IPlayerInputLocking
    {
        void SetInputEnabled(bool enabled);
    }
}
