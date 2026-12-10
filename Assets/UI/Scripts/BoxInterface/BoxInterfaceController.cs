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
        public static BoxInterfaceController Instance { get; private set; }

        public string SelectedItemId { get; private set; }
        private DeliveryBox _activeBox;


        [SerializeField] private VisualTreeAsset itemCardTemplate;
        [SerializeField] private Vector2Event onPlayerScrollWheel;


        private UIDocument _uiDocument;
        private ItemCardElement _itemCard;
        private List<InventoryStack> _currentBoxedItems;
        private int _currentIndex = 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;


            _uiDocument = GetComponent<UIDocument>();
            _uiDocument.rootVisualElement.style.display = DisplayStyle.None;
        }

        private void Start()
        {
            if (itemCardTemplate != null && _uiDocument != null)
            {
                _itemCard = new ItemCardElement();
                _itemCard.BindTemplate(itemCardTemplate);

                // Hide the buy button since this is just an info display

                var buyButton = _itemCard.Q<Button>("buy-button");
                if (buyButton != null)

                    buyButton.style.display = DisplayStyle.None;

                // Position it at bottom right

                _itemCard.style.position = Position.Absolute;
                _itemCard.style.bottom = 50;
                _itemCard.style.right = 50;

                _uiDocument.rootVisualElement.Add(_itemCard);
            }
            else
            {
                Debug.LogWarning("[BoxInterfaceController] ItemCardTemplate or UIDocument is missing!");
            }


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

                Debug.Log($"[BoxInterfaceController] Selected item: {_currentBoxedItems[_currentIndex].ItemId} ; index: {_currentIndex} ; count: {_currentBoxedItems.Count}");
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
            Debug.Log($"[BoxInterfaceController.RefreshUI] items={_currentBoxedItems.Count}, currentIndex={_currentIndex}, previousSelectedId='{SelectedItemId}'");

            if (_currentBoxedItems.Count > 0)
            {
                // Auto-select first item if nothing is selected yet
                if (string.IsNullOrEmpty(SelectedItemId))
                {
                    _currentIndex = 0;
                    Debug.Log("[BoxInterfaceController] Auto-selecting first item: " + _currentBoxedItems[0].ItemId);
                }

                // Ensure index is valid after potential reset
                if (_currentIndex >= _currentBoxedItems.Count)
                    _currentIndex = 0;

                SelectStockItem(_currentBoxedItems[_currentIndex].ItemId);
            }
            else
            {
                SelectedItemId = null;
                if (_itemCard != null)
                    _itemCard.style.display = DisplayStyle.None;
            }
        }

        public void SelectStockItem(string itemId)
        {
            SelectedItemId = itemId;


            if (_itemCard != null)
            {
                _itemCard.style.display = DisplayStyle.Flex;
                // Currently mocking price and icon as 0 and null since we don't have a catalog lookup handy here
                // but this satisfies the requirement of showing what is selected.
                _itemCard.SetData(itemId, 0, null, true);
            }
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
