using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.UIElements;

public class UIWorldSpaceCrosshairInteractor : MonoBehaviour
{
    [Header("Crosshair Viewport Position")]
    [InspectorDescription("Used to take the ViewportCrosshairPosition. Leave it empty for using this component crosshairViewport property")]
    [SerializeField] private InteractionAddon m_interactionAddon;
    public Vector2 crosshairViewport = new Vector2(0.5f, 0.315f);

    [Header("Events")]
    [SerializeField] private GameEvent onPrimaryActionPressed;

    [Header("Raycast Settings")]
    public float interactionDistance = InteractionAddon.CanonicalRaycastDistance;
    [Tooltip("Set this to the specific Layer your UI is on (e.g., 'UI')")]
    public LayerMask uiLayerMask;

    private Camera mainCam;
    private VisualElement lastHoveredElement = null;
    private IPanel currentPanel = null;
    private VisualElement currentPickedElement = null;

    private Vector2 currentCrosshairViewport;

    void Start()
    {
        mainCam = Camera.main;
        if (m_interactionAddon != null)
        {
            currentCrosshairViewport = m_interactionAddon.ViewportCrosshairPosition;
        }
        else
        {
            currentCrosshairViewport = crosshairViewport;
        }
    }

    private void OnEnable()
    {
        onPrimaryActionPressed.RegisterListener(InteractWithUI);
    }

    private void OnDisable()
    {
        onPrimaryActionPressed.UnregisterListener(InteractWithUI);
    }

    void Update()
    {
        if (mainCam == null) return;

        // 1. Shoot ray from the custom crosshair viewport position
        Ray ray = mainCam.ViewportPointToRay(new Vector3(currentCrosshairViewport.x, currentCrosshairViewport.y, 0f));
        currentPickedElement = null;

        // 2. QueryTriggerInteraction.Collide is required to hit UI Toolkit's Trigger colliders
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, uiLayerMask, QueryTriggerInteraction.Collide))
        {
            UIDocument uiDoc = hit.collider.GetComponentInParent<UIDocument>();
            if (uiDoc != null && uiDoc.rootVisualElement != null && uiDoc.gameObject.activeInHierarchy)
            {
                currentPanel = uiDoc.rootVisualElement.panel;

                // Convert 3D world hit point to 2D Panel Space
                Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(currentPanel, hit.point, mainCam);
                currentPickedElement = currentPanel.Pick(panelPosition);
            }
        }
        else
        {
            currentPanel = null;
        }

        // 3. Handle Hover States (PointerEnter & PointerLeave)
        if (currentPickedElement != lastHoveredElement)
        {
            if (lastHoveredElement != null)
            {
                using (var e = PointerLeaveEvent.GetPooled())
                {
                    e.target = lastHoveredElement;
                    lastHoveredElement.SendEvent(e);
                }
            }

            if (currentPickedElement != null)
            {
                using (var e = PointerEnterEvent.GetPooled())
                {
                    e.target = currentPickedElement;
                    currentPickedElement.SendEvent(e);
                }
            }
            lastHoveredElement = currentPickedElement;
        }
    }

    /// <summary>
    /// Call this method from your Input Handler when the primary action button is pressed.
    /// </summary>
    public void InteractWithUI()
    {
        if (currentPickedElement != null)
        {
            // Send PointerDown & PointerUp events for visual button pressing (e.g., the :active USS pseudo-class)
            using (var downEvent = PointerDownEvent.GetPooled())
            {
                downEvent.target = currentPickedElement;
                currentPickedElement.SendEvent(downEvent);
            }

            using (var upEvent = PointerUpEvent.GetPooled())
            {
                upEvent.target = currentPickedElement;
                currentPickedElement.SendEvent(upEvent);
            }

            // Send the actual ClickEvent to trigger logic
            using (var clickEvent = ClickEvent.GetPooled())
            {
                clickEvent.target = currentPickedElement;
                currentPickedElement.SendEvent(clickEvent);
            }

            Debug.Log($"<color=cyan>[UI Interactor]</color> Custom Click fired at {currentPickedElement.name}");
        }
    }
}