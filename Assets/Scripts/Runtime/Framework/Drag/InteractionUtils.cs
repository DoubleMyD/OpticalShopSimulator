using UnityEngine;

/// <summary>
/// Projects a screen-space pixel delta onto the camera's local XY plane.
/// The result is in camera-local units (1 unit = 1 unit of right/up on the frustum).
/// For perspective-correct dragging, multiply by the raycast depth to scale into world space.
/// </summary>
public static class InteractionUtils
{
    /// <param name="delta">Screen-space delta in pixels (x = right, y = up).</param>
    /// <param name="cam">Camera whose frustum axes define the projection plane.</param>
    public static Vector3 ProjectToCameraSpace(Vector2 delta, Camera cam)
    {
        var right = cam.transform.right;
        var up = cam.transform.up;
        return (right * delta.x) + (up * delta.y);
    }
}
