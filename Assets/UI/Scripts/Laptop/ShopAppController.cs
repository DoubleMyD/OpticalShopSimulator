using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.Laptop
{
    public class ShopAppController : MonoBehaviour
    {
        [SerializeField] private UIDocument _uiDocument;
        [SerializeField] private SItemCatalog _itemCatalog;

        private void OnEnable()
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null) return;
            PopulateShop();
        }

        private void PopulateShop()
        {
            // Example of UI Toolkit architecture placeholder
            var root = _uiDocument.rootVisualElement;
            var container = root.Q<VisualElement>("ShopItemsContainer");
            if (container == null) return;

            container.Clear();

            int currentRep = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 0;

            foreach (var item in _itemCatalog.items)
            {
                // In a real implementation, we'd instantiate a VisualTreeAsset per item
                // and bind the button. For this architectural skeleton, we just mock the logic.

                bool isLocked = false; // Logic to check if item is locked based on Rep level
                // (Assuming ItemCatalogEntry has a RequiredRepLevel or we check UnlockMatrix)

                if (!isLocked)
                {
                    // Order item example:
                    // InventoryManager.Instance.OrderItems(item.itemId, 1, item.baseCost, item.category);
                }
            }
        }
    }
}
