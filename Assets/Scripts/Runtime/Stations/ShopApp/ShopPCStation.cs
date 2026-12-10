using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.UI.Laptop;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.ShopApp
{
    /// <summary>Interactable PC that toggles the shop UI panel on/off.
    /// Extends StationComponent for auto-registration to StationQueryService and IInteractable implementation.
    /// Drag LaptopShopUIDocument from scene into _shopUIDocument field in Inspector.</summary>
    public class ShopPCStation : InteractableStationComponent
    {
        [SerializeField] private LaptopNavigationController _shopAppController;  // Reference to LaptopNavigationController (populated in Inspector)

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            return base.OnCanBeFocused(interactor) && (_shopAppController == null || !_shopAppController.IsAppVisible);
        }

        protected override bool OnCanInteract(GameObject interactor) => true;  // Always available to interact — no phase gating needed for shop access

        protected override void OnInteract(GameObject interactor)
        {
            if (_shopAppController == null)
            {
                Debug.LogWarning("[ShopPCStation] _shopAppController is null. Drag LaptopShopUIDocument from scene into the Inspector.", this);
                return;
            }

            _shopAppController.OpenApp();
        }

        public override void HandleCustomerRequest(CustomerRequest request)
        {
            switch (request.Type)
            {
                case RequestType.FrameSale:
                    ProcessFrameSale(request);
                    break;
                case RequestType.AccessoryPurchase:
                    ProcessAccessoryPurchase(request);
                    break;
                default:
                    // Other request types pass through — no action needed
                    break;
            }
        }

        private void ProcessFrameSale(CustomerRequest request)
        {
            if (InventoryManager.Instance == null || EconomyManager.Instance == null)
            {
                CompleteInteraction(false);
                return;
            }

            bool hasFrameStock = InventoryManager.Instance.HasStockOnShelf(request.FrameItemId);
            bool hasLensStock = InventoryManager.Instance.HasStockOnShelf(request.LensItemId);

            if (!hasFrameStock || !hasLensStock)
            {
                CompleteInteraction(false);
                return;
            }

            // Consume stock
            InventoryManager.Instance.TryStockShelf(request.FrameItemId);
            InventoryManager.Instance.TryStockShelf(request.LensItemId);

            // Process payment via EconomyManager
            float total = EconomyManager.Instance.GetSalePrice(request.FrameItemId) +
                          EconomyManager.Instance.GetSalePrice(request.LensItemId);
            ItemCategory frameCategory = GetCategoryForItem(request.FrameItemId);
            EconomyManager.Instance.AddMoney(total, frameCategory, request.FrameItemId);

            CompleteInteraction(true);
        }

        private void ProcessAccessoryPurchase(CustomerRequest request)
        {
            if (InventoryManager.Instance == null || EconomyManager.Instance == null)
            {
                CompleteInteraction(false);
                return;
            }

            bool hasStock = InventoryManager.Instance.HasStockOnShelf(request.AccessoryItemId);

            if (!hasStock)
            {
                CompleteInteraction(false);
                return;
            }

            InventoryManager.Instance.TryStockShelf(request.AccessoryItemId);

            float price = EconomyManager.Instance.GetSalePrice(request.AccessoryItemId);
            ItemCategory category = GetCategoryForItem(request.AccessoryItemId);
            EconomyManager.Instance.AddMoney(price, category, request.AccessoryItemId);

            CompleteInteraction(true);
        }

        private ItemCategory GetCategoryForItem(string itemId)
        {
            var entry = EconomyManager.Instance.GetCatalogEntry(itemId);
            return entry?.category ?? ItemCategory.Other;
        }

    }
}