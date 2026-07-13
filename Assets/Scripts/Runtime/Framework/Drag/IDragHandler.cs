using UnityEngine;

public interface IDragHandler
{
    void OnDragStart(IDraggable target);
    /// <summary>
    /// Returns true to continue processing remaining handlers, false to cancel the drag.
    /// </summary>
    bool OnDrag(IDraggable target, Vector3 delta);
    void OnDragEnd(IDraggable target);
}
