using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Lifecycle hook interface for player components.
    /// Attach to any player GameObject to receive spawn/despawn events.
    /// </summary>
    public interface IPlayerAddon
    {
        /// <summary>
        /// Called once by the host GameObject during Awake.
        /// </summary>
        void Initialize(GameObject playerObject);

        /// <summary>
        /// Called when the player is ready to play.
        /// </summary>
        void OnPlayerSpawn();

        /// <summary>
        /// Called when the player object is destroyed.
        /// </summary>
        void OnPlayerDespawn();
    }
}
