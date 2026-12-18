using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Placement
{
    /// <summary>
    /// Component that enables direct unboxing of items from a held DeliveryBox into an ItemReceptacle.
    ///
    /// WHY THIS COMPONENT EXISTS:
    /// When restocking retail displays (shelves, display cases), players hold a cardboard delivery box
    /// and choose which items to stock using the Box UI. Instead of forcing players to unpack items
    /// individually onto the floor and pick them up again, this provider allows direct batch unboxing
    /// into targeted receptacle slots.
    /// </summary>
    [RequireComponent(typeof(ItemReceptacle))]
    public class DeliveryBoxUnboxProvider : MonoBehaviour
    {
        private ItemReceptacle m_receptacle;
        private BoxInterfaceController m_boxInterface;  // 12: singleton dead — FindFirstObjectByType, cached

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
            m_boxInterface = FindAnyObjectByType<BoxInterfaceController>();
        }

        /// <summary>
        /// Checks if the player is holding a delivery box.
        /// </summary>
        public bool IsHoldingDeliveryBox(PickupAddon pickup)
        {
            return pickup != null && pickup.HeldItem is DeliveryBox;
        }

        /// <summary>
        /// Checks if the player has a valid item selected in the box unboxing UI.
        /// </summary>
        public bool HasSelectedBoxItem()
        {
            return ResolveBoxInterface() != null &&
                   !string.IsNullOrEmpty(ResolveBoxInterface().SelectedItemId);
        }

        /// <summary>
        /// Attempts to unbox one unit of the selected item from the box into the designated slot.
        /// Consumes boxed stock via the inventory service and instantiates the catalog preview prefab.
        /// </summary>
        public bool TryUnboxToSlot(int targetSlotIndex)
        {
            if (m_receptacle == null)
                m_receptacle = GetComponent<ItemReceptacle>();

            var boxInterface = ResolveBoxInterface();
            if (boxInterface == null || GameCompositionRoot.Instance?.Inventory == null)
                return false;

            string itemId = boxInterface.SelectedItemId;
            if (string.IsNullOrEmpty(itemId))
                return false;

            var inv = GameCompositionRoot.Instance.Inventory;
            int currentStock = inv.GetBoxedQuantity(itemId);
            if (currentStock <= 0)
                return false;

            // 09: previewPrefab lives on the SO asset (EconomyManager.GetCatalogEntry died)
            var catalog = GameCompositionRoot.Instance.StationCatalog;
            var entry = catalog?.GetEntry(itemId);

            // Validate that the receptacle can accept this item before consuming stock
            var filter = m_receptacle.GetFilter();
            if (filter != null && !filter.CanAcceptItem(null, itemId, targetSlotIndex, out string reason))
            {
                Debug.Log($"[DeliveryBoxUnboxProvider] Cannot unbox '{itemId}' to slot {targetSlotIndex}: {reason}");
                return false;
            }

            var shelf = GetComponent<Blocks.Gameplay.Stations.Shelves.ShelfInteractable>();
            bool isImpulseRack = shelf != null && shelf.IsImpulseRack;

            // Consume one unit from the box
            boxInterface.ConsumeSelectedItem(isImpulseRack);
            int newStock = inv.GetBoxedQuantity(itemId);

            if (newStock < currentStock)
            {
                if (entry != null && entry.previewPrefab != null)  // 09: SO previewPrefab via StationCatalog
                {
                    var slot = m_receptacle.GetSlot(targetSlotIndex);
                    Transform spawnParent = slot?.SlotAnchor != null ? slot.SlotAnchor : m_receptacle.CenterTransform;
                    Vector3 spawnPos = spawnParent.position;
                    Quaternion spawnRot = spawnParent.rotation;

                    GameObject spawnedItem = Instantiate(entry.previewPrefab, spawnPos, spawnRot, spawnParent);
                    bool placed = m_receptacle.TryPlaceItem(spawnedItem, targetSlotIndex);

                    if (!placed)
                    {
                        // Fallback safety: destroy spawned instance if receptacle rejected placement
                        Destroy(spawnedItem);
                        return false;
                    }

                    return true;
                }
            }

            return false;
        }

        private BoxInterfaceController ResolveBoxInterface()
        {
            // 12: singleton dead — lazy resolve handles scene load order.
            if (m_boxInterface == null)
                m_boxInterface = FindAnyObjectByType<BoxInterfaceController>();
            return m_boxInterface;
        }
    }
}
