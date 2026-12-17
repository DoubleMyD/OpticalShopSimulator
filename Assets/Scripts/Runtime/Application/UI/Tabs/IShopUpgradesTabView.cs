using System.Collections.Generic;

namespace OpticalShop.Application.UI.Tabs
{
    public interface IShopUpgradesTabView
    {
        void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades);
        void SetShopStatus(int storeCustomerCap, int totalShelfUnits, int maxShelfUnits, decimal outstandingCreditDebt, decimal availableCash, bool isLimitedMode);
        void ShowFeedback(string message, bool isError = false);
    }
}
