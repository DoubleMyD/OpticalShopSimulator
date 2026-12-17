namespace OpticalShop.Application.UI
{
    public enum LaptopTab
    {
        PriceMatrix = 0,
        StockAndSupplies = 1,
        FinancialReports = 2,
        RivalIntel = 3,
        ShopUpgrades = 4
    }

    /// <summary>
    /// Passive View contract for the Office Laptop Hub management console (GDD Section 10).
    /// </summary>
    public interface ILaptopHubView
    {
        void SetVisible(bool visible);
        void SelectTab(LaptopTab tab);
        void SetCashHeader(decimal balance);
        void SetDebtHeader(decimal outstandingCreditDebt);
        void SetReputationHeader(int level, string title, int xp);
        void SetLimitedMode(bool isLimitedMode, string bannerText);
    }
}
