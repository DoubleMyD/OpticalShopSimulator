using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Placement
{
    /// <summary>
    /// Implements area/proximity detection for items dropped or tossed into a container volume (e.g., customer desk bowls).
    /// 
    /// WHY THIS COMPONENT EXISTS:
    /// Containers like desk bowls, trash bins, and return trays feel much more intuitive when players can
    /// freely drop, toss, or direct-interact [E] items into a zone without pixel-perfect aiming.
    /// Uses non-allocating sphere queries to prevent per-frame garbage collection.
    /// </summary>
    [RequireComponent(typeof(ItemReceptacle))]
    public class AreaDropTargeter : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] private InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] private int priority = 0;
        [SerializeField] private string promptText = "Drop Item";
        [SerializeField] private string fullPromptText = "Full";
        [SerializeField] private bool useProximityDetection = false;

        [Header("Area Detection Settings")]
        [Tooltip("Center point of the spatial detection sphere. Defaults to this transform.")]
        [SerializeField] private Transform areaCenter;

        [Tooltip("Radius of the detection sphere that catches free-falling and dropped items.")]
        [SerializeField] private float detectionRadius = 0.5f;

        [Tooltip("If true, items rejected by the active filter are still physically accepted into the container, firing OnWrongItemPlaced.")]
        [SerializeField] private bool allowWrongItemPlacement = false;

        [Tooltip("Layers checked for dropped items.")]
        [SerializeField] private LayerMask detectionLayerMask = ~0;

        private ItemReceptacle m_receptacle;
        private bool m_hasDedicatedContainerInteractable;
        private readonly Collider[] m_overlapBuffer = new Collider[16];

        private bool EffectiveAllowWrongItemPlacement => !m_hasDedicatedContainerInteractable && allowWrongItemPlacement;

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public bool UseProximityDetection => !m_hasDedicatedContainerInteractable && useProximityDetection;
        public float DetectionRadius => detectionRadius;
        public Transform AreaCenter => areaCenter != null ? areaCenter : transform;

        public string InteractionPromptText
        {
            get
            {
                if (m_receptacle != null && m_receptacle.IsFull)
                    return fullPromptText;
                return promptText;
            }
        }

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
            if (areaCenter == null)
                areaCenter = transform;

            var interactables = GetComponents<IInteractable>();
            for (int i = 0; i < interactables.Length; i++)
            {
                if (!ReferenceEquals(interactables[i], this))
                {
                    m_hasDedicatedContainerInteractable = true;
                    break;
                }
            }
        }

        #region IInteractable Implementation

        public bool CanBeFocused(GameObject interactor)
        {
            if (m_hasDedicatedContainerInteractable)
                return false;

            return TryGetPlaceableHeldObject(interactor, out _, out _);
        }

        public bool CanInteract(GameObject interactor)
        {
            if (m_hasDedicatedContainerInteractable)
                return false;

            return TryGetPlaceableHeldObject(interactor, out _, out _);
        }

        public void Interact(GameObject interactor)
        {
            if (m_hasDedicatedContainerInteractable)
                return;

            if (!TryGetPlaceableHeldObject(interactor, out var pickup, out var heldObj))
                return;

            if (m_receptacle.TryPlaceItem(heldObj, -1, EffectiveAllowWrongItemPlacement))
            {
                pickup.TransferItem();
            }
        }

        public void InteractionFailed(GameObject interactor)
        {
            if (m_receptacle != null && m_receptacle.IsFull)
            {
                Debug.Log($"[AreaDropTargeter:{gameObject.name}] Interaction failed: Container is full.");
            }
        }

        private bool TryGetPlaceableHeldObject(GameObject interactor, out PickupAddon pickup, out GameObject heldObj)
        {
            pickup = null;
            heldObj = null;

            if (interactor == null || m_receptacle == null || m_receptacle.IsFull)
                return false;

            pickup = interactor.GetComponent<PickupAddon>();
            if (pickup == null || pickup.HeldItem == null)
                return false;

            heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
            if (heldObj == null)
                return false;

            var (itemId, rootObj) = ItemReceptacle.GetItemIdFromObject(heldObj);
            if (string.IsNullOrEmpty(itemId) || rootObj == null)
                return false;

            if (!EffectiveAllowWrongItemPlacement)
            {
                var filter = m_receptacle.GetFilter();
                if (filter != null && !filter.CanAcceptItem(rootObj, itemId, -1, out _))
                    return false;
            }

            return true;
        }

        #endregion

        private void Update()
        {
            CheckForDroppedItems();
        }

        /// <summary>
        /// Performs a non-allocating sphere cast to automatically capture dropped or thrown physics objects.
        /// </summary>
        private void CheckForDroppedItems()
        {
            if (m_receptacle == null || m_receptacle.IsFull) return;

            Vector3 center = AreaCenter.position;
            int count = Physics.OverlapSphereNonAlloc(center, detectionRadius, m_overlapBuffer, detectionLayerMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = m_overlapBuffer[i];
                if (col == null || col.isTrigger) continue;

                GameObject targetObj = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
                if (!targetObj.activeInHierarchy) continue;

                // Ignore items currently held in the player's hands
                if (IsObjectHeldByPlayer(targetObj)) continue;

                var (itemId, rootItemObj) = ItemReceptacle.GetItemIdFromObject(targetObj);
                if (string.IsNullOrEmpty(itemId) || rootItemObj == null) continue;

                // If the item is already tracked in this receptacle, skip it
                if (m_receptacle.Slots.Any(s => s.PlacedObject == rootItemObj)) continue;

                // Attempt to register the dropped physical object into the receptacle
                m_receptacle.TryPlaceItem(rootItemObj, -1, EffectiveAllowWrongItemPlacement);
            }
        }

        /// <summary>
        /// Verifies whether the specified object or its hierarchy is currently held by any player.
        /// </summary>
        private bool IsObjectHeldByPlayer(GameObject obj)
        {
            if (obj == null) return false;
            var pickups = FindObjectsByType<PickupAddon>();
            foreach (var pickup in pickups)
            {
                if (pickup != null && pickup.HeldItem != null)
                {
                    var heldGo = (pickup.HeldItem as MonoBehaviour)?.gameObject;
                    if (heldGo == obj || obj.transform.IsChildOf(pickup.transform))
                        return true;
                }
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 center = AreaCenter.position;
            Gizmos.DrawWireSphere(center, detectionRadius);
        }
    }
}
