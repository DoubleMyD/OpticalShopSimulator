using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Master Presenter orchestrating the Laptop Hub management console (GDD Section 10).
    /// Coordinates the 5 sub-tab presenters, enforces Open-phase Limited Mode (D12),
    /// and maintains high-level hub navigation.
    /// Pure C# application service.
    /// </summary>
    public class LaptopHubPresenter
    {
        private readonly ILaptopHubView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDayCycleRepository _dayCycleRepository;

        public PriceMatrixTabPresenter PriceMatrixPresenter { get; }
        public StockSuppliesTabPresenter StockSuppliesPresenter { get; }
        public FinancialReportsTabPresenter FinancialReportsPresenter { get; }
        public RivalIntelTabPresenter RivalIntelPresenter { get; }
        public ShopUpgradesTabPresenter ShopUpgradesPresenter { get; }

        public LaptopTab CurrentTab { get; private set; } = LaptopTab.PriceMatrix;
        public bool IsOpen { get; private set; }
        public bool IsLimitedMode => _dayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;

        public event Action OnHubOpened;
        public event Action<LaptopTab> OnTabSelected;

        public LaptopHubPresenter(
            ILaptopHubView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            PriceMatrixTabPresenter priceMatrixPresenter,
            StockSuppliesTabPresenter stockSuppliesPresenter,
            FinancialReportsTabPresenter financialReportsPresenter,
            RivalIntelTabPresenter rivalIntelPresenter,
            ShopUpgradesTabPresenter shopUpgradesPresenter,
            IDayCycleRepository dayCycleRepository = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _dayCycleRepository = dayCycleRepository;

            PriceMatrixPresenter = priceMatrixPresenter;
            StockSuppliesPresenter = stockSuppliesPresenter;
            FinancialReportsPresenter = financialReportsPresenter;
            RivalIntelPresenter = rivalIntelPresenter;
            ShopUpgradesPresenter = shopUpgradesPresenter;
        }

        public void OpenHub()
        {
            IsOpen = true;
            _view.SetVisible(true);
            RefreshHeader();
            OnHubOpened?.Invoke();
            SwitchTab(CurrentTab);
        }

        public void CloseHub()
        {
            IsOpen = false;
            _view.SetVisible(false);
        }

        public void SwitchTab(LaptopTab tab)
        {
            CurrentTab = tab;
            _view.SelectTab(tab);
            RefreshActiveView();
            OnTabSelected?.Invoke(tab);
        }

        public void RefreshActiveView()
        {
            RefreshHeader();

            switch (CurrentTab)
            {
                case LaptopTab.PriceMatrix:
                    PriceMatrixPresenter?.RefreshAll();
                    break;
                case LaptopTab.StockAndSupplies:
                    StockSuppliesPresenter?.RefreshView();
                    break;
                case LaptopTab.FinancialReports:
                    FinancialReportsPresenter?.RefreshReport();
                    break;
                case LaptopTab.RivalIntel:
                    RivalIntelPresenter?.RefreshView();
                    break;
                case LaptopTab.ShopUpgrades:
                    ShopUpgradesPresenter?.RefreshView();
                    break;
            }
        }

        public void RefreshHeader()
        {
            var wallet = _walletRepository?.GetWallet();
            var rep = _reputationRepository?.GetReputationEngine();

            if (wallet != null)
            {
                _view.SetCashHeader(wallet.Balance);
                _view.SetDebtHeader(wallet.OutstandingCreditDebt);
            }

            if (rep != null)
            {
                _view.SetReputationHeader(rep.CurrentLevel, rep.CurrentLevelInfo.Title, rep.CurrentXP);
            }

            bool limited = IsLimitedMode;
            _view.SetLimitedMode(limited, limited ? UiStringKeys.LaptopLimitedModeBanner : string.Empty);
        }
    }
}
