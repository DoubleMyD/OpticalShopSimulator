using UnityEngine;
using UnityEngine.UIElements;

public class UIWorldSpaceDebugger : MonoBehaviour
{
    [Header("Raycast Settings")]
    [Tooltip("How far the player can interact with the world UI")]
    public float interactionDistance = 10f;
    [Tooltip("Make sure this includes the layer your UI object is on!")]
    public LayerMask uiLayerMask = ~0;

    private Camera mainCam;
    private VisualElement lastPickedElement = null;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        if (mainCam == null) return;

        // Shoot a ray directly from the exact center of the screen (0.5, 0.5)
        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        VisualElement currentPickedElement = null;
        string documentName = "";

        // The critical QueryTriggerInteraction.Collide allows us to hit the UI Toolkit's Trigger colliders
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, uiLayerMask, QueryTriggerInteraction.Collide))
        {
            UIDocument uiDoc = hit.collider.GetComponentInParent<UIDocument>();

            if (uiDoc != null && uiDoc.rootVisualElement != null && uiDoc.gameObject.activeInHierarchy)
            {
                IPanel panel = uiDoc.rootVisualElement.panel;
                documentName = uiDoc.gameObject.name;

                // Convert 3D world hit point into 2D Panel Space
                Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(panel, hit.point, mainCam);
                currentPickedElement = panel.Pick(panelPosition);
            }
        }

        // --- Log State Changes ---
        if (currentPickedElement != lastPickedElement)
        {
            if (currentPickedElement != null)
            {
                Debug.Log($"<color=#55FF55>[UI Hover Start]</color> Doc: '{documentName}' | Element: '{currentPickedElement.name}' | Type: {currentPickedElement.GetType().Name}");
            }
            else if (lastPickedElement != null)
            {
                Debug.Log("<color=#FF5555>[UI Hover Exit]</color> Crosshair moved off UI element.");
            }

            lastPickedElement = currentPickedElement;
        }
    }
}