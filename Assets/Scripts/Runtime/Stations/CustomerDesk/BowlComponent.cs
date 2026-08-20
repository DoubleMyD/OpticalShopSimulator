using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>
    /// Drop zone at CustomerDeskStation. Detects dropped items via trigger, 
    /// tracks collection against ActiveRequest, fires CompletePurchase when all needed items present.
    /// </summary>
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Drop Item";
        [SerializeField] protected string fullPromptText = "Bowl Full";
        [SerializeField] protected bool useProximityDetection = true;

        [Header("Testing")]
        [Tooltip("If true, you can place items into the bowl even if there is no active NPC or if the item doesn't match the customer's request.")]
        [SerializeField] private bool allowFreePlacementForTesting = false;

        [Header("Bowl Settings")]
        [SerializeField] float bowlRadius = 0.5f;
        [SerializeField] Transform bowlCenter;
        [SerializeField] private int maxCapacity = 4;
        [Tooltip("Optional predefined slots inside the bowl. If left empty, items are placed evenly in a ring without overlapping.")]
        [SerializeField] private Transform[] itemSlots;

        private CustomerDeskStation m_deskStation;
        private CustomerRequest m_activeRequestData;
        private bool m_hasActiveRequest;
        private GameObject m_activeNPC;

        private readonly Dictionary<string, int> m_collectedItems = new();
        private readonly List<GameObject> m_physicalItemsInBowl = new(); // Tracks gameobjects to position and delete later

        public CustomerRequest ActiveRequest => m_activeRequestData;
        public bool IsBusy => m_activeNPC != null;
        public GameObject GetActiveNPC() => m_activeNPC;
        public int CollectedCount => m_collectedItems.Count;
        public bool HasCollectedItem(string itemId) => m_collectedItems.ContainsKey(itemId);


        public event System.Action<string> BowlItemAdded;
        public event System.Action CompletePurchase;
        public event System.Action<CustomerStateMachine, CustomerRequest> OnCheckInRequested;
        public event System.Action<GameObject> OnNPCActiveChanged; // fires when active NPC is set or cleared


        /// <summary>Sets the NPC currently interacting with this bowl. Must be called before items can be registered.</summary>
        public void SetActiveNPC(GameObject npc)
        {
            if (m_activeNPC != npc)
            {
                m_activeNPC = npc;
                OnNPCActiveChanged?.Invoke(npc);
            }
        }

        #region IInteractable Implementation

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        // Dynamic prompt text depending on capacity state
        public string InteractionPromptText
        {
            get
            {
                if (m_physicalItemsInBowl.Count >= maxCapacity)
                    return fullPromptText;
                return promptText;
            }
        }
        public bool UseProximityDetection => useProximityDetection;

        public bool CanBeFocused(GameObject interactor)
        {
            if (IsBusy) return true;
            // Allow focus if holding a placeable object so we can see the prompt
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem != null;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (IsBusy) return true;
            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null)
            {
                // Block interaction if bowl is full
                if (m_physicalItemsInBowl.Count >= maxCapacity) return false;
                return true;
            }
            return false;
        }

        public void Interact(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null)
            {
                GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
                if (heldObj != null && heldObj.GetComponent<ItemDataProxy>() != null)
                {
                    // Pass isDirectInteraction: true when player explicitly interacts
                    if (TryRegisterObject(heldObj, isDirectInteraction: true))
                    {
                        pickup.TransferItem();
                        return;
                    }
                }
            }

            ProcessCheckIn(interactor);
        }


        public void InteractionFailed(GameObject interactor)
        {
            if (m_physicalItemsInBowl.Count >= maxCapacity)
            {
                Debug.Log("[BowlComponent] Interaction failed: Bowl is full.");
                // Option: play error audio clip here if desired
            }
        }

        #endregion

        private void Awake()
        {
            if (bowlCenter == null) bowlCenter = transform;
            m_deskStation = GetComponentInParent<CustomerDeskStation>();
        }

        private void Update()
        {
            // Sync physical items: clean up items removed/picked up by player
            for (int i = m_physicalItemsInBowl.Count - 1; i >= 0; i--)
            {
                var itemObj = m_physicalItemsInBowl[i];
                if (itemObj == null || itemObj.transform.parent != bowlCenter)
                {
                    if (itemObj != null)
                    {
                        string itemId = GetItemIdFromObject(itemObj);
                        if (!string.IsNullOrEmpty(itemId) && m_collectedItems.ContainsKey(itemId))
                        {
                            m_collectedItems[itemId]--;
                            if (m_collectedItems[itemId] <= 0)
                                m_collectedItems.Remove(itemId);
                        }
                    }
                    m_physicalItemsInBowl.RemoveAt(i);
                }
            }

            CheckForDroppedItems();
        }

        private void CheckForDroppedItems()
        {
            Collider[] hits = new Collider[10];
            int count = Physics.OverlapSphereNonAlloc(bowlCenter.position, bowlRadius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].isTrigger) continue;
                var targetObj = hits[i].attachedRigidbody ? hits[i].attachedRigidbody.gameObject : hits[i].gameObject;
                TryRegisterObject(targetObj, isDirectInteraction: false);
            }
        }

        /// <summary>Checks if an object is currently being held by a player's PickupAddon.</summary>
        private bool IsObjectHeldByPlayer(GameObject obj)
        {
            if (obj == null) return false;
            var pickupAddons = FindObjectsByType<PickupAddon>();
            foreach (var pickup in pickupAddons)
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
            Gizmos.DrawWireSphere(bowlCenter.position, bowlRadius);
        }

        /// <summary>Try to register a dropped item against the active request. Returns true if accepted.</summary>
        private bool TryRegisterItem(string itemId)
        {
            if (!m_hasActiveRequest) return false;

            var req = m_activeRequestData;

            if (req.Type == RequestType.FrameSale)
            {
                bool isFrame = itemId == req.FrameItemId && !m_collectedItems.ContainsKey(req.FrameItemId);
                bool isLens = itemId == req.LensItemId && !m_collectedItems.ContainsKey(req.LensItemId);
                if (!isFrame && !isLens) return false;

                string matchedId = isFrame ? req.FrameItemId : req.LensItemId;
                m_collectedItems[matchedId] = 1;
                BowlItemAdded?.Invoke(matchedId);
            }
            else if (req.Type == RequestType.AccessoryPurchase)
            {
                if (itemId != req.AccessoryItemId || m_collectedItems.ContainsKey(itemId)) return false;
                m_collectedItems[itemId] = 1;
                BowlItemAdded?.Invoke(itemId);
            }
            else
            {
                return false;
            }

            CheckCompletion();
            return true;
        }

        private void CheckCompletion()
        {
            bool complete = false;
            if (m_activeRequestData.Type == RequestType.FrameSale)
                complete = m_collectedItems.ContainsKey(m_activeRequestData.FrameItemId) && m_collectedItems.ContainsKey(m_activeRequestData.LensItemId);
            else if (m_activeRequestData.Type == RequestType.AccessoryPurchase)
                complete = m_collectedItems.ContainsKey(m_activeRequestData.AccessoryItemId);

            if (complete) CompletePurchase?.Invoke();
        }

        public bool TryRegisterObject(GameObject obj, bool isDirectInteraction = false)
        {
            // Do not passively capture objects currently held in the player's hand
            if (!isDirectInteraction && IsObjectHeldByPlayer(obj))
            {
                return false;
            }

            string itemId = GetItemIdFromObject(obj);
            if (string.IsNullOrEmpty(itemId)) return false;

            bool isAlreadyInBowl = m_physicalItemsInBowl.Contains(obj);

            if (allowFreePlacementForTesting)
            {
                if (!isAlreadyInBowl)
                {
                    if (m_physicalItemsInBowl.Count >= maxCapacity) return false;
                    m_collectedItems[itemId] = m_collectedItems.GetValueOrDefault(itemId) + 1;
                    PlaceObjectInBowl(obj);
                }
                return true;
            }

            if (m_activeNPC == null)
            {
                Debug.Log($"[BowlComponent] Rejected {obj.name}: No active NPC at the desk. Enable 'allowFreePlacementForTesting' to bypass.");
                return false;
            }

            if (TryRegisterItem(itemId))
            {
                if (!isAlreadyInBowl)
                {
                    if (m_physicalItemsInBowl.Count >= maxCapacity) return false;
                    PlaceObjectInBowl(obj);
                }
                return true;
            }

            Debug.Log($"[BowlComponent] Rejected {obj.name}: Item ID {itemId} does not match the active customer request.");
            return false;
        }


        private void PlaceObjectInBowl(GameObject obj)
        {
            m_physicalItemsInBowl.Add(obj);
            int index = m_physicalItemsInBowl.Count - 1;

            obj.transform.SetParent(bowlCenter);

            if (itemSlots != null && itemSlots.Length > 0)
            {
                Transform slot = itemSlots[index % itemSlots.Length];
                obj.transform.position = slot.position;
                obj.transform.rotation = slot.rotation;
            }
            else
            {
                // Non-overlapping ring layout around bowlCenter
                float radiusOffset = bowlRadius * 0.4f;
                float angle = (360f / Mathf.Max(1, maxCapacity)) * index;
                Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * radiusOffset;

                obj.transform.position = bowlCenter.position + offset;
                obj.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            }

            if (obj.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Keep colliders enabled so player can interact with and pick up items from the bowl
            var colliders = obj.GetComponentsInChildren<Collider>();
            foreach (var col in colliders) col.enabled = true;
        }

        /// <summary>Clear active request and tracking data. Preserves physical leftover items in bowl.</summary>
        public void ClearRequest()
        {
            m_hasActiveRequest = false;
            m_activeRequestData = default;
            m_collectedItems.Clear();

            GameObject previousNPC = m_activeNPC;
            m_activeNPC = null;
            if (previousNPC != null) OnNPCActiveChanged?.Invoke(null);
        }

        /// <summary>Set the active request without clearing collected items.</summary>
        public void SetActiveRequest(CustomerRequest request)
        {
            m_activeRequestData = request;
            m_hasActiveRequest = true;
            m_collectedItems.Clear();
        }

        /// <summary>Process auto-purchase when all items are collected.</summary>
        public bool ProcessAutoComplete()
        {
            if (!m_hasActiveRequest || m_deskStation == null) return false;

            var req = m_activeRequestData;
            bool handled = false;

            switch (req.Type)
            {
                case RequestType.FrameSale:
                    if (InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.TryStockShelf(req.FrameItemId);
                        InventoryManager.Instance.TryStockShelf(req.LensItemId);
                    }
                    if (EconomyManager.Instance != null)
                    {
                        float total = EconomyManager.Instance.GetSalePrice(req.FrameItemId)
                                    + EconomyManager.Instance.GetSalePrice(req.LensItemId);
                        ItemCategory cat = GetCategory(req.FrameItemId);
                        EconomyManager.Instance.AddMoney(total, cat, req.FrameItemId);
                    }
                    handled = true;
                    break;

                case RequestType.AccessoryPurchase:
                    if (InventoryManager.Instance != null)
                        InventoryManager.Instance.TryStockShelf(req.AccessoryItemId);

                    if (EconomyManager.Instance != null)
                    {
                        float price = EconomyManager.Instance.GetSalePrice(req.AccessoryItemId);
                        ItemCategory cat = GetCategory(req.AccessoryItemId);
                        EconomyManager.Instance.AddMoney(price, cat, req.AccessoryItemId);
                    }
                    handled = true;
                    break;
            }

            if (handled)
            {
                // Only destroy physical items when purchase completes successfully
                foreach (var obj in m_physicalItemsInBowl)
                {
                    if (obj != null) Destroy(obj);
                }
                m_physicalItemsInBowl.Clear();

                m_deskStation.CompleteInteraction(true);
            }

            return handled;
        }

        /// <summary>Called when player clicks "Check Items" on the desk. Routes NPC based on request type.</summary>
        public bool ProcessCheckIn(GameObject npcObj)
        {
            if (!m_hasActiveRequest || m_activeNPC != null && m_activeNPC != npcObj) return false;

            if (m_activeNPC == null)
            {
                m_activeNPC = npcObj;
                OnNPCActiveChanged?.Invoke(npcObj);
            }

            var req = m_activeRequestData;
            if (req.Type == RequestType.RepairJob || req.Type == RequestType.EyeExam)
            {
                var fsm = npcObj.GetComponent<CustomerStateMachine>();
                OnCheckInRequested?.Invoke(fsm, req);
                return true;
            }

            return false;
        }

        private ItemCategory GetCategory(string itemId)
        {
            var entry = EconomyManager.Instance?.GetCatalogEntry(itemId);
            return entry?.category ?? ItemCategory.Other;
        }

        private string GetItemIdFromObject(GameObject obj)
        {
            var tag = obj.GetComponentInChildren<ItemDataProxy>();
            if (tag != null && !string.IsNullOrEmpty(tag.ItemId)) return tag.ItemId;
            return null;
        }
    }
}