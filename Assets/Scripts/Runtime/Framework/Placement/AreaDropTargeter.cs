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
        [SerializeField] private bool useProximityDetection = true;

        [Header("Area Detection Settings")]
        [Tooltip("Center point of the spatial detection sphere. Defaults to this transform.")]
        [SerializeField] private Transform areaCenter;

        [Tooltip("Radius of the detection sphere that catches free-falling and dropped items.")]
        [SerializeField] private float detectionRadius = 0.5f;

        [Tooltip("If true, items rejected by the active filter are still physically accepted into the container, firing OnWrongItemPlaced.")]
        [SerializeField] private bool allowWrongItemPlacement = true;

        [Tooltip("Layers checked for dropped items.")]
        [SerializeField] private LayerMask detectionLayerMask = ~0;

        private ItemReceptacle m_receptacle;
        private readonly Collider[] m_overlapBuffer = new Collider[16];

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public bool UseProximityDetection => useProximityDetection;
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
        }

        #region IInteractable Implementation

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem != null;
        }

        public bool CanInteract(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem != null && m_receptacle != null && !m_receptacle.IsFull;
        }

        public void Interact(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup == null || pickup.HeldItem == null) return;

            GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
            if (heldObj == null) return;

            pickup.TransferItem();
            m_receptacle.TryPlaceItem(heldObj, -1, allowWrongItemPlacement);
        }

        public void InteractionFailed(GameObject interactor)
        {
            if (m_receptacle != null && m_receptacle.IsFull)
            {
                Debug.Log($"[AreaDropTargeter:{gameObject.name}] Interaction failed: Container is full.");
            }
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
                m_receptacle.TryPlaceItem(rootItemObj, -1, allowWrongItemPlacement);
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
