using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class StockSuppliesTabPresenter
    {
        private readonly IStockSuppliesTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly ICatalogProvider _catalogProvider;
        private readonly Dictionary<string, int> _cartQuantities = new Dictionary<string, int>();

        public StockSuppliesTabPresenter(
            IStockSuppliesTabView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            ICatalogProvider catalogProvider = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _catalogProvider = catalogProvider;
        }

        public void Initialize()
        {
            _cartQuantities.Clear();
            RefreshView();
        }

        public void SetItemQuantity(string productId, int quantity)
        {
            _cartQuantities[productId] = Math.Max(0, quantity);
            RecalculateOrderSummary();
        }

        public void RefreshView()
        {
            var rep = _reputationRepository.GetReputationEngine();
            var items = new List<StockCatalogItemViewModel>();

            var catalogItems = _catalogProvider != null ? _catalogProvider.AllItems.Values : CatalogRegistry.AllItems.Values;
            foreach (var prod in catalogItems)
            {
                _cartQuantities.TryGetValue(prod.Id, out int qty);
                items.Add(new StockCatalogItemViewModel
                {
                    ProductId = prod.Id,
                    DisplayName = prod.DisplayName,
                    Category = prod.Category.ToString(),
                    UnitCost = prod.BaseCost,
                    IsUnlocked = UnlockMatrix.IsStockUnlocked(prod.Id, rep.CurrentLevel, _catalogProvider),
                    CurrentShelfStock = 0, // Provided by physical inventory counter adapter
                    OrderQuantity = qty
                });
            }

            _view.RenderCatalog(items);
            RecalculateOrderSummary();
        }

        public void SubmitOrder()
        {
            var wallet = _walletRepository.GetWallet();
            decimal totalCost = CalculateTotalOrderCost();

            if (totalCost <= 0m)
            {
                _view.ShowFeedback("Il carrello è vuoto. Seleziona almeno un articolo.", isError: true);
                return;
            }

            if (!wallet.CanAfford(totalCost))
            {
                var emergencyLines = new List<(ProductItem item, decimal lineCost)>();
                foreach (var kvp in _cartQuantities)
                {
                    if (kvp.Value <= 0) continue;
                    bool found = _catalogProvider != null
                        ? _catalogProvider.TryGetItem(kvp.Key, out var item)
                        : CatalogRegistry.TryGetItem(kvp.Key, out item);

                    if (!found || !Wallet.IsEmergencyCreditEligible(kvp.Key, _catalogProvider))
                    {
                        _view.ShowFeedback($"Fondi insufficienti. Totale: ${totalCost:F2}, Cassa: ${wallet.Balance:F2}.", isError: true);
                        return;
                    }

                    emergencyLines.Add((item, item.BaseCost * kvp.Value));
                }

                decimal cashBefore = wallet.Balance;
                decimal debtBefore = wallet.OutstandingCreditDebt;
                foreach (var line in emergencyLines)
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

                decimal cashUsed = cashBefore - wallet.Balance;
                decimal debtAdded = wallet.OutstandingCreditDebt - debtBefore;
                _walletRepository.SaveWallet(wallet);
                _cartQuantities.Clear();
                RefreshView();
                _view.ShowFeedback($"Ordine completato a credito (Cassa: ${cashUsed:F2}, Debito aggiunto: ${debtAdded:F2}). Consegna al mattino.", isError: false);
            }
            else
            {
                var debitRes = wallet.Debit(totalCost, TransactionType.StockProcurement, "Approvvigionamento stock laptop");
                if (debitRes.IsFailure)
                {
                    _view.ShowFeedback(debitRes.Error, isError: true);
                    return;
                }

                _walletRepository.SaveWallet(wallet);
                _cartQuantities.Clear();
                RefreshView();
                _view.ShowFeedback($"Ordine inviato con successo! Pagati ${totalCost:F2}. Scatoloni in arrivo domani mattina.", isError: false);
            }
        }

        private decimal CalculateTotalOrderCost()
        {
            decimal total = 0m;
            foreach (var kvp in _cartQuantities)
            {
                if (kvp.Value <= 0) continue;
                bool found = _catalogProvider != null
                    ? _catalogProvider.TryGetItem(kvp.Key, out var item)
                    : CatalogRegistry.TryGetItem(kvp.Key, out item);
                if (found)
                {
                    total += item.BaseCost * kvp.Value;
                }
            }
            return total;
        }

        private void RecalculateOrderSummary()
        {
            var wallet = _walletRepository.GetWallet();
            decimal total = CalculateTotalOrderCost();
            bool canAfford = wallet.CanAfford(total);
            bool isEmergency = wallet.Balance <= 0m && total > 0m;

            _view.SetOrderSummary(total, canAfford || isEmergency, isEmergency);
        }
    }
}
