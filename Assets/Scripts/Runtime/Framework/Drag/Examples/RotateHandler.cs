using UnityEngine;

public class RotateHandler : MonoBehaviour, IDragHandler
{
    public float sensitivity = 1.0f;

    public void OnDragStart(IDraggable target) { }

    public bool OnDrag(IDraggable target, Vector3 delta)
    {
        // DragManager already filters by minDeltaThreshold before calling.
        var rot = Quaternion.Euler(-delta.y * sensitivity, delta.x * sensitivity, 0);
        target.ApplyDragRotation(rot);
        return true;
    }

    public void OnDragEnd(IDraggable target) { }
}
