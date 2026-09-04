using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>
    /// Drop zone at CustomerDeskStation. Composes ItemReceptacle, AreaDropTargeter, and CustomerRequestFilter
    /// to validate dropped/placed items against the active customer request and trigger purchase completion.
    /// 
    /// WHY THIS IS REFACTORED:
    /// BowlComponent previously mixed customer queue logic, transaction completion, overlap sphere physics,
    /// and radial transform mathematics in one 500-line script. By delegating placement physics to
    /// ItemReceptacle and AreaDropTargeter, BowlComponent focuses purely on desk checkout flow.
    /// </summary>
    [RequireComponent(typeof(ItemReceptacle))]
    [RequireComponent(typeof(AreaDropTargeter))]
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        private const string ASSEMBLED_GLASSES_ID = "glasses_assembled";
        private const float PERFECT_FIT_MULTIPLIER = 1.5f;
        private const float BASE_SALE_XP = 10f;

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
        [SerializeField] private Transform bowlCenter;

        [Header("Sounds")]
        [SerializeField] private SoundDef correctItemSound;
        [SerializeField] private SoundDef wrongItemSound;
        [Header("Sound Source")]
        [SerializeField] private Transform soundSource;

        private CustomerDeskStation m_deskStation;
        private ItemReceptacle m_receptacle;
        private AreaDropTargeter m_dropTargeter;
        private readonly CustomerRequestFilter m_requestFilter = new();
        private readonly Dictionary<string, int> m_collectedItems = new();

        private CustomerRequest m_activeRequestData;
        private bool m_hasActiveRequest;
        private GameObject m_activeNPC;
        private bool m_wasSatisfied;
        private int m_purchaseInProgress;
        private bool m_processingPurchase;

        public bool WasLastCustomerSatisfied => m_wasSatisfied;
        public CustomerRequest ActiveRequest => m_activeRequestData;
        public bool IsBusy => m_activeNPC != null;
        public bool IsFull => m_receptacle != null && m_receptacle.IsFull;
        public int CollectedCount => m_collectedItems.Count;
        public ItemReceptacle Receptacle => m_receptacle;

        public event System.Action<string> BowlItemAdded;
        public event System.Action CompletePurchase;
        public event System.Action<CustomerStateMachine, CustomerRequest> OnCheckInRequested;
        public event System.Action<GameObject> OnNPCActiveChanged;
        public event System.Action<GameObject, string> OnWrongItemPlaced;

        private void Awake()
        {
            InitializeComponents();
            ConfigureFilters();
            WireEvents();
        }

        private void OnDestroy() => UnwireEvents();

        private void InitializeComponents()
        {
            if (bowlCenter == null) bowlCenter = transform;
            if (soundSource == null) soundSource = transform;
            m_deskStation = GetComponentInParent<CustomerDeskStation>();
            m_receptacle = GetComponent<ItemReceptacle>();
            m_dropTargeter = GetComponent<AreaDropTargeter>();
        }

        private void ConfigureFilters()
        {
            if (allowFreePlacementForTesting)
                m_receptacle.SetFilter(new OpenPlacementFilter());
            else
                m_receptacle.SetFilter(m_requestFilter);
        }

        private void WireEvents()
        {
            m_receptacle.OnItemPlaced += HandleItemPlaced;
            m_receptacle.OnItemRemoved += HandleItemRemoved;
            m_receptacle.OnWrongItemPlaced += HandleWrongItemPlaced;
        }

        private void UnwireEvents()
        {
            if (m_receptacle != null)
            {
                m_receptacle.OnItemPlaced -= HandleItemPlaced;
                m_receptacle.OnItemRemoved -= HandleItemRemoved;
                m_receptacle.OnWrongItemPlaced -= HandleWrongItemPlaced;
            }
        }

        /// <summary>Sets the NPC currently interacting with this bowl. Must be called before items can be registered.</summary>
        public void SetActiveNPC(GameObject npc)
        {
            if (m_activeNPC == npc) return;
            m_activeNPC = npc;
            OnNPCActiveChanged?.Invoke(npc);
        }

        public GameObject GetActiveNPC() => m_activeNPC;
        public bool HasCollectedItem(string itemId) => m_collectedItems.ContainsKey(itemId);

        /// <summary>Set the active request. Collected items are cleared.</summary>
        public void SetActiveRequest(CustomerRequest request)
        {
            // Guard: don't repopulate m_collectedItems while ProcessAutoComplete may be mid-stream.
            // Prevents re-entrant CheckCompletion from finding phantom items.
            if (m_purchaseInProgress > 0 || m_processingPurchase) return;

            m_activeRequestData = request;
            m_hasActiveRequest = true;
            m_collectedItems.Clear();

            if (!allowFreePlacementForTesting)
            {
                m_requestFilter.SetActiveRequest(request);
                m_receptacle.SetFilter(m_requestFilter);
            }

            ScanExistingItems();
            // Check if pre-placed items already satisfy the request.
            CheckCompletion();
        }

        /// <summary>
        /// Scan existing bowl slots and count items that match the new request.
        /// </summary>
        private void ScanExistingItems()
        {
            foreach (var slot in m_receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;


                m_collectedItems[slot.ItemId] = m_collectedItems.GetValueOrDefault(slot.ItemId) + 1;
                if (!allowFreePlacementForTesting)
                    m_requestFilter.MarkItemCollected(slot.ItemId);
            }
        }



        /// <summary>Clear active request and tracking data. Preserves physical leftover items in bowl.</summary>
        public void ClearRequest()
        {
            m_hasActiveRequest = false;
            m_activeRequestData = default;
            m_collectedItems.Clear();
            m_requestFilter.ClearRequest();

            GameObject previousNPC = m_activeNPC;
            m_activeNPC = null;
            if (previousNPC != null) OnNPCActiveChanged?.Invoke(null);
        }

        /// <summary>Clear satisfaction flag after station reads it. Must be called on customer departure.</summary>
        public void ClearSatisfactionFlag() => m_wasSatisfied = false;

        private void HandleItemPlaced(ItemSlot slot, GameObject itemObj)
        {
            string itemId = slot.ItemId;
            if (string.IsNullOrEmpty(itemId)) return;

            m_collectedItems[itemId] = m_collectedItems.GetValueOrDefault(itemId) + 1;
            m_requestFilter.MarkItemCollected(itemId);
            BowlItemAdded?.Invoke(itemId);
            CheckCompletion();
            CoreDirector.RequestAudio(correctItemSound).WithPosition(soundSource.position).Play();
        }

        private void HandleItemRemoved(ItemSlot slot, GameObject itemObj)
        {
            string itemId = slot.ItemId;
            if (string.IsNullOrEmpty(itemId) || !m_collectedItems.ContainsKey(itemId)) return;

            m_collectedItems[itemId]--;
            if (m_collectedItems[itemId] <= 0)
            {
                m_collectedItems.Remove(itemId);
                m_requestFilter.UnmarkItemCollected(itemId);
            }
        }

        private void HandleWrongItemPlaced(GameObject itemObj, string itemId, string reason)
        {
            Debug.LogWarning($"[BowlComponent] Wrong item placed: {itemId} on {itemObj.name}. Reason: {reason}");
            OnWrongItemPlaced?.Invoke(itemObj, itemId);
            CoreDirector.RequestAudio(wrongItemSound).WithPosition(soundSource.position).Play();
        }

        private void CheckCompletion()
        {
            if (!m_hasActiveRequest || m_processingPurchase) return;

            bool complete = m_activeRequestData.Type switch
            {
                RequestType.FrameSale => HasCompleteFrameSaleItems(),
                RequestType.AccessoryPurchase => m_collectedItems.ContainsKey(m_activeRequestData.AccessoryItemId),
                _ => false
            };

            if (complete) CompletePurchase?.Invoke();
        }

        private bool HasCompleteFrameSaleItems()
        {
            string expectedGlassesId = $"glasses_{m_activeRequestData.FrameItemId}_{m_activeRequestData.LensItemId}";
            bool hasAssembledGlasses = m_collectedItems.ContainsKey(expectedGlassesId) || m_collectedItems.ContainsKey(ASSEMBLED_GLASSES_ID);
            bool hasSeparateRawItems = m_collectedItems.ContainsKey(m_activeRequestData.FrameItemId) &&
                                       m_collectedItems.ContainsKey(m_activeRequestData.LensItemId);
            return hasAssembledGlasses || hasSeparateRawItems;
        }

        /// <summary>Processes auto-purchase when all items are collected.</summary>
        public bool ProcessAutoComplete()
        {
            // Guard: prevent concurrent purchase processing from nested events (SetActiveRequest repopulating m_collectedItems during CompletePurchase event)
            if (m_purchaseInProgress > 0 || m_processingPurchase) return false;
            m_purchaseInProgress = 1;
            m_processingPurchase = true;

            if (m_deskStation == null)
                m_deskStation = GetComponentInParent<CustomerDeskStation>();

            if (!m_hasActiveRequest || m_deskStation == null)
            {
                Debug.LogWarning($"[BowlComponent.ProcessAutoComplete] Aborted: hasActiveRequest={m_hasActiveRequest}, deskStation={m_deskStation != null}");
                return false;
            }

            var req = m_activeRequestData;
            bool handled = false;

            switch (req.Type)
            {
                case RequestType.FrameSale:
                    // 1. Check if an assembled GlassesItem is present in the receptacle
                    GlassesItem placedGlasses = null;
                    foreach (var slot in m_receptacle.Slots)
                    {
                        if (slot.IsOccupied && slot.PlacedObject != null)
                        {
                            var glasses = slot.PlacedObject.GetComponentInChildren<GlassesItem>();
                            if (glasses != null)
                            {
                                placedGlasses = glasses;
                                break;
                            }
                        }
                    }

                    float totalRevenue = 0f;
                    float repXpGain = 10f; // Base XP for successful sale (GDD Section 3)

                    if (placedGlasses != null)
                    {
                        // Assembled Glasses path (GDD Section 7 & 3)
                        totalRevenue = placedGlasses.Data.CalculatedRetailPrice;
                        if (totalRevenue <= 0f && EconomyManager.Instance != null)
                        {
                            float framePrice = EconomyManager.Instance.GetSalePrice(req.FrameItemId);
                            float lensPrice = EconomyManager.Instance.GetSalePrice(req.LensItemId);
                            float mult = placedGlasses.Data.IsPerfectFit ? 1.5f : 1.0f;
                            totalRevenue = (framePrice + lensPrice) * mult;
                        }

                        if (placedGlasses.Data.IsPerfectFit)
                        {
                            repXpGain *= 1.5f; // GDD Section 7 & 3: 1.5x XP multiplier for Perfect Fit
                            Debug.Log("[BowlComponent] Perfect Fit applied: 1.5x sale price & XP bonus!");
                        }
                    }
                    else
                    {
                        // Raw items fallback path
                        if (InventoryManager.Instance != null)
                        {
                            InventoryManager.Instance.ConsumeFromShelf(req.FrameItemId);
                            InventoryManager.Instance.ConsumeFromShelf(req.LensItemId);
                        }
                        if (EconomyManager.Instance != null)
                        {
                            totalRevenue = EconomyManager.Instance.GetSalePrice(req.FrameItemId)
                                         + EconomyManager.Instance.GetSalePrice(req.LensItemId);
                        }
                    }

                    if (EconomyManager.Instance != null)
                    {
                        ItemCategory cat = GetCategory(req.FrameItemId);
                        EconomyManager.Instance.AddMoney(totalRevenue, cat, req.FrameItemId);
                        EconomyManager.Instance.AddReputationXP(repXpGain);
                    }
                    handled = true;
                    break;

                case RequestType.AccessoryPurchase:
                    if (InventoryManager.Instance != null)
                        InventoryManager.Instance.ConsumeFromShelf(req.AccessoryItemId);

                    if (EconomyManager.Instance != null)
                    {
                        float price = EconomyManager.Instance.GetSalePrice(req.AccessoryItemId);
                        ItemCategory cat = GetCategory(req.AccessoryItemId);
                        EconomyManager.Instance.AddMoney(price, cat, req.AccessoryItemId);
                        EconomyManager.Instance.AddReputationXP(10f); // GDD Section 3: Successful sale +10 XP
                    }
                    handled = true;
                    break;
            }

            if (handled)
            {
                Debug.Log($"[BowlComponent.ProcessAutoComplete] Purchase completed for request type: {req.Type}. Completing station interaction.");

                // Track satisfaction for departure sound
                m_wasSatisfied = true;

                // Collect IDs of items that were actually consumed by this purchase, respecting quantity counts
                var consumeCounts = new Dictionary<string, int>();
                switch (req.Type)
                {
                    case RequestType.FrameSale:
                        string assembledId = $"glasses_{req.FrameItemId}_{req.LensItemId}";
                        if (m_collectedItems.ContainsKey(assembledId) || m_collectedItems.ContainsKey("glasses_assembled"))
                            consumeCounts.Add(m_collectedItems.ContainsKey(assembledId) ? assembledId : "glasses_assembled", 1);
                        else
                        {
                            consumeCounts.Add(req.FrameItemId, 1);
                            if (!consumeCounts.ContainsKey(req.LensItemId))
                                consumeCounts.Add(req.LensItemId, 1);
                        }
                        break;
                    case RequestType.AccessoryPurchase:
                        if (m_collectedItems.ContainsKey(req.AccessoryItemId))
                            consumeCounts.Add(req.AccessoryItemId, 1);
                        break;
                }

                // Destroy exactly the requested count of each item type, leave leftovers in bowl
                foreach (var slot in m_receptacle.Slots)
                {
                    if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;

                    string id = slot.ItemId;
                    if (consumeCounts.TryGetValue(id, out int needed) && needed > 0)
                    {
                        GameObject obj = slot.PlacedObject;
                        slot.Clear();
                        if (obj != null) Destroy(obj);
                        needed--;
                    }

                    // Safely update back — TryGetValue ensures key exists, but guard against stale entries
                    if (!consumeCounts.ContainsKey(id)) continue;
                    consumeCounts[id] = needed;
                }

                // Remove any unrequested items still sitting in slots to prevent spurious completions for next customer
                foreach (var slot in m_receptacle.Slots)
                {
                    if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;
                    bool isConsumed = consumeCounts.ContainsKey(slot.ItemId);
                    if (!isConsumed)
                    {
                        GameObject obj = slot.PlacedObject;
                        slot.Clear();
                        if (obj != null) Destroy(obj);
                    }
                }

                // Clear tracking before events to prevent re-entrant CheckCompletion from finding phantom items
                m_collectedItems.Clear();
                m_deskStation.CompleteInteraction(true);
            }

            // Unset AFTER all events fire so SetActiveRequest/CheckCompletion see stale state during event dispatch
            m_processingPurchase = false;
            m_purchaseInProgress = 0;
            return handled;
        }

        /// <summary>Called when player clicks "Check Items" on the desk. Routes NPC based on request type.</summary>
        public bool ProcessCheckIn(GameObject npcObj)
        {
            if (!m_hasActiveRequest || (m_activeNPC != null && m_activeNPC != npcObj)) return false;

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

        public bool TryRegisterObject(GameObject obj, bool isDirectInteraction = false)
        {
            if (obj == null) return false;
            return m_receptacle.TryPlaceItem(obj, -1, allowWrongItemPlacement: true);
        }

        #region IInteractable Implementation

        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => IsFull ? fullPromptText : promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem != null;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (IsBusy) return true;
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem != null && !IsFull;
        }

        public void Interact(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            GameObject heldObj = (pickup?.HeldItem as MonoBehaviour)?.gameObject;

            if (heldObj != null && m_receptacle.TryPlaceItem(heldObj, -1, allowWrongItemPlacement: true))
            {
                pickup.TransferItem();
                return;
            }

            ProcessCheckIn(interactor);
        }

        public void InteractionFailed(GameObject interactor)
        {
            if (IsFull)
            {
                Debug.Log("[BowlComponent] Interaction failed: Bowl is full.");
            }
        }

        #endregion
    }
}