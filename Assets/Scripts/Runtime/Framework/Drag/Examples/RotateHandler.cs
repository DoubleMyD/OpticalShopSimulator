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

    [Header("Range Mapping")]
    [SerializeField] private bool useRangeMapping = false;

    [Tooltip("The minimum and maximum accumulated drag input. E.g., -500 to 500")]
    [SerializeField] private Vector2 inputDragRange = new Vector2(-500f, 500f);

    [Tooltip("The rotation Euler angles mapped to the minimum input drag.")]
    [SerializeField] private Vector3 outputRotationMin = new Vector3(-45f, -90f, 0f);

    [Tooltip("The rotation Euler angles mapped to the maximum input drag.")]
    [SerializeField] private Vector3 outputRotationMax = new Vector3(45f, 90f, 0f);

    // State tracking for range mapping
    private Vector2 accumulatedDrag;
    private Vector3 currentMappedRotation;

    public void OnDragStart(IDraggable target)
    {
        // Optional: Uncomment the lines below if you want the object to snap back 
        // to its original mapping center every time a new drag starts.
        // accumulatedDrag = Vector2.zero;
        // currentMappedRotation = Vector3.zero;
    }

    public bool OnDrag(IDraggable target, Vector3 delta)
    {
        Quaternion rotationToApply = Quaternion.identity;

        if (useRangeMapping)
        {
            // 1. Accumulate input (multiplied by sensitivity for speed control)
            accumulatedDrag += (Vector2)delta * sensitivity;

            // 2. Clamp input so it doesn't exceed the mapped ranges
            accumulatedDrag.x = Mathf.Clamp(accumulatedDrag.x, inputDragRange.x, inputDragRange.y);
            accumulatedDrag.y = Mathf.Clamp(accumulatedDrag.y, inputDragRange.x, inputDragRange.y);

            // 3. Map accumulated drag to the target absolute rotation
            // Note: delta.y maps to X-axis rotation, delta.x maps to Y and Z-axis rotation
            float targetRotX = rotateX ? MapValue(accumulatedDrag.y, inputDragRange.x, inputDragRange.y, outputRotationMin.x, outputRotationMax.x) : 0f;
            float targetRotY = rotateY ? MapValue(accumulatedDrag.x, inputDragRange.x, inputDragRange.y, outputRotationMin.y, outputRotationMax.y) : 0f;
            float targetRotZ = rotateZ ? MapValue(accumulatedDrag.x, inputDragRange.x, inputDragRange.y, outputRotationMin.z, outputRotationMax.z) : 0f;

            // 4. Calculate the frame-specific difference to pass to your interface
            float diffX = targetRotX - currentMappedRotation.x;
            float diffY = targetRotY - currentMappedRotation.y;
            float diffZ = targetRotZ - currentMappedRotation.z;

            // Update tracked rotation for the next frame
            currentMappedRotation = new Vector3(targetRotX, targetRotY, targetRotZ);

            // Construct this frame's delta rotation
            rotationToApply = Quaternion.Euler(diffX, diffY, diffZ);
        }
        else
        {
            // Original free-rotation logic
            float rotX = rotateX ? -delta.y * sensitivity : 0;
            float rotY = rotateY ? delta.x * sensitivity : 0;
            float rotZ = rotateZ ? delta.x * sensitivity : 0;

            rotationToApply = Quaternion.Euler(rotX, rotY, rotZ);
        }

        // Apply rotation in the desired space
        if (rotationSpace == Space.Self)
            target.ApplyDragRotation(rotationToApply);
        else
            target.ApplyDragRotation(rotationToApply * ((MonoBehaviour)target).transform.rotation);

        return true;
    }

    public void OnDragEnd(IDraggable target) { }

    /// <summary>
    /// Maps a value from one range to another.
    /// </summary>
    private float MapValue(float value, float inMin, float inMax, float outMin, float outMax)
    {
        // InverseLerp gets a normalized float (0.0 to 1.0) based on where 'value' sits between inMin and inMax
        float t = Mathf.InverseLerp(inMin, inMax, value);

        // Lerp maps that 0.0-1.0 float to your target rotation range
        return Mathf.Lerp(outMin, outMax, t);
    }
}