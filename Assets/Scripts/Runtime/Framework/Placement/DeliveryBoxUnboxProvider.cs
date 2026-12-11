using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.UI.BoxInterface;
using OpticalShop.Adapters.Composition;
using UnityEngine;
using UnityEngine.UIElements;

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
        [Tooltip("Item card template for the box unboxing UI (moved here from BoxInterfaceController — 13, ItemCardElement lives Assembly-CSharp). Wire the same asset the old controller used.")]
        [SerializeField] private VisualTreeAsset itemCardTemplate;

        private ItemReceptacle m_receptacle;
        private BoxInterfaceController m_boxInterface;  // 12: singleton dead — FindFirstObjectByType, cached
        private UIDocument m_boxUiDocument;  // 13: card host (Box UI GO)
        private VisualElement m_itemCard;    // 13: card element (ItemCardElement type is quarantined — used via `new`/`as`, no type reference)
        private object m_itemCardElement;   // 13: typed cache for SetData via reflection

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
            m_boxInterface = FindFirstObjectByType<BoxInterfaceController>();
            if (m_boxInterface != null)
                m_boxUiDocument = m_boxInterface.GetComponent<UIDocument>();
        }

        /// <summary>
        /// 13: ItemCardElement is Assembly-CSharp; the controller panel (Assets/UI) no longer
        /// creates the card. Provider wires it onto the Box UI document on first selection.
        /// </summary>
        private void EnsureItemCard()
        {
            if (m_itemCard != null || itemCardTemplate == null || m_boxUiDocument == null) return;

            // 13/18: ItemCardElement type is quarantined — resolve + instantiate via reflection,
            // no compile-time type reference (the quarantine folder no longer compiles).
            var cardType = System.Type.GetType("ItemCardElement, Assembly-CSharp");
            if (cardType == null) return;

            var card = (VisualElement)System.Activator.CreateInstance(cardType);
            m_itemCard = card;
            m_itemCardElement = card;  // cache typed ref for SetData via reflection
            cardType.GetMethod("BindTemplate")?.Invoke(m_itemCardElement, new object[] { itemCardTemplate });

            // Info display only — hide the buy button
            var buyButton = m_itemCard.Q<Button>("buy-button");
            if (buyButton != null)
                buyButton.style.display = DisplayStyle.None;

            m_itemCard.style.position = Position.Absolute;
            m_itemCard.style.bottom = 50;
            m_itemCard.style.right = 50;
            m_boxUiDocument.rootVisualElement.Add(m_itemCard);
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
            if (!string.IsNullOrEmpty(itemId))
                EnsureItemCard();  // 13: render card alongside unbox (ItemCardElement now lives here)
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
            boxInterface.ConsumeSelectedItem();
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
                m_boxInterface = FindFirstObjectByType<BoxInterfaceController>();
            return m_boxInterface;
        }

        private void Update()
        {
            // 13: card mirror — Box UI is only visible while holding a box; refresh while it is.
            if (m_itemCard == null || m_boxInterface == null || m_boxUiDocument == null) return;
            if (m_boxUiDocument.rootVisualElement.style.display != DisplayStyle.Flex) return;

            string itemId = m_boxInterface.SelectedItemId;
            bool hasItem = !string.IsNullOrEmpty(itemId);
            m_itemCard.style.display = hasItem ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasItem)
            {
                // Price/icon mocked as 0/null (same as the old controller behavior)
                if (m_itemCardElement != null)
                {
                    var cardType = System.Type.GetType("ItemCardElement, Assembly-CSharp");
                    cardType?.GetMethod("SetData")?.Invoke(m_itemCardElement, new object[] { itemId, 0, null, true });
                }
            }
        }
    }
}
