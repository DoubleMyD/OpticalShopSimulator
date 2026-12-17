using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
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
        private readonly IDayCycleRepository _dayCycleRepository;

        public bool IsLimitedMode => _dayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;

        public PriceMatrixTabPresenter(
            IPriceMatrixTabView view,
            IPricingRepository pricingRepository,
            IReputationRepository reputationRepository,
            UpdateProductPriceUseCase updatePriceUseCase,
            ICatalogProvider catalogProvider = null,
            IDayCycleRepository dayCycleRepository = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _pricingRepository = pricingRepository;
            _reputationRepository = reputationRepository;
            _updatePriceUseCase = updatePriceUseCase;
            _catalogProvider = catalogProvider;
            _dayCycleRepository = dayCycleRepository;
        }

        public void Initialize()
        {
            RefreshAll();
        }

        public void RefreshAll()
        {
            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            bool isLimited = IsLimitedMode;
            var list = new List<PriceMatrixItemViewModel>();

            var items = _catalogProvider != null ? _catalogProvider.AllItems.Values : CatalogRegistry.AllItems.Values;
            foreach (var item in items)
            {
                if (!IsRetailCatalogItem(item))
                    continue;

                list.Add(BuildItemViewModel(item, pricing, rep.CurrentLevel, isLimited));
            }

            _view.Render(list);
        }

        public void HandlePriceChange(string productId, decimal newRetailPrice)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                RefreshAll();
                return;
            }

            var result = _updatePriceUseCase.Execute(productId, newRetailPrice);
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                RefreshSingleRow(productId);
                return;
            }

            RefreshSingleRowAndNotify(productId, newRetailPrice);
        }

        public void AdjustPriceByStep(string productId, int dollarDelta)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var pricing = _pricingRepository.GetPricingMatrix();
            decimal current = pricing.GetPrice(productId);
            decimal target = Math.Max(0m, decimal.Truncate(current) + dollarDelta);
            HandlePriceChange(productId, target);
        }

        public void ApplyPreset(string productId, PricePreset preset)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var result = _updatePriceUseCase.ExecutePreset(productId, preset);
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            if (TryGetItem(productId, out var item))
            {
                var updatedVm = BuildItemViewModel(item, pricing, rep.CurrentLevel, IsLimitedMode);
                _view.UpdateItemRow(updatedVm);
                _view.ShowFeedback(string.Format(UiStringKeys.PricePresetAppliedFormat, GetPresetDisplayName(preset), item.DisplayName), isError: false);
            }
        }

        public void ApplyPresetToAll(PricePreset preset)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var pricing = _pricingRepository.GetPricingMatrix();
            pricing.ApplyPresetToAllOpticalSkus(preset);
            _pricingRepository.SavePricingMatrix(pricing);

            RefreshAll();
            _view.ShowFeedback(string.Format(UiStringKeys.PricePresetAppliedAllFormat, GetPresetDisplayName(preset)), isError: false);
        }

        private void RefreshSingleRow(string productId)
        {
            if (!TryGetItem(productId, out var item) || !IsRetailCatalogItem(item))
                return;

            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            _view.UpdateItemRow(BuildItemViewModel(item, pricing, rep.CurrentLevel, IsLimitedMode));
        }

        private void RefreshSingleRowAndNotify(string productId, decimal newRetailPrice)
        {
            if (!TryGetItem(productId, out var item))
                return;

            var pricing = _pricingRepository.GetPricingMatrix();
            var rep = _reputationRepository.GetReputationEngine();
            var updatedVm = BuildItemViewModel(item, pricing, rep.CurrentLevel, IsLimitedMode);
            _view.UpdateItemRow(updatedVm);
            _view.ShowFeedback(string.Format(UiStringKeys.PriceUpdatedFeedbackFormat, item.DisplayName, newRetailPrice), isError: false);
        }

        private bool TryGetItem(string productId, out ProductItem item)
        {
            return _catalogProvider != null
                ? _catalogProvider.TryGetItem(productId, out item)
                : CatalogRegistry.TryGetItem(productId, out item);
        }

        private static bool IsRetailCatalogItem(ProductItem item)
        {
            return item != null
                && (item.Category == ItemCategory.Frame
                    || item.Category == ItemCategory.Lens
                    || item.Category == ItemCategory.Accessory);
        }

        private static string GetPresetDisplayName(PricePreset preset)
        {
            switch (preset)
            {
                case PricePreset.SuperDealMinus10:
                    return UiStringKeys.PricePresetSuperDeal;
                case PricePreset.MarginPlus15:
                    return UiStringKeys.PricePresetPlus15Margin;
                case PricePreset.SuggestedRetail:
                default:
                    return UiStringKeys.PricePresetSuggestedRetail;
            }
        }

        private PriceMatrixItemViewModel BuildItemViewModel(ProductItem item, PricingMatrix pricing, int repLevel, bool isLimitedMode)
        {
            decimal retail = pricing.GetPrice(item.Id);
            decimal marginAmt = retail - item.BaseCost;
            float marginPct = retail > 0m ? (float)((marginAmt / retail) * 100m) : 0f;
            bool isImpulse = item.Category == ItemCategory.Accessory;
            bool isUnlocked = UnlockMatrix.IsStockUnlocked(item.Id, repLevel, _catalogProvider);

            string badge;
            string color;
            if (isImpulse)
            {
                badge = UiStringKeys.PriceSensitivityFixedImpulse;
                color = "#9E9E9E";
            }
            else
            {
                var productPrice = new ProductPrice(item.Id, item.BaseCost, item.SuggestedRetail, retail);
                var sensitivity = productPrice.EvaluateMarketSensitivity();
                switch (sensitivity)
                {
                    case PriceSensitivityCategory.SuperDeal:
                        badge = UiStringKeys.PriceSensitivitySuperDeal;
                        color = "#4CAF50";
                        break;
                    case PriceSensitivityCategory.FairPrice:
                        badge = UiStringKeys.PriceSensitivityFairPrice;
                        color = "#2196F3";
                        break;
                    case PriceSensitivityCategory.AcceptedMarkup:
                        badge = UiStringKeys.PriceSensitivityAcceptedMarkup;
                        color = "#FF9800";
                        break;
                    case PriceSensitivityCategory.OverBudget:
                        badge = UiStringKeys.PriceSensitivityOverBudget;
                        color = "#F44336";
                        break;
                    default:
                        badge = UiStringKeys.PriceSensitivityFairPrice;
                        color = "#9E9E9E";
                        break;
                }
            }

            bool budgetAccepts = item.SuggestedRetail <= 0m || retail <= item.SuggestedRetail * CustomerArchetype.Risparmiatore.BudgetMultiplierMax;
            bool standardAccepts = item.SuggestedRetail <= 0m || retail <= item.SuggestedRetail * CustomerArchetype.Standard.BudgetMultiplierMax;
            bool proAccepts = item.SuggestedRetail <= 0m || retail <= item.SuggestedRetail * CustomerArchetype.Professionista.BudgetMultiplierMax;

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
                IsUnlocked = isUnlocked,
                IsEditable = isUnlocked && !isImpulse && !isLimitedMode,
                IsImpulseAccessory = isImpulse,
                IsLimitedMode = isLimitedMode,
                SuperDealPresetPrice = isImpulse ? item.SuggestedRetail : PricingMatrix.CalculatePresetPrice(item.SuggestedRetail, PricePreset.SuperDealMinus10),
                MarginPlus15PresetPrice = isImpulse ? item.SuggestedRetail : PricingMatrix.CalculatePresetPrice(item.SuggestedRetail, PricePreset.MarginPlus15),
                BudgetConsciousAccepts = budgetAccepts,
                StandardAccepts = standardAccepts,
                ProfessionalAccepts = proAccepts
            };
        }
    }
}
