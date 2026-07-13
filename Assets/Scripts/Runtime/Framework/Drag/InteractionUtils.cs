using UnityEngine;

public static class InteractionUtils
{
    public static Vector3 ProjectToCameraSpace(Vector3 delta, Camera cam)
    {
        // Projects the screen-space movement onto the camera's plane
        Vector3 right = cam.transform.right;
        Vector3 up = cam.transform.up;
        return (right * delta.x) + (up * delta.y);
    }
}