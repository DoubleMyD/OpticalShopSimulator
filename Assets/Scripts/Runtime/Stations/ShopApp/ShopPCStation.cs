using Blocks.Gameplay.Customers;
using Blocks.Gameplay.UI.Laptop;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Economy;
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
            var gcr = GameCompositionRoot.Instance;
            var inv = gcr?.Inventory;
            if (inv == null || gcr.ProcessSaleUseCase == null)
            {
                CompleteInteraction(false);
                return;
            }

            bool hasFrameStock = inv.HasStockOnShelf(request.FrameItemId);
            bool hasLensStock = inv.HasStockOnShelf(request.LensItemId);

            if (!hasFrameStock || !hasLensStock)
            {
                CompleteInteraction(false);
                return;
            }

            // Consume stock (sale path — 08 fix: ConsumeFromShelf, not the TryStockShelf mislabel)
            inv.ConsumeFromShelf(request.FrameItemId);
            inv.ConsumeFromShelf(request.LensItemId);

            // 09: price from PricingMatrix, sale through ProcessSaleTransactionUseCase
            var pricing = gcr.PricingRepository.GetPricingMatrix();
            decimal total = pricing.GetPrice(request.FrameItemId) + pricing.GetPrice(request.LensItemId);
            gcr.ProcessSaleUseCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = total,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = request.FrameItemId
            });

            CompleteInteraction(true);
        }

        private void ProcessAccessoryPurchase(CustomerRequest request)
        {
            var gcr = GameCompositionRoot.Instance;
            var inv = gcr?.Inventory;
            if (inv == null || gcr.ProcessSaleUseCase == null)
            {
                CompleteInteraction(false);
                return;
            }

            bool hasStock = inv.HasStockOnShelf(request.AccessoryItemId);

            if (!hasStock)
            {
                CompleteInteraction(false);
                return;
            }

            inv.ConsumeFromShelf(request.AccessoryItemId);

            var pricing = gcr.PricingRepository.GetPricingMatrix();
            gcr.ProcessSaleUseCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = pricing.GetPrice(request.AccessoryItemId),
                TransactionType = TransactionType.SaleAccessory,
                ItemDescription = request.AccessoryItemId
            });

            CompleteInteraction(true);
        }
    }
}