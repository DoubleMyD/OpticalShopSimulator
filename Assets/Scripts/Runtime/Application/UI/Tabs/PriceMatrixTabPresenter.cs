using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class PriceMatrixTabPresenter
    {
        private readonly IPriceMatrixTabView _view;
        private readonly IPricingRepository _pricingRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly UpdateProductPriceUseCase _updatePriceUseCase;
        private readonly ICatalogProvider _catalogProvider;

        public PriceMatrixTabPresenter(
            IPriceMatrixTabView view,
            IPricingRepository pricingRepository,
            IReputationRepository reputationRepository,
            UpdateProductPriceUseCase updatePriceUseCase,
            ICatalogProvider catalogProvider = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _pricingRepository = pricingRepository;
            _reputationRepository = reputationRepository;
            _updatePriceUseCase = updatePriceUseCase;
            _catalogProvider = catalogProvider;
        }

        public void Initialize()
        {
            RefreshAll();
        }

        public void RefreshAll()
        {
            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            var list = new List<PriceMatrixItemViewModel>();

            var items = _catalogProvider != null ? _catalogProvider.AllItems.Values : CatalogRegistry.AllItems.Values;
            foreach (var item in items)
            {
                var vm = BuildItemViewModel(item, pricing, rep.CurrentLevel);
                list.Add(vm);
            }

            _view.Render(list);
        }

        public void HandlePriceChange(string productId, decimal newRetailPrice)
        {
            var result = _updatePriceUseCase.Execute(productId, newRetailPrice);
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            bool found = _catalogProvider != null
                ? _catalogProvider.TryGetItem(productId, out var item)
                : CatalogRegistry.TryGetItem(productId, out item);
            if (found)
            {
                var updatedVm = BuildItemViewModel(item, pricing, rep.CurrentLevel);
                _view.UpdateItemRow(updatedVm);
                _view.ShowFeedback($"Updated {item.DisplayName} price to ${newRetailPrice:F2}", isError: false);
            }
        }

        private PriceMatrixItemViewModel BuildItemViewModel(ProductItem item, PricingMatrix pricing, int repLevel)
        {
            decimal retail = pricing.GetPrice(item.Id);
            decimal marginAmt = retail - item.BaseCost;
            float marginPct = retail > 0m ? (float)((marginAmt / retail) * 100m) : 0f;

            var productPrice = new ProductPrice(item.Id, item.BaseCost, item.SuggestedRetail, retail);
            var sensitivity = productPrice.EvaluateMarketSensitivity();

            string badge;
            string color;
            switch (sensitivity)
            {
                case PriceSensitivityCategory.SuperDeal:
                    badge = "Super Deal (+5 XP)";
                    color = "#4CAF50"; // Green
                    break;
                case PriceSensitivityCategory.FairPrice:
                    badge = "Prezzo Equo";
                    color = "#2196F3"; // Blue
                    break;
                case PriceSensitivityCategory.AcceptedMarkup:
                    badge = "Ricarico Accettato";
                    color = "#FF9800"; // Orange
                    break;
                case PriceSensitivityCategory.OverBudget:
                    badge = "Fuori Budget (-5 XP Walkout Risk)";
                    color = "#F44336"; // Red
                    break;
                default:
                    badge = "Normale";
                    color = "#9E9E9E";
                    break;
            }

            return new PriceMatrixItemViewModel
            {
                ProductId = item.Id,
                DisplayName = item.DisplayName,
                Category = item.Category.ToString(),
                BaseCost = item.BaseCost,
                SuggestedRetail = item.SuggestedRetail,
                CurrentRetail = retail,
                ProfitMarginAmount = marginAmt,
                ProfitMarginPercentage = marginPct,
                SensitivityFeedback = badge,
                SensitivityBadgeColor = color,
                IsUnlocked = UnlockMatrix.IsStockUnlocked(item.Id, repLevel, _catalogProvider)
            };
        }
    }
}
