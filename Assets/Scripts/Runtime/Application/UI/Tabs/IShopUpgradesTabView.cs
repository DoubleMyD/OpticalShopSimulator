using System.Collections.Generic;

namespace OpticalShop.Application.UI.Tabs
{
    public interface IShopUpgradesTabView
    {
        void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades);
        void ShowFeedback(string message, bool isError = false);
    }
}
