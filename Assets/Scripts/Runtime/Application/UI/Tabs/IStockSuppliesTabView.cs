using System.Collections.Generic;

namespace OpticalShop.Application.UI.Tabs
{
    public interface IStockSuppliesTabView
    {
        void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems);
        void SetOrderSummary(decimal orderTotal, bool canAfford, bool isEmergencyCredit);
        void SetCreditDebtStatus(decimal outstandingDebt, decimal availableCash, bool isLimitedMode);
        void ShowFeedback(string message, bool isError = false);
    }
}
