using UnityEngine;
using Blocks.Gameplay.Inventory;
using System.Collections.Generic;

namespace Blocks.Gameplay.UI.BoxInterface
{
    public class BoxInterfaceController : MonoBehaviour
    {
        public static BoxInterfaceController Instance { get; private set; }

        public string SelectedItemId { get; private set; }
        private DeliveryBox _activeBox;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            
            // Assume the UI canvas starts hidden
            gameObject.SetActive(false);
        }

        public void OpenBoxInterface(DeliveryBox box)
        {
            _activeBox = box;
            gameObject.SetActive(true);
            RefreshUI();
        }

        public void CloseBoxInterface()
        {
            _activeBox = null;
            SelectedItemId = null;
            gameObject.SetActive(false);
        }

        public void RefreshUI()
        {
            if (InventoryManager.Instance == null) return;

            List<InventoryStack> boxedItems = InventoryManager.Instance.GetBoxedItems();
            
            // For the architectural skeleton, we mock auto-selecting the first item if none is selected
            // In reality, this would dynamically spawn UI buttons for each item in boxedItems.
            if (boxedItems.Count > 0 && string.IsNullOrEmpty(SelectedItemId))
            {
                SelectStockItem(boxedItems[0].ItemId);
            }
            else if (boxedItems.Count == 0)
            {
                SelectedItemId = null;
                // Maybe auto-drop the box if it's empty?
            }
        }

        // Called by UI buttons
        public void SelectStockItem(string itemId)
        {
            SelectedItemId = itemId;
        }
    }
}
