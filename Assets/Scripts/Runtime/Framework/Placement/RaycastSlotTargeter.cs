using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Placement
{
    /// <summary>
    /// Implements precise raycast targeting and ghost-preview projection onto receptacle slots.
    /// 
    /// WHY THIS COMPONENT EXISTS:
    /// Displays, shelves, and machine sockets require high precision so players know exactly which slot
    /// an item will snap to. By casting a ray from the camera crosshair to the shelf surface collider,
    /// this component finds the closest vacant slot and displays a holographic ghost preview before placement.
    /// </summary>
    [RequireComponent(typeof(ItemReceptacle))]
    public class RaycastSlotTargeter : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] private InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] private int priority = 1;
        [SerializeField] private string interactionPromptText = "Place Item";
        [SerializeField] private bool useProximityDetection = false;

        [Header("Targeting & Preview")]
        [Tooltip("The collider of the furniture surface that receives the placement raycast.")]
        [SerializeField] private Collider surfaceCollider;

        [Tooltip("Ghost preview prefab rendered at the targeted slot.")]
        [SerializeField] private GameObject previewPrefab;

        [Tooltip("Maximum raycast distance for targeting slots.")]
        [SerializeField] private float maxRaycastDistance = InteractionAddon.CanonicalRaycastDistance;

        [Tooltip("Viewport point for the crosshair raycast (0.5, 0.4 tilts slightly down for tabletop accuracy).")]
        [SerializeField] private Vector2 viewportRaycastPoint = new Vector2(0.5f, 0.4f);

        private ItemReceptacle m_receptacle;
        private DeliveryBoxUnboxProvider m_unboxProvider;
        private GameObject m_currentPreview;
        private int m_currentTargetSlotIndex = -1;
        private Camera m_mainCam;

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => interactionPromptText;
        public bool UseProximityDetection => useProximityDetection;
        public float MaxRaycastDistance => maxRaycastDistance;
        public int CurrentTargetSlotIndex => m_currentTargetSlotIndex;

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
            m_unboxProvider = GetComponent<DeliveryBoxUnboxProvider>();
            m_mainCam = Camera.main;

            if (surfaceCollider == null)
                surfaceCollider = GetComponentInChildren<Collider>();
        }

        private void Start()
        {
            if (previewPrefab != null)
            {
                m_currentPreview = Instantiate(previewPrefab, transform);
                m_currentPreview.SetActive(false);
            }
        }

        #region Helper Checks

        private bool IsHoldingDeliveryBox(PickupAddon pickup)
        {
            return m_unboxProvider != null && m_unboxProvider.IsHoldingDeliveryBox(pickup);
        }

        private bool IsHoldingValidItem(PickupAddon pickup)
        {
            if (pickup == null || pickup.HeldItem == null) return false;
            GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
            if (heldObj == null) return false;

            var (itemId, _) = ItemReceptacle.GetItemIdFromObject(heldObj);
            return !string.IsNullOrEmpty(itemId);
        }

        #endregion

        #region IInteractable Implementation

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return IsHoldingDeliveryBox(pickup) || IsHoldingValidItem(pickup);
        }

        public bool CanInteract(GameObject interactor)
        {
            if (m_currentTargetSlotIndex == -1) return false;

            var slot = m_receptacle.GetSlot(m_currentTargetSlotIndex);
            if (slot == null || slot.IsOccupied) return false;

            var pickup = interactor.GetComponent<PickupAddon>();
            if (IsHoldingDeliveryBox(pickup))
            {
                return m_unboxProvider != null && m_unboxProvider.HasSelectedBoxItem();
            }

            return IsHoldingValidItem(pickup);
        }

        public void Interact(GameObject interactor)
        {
            if (m_currentTargetSlotIndex == -1) return;

            var slot = m_receptacle.GetSlot(m_currentTargetSlotIndex);
            if (slot == null || slot.IsOccupied) return;

            var pickup = interactor.GetComponent<PickupAddon>();

            if (IsHoldingDeliveryBox(pickup))
            {
                if (m_unboxProvider != null && m_unboxProvider.TryUnboxToSlot(m_currentTargetSlotIndex))
                {
                    HidePreview();
                }
            }
            else if (IsHoldingValidItem(pickup))
            {
                GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
                if (heldObj != null)
                {
                    pickup.TransferItem();
                    m_receptacle.TryPlaceItem(heldObj, m_currentTargetSlotIndex);
                    HidePreview();
                }
            }
        }

        public void InteractionFailed(GameObject interactor)
        {
        }

        #endregion

        private void Update()
        {
            if (m_mainCam == null)
                m_mainCam = Camera.main;

            if (m_mainCam == null || surfaceCollider == null) return;

            var pickup = FindAnyObjectByType<PickupAddon>();
            bool hasBox = IsHoldingDeliveryBox(pickup);
            bool hasItem = IsHoldingValidItem(pickup);

            if (!hasBox && !hasItem)
            {
                HidePreview();
                return;
            }

            // If holding a delivery box, ensure an item is selected in the unboxing UI
            if (hasBox && (m_unboxProvider == null || !m_unboxProvider.HasSelectedBoxItem()))
            {
                HidePreview();
                return;
            }

            // If the player is focusing on a placed item (e.g. to pick it up), hide the ghost placement preview
            var interactionAddon = pickup != null ? pickup.GetComponent<InteractionAddon>() : null;
            if (interactionAddon != null && interactionAddon.CurrentFocusedInteractable is PickableObject)
            {
                HidePreview();
                return;
            }

            // Cast ray against the surface collider to determine slot proximity
            Ray ray = m_mainCam.ViewportPointToRay(new Vector3(viewportRaycastPoint.x, viewportRaycastPoint.y, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (hit.collider == surfaceCollider)
                {
                    UpdatePreview(hit.point);
                    return;
                }
            }

            HidePreview();
        }

        /// <summary>
        /// Finds the nearest vacant slot to the raycast hit point and moves the ghost preview to it.
        /// </summary>
        private void UpdatePreview(Vector3 hitPoint)
        {
            float minDistance = float.MaxValue;
            int nearestIndex = -1;

            var slots = m_receptacle.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsOccupied) continue;

                Transform anchor = slots[i].SlotAnchor != null ? slots[i].SlotAnchor : transform;
                float dist = Vector3.Distance(anchor.position, hitPoint);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestIndex = i;
                }
            }

            m_currentTargetSlotIndex = nearestIndex;

            if (nearestIndex != -1 && m_currentPreview != null)
            {
                var targetSlot = slots[nearestIndex];
                Transform anchor = targetSlot.SlotAnchor != null ? targetSlot.SlotAnchor : transform;

                m_currentPreview.SetActive(true);
                m_currentPreview.transform.position = anchor.position;
                m_currentPreview.transform.rotation = anchor.rotation;
            }
            else
            {
                HidePreview();
            }
        }

        private void HidePreview()
        {
            m_currentTargetSlotIndex = -1;
            if (m_currentPreview != null)
            {
                m_currentPreview.SetActive(false);
            }
        }
    }
}
