using System.Collections.Generic;
using UnityEngine;

public interface IDraggable
{
    // The list of operations (Rotate, Move, etc.) to run concurrently
    List<IDragHandler> Handlers { get; }
    void ApplyPosition(Vector3 delta);
    void ApplyRotation(Quaternion delta);
}