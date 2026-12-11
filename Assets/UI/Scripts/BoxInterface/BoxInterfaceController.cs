using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using OpticalShop.Adapters.Composition;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.BoxInterface
{
    [RequireComponent(typeof(UIDocument))]
    public class BoxInterfaceController : MonoBehaviour
    {
        // 12: singleton dead (wayfinder 12 Q2) — consumers resolve via FindFirstObjectByType.
        // 13: panel survives for the pickup UI; ItemCardElement type quarantined, so card
        // creation moved to the unbox provider (Assembly-CSharp) which wires it here.
        public string SelectedItemId { get; private set; }
        private DeliveryBox _activeBox;


        [SerializeField] private Vector2Event onPlayerScrollWheel;


        private UIDocument _uiDocument;
        private List<InventoryStack> _currentBoxedItems;
        private int _currentIndex = 0;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            _uiDocument.rootVisualElement.style.display = DisplayStyle.None;
        }

        private void OnEnable()
        {
            onPlayerScrollWheel.RegisterListener(OnPlayerScrollWheel);
        }

        private void OnDisable()
        {
            onPlayerScrollWheel.UnregisterListener(OnPlayerScrollWheel);
        }

        private void OnPlayerScrollWheel(Vector2 input)
        {
            if (_activeBox == null || _currentBoxedItems == null || _currentBoxedItems.Count == 0) return;

            float scroll = input.y;
            if (Mathf.Abs(scroll) > 0.1f)
            {
                if (scroll > 0)
                    _currentIndex--;
                else
                    _currentIndex++;

                if (_currentIndex < 0) _currentIndex = _currentBoxedItems.Count - 1;
                if (_currentIndex >= _currentBoxedItems.Count) _currentIndex = 0;

                SelectStockItem(_currentBoxedItems[_currentIndex].ItemId);
            }
        }

        public void OpenBoxInterface(DeliveryBox box)
        {
            _activeBox = box;
            _uiDocument.rootVisualElement.style.display = DisplayStyle.Flex;
            RefreshUI();
        }

        public void CloseBoxInterface()
        {
            _activeBox = null;
            SelectedItemId = null;
            if (_uiDocument != null && _uiDocument.rootVisualElement != null)
                _uiDocument.rootVisualElement.style.display = DisplayStyle.None;
        }

        public void RefreshUI()
        {
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return;

            _currentBoxedItems = inv.GetBoxedItems().ConvertAll(s => new InventoryStack(s.ItemId, s.Quantity));

            if (_currentBoxedItems.Count > 0)
            {
                // Auto-select first item if nothing is selected yet
                if (string.IsNullOrEmpty(SelectedItemId))
                {
                    _currentIndex = 0;
                }

                // Ensure index is valid after potential reset
                if (_currentIndex >= _currentBoxedItems.Count)
                    _currentIndex = 0;

                SelectStockItem(_currentBoxedItems[_currentIndex].ItemId);
            }
            else
            {
                SelectedItemId = null;
                // 13: card hide now lives in the unbox provider's card mirror (ItemCardElement quarantined).
            }
        }

        public void SelectStockItem(string itemId)
        {
            SelectedItemId = itemId;

            // 13: card rendering delegated to the unbox provider's card listener (ItemCardElement quarantined).
        }


        public void ConsumeSelectedItem()
        {
            if (string.IsNullOrEmpty(SelectedItemId)) return;


            if (GameCompositionRoot.Instance?.Inventory?.TryStockShelf(SelectedItemId) == true)
            {
                RefreshUI();

                // If box is empty after stocking, we could drop it or destroy it

                if (_currentBoxedItems == null || _currentBoxedItems.Count == 0)
                {
                    // Find the player PickupAddon and force drop (or just destroy the box)
                    var pickupAddon = FindAnyObjectByType<Blocks.Gameplay.Pickup.PickupAddon>();
                    if (pickupAddon != null && pickupAddon.HeldItem == _activeBox as Blocks.Gameplay.Pickup.IPickableItem)
                    {
                        pickupAddon.OnItemUsedSuccessfully(); // This drops and hides it
                        Destroy(_activeBox.gameObject);
                    }
                    CloseBoxInterface();
                }
            }
        }
    }
}
