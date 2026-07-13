using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents an object that can be dragged via input events.
/// This interface is for **drag-input-driven** positional/rotational changes (delta response).
/// For general movement mechanics (teleport, physics forces, velocity control), implement
/// <see cref="Blocks.Gameplay.Core.IMovementController"/> instead.
/// </summary>
public interface IDraggable
{
    IReadOnlyList<IDragHandler> Handlers { get; }
    void ApplyPosition(Vector3 delta);
    void ApplyRotation(Quaternion delta);
}
