using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI.Tabs;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Master Presenter orchestrating the Laptop Hub management console (GDD Section 10).
    /// Coordinates the 5 sub-tab presenters and maintains high-level hub navigation.
    /// Pure C# application service.
    /// </summary>
    public class LaptopHubPresenter
    {
        private readonly ILaptopHubView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;

        public PriceMatrixTabPresenter PriceMatrixPresenter { get; }
        public StockSuppliesTabPresenter StockSuppliesPresenter { get; }
        public FinancialReportsTabPresenter FinancialReportsPresenter { get; }
        public RivalIntelTabPresenter RivalIntelPresenter { get; }
        public ShopUpgradesTabPresenter ShopUpgradesPresenter { get; }

        public LaptopTab CurrentTab { get; private set; } = LaptopTab.PriceMatrix;

        public LaptopHubPresenter(
            ILaptopHubView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            PriceMatrixTabPresenter priceMatrixPresenter,
            StockSuppliesTabPresenter stockSuppliesPresenter,
            FinancialReportsTabPresenter financialReportsPresenter,
            RivalIntelTabPresenter rivalIntelPresenter,
            ShopUpgradesTabPresenter shopUpgradesPresenter)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;

            PriceMatrixPresenter = priceMatrixPresenter;
            StockSuppliesPresenter = stockSuppliesPresenter;
            FinancialReportsPresenter = financialReportsPresenter;
            RivalIntelPresenter = rivalIntelPresenter;
            ShopUpgradesPresenter = shopUpgradesPresenter;
        }

        public void OpenHub()
        {
            _view.SetVisible(true);
            RefreshHeader();
            SwitchTab(CurrentTab);
        }

        public void CloseHub()
        {
            _view.SetVisible(false);
        }

        public void SwitchTab(LaptopTab tab)
        {
            CurrentTab = tab;
            _view.SelectTab(tab);
            RefreshHeader();

            switch (tab)
            {
                case LaptopTab.PriceMatrix:
                    PriceMatrixPresenter.RefreshAll();
                    break;
                case LaptopTab.StockAndSupplies:
                    StockSuppliesPresenter.RefreshView();
                    break;
                case LaptopTab.FinancialReports:
                    FinancialReportsPresenter.RefreshReport();
                    break;
                case LaptopTab.RivalIntel:
                    RivalIntelPresenter.RefreshView();
                    break;
                case LaptopTab.ShopUpgrades:
                    ShopUpgradesPresenter.RefreshView();
                    break;
            }
        }

        public void RefreshHeader()
        {
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();

            _view.SetCashHeader(wallet.Balance);
            _view.SetReputationHeader(rep.CurrentLevel, rep.CurrentLevelInfo.Title, rep.CurrentXP);
        }
    }
}
