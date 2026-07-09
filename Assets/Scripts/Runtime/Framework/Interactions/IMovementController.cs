using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Abstracts movement operations so that interaction effects work on both CoreMovement (networked players)
    /// and CFirstPersonController (single-player).
    /// </summary>
    public interface IMovementController
    {
        void SetPosition(Vector3 position);
        void ApplyExternalForce(Vector3 force);
        void SetVerticalVelocity(float velocity);
        Vector3 Forward { get; }
        Vector3 Position { get; }
    }
}
