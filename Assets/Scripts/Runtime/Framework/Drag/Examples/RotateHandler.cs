using UnityEngine;

public class RotateHandler : MonoBehaviour, IDragHandler
{
    [Header("Rotation Settings")]
    [SerializeField] private float sensitivity = 1.0f;
    [SerializeField] private Space rotationSpace = Space.Self;

    [Tooltip("Check the axes that should be affected by the drag.")]
    [SerializeField] private bool rotateX = true;
    [SerializeField] private bool rotateY = true;
    [SerializeField] private bool rotateZ = false;

    public void OnDragStart(IDraggable target) { }

    public bool OnDrag(IDraggable target, Vector3 delta)
    {
        // Calculate rotation based on delta
        float rotX = rotateX ? -delta.y * sensitivity : 0;
        float rotY = rotateY ? delta.x * sensitivity : 0;
        float rotZ = rotateZ ? delta.x * sensitivity : 0; // Or delta.y, depending on your needs

        var rotation = Quaternion.Euler(rotX, rotY, rotZ);

        // Apply rotation in the desired space
        if (rotationSpace == Space.Self)
            target.ApplyDragRotation(rotation);
        else
            target.ApplyDragRotation(rotation * ((MonoBehaviour)target).transform.rotation); // Simplified example

        return true;
    }

    public void OnDragEnd(IDraggable target) { }
}
