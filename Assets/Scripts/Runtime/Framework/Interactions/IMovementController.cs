using UnityEngine;

/// <summary>
/// Combines ITeleport, IExternalForce, IVerticalVelocityControl, and IBodyDirection
/// for code that needs all movement capabilities at once. Most consumers should prefer
/// the individual interfaces to reduce coupling.
/// </summary>
public interface IMovementController : ITeleport, IExternalForce, IVerticalVelocityControl, IBodyDirection { }

