using UnityEngine;

/// <summary>
/// Abstracts movement operations so that interaction effects work on both CoreMovement (networked players)
/// and CFirstPersonController (single-player).
/// </summary>

/// <summary>
/// Combines ITeleport, IExternalForce, IVerticalVelocityControl, and IBodyDirection
/// for code that needs all movement capabilities at once. Most consumers should prefer
/// the individual interfaces to reduce coupling.
/// </summary>
public interface IMovementController : ITeleport, IExternalForce, IVerticalVelocityControl, IBodyDirection { }

