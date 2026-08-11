using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIWorldSpaceDebugger : MonoBehaviour
{
    [Header("Crosshair Viewport Position")]
    [Tooltip("Set your custom coordinates (e.g., X=0.5, Y=0.315)")]
    public Vector2 crosshairViewport = new Vector2(0.5f, 0.315f);

    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        if (mainCam == null || EventSystem.current == null) return;

        // 1. Convert viewport coordinates to screen pixel coordinates
        Vector2 screenPosition = new Vector2(
            crosshairViewport.x * Screen.width,
            crosshairViewport.y * Screen.height
        );

        // 2. Create mock pointer data for the Event System
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        // 3. Raycast against everything the Event System interacts with
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        // 4. Generate the visual ray starting from the camera
        Ray cameraRay = mainCam.ScreenPointToRay(screenPosition);

        if (results.Count > 0)
        {
            RaycastResult hit = results[0];
            Vector3 hitPoint = hit.worldPosition;

            // UI Toolkit PanelRaycaster sometimes leaves worldPosition at Vector3.zero. 
            // If so, we calculate it using the hit distance along the ray.
            if (hitPoint == Vector3.zero && hit.distance > 0)
            {
                hitPoint = cameraRay.GetPoint(hit.distance);
            }

            // Draw a green line to the UI element we hit
            Debug.DrawLine(cameraRay.origin, hitPoint, Color.green);
            Debug.Log($"[UI Debug] Hit: {hit.gameObject?.name} at depth {hit.distance}");
        }
        else
        {
            // Draw a red line indicating a miss
            Debug.DrawRay(cameraRay.origin, cameraRay.direction * 50f, Color.red);
        }
    }
}