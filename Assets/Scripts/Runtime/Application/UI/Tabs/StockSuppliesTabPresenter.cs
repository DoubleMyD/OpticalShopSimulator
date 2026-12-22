using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class StockSuppliesTabPresenter
    {
        private readonly IStockSuppliesTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly ICatalogProvider _catalogProvider;
        private readonly IInventoryService _inventoryService;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly Action _onWalletChanged;
        private readonly IDomainEventBus _eventBus;
        private readonly Dictionary<string, int> _cartQuantities = new Dictionary<string, int>(StringComparer.Ordinal);

        public bool IsLimitedMode => _dayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;

        public StockSuppliesTabPresenter(
            IStockSuppliesTabView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            ICatalogProvider catalogProvider = null,
            IInventoryService inventoryService = null,
            IShopProgressionRepository progressionRepository = null,
            IDayCycleRepository dayCycleRepository = null,
            Action onWalletChanged = null,
            IDomainEventBus eventBus = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _catalogProvider = catalogProvider;
            _inventoryService = inventoryService;
            _progressionRepository = progressionRepository;
            _dayCycleRepository = dayCycleRepository;
            _onWalletChanged = onWalletChanged;
            _eventBus = eventBus;
        }

        public void Initialize()
        {
            _cartQuantities.Clear();
            RefreshView();
        }

        public void SetItemQuantity(string productId, int quantity)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            if (string.IsNullOrWhiteSpace(productId))
                return;

            int allowance = _inventoryService != null
                ? _inventoryService.GetRemainingNightlyOrderAllowance(productId)
                : InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU;

            int sanitized = Math.Max(0, quantity);
            if (sanitized > allowance)
            {
                sanitized = allowance;
                _view.ShowFeedback(UiStringKeys.StockNightlyCapReached, isError: true);
            }

            _cartQuantities[productId] = sanitized;
            RecalculateOrderSummary();
        }

        public void RefreshView()
        {
            var rep = _reputationRepository.GetReputationEngine();
            var wallet = _walletRepository.GetWallet();
            var progression = _progressionRepository?.GetProgression();
            bool isLimited = IsLimitedMode;
            var items = new List<StockCatalogItemViewModel>();

            var catalogItems = _catalogProvider != null ? _catalogProvider.AllItems.Values : CatalogRegistry.AllItems.Values;
            foreach (var prod in catalogItems)
            {
                if (!IsOrderableCatalogItem(prod))
                    continue;

                bool isUnlocked = IsItemAvailableToOrder(prod, rep.CurrentLevel, progression, out string lockReason);
                _cartQuantities.TryGetValue(prod.Id, out int qty);

                int onHand = _inventoryService != null ? _inventoryService.GetOnHandQuantity(prod.Id) : 0;
                int inTransit = _inventoryService != null ? _inventoryService.GetInTransitQuantity(prod.Id) : 0;
                int allowance = _inventoryService != null
                    ? _inventoryService.GetRemainingNightlyOrderAllowance(prod.Id)
                    : InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU;

                items.Add(new StockCatalogItemViewModel
                {
                    ProductId = prod.Id,
                    DisplayName = prod.DisplayName,
                    Category = prod.Category.ToString(),
                    UnitCost = prod.BaseCost,
                    IsUnlocked = isUnlocked,
                    CurrentShelfStock = onHand,
                    InTransitStock = inTransit,
                    RemainingNightlyAllowance = allowance,
                    OrderQuantity = qty,
                    IsEmergencyCreditEligible = Wallet.IsEmergencyCreditEligible(prod.Id, _catalogProvider),
                    IsLimitedMode = isLimited,
                    LockReason = lockReason
                });
            }

            _view.RenderCatalog(items);
            _view.SetCreditDebtStatus(wallet.OutstandingCreditDebt, wallet.Balance, isLimited);
            RecalculateOrderSummary();
        }

        public void SubmitOrder()
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var progression = _progressionRepository?.GetProgression();

            var orderLines = new List<(ProductItem item, int quantity, decimal lineCost)>();
            decimal totalCost = 0m;

            foreach (var kvp in _cartQuantities)
            {
                if (kvp.Value <= 0)
                    continue;

                if (!TryGetCatalogItem(kvp.Key, out var item) || !IsOrderableCatalogItem(item))
                    continue;

                if (!IsItemAvailableToOrder(item, rep.CurrentLevel, progression, out string lockReason))
                {
                    _view.ShowFeedback(string.IsNullOrEmpty(lockReason) ? UiStringKeys.StockCutterHeadPrereqRequired : lockReason, isError: true);
                    return;
                }

                if (_inventoryService != null && kvp.Value > _inventoryService.GetRemainingNightlyOrderAllowance(item.Id))
                {
                    _view.ShowFeedback(UiStringKeys.StockNightlyCapReached, isError: true);
                    return;
                }

                decimal lineCost = item.BaseCost * kvp.Value;
                orderLines.Add((item, kvp.Value, lineCost));
                totalCost += lineCost;
            }

            if (orderLines.Count == 0 || totalCost <= 0m)
            {
                _view.ShowFeedback(UiStringKeys.StockCartEmptyError, isError: true);
                return;
            }

            if (!wallet.CanAfford(totalCost))
            {
                foreach (var line in orderLines)
                {
                    if (!Wallet.IsEmergencyCreditEligible(line.item.Id, _catalogProvider))
                    {
                        _view.ShowFeedback(string.Format(UiStringKeys.StockInsufficientFundsFormat, totalCost, wallet.Balance), isError: true);
                        return;
                    }
                }

                decimal cashBefore = wallet.Balance;
                decimal debtBefore = wallet.OutstandingCreditDebt;
                foreach (var line in orderLines)
                {
                    var creditRes = wallet.ProcureEmergencyOnCredit(
                        line.item.Id,
                        line.lineCost,
                        $"Emergency stock: {line.item.DisplayName}",
                        _catalogProvider);

                    if (creditRes.IsFailure)
                    {
                        _view.ShowFeedback(creditRes.Error, isError: true);
                        return;
                    }
                }

                foreach (var line in orderLines)
                {
                    _inventoryService?.OrderItems(line.item.Id, line.quantity);
                }

                decimal cashUsed = cashBefore - wallet.Balance;
                decimal debtAdded = wallet.OutstandingCreditDebt - debtBefore;
                _walletRepository.SaveWallet(wallet);
                PublishWalletEvents(wallet);
                foreach (var line in orderLines)
                {
                    _eventBus?.Publish(new ItemOrderedDomainEvent(line.item.Id, line.quantity, line.lineCost, isOnCredit: true));
                }
                _cartQuantities.Clear();
                RefreshView();
                _onWalletChanged?.Invoke();
                _view.ShowFeedback(string.Format(UiStringKeys.StockEmergencyCreditSuccessFormat, cashUsed, debtAdded), isError: false);
                return;
            }

            var debitRes = wallet.Debit(totalCost, TransactionType.StockProcurement, "Laptop stock procurement");
            if (debitRes.IsFailure)
            {
                _view.ShowFeedback(debitRes.Error, isError: true);
                return;
            }

            foreach (var line in orderLines)
            {
                _inventoryService?.OrderItems(line.item.Id, line.quantity);
            }

            _walletRepository.SaveWallet(wallet);
            PublishWalletEvents(wallet);
            foreach (var line in orderLines)
            {
                _eventBus?.Publish(new ItemOrderedDomainEvent(line.item.Id, line.quantity, line.lineCost, isOnCredit: false));
            }
            _cartQuantities.Clear();
            RefreshView();
            _onWalletChanged?.Invoke();
            _view.ShowFeedback(string.Format(UiStringKeys.StockOrderSuccessFormat, totalCost), isError: false);
        }

        public void RepayCreditDebt(decimal amount)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var wallet = _walletRepository.GetWallet();
            if (wallet.OutstandingCreditDebt <= 0m)
            {
                _view.ShowFeedback(UiStringKeys.StockNoDebtToRepay, isError: true);
                return;
            }

            decimal targetAmount = Math.Min(amount, wallet.OutstandingCreditDebt);
            if (!wallet.CanAfford(targetAmount))
            {
                _view.ShowFeedback(string.Format(UiStringKeys.StockInsufficientFundsForDebtFormat, targetAmount, wallet.Balance), isError: true);
                return;
            }

            var res = wallet.RepayCreditDebt(targetAmount);
            if (res.IsFailure)
            {
                _view.ShowFeedback(res.Error, isError: true);
                return;
            }

            _walletRepository.SaveWallet(wallet);
            PublishWalletEvents(wallet);
            RefreshView();
            _onWalletChanged?.Invoke();
            _view.ShowFeedback(string.Format(UiStringKeys.StockDebtRepaidFormat, targetAmount, wallet.OutstandingCreditDebt), isError: false);
        }

        private void PublishWalletEvents(Wallet wallet)
        {
            if (wallet == null || _eventBus == null)
                return;

            foreach (var ev in wallet.DomainEvents)
            {
                _eventBus.Publish(ev);
            }
            wallet.ClearDomainEvents();
        }

        public void RepayMaxAffordableCreditDebt()
        {
            var wallet = _walletRepository.GetWallet();
            if (wallet.OutstandingCreditDebt <= 0m)
            {
                RepayCreditDebt(0m);
                return;
            }

            decimal maxAffordable = Math.Min(wallet.Balance, wallet.OutstandingCreditDebt);
            if (maxAffordable <= 0m)
            {
                _view.ShowFeedback(string.Format(UiStringKeys.StockInsufficientFundsForDebtFormat, wallet.OutstandingCreditDebt, wallet.Balance), isError: true);
                return;
            }

            RepayCreditDebt(maxAffordable);
        }

        private bool IsItemAvailableToOrder(ProductItem prod, int repLevel, ShopProgressionState progression, out string lockReason)
        {
            lockReason = string.Empty;
            if (prod == null)
                return false;

            if (!UnlockMatrix.IsStockUnlocked(prod.Id, repLevel, _catalogProvider))
            {
                lockReason = string.Format(UiStringKeys.UpgradesRepRequiredFormat, prod.RequiredRepLevel);
                return false;
            }

            if (progression != null && prod.Category == ItemCategory.CutterTestina)
            {
                if (string.Equals(prod.Id, CatalogRegistry.TestinaCarbide.Id, StringComparison.Ordinal)
                    && !progression.HasUpgrade(ShopUpgradeCatalog.CutterT2CarbideId))
                {
                    lockReason = UiStringKeys.StockCutterHeadPrereqRequired;
                    return false;
                }

                if (string.Equals(prod.Id, CatalogRegistry.TestinaDiamond.Id, StringComparison.Ordinal)
                    && !progression.HasUpgrade(ShopUpgradeCatalog.CutterT3DiamondId))
                {
                    lockReason = UiStringKeys.StockCutterHeadPrereqRequired;
                    return false;
                }
            }

            return true;
        }

        private bool TryGetCatalogItem(string productId, out ProductItem item)
        {
            return _catalogProvider != null
                ? _catalogProvider.TryGetItem(productId, out item)
                : CatalogRegistry.TryGetItem(productId, out item);
        }

        private static bool IsOrderableCatalogItem(ProductItem prod)
        {
            return prod != null
                && (prod.Category == ItemCategory.Frame
                    || prod.Category == ItemCategory.Lens
                    || prod.Category == ItemCategory.Accessory
                    || prod.Category == ItemCategory.CutterTestina);
        }

        private decimal CalculateTotalOrderCost()
        {
            decimal total = 0m;
            foreach (var kvp in _cartQuantities)
            {
                if (kvp.Value <= 0)
                    continue;

                if (TryGetCatalogItem(kvp.Key, out var item) && IsOrderableCatalogItem(item))
                {
                    total += item.BaseCost * kvp.Value;
                }
            }
            return total;
        }

        private bool AreAllCartItemsEmergencyEligible()
        {
            bool hasItem = false;
            foreach (var kvp in _cartQuantities)
            {
                if (kvp.Value <= 0)
                    continue;

                hasItem = true;
                if (!Wallet.IsEmergencyCreditEligible(kvp.Key, _catalogProvider))
                    return false;
            }
            return hasItem;
        }

        private void RecalculateOrderSummary()
        {
            var wallet = _walletRepository.GetWallet();
            decimal total = CalculateTotalOrderCost();
            bool canAffordCash = wallet.CanAfford(total);
            bool isEmergency = !canAffordCash && total > 0m && AreAllCartItemsEmergencyEligible();

            _view.SetOrderSummary(total, !IsLimitedMode && (canAffordCash || isEmergency), isEmergency);
        }
    }
}
