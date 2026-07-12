using UnityEngine;

public interface IDragHandler
{
    void OnDragStart(IDraggable target);
    void OnDrag(IDraggable target, Vector3 delta);
    void OnDragEnd(IDraggable target);
}