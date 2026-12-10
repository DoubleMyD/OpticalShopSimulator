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

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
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
            return BoxInterfaceController.Instance != null &&
                   !string.IsNullOrEmpty(BoxInterfaceController.Instance.SelectedItemId);
        }

        /// <summary>
        /// Attempts to unbox one unit of the selected item from the box into the designated slot.
        /// Consumes boxed stock via the inventory service and instantiates the catalog preview prefab.
        /// </summary>
        public bool TryUnboxToSlot(int targetSlotIndex)
        {
            if (m_receptacle == null)
                m_receptacle = GetComponent<ItemReceptacle>();

            if (BoxInterfaceController.Instance == null || GameCompositionRoot.Instance?.Inventory == null)
                return false;

            string itemId = BoxInterfaceController.Instance.SelectedItemId;
            if (string.IsNullOrEmpty(itemId))
                return false;

            var inv = GameCompositionRoot.Instance.Inventory;
            int currentStock = inv.GetBoxedQuantity(itemId);
            if (currentStock <= 0)
                return false;

            // 09: previewPrefab lives on the SO asset (EconomyManager.GetCatalogEntry died)
            var catalog = GameCompositionRoot.Instance.StationCatalog as Blocks.Gameplay.Economy.StationCatalog;
            var entry = catalog?.GetEntry(itemId);

            // Validate that the receptacle can accept this item before consuming stock
            var filter = m_receptacle.GetFilter();
            if (filter != null && !filter.CanAcceptItem(null, itemId, targetSlotIndex, out string reason))
            {
                Debug.Log($"[DeliveryBoxUnboxProvider] Cannot unbox '{itemId}' to slot {targetSlotIndex}: {reason}");
                return false;
            }

            // Consume one unit from the box
            BoxInterfaceController.Instance.ConsumeSelectedItem();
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
    }
}
