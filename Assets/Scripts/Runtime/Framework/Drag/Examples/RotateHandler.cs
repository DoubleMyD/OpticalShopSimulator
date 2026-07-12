using UnityEngine;

public class RotateHandler : MonoBehaviour, IDragHandler
{
    public float sensitivity = 1.0f;

    public void OnDrag(IDraggable target, Vector3 delta)
    {
        // Here we use the logic: drag x maps to rotation around local Y
        Quaternion rotation = Quaternion.Euler(0, -delta.x * sensitivity, 0);
        target.ApplyRotation(rotation);
    }

    public void OnDragStart(IDraggable target) { }
    public void OnDragEnd(IDraggable target) { }
}