using System;
using System.Globalization;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the Commercial Buyout Victory &amp; Free Play overlay (GDD §20.13, UI-005).
    /// Surfaces once upon acquiring LuxOptic Corp, summarizes career statistics (days played, total revenue,
    /// Perfect Fit exam count, reputation, cash reserves), and offers Continue in Free Play (default / [Esc])
    /// or Return to Menu.
    /// </summary>
    public class BuyoutEndingPresenter
    {
        private readonly IBuyoutEndingView _view;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly Action _onContinueFreePlay;
        private readonly Action _onReturnToMenu;

        private int _dayStartWalletTxIndex;

        public BuyoutEndingViewModel CurrentViewModel { get; private set; }
        public bool IsVisible { get; private set; }
        public bool HasShownEnding { get; private set; }

        public BuyoutEndingPresenter(
            IBuyoutEndingView view,
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IShopProgressionRepository progressionRepository,
            Action onContinueFreePlay = null,
            Action onReturnToMenu = null,
            int initialDayWalletTxStartIndex = 0)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _progressionRepository = progressionRepository ?? throw new ArgumentNullException(nameof(progressionRepository));
            _onContinueFreePlay = onContinueFreePlay;
            _onReturnToMenu = onReturnToMenu;
            _dayStartWalletTxIndex = Math.Max(0, initialDayWalletTxStartIndex);

            CurrentViewModel = BuildViewModel(isVisible: false);
            _view.Render(CurrentViewModel);
        }

        public BuyoutEndingViewModel ShowVictorySequence(bool force = false)
        {
            if (!force && HasShownEnding)
                return CurrentViewModel;

            HasShownEnding = true;
            IsVisible = true;
            CurrentViewModel = BuildViewModel(isVisible: true);
            _view.Render(CurrentViewModel);
            return CurrentViewModel;
        }

        public void ContinueInFreePlay()
        {
            if (!IsVisible)
                return;

            IsVisible = false;
            CurrentViewModel = BuildViewModel(isVisible: false);
            _view.Render(CurrentViewModel);
            _onContinueFreePlay?.Invoke();
        }

        public void ReturnToMenu()
        {
            if (!IsVisible)
                return;

            IsVisible = false;
            CurrentViewModel = BuildViewModel(isVisible: false);
            _view.Render(CurrentViewModel);
            _onReturnToMenu?.Invoke();
        }

        public bool HandleEscape()
        {
            if (!IsVisible)
                return false;

            ContinueInFreePlay();
            return true;
        }

        public void SyncCurrentDayWalletBaseline()
        {
            var wallet = _walletRepository.GetWallet();
            _dayStartWalletTxIndex = wallet != null && wallet.History != null ? wallet.History.Count : 0;
        }

        public void HandleDayAdvanced()
        {
            SyncCurrentDayWalletBaseline();
        }

        public void HandleGameLoaded(bool buyoutAlreadyComplete)
        {
            IsVisible = false;
            HasShownEnding = buyoutAlreadyComplete;
            SyncCurrentDayWalletBaseline();
            CurrentViewModel = BuildViewModel(isVisible: false);
            _view.Render(CurrentViewModel);
        }

        public void ResetForNewSession()
        {
            IsVisible = false;
            HasShownEnding = false;
            _dayStartWalletTxIndex = 0;
            CurrentViewModel = BuildViewModel(isVisible: false);
            _view.Render(CurrentViewModel);
        }

        private BuyoutEndingViewModel BuildViewModel(bool isVisible)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();
            var progression = _progressionRepository.GetProgression();

            int daysPlayed = Math.Max(1, dayCycle != null ? dayCycle.CurrentDay : 1);
            decimal totalRevenue = CalculateTotalRevenue(wallet, progression);
            int perfectFitCount = Math.Max(0, progression != null ? progression.LifetimePerfectFitCount : 0);
            int repLevel = reputation != null ? Math.Max(1, reputation.CurrentLevel) : 1;
            string repTitle = reputation?.CurrentLevelInfo?.Title ?? string.Empty;
            decimal cashBalance = Math.Max(0m, wallet != null ? wallet.Balance : 0m);

            string daysText = daysPlayed == 1
                ? UiStringKeys.BuyoutEndingDaySingular
                : string.Format(CultureInfo.InvariantCulture, UiStringKeys.BuyoutEndingDaysFormat, daysPlayed);

            string reputationText = string.IsNullOrWhiteSpace(repTitle)
                ? string.Format(CultureInfo.InvariantCulture, UiStringKeys.BuyoutEndingReputationLevelOnlyFormat, repLevel)
                : string.Format(CultureInfo.InvariantCulture, UiStringKeys.BuyoutEndingReputationFormat, repLevel, repTitle);

            return new BuyoutEndingViewModel
            {
                IsVisible = isVisible,
                BadgeText = UiStringKeys.BuyoutEndingBadge,
                TitleText = UiStringKeys.BuyoutEndingTitle,
                SequenceText = UiStringKeys.BuyoutEndingSequenceText,
                StatsSectionTitle = UiStringKeys.BuyoutEndingStatsTitle,
                FreePlayNoticeText = UiStringKeys.BuyoutEndingFreePlayNotice,
                DismissHintText = UiStringKeys.BuyoutEndingDismissHint,

                DaysPlayed = daysPlayed,
                TotalRevenue = totalRevenue,
                PerfectFitCount = perfectFitCount,
                ReputationLevel = repLevel,
                ReputationTitle = repTitle,
                FinalCashBalance = cashBalance,

                DaysPlayedText = daysText,
                TotalRevenueText = FormatCurrency(totalRevenue),
                PerfectFitCountText = perfectFitCount.ToString(CultureInfo.InvariantCulture),
                ReputationText = reputationText,
                FinalCashText = FormatCurrency(cashBalance),

                ContinueFreePlayButtonText = UiStringKeys.BuyoutEndingContinueFreePlayButton,
                ReturnToMenuButtonText = UiStringKeys.BuyoutEndingReturnToMenuButton
            };
        }

        private decimal CalculateTotalRevenue(Wallet wallet, ShopProgressionState progression)
        {
            decimal total = 0m;

            if (progression != null && progression.FinancialReportHistory != null)
            {
                for (int i = 0; i < progression.FinancialReportHistory.Count; i++)
                {
                    var report = progression.FinancialReportHistory[i];
                    if (report == null)
                        continue;

                    total += Math.Max(0m, report.CoreServiceRevenue);
                    total += Math.Max(0m, report.AncillaryRevenue);
                }
            }

            if (wallet != null && wallet.History != null)
            {
                int startIndex = _dayStartWalletTxIndex <= wallet.History.Count
                    ? Math.Max(0, _dayStartWalletTxIndex)
                    : 0;

                for (int i = startIndex; i < wallet.History.Count; i++)
                {
                    var tx = wallet.History[i];
                    if (tx != null && tx.Amount > 0m)
                    {
                        total += tx.Amount;
                    }
                }
            }

            return total;
        }

        private static string FormatCurrency(decimal amount)
        {
            return string.Format(CultureInfo.InvariantCulture, UiStringKeys.BuyoutEndingCurrencyFormat, Math.Max(0m, amount));
        }
    }
}
