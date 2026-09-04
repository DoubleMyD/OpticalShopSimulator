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
            ResyncCollectedItems();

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
            if (m_purchaseInProgress > 0 || m_processingPurchase) return false;


            m_deskStation ??= GetComponentInParent<CustomerDeskStation>();


            if (!m_hasActiveRequest || m_deskStation == null)
            {
                Debug.LogWarning($"[BowlComponent.ProcessAutoComplete] Aborted: hasActiveRequest={m_hasActiveRequest}, deskStation={m_deskStation != null}");
                return false;
            }

            m_purchaseInProgress = 1;
            m_processingPurchase = true;

            bool handled = m_activeRequestData.Type switch
            {
                RequestType.FrameSale => ProcessFrameSale(),
                RequestType.AccessoryPurchase => ProcessAccessoryPurchase(),
                _ => false
            };

            if (handled) FinalizeSuccessfulPurchase();

            m_processingPurchase = false;
            m_purchaseInProgress = 0;
            return handled;
        }

        private bool ProcessFrameSale()
        {
            GlassesItem placedGlasses = FindPlacedGlasses();
            float totalRevenue = 0f;
            float repXpGain = BASE_SALE_XP;

            if (placedGlasses != null)
            {
                totalRevenue = CalculateAssembledGlassesRevenue(placedGlasses, out float xpMultiplier);
                repXpGain *= xpMultiplier;
            }
            else
            {
                totalRevenue = CalculateAndConsumeRawItems();
            }

            ProcessEconomyTransaction(totalRevenue, GetCategory(m_activeRequestData.FrameItemId), m_activeRequestData.FrameItemId, repXpGain);
            return true;
        }

        private GlassesItem FindPlacedGlasses()
        {
            foreach (var slot in m_receptacle.Slots)
            {
                if (slot.IsOccupied && slot.PlacedObject != null)
                {
                    var glasses = slot.PlacedObject.GetComponentInChildren<GlassesItem>();
                    if (glasses != null) return glasses;
                }
            }
            return null;
        }

        private float CalculateAssembledGlassesRevenue(GlassesItem placedGlasses, out float xpMultiplier)
        {
            float revenue = placedGlasses.Data.CalculatedRetailPrice;
            xpMultiplier = 1.0f;

            if (revenue <= 0f && EconomyManager.Instance != null)
            {
                float framePrice = EconomyManager.Instance.GetSalePrice(m_activeRequestData.FrameItemId);
                float lensPrice = EconomyManager.Instance.GetSalePrice(m_activeRequestData.LensItemId);
                float mult = placedGlasses.Data.IsPerfectFit ? PERFECT_FIT_MULTIPLIER : 1.0f;
                revenue = (framePrice + lensPrice) * mult;
            }

            if (placedGlasses.Data.IsPerfectFit)
            {
                xpMultiplier = PERFECT_FIT_MULTIPLIER;
                Debug.Log("[BowlComponent] Perfect Fit applied: 1.5x sale price & XP bonus!");
            }

            return revenue;
        }

        private float CalculateAndConsumeRawItems()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.ConsumeFromShelf(m_activeRequestData.FrameItemId);
                InventoryManager.Instance.ConsumeFromShelf(m_activeRequestData.LensItemId);
            }


            if (EconomyManager.Instance != null)
            {
                return EconomyManager.Instance.GetSalePrice(m_activeRequestData.FrameItemId)
                     + EconomyManager.Instance.GetSalePrice(m_activeRequestData.LensItemId);
            }
            return 0f;
        }

        private bool ProcessAccessoryPurchase()
        {
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.ConsumeFromShelf(m_activeRequestData.AccessoryItemId);

            float price = EconomyManager.Instance?.GetSalePrice(m_activeRequestData.AccessoryItemId) ?? 0f;
            ProcessEconomyTransaction(price, GetCategory(m_activeRequestData.AccessoryItemId), m_activeRequestData.AccessoryItemId, BASE_SALE_XP);
            return true;
        }

        private void ProcessEconomyTransaction(float amount, ItemCategory category, string itemId, float xpGain)
        {
            if (EconomyManager.Instance == null) return;
            EconomyManager.Instance.AddMoney(amount, category, itemId);
            EconomyManager.Instance.AddReputationXP(xpGain);
        }

        private void FinalizeSuccessfulPurchase()
        {
            Debug.Log($"[BowlComponent.ProcessAutoComplete] Purchase completed for request type: {m_activeRequestData.Type}.");
            m_wasSatisfied = true;
            ConsumePurchasedItemsFromReceptacle();
            ResyncCollectedItems();
            m_deskStation.CompleteInteraction(true);
        }

        private void ConsumePurchasedItemsFromReceptacle()
        {
            var consumeCounts = GetRequiredConsumptionCounts();

            foreach (var slot in m_receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;

                string id = slot.ItemId;

                // 1. Direct match with specific quantity required
                if (consumeCounts.TryGetValue(id, out int needed) && needed > 0)
                {
                    DestroyItemInSlot(slot);
                    consumeCounts[id] = needed - 1;
                    continue;
                }

                // 2. Assembled glasses fallback matching
                if (m_activeRequestData.Type == RequestType.FrameSale)
                {
                    bool isAssembledSlot = id == ASSEMBLED_GLASSES_ID || id.StartsWith("glasses_");
                    if (isAssembledSlot)
                    {
                        string matchingKey = null;
                        foreach (var kvp in consumeCounts)
                        {
                            if (kvp.Value > 0 && (kvp.Key == ASSEMBLED_GLASSES_ID || kvp.Key.StartsWith("glasses_")))
                            {
                                matchingKey = kvp.Key;
                                break;
                            }
                        }

                        if (matchingKey != null)
                        {
                            DestroyItemInSlot(slot);
                            consumeCounts[matchingKey]--;
                            continue;
                        }
                    }
                }
            }
        }

        private void ResyncCollectedItems()
        {
            m_collectedItems.Clear();
            foreach (var slot in m_receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;
                m_collectedItems[slot.ItemId] = m_collectedItems.GetValueOrDefault(slot.ItemId) + 1;
            }
        }

        private void DestroyItemInSlot(ItemSlot slot)
        {
            GameObject obj = slot.PlacedObject;
            slot.Clear();
            if (obj != null) Destroy(obj);
        }

        private Dictionary<string, int> GetRequiredConsumptionCounts()
        {
            var counts = new Dictionary<string, int>();
            var req = m_activeRequestData;

            if (req.Type == RequestType.FrameSale)
            {
                string assembledId = $"glasses_{req.FrameItemId}_{req.LensItemId}";
                if (m_collectedItems.ContainsKey(assembledId))
                {
                    counts[assembledId] = 1;
                }
                else if (m_collectedItems.ContainsKey(ASSEMBLED_GLASSES_ID))
                {
                    counts[ASSEMBLED_GLASSES_ID] = 1;
                }
                else
                {
                    counts[req.FrameItemId] = 1;
                    counts[req.LensItemId] = 1;
                }
            }
            else if (req.Type == RequestType.AccessoryPurchase && m_collectedItems.ContainsKey(req.AccessoryItemId))
            {
                counts[req.AccessoryItemId] = 1;
            }
            return counts;
        }

        /// <summary>Called when player clicks "Check Items" on the desk. Routes NPC based on request type.</summary>
        public bool ProcessCheckIn(GameObject npcObj)
        {
            if (!m_hasActiveRequest || (m_activeNPC != null && m_activeNPC != npcObj)) return false;

            SetActiveNPC(npcObj);

            if (m_activeRequestData.Type == RequestType.RepairJob || m_activeRequestData.Type == RequestType.EyeExam)
            {
                var fsm = npcObj.GetComponent<CustomerStateMachine>();
                OnCheckInRequested?.Invoke(fsm, m_activeRequestData);
                return true;
            }
            return false;
        }

        private ItemCategory GetCategory(string itemId) => EconomyManager.Instance?.GetCatalogEntry(itemId)?.category ?? ItemCategory.Other;

        public bool TryRegisterObject(GameObject obj, bool isDirectInteraction = false) =>

            obj != null && m_receptacle.TryPlaceItem(obj, -1, allowWrongItemPlacement: true);

        #region IInteractable Implementation
        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => IsFull ? fullPromptText : promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanBeFocused(GameObject interactor) => interactor.GetComponent<PickupAddon>()?.HeldItem != null;

        public bool CanInteract(GameObject interactor) => IsBusy || (CanBeFocused(interactor) && !IsFull);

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
            if (IsFull) Debug.Log("[BowlComponent] Interaction failed: Bowl is full.");
        }
        #endregion
    }
}