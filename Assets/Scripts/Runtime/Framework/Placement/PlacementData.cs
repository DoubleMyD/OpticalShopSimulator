using System;
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Economy;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.CustomerDesk;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Placement
{
    /// <summary>
    /// Represents an individual physical or logical slot within an ItemReceptacle.
    /// 
    /// WHY THIS CLASS EXISTS:
    /// In optical boutique simulations, items are placed onto discrete display shelves, machine sockets,
    /// or container compartments. Encapsulating slot state (anchor transform, occupied GameObject, item ID)
    /// into a dedicated object cleanly decouples container data from rendering and interaction logic.
    /// </summary>
    [System.Serializable]
    public class ItemSlot
    {
        [Tooltip("Zero-based index of this slot within the parent receptacle.")]
        public int SlotIndex { get; private set; }

        [Tooltip("The world/local Transform where items in this slot are physically positioned and parented.")]
        public Transform SlotAnchor { get; set; }

        [Tooltip("The physical GameObject currently residing in this slot (null if empty).")]
        public GameObject PlacedObject { get; private set; }

        [Tooltip("Economy/catalog item ID corresponding to the placed item (empty/null if vacant).")]
        public string ItemId { get; private set; }

        public bool IsOccupied => PlacedObject != null;

        public ItemSlot(int index, Transform anchor)
        {
            SlotIndex = index;
            SlotAnchor = anchor;
        }

        /// <summary>
        /// Assigns an item to this slot.
        /// WHY: Centralizes state mutation so container tracking and persistence stay synchronized.
        /// </summary>
        public void SetItem(GameObject itemObj, string itemId)
        {
            PlacedObject = itemObj;
            ItemId = itemId;
        }

        /// <summary>
        /// Clears the item reference from this slot.
        /// WHY: Used when items are picked up by the player, purchased, or transferred away.
        /// </summary>
        public void Clear()
        {
            PlacedObject = null;
            ItemId = null;
        }
    }

    /// <summary>
    /// Pluggable validation strategy contract to verify whether a given item is allowed in a slot.
    /// 
    /// WHY THIS INTERFACE EXISTS:
    /// Different stations require vastly different acceptance rules:
    /// - Shelves might only allow Frames or Accessories.
    /// - Customer desk bowls only allow items matching the active customer request.
    /// - Lens Cutter machines require raw uncut lenses and prescription tickets.
    /// This strategy pattern avoids polluting core container logic with station-specific business rules.
    /// </summary>
    public interface IPlacementFilter
    {
        /// <summary>
        /// Evaluates if the item with the given ID can be placed into the specified slot index.
        /// </summary>
        /// <param name="itemObj">The physical GameObject of the item.</param>
        /// <param name="itemId">The economy identifier of the item.</param>
        /// <param name="slotIndex">The target slot index within the receptacle.</param>
        /// <param name="rejectionReason">Human-readable description if rejected, for debug and feedback.</param>
        /// <returns>True if the item is permitted, false otherwise.</returns>
        bool CanAcceptItem(GameObject itemObj, string itemId, int slotIndex, out string rejectionReason);
    }

    /// <summary>
    /// Default permissive filter that accepts any item containing a valid ItemId.
    /// 
    /// WHY THIS EXISTS:
    /// General storage, test benches, and unconstrained display tables can accept any object without restrictions.
    /// </summary>
    public class OpenPlacementFilter : IPlacementFilter
    {
        public bool CanAcceptItem(GameObject itemObj, string itemId, int slotIndex, out string rejectionReason)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                rejectionReason = "Item has no valid ItemId.";
                return false;
            }

            rejectionReason = string.Empty;
            return true;
        }
    }

    /// <summary>
    /// Filter that restricts placement based on allowed ItemCategory types (e.g. Frames only).
    /// 
    /// WHY THIS EXISTS:
    /// Retail displays in the optical boutique are specialized (e.g. Sunglass Racks, Lens Trays, Accessory Counters).
    /// Restricting items by category prevents players from stocking incompatible items on specialized furniture.
    /// </summary>
    [System.Serializable]
    public class CategoryPlacementFilter : IPlacementFilter
    {
        [Tooltip("The allowed item categories for this receptacle.")]
        [SerializeField] private List<ItemCategory> allowedCategories = new();

        public CategoryPlacementFilter() { }

        public CategoryPlacementFilter(params ItemCategory[] categories)
        {
            if (categories != null)
                allowedCategories.AddRange(categories);
        }

        public bool CanAcceptItem(GameObject itemObj, string itemId, int slotIndex, out string rejectionReason)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                rejectionReason = "Item has no valid ItemId.";
                return false;
            }

            if (allowedCategories == null || allowedCategories.Count == 0)
            {
                rejectionReason = string.Empty;
                return true;
            }

            // 09: catalog lookup via GCR StationCatalog (EconomyManager.GetCatalogEntry died)
            var catalog = GameCompositionRoot.Instance?.StationCatalog as StationCatalog;
            var entry = catalog?.GetEntry(itemId);
            if (entry == null)
            {
                rejectionReason = $"Item '{itemId}' not found in economy catalog.";
                return false;
            }

            if (allowedCategories.Contains(entry.category))
            {
                rejectionReason = string.Empty;
                return true;
            }

            rejectionReason = $"Item category '{entry.category}' is not permitted in this display.";
            return false;
        }
    }

    /// <summary>
    /// Dynamic filter that verifies items against an active CustomerRequest at the customer desk.
    /// 
    /// WHY THIS EXISTS:
    /// The customer service desk bowl only accepts items that fulfill what the currently waiting NPC ordered
    /// (e.g. matching FrameItemId + LensItemId for FrameSale, or AccessoryItemId for AccessoryPurchase).
    /// </summary>
    public class CustomerRequestFilter : IPlacementFilter
    {
        private CustomerRequest m_activeRequest;
        private bool m_hasActiveRequest;
        private readonly HashSet<string> m_alreadyCollectedItemIds = new();

        public bool HasActiveRequest => m_hasActiveRequest;
        public CustomerRequest ActiveRequest => m_activeRequest;

        public void SetActiveRequest(CustomerRequest request)
        {
            m_activeRequest = request;
            m_hasActiveRequest = true;
            m_alreadyCollectedItemIds.Clear();
        }

        public void ClearRequest()
        {
            m_hasActiveRequest = false;
            m_activeRequest = default;
            m_alreadyCollectedItemIds.Clear();
        }

        public void MarkItemCollected(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId))
                m_alreadyCollectedItemIds.Add(itemId);
        }

        public void UnmarkItemCollected(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId))
                m_alreadyCollectedItemIds.Remove(itemId);
        }

        public bool CanAcceptItem(GameObject itemObj, string itemId, int slotIndex, out string rejectionReason)
        {
            if (!m_hasActiveRequest)
            {
                rejectionReason = "No active customer request at the desk.";
                return false;
            }

            if (m_alreadyCollectedItemIds.Contains(itemId))
            {
                rejectionReason = $"Item '{itemId}' has already been placed for this request.";
                return false;
            }

            switch (m_activeRequest.Type)
            {
                case RequestType.FrameSale:
                    // WHY: FrameSale requires assembled glasses from the Lens Cutter.
                    // Raw frame/lens items are no longer accepted in the bowl — player must use the station.
                    string expectedGlassesId = $"glasses_{m_activeRequest.FrameItemId}_{m_activeRequest.LensItemId}";
                    if (itemId == expectedGlassesId || itemId == "glasses_assembled")
                    {
                        var glasses = itemObj?.GetComponent<Blocks.Gameplay.Stations.LensCutter.GlassesItem>()
                            ?? itemObj?.GetComponentInChildren<Blocks.Gameplay.Stations.LensCutter.GlassesItem>()
                            ?? itemObj?.GetComponentInParent<Blocks.Gameplay.Stations.LensCutter.GlassesItem>();

                        if (glasses != null)
                        {
                            // ponytail: 0.1D matches ExamChairData.IsPerfectFit precision threshold
                            float expectedPrescription = m_activeRequest.ExpectedPrescriptionValue;
                            if (Mathf.Abs(glasses.Data.PrescriptionValue - expectedPrescription) > 0.1f)
                            {
                                rejectionReason = $"Prescription mismatch. Expected {expectedPrescription:F2}D but glasses are {glasses.Data.PrescriptionValue:F2}D.";
                                return false;
                            }
                        }
                        else
                        {
                            // ponytail: guard — if runtime ID is a known glasses ID but component lookup failed, reject
                            rejectionReason = "Assembled glasses object missing GlassesItem component.";
                            return false;
                        }

                        rejectionReason = string.Empty;
                        return true;
                    }
                    else if (itemId.StartsWith("glasses_"))
                    {
                        rejectionReason = $"Assembled glasses do not match customer order (expected Frame '{m_activeRequest.FrameItemId}' and Lens '{m_activeRequest.LensItemId}').";
                        return false;
                    }

                    // Reject raw components — must be assembled at the Lens Cutter first.
                    rejectionReason = $"FrameSale requires assembled glasses. Use the Lens Cutter to combine Frame '{m_activeRequest.FrameItemId}' and Lens '{m_activeRequest.LensItemId}'. ";
                    return false;

                case RequestType.AccessoryPurchase:
                    if (itemId == m_activeRequest.AccessoryItemId)
                    {
                        rejectionReason = string.Empty;
                        return true;
                    }
                    rejectionReason = $"Request expects Accessory '{m_activeRequest.AccessoryItemId}'.";
                    return false;

                default:
                    rejectionReason = $"Request type '{m_activeRequest.Type}' does not accept physical item delivery.";
                    return false;
            }
        }
    }
}
