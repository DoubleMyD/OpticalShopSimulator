using System;
using System.Collections.Generic;
using System.Globalization;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the Dual-Mode End-of-Day Summary overlay (UI-003):
    /// - ShiftSummary (Open -> Night): intraday financials, projected R_target check, walkouts, deferred level-up.
    /// - OvernightReport (Office Bed Night -> Morning): finalized DailyFinancialReportRecord, LuxOptic resolution,
    ///   bedtime sweep / morning deliveries / impulse auto-refill, incoming rival alert, and atomic save badge.
    /// </summary>
    public class EndOfDaySummaryPresenter
    {
        private readonly IEndOfDaySummaryView _view;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly ICatalogProvider _catalogProvider;
        private readonly Func<(int optical, int repair)?> _activeRosterCountsProvider;
        private readonly Action _onDismissed;

        private int _dayStartWalletTxIndex;
        private int _dayStartXp;
        private int _dayStartRepLevel = 1;
        private int _dailyWalkoutCount;
        private int _lastForcedCutoffRemainingCustomers;

        public bool IsVisible { get; private set; }
        public EndOfDaySummaryMode? CurrentMode { get; private set; }
        public EndOfDaySummaryViewModel CurrentViewModel { get; private set; }

        public EndOfDaySummaryPresenter(
            IEndOfDaySummaryView view,
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IRivalShopRepository rivalRepository,
            IShopProgressionRepository progressionRepository = null,
            ICatalogProvider catalogProvider = null,
            Func<(int optical, int repair)?> activeRosterCountsProvider = null,
            Action onDismissed = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _progressionRepository = progressionRepository;
            _catalogProvider = catalogProvider;
            _activeRosterCountsProvider = activeRosterCountsProvider;
            _onDismissed = onDismissed;

            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            ResetDayTracking(
                wallet?.History.Count ?? 0,
                rep?.CurrentXP ?? 0,
                rep?.CurrentLevel ?? 1);

            CurrentViewModel = new EndOfDaySummaryViewModel { IsVisible = false };
            _view.Render(CurrentViewModel);
        }

        public void ResetDayTracking(int walletTransactionCount, int currentXp, int currentRepLevel)
        {
            _dayStartWalletTxIndex = Math.Max(0, walletTransactionCount);
            _dayStartXp = Math.Max(0, currentXp);
            _dayStartRepLevel = Math.Max(1, currentRepLevel);
            _dailyWalkoutCount = 0;
            _lastForcedCutoffRemainingCustomers = 0;
        }

        public void RecordCustomerWalkout()
        {
            _dailyWalkoutCount++;
        }

        public void RecordForcedCloseRemainingCustomers(int remainingCustomerCount)
        {
            _lastForcedCutoffRemainingCustomers = Math.Max(0, remainingCustomerCount);
        }

        public void ShowShiftSummary()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var rival = _rivalRepository.GetRivalShop();
            if (dayCycle == null || wallet == null || rep == null || rival == null)
                return;

            var intraday = AggregateIntradayWallet(wallet);

            int snapshottedLevel = dayCycle.SnapshottedOpenRepLevel > 0
                ? dayCycle.SnapshottedOpenRepLevel
                : _dayStartRepLevel;

            (int actualOptical, int actualRepair) = ResolveRosterCounts(snapshottedLevel);
            decimal targetRevenue = EconomicBalanceModel.CalculateTargetGrossRevenue(
                snapshottedLevel,
                actualOptical,
                actualRepair,
                _catalogProvider);

            bool targetMet = EconomicBalanceModel.MeetsTargetGrossRevenue(intraday.CoreRevenue, targetRevenue);
            int xpEarned = rep.CurrentXP - _dayStartXp;
            int walkouts = _dailyWalkoutCount > 0
                ? _dailyWalkoutCount
                : (dayCycle.LastCloseWasForcedCutoff ? _lastForcedCutoffRemainingCustomers : 0);

            int levelBeforeNight = Math.Min(_dayStartRepLevel, snapshottedLevel);
            bool didLevelUp = rep.CurrentLevel > levelBeforeNight;

            string badgeText;
            bool isWarningBadge = false;
            bool isSuccessBadge = false;
            if (dayCycle.LastCloseWasForcedCutoff)
            {
                badgeText = UiStringKeys.EndOfDayBadgeForcedCutoff;
                isWarningBadge = true;
            }
            else if (dayCycle.LastCloseWasEarlyClose)
            {
                badgeText = UiStringKeys.EndOfDayBadgeEarlyClose;
                isSuccessBadge = true;
            }
            else
            {
                badgeText = UiStringKeys.EndOfDayBadgeNormalClose;
                isSuccessBadge = true;
            }

            string rivalSummary;
            string rivalSecondary = string.Empty;
            if (rival.BuyoutComplete)
            {
                rivalSummary = UiStringKeys.EndOfDayRivalAcquired;
            }
            else if (rival.Vitality <= 0f)
            {
                rivalSummary = UiStringKeys.EndOfDayRivalBankrupt;
            }
            else
            {
                rivalSummary = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayRivalProjectedFormat,
                    rival.Vitality,
                    rival.State);
                rivalSecondary = targetMet
                    ? UiStringKeys.EndOfDayTargetProjectedMet
                    : UiStringKeys.EndOfDayTargetProjectedMissed;
            }

            IsVisible = true;
            CurrentMode = EndOfDaySummaryMode.ShiftSummary;
            CurrentViewModel = new EndOfDaySummaryViewModel
            {
                IsVisible = true,
                Mode = EndOfDaySummaryMode.ShiftSummary,
                CompletedDay = dayCycle.CurrentDay,
                NextDay = dayCycle.CurrentDay,

                TitleText = string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDayShiftTitleFormat, dayCycle.CurrentDay),
                SubtitleText = UiStringKeys.EndOfDaySubtitleShift,
                StatusBadgeText = badgeText,
                IsWarningBadge = isWarningBadge,
                IsSuccessBadge = isSuccessBadge,
                ShowSavedBadge = false,
                SavedBadgeText = string.Empty,

                CoreServiceRevenue = intraday.CoreRevenue,
                TargetGrossRevenue = targetRevenue,
                AncillaryRevenue = intraday.AncillaryRevenue,
                TotalExpenses = intraday.TotalExpenses,
                NetProfit = intraday.NetProfit,
                EndingBalance = wallet.Balance,
                EndingCreditDebt = wallet.OutstandingCreditDebt,
                IsTargetMet = targetMet,
                IsNetProfitPositive = intraday.NetProfit >= 0m,

                CoreRevenueText = FormatCurrency(intraday.CoreRevenue),
                TargetRevenueText = FormatCurrency(targetRevenue),
                AncillaryRevenueText = FormatCurrency(intraday.AncillaryRevenue),
                TotalExpensesText = FormatCurrency(intraday.TotalExpenses),
                NetProfitText = FormatSignedCurrency(intraday.NetProfit),
                EndingBalanceText = FormatCurrency(wallet.Balance),
                CreditDebtText = FormatCurrency(wallet.OutstandingCreditDebt),
                ShowCreditDebtRow = wallet.OutstandingCreditDebt > 0m,

                CompletedSalesCount = intraday.SalesCount,
                CompletedRepairsCount = intraday.RepairsCount,
                WalkoutCount = walkouts,
                XpEarned = xpEarned,
                ReputationLevel = rep.CurrentLevel,
                ReputationTitle = rep.CurrentLevelInfo.Title,
                DidLevelUp = didLevelUp,
                LevelUpBannerText = didLevelUp
                    ? string.Format(
                        CultureInfo.InvariantCulture,
                        UiStringKeys.EndOfDayLevelUpBannerFormat,
                        levelBeforeNight,
                        rep.CurrentLevel,
                        rep.CurrentLevelInfo.Title)
                    : string.Empty,

                SalesRepairsText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDaySalesRepairsValueFormat,
                    intraday.SalesCount,
                    intraday.RepairsCount),
                WalkoutsText = walkouts.ToString(CultureInfo.InvariantCulture),
                ReputationText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayReputationValueFormat,
                    rep.CurrentLevel,
                    rep.CurrentLevelInfo.Title,
                    rep.CurrentXP),
                XpEarnedText = FormatXpDelta(xpEarned),

                RivalVitality = rival.Vitality,
                RivalSummaryText = rivalSummary,
                RivalSecondaryText = rivalSecondary,
                ShowRivalSecondaryText = !string.IsNullOrEmpty(rivalSecondary),

                ShowLogisticsSection = false,
                LogisticsSummaryText = string.Empty,
                HasRivalAlert = false,
                RivalAlertText = string.Empty,

                ContinueButtonText = UiStringKeys.EndOfDayContinueToNight
            };

            _view.Render(CurrentViewModel);
        }

        public void ShowOvernightReport(SleepAndAdvanceDayResult sleepResult)
        {
            if (sleepResult == null)
                return;

            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var rival = _rivalRepository.GetRivalShop();
            if (wallet == null || rep == null || rival == null)
                return;

            var report = FindFinancialReportForDay(sleepResult.CompletedDay);

            decimal coreRevenue = report?.CoreServiceRevenue ?? sleepResult.DailyCoreServiceRevenue;
            decimal targetRevenue = report?.TargetGrossRevenue ?? sleepResult.DailyTargetRevenue;
            decimal ancillaryRevenue = report?.AncillaryRevenue ?? 0m;
            decimal totalExpenses = report != null
                ? report.StockProcurementExpenses + report.UpgradeAndFixtureExpenses + report.SabotageAndFineExpenses
                : 0m;
            decimal netProfit = report?.NetProfit ?? (coreRevenue + ancillaryRevenue - totalExpenses);
            decimal endingBalance = report?.EndingBalance ?? wallet.Balance;
            decimal endingDebt = report?.EndingCreditDebt ?? wallet.OutstandingCreditDebt;
            int salesCount = report?.CompletedSalesCount ?? 0;
            int repairsCount = report?.CompletedRepairsCount ?? 0;
            int xpEarned = report?.XpEarned ?? (rep.CurrentXP - _dayStartXp);
            int walkouts = _dailyWalkoutCount > 0 ? _dailyWalkoutCount : _lastForcedCutoffRemainingCustomers;

            bool targetMet = EconomicBalanceModel.MeetsTargetGrossRevenue(coreRevenue, targetRevenue);
            bool didLevelUp = rep.CurrentLevel > _dayStartRepLevel;

            string rivalSummary = BuildOvernightRivalSummary(sleepResult.RivalResolution, rival);
            string logisticsSummary = BuildLogisticsSummary(sleepResult);
            string rivalAlert = BuildMorningRivalAlert(sleepResult);

            IsVisible = true;
            CurrentMode = EndOfDaySummaryMode.OvernightReport;
            CurrentViewModel = new EndOfDaySummaryViewModel
            {
                IsVisible = true,
                Mode = EndOfDaySummaryMode.OvernightReport,
                CompletedDay = sleepResult.CompletedDay,
                NextDay = sleepResult.NewDay,

                TitleText = string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDayOvernightTitleFormat, sleepResult.CompletedDay),
                SubtitleText = string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDaySubtitleOvernightFormat, sleepResult.NewDay),
                StatusBadgeText = string.Empty,
                IsWarningBadge = false,
                IsSuccessBadge = false,
                ShowSavedBadge = sleepResult.SaveMetadata != null,
                SavedBadgeText = sleepResult.SaveMetadata != null ? UiStringKeys.EndOfDayBadgeSaved : string.Empty,

                CoreServiceRevenue = coreRevenue,
                TargetGrossRevenue = targetRevenue,
                AncillaryRevenue = ancillaryRevenue,
                TotalExpenses = totalExpenses,
                NetProfit = netProfit,
                EndingBalance = endingBalance,
                EndingCreditDebt = endingDebt,
                IsTargetMet = targetMet,
                IsNetProfitPositive = netProfit >= 0m,

                CoreRevenueText = FormatCurrency(coreRevenue),
                TargetRevenueText = FormatCurrency(targetRevenue),
                AncillaryRevenueText = FormatCurrency(ancillaryRevenue),
                TotalExpensesText = FormatCurrency(totalExpenses),
                NetProfitText = FormatSignedCurrency(netProfit),
                EndingBalanceText = FormatCurrency(endingBalance),
                CreditDebtText = FormatCurrency(endingDebt),
                ShowCreditDebtRow = endingDebt > 0m,

                CompletedSalesCount = salesCount,
                CompletedRepairsCount = repairsCount,
                WalkoutCount = walkouts,
                XpEarned = xpEarned,
                ReputationLevel = rep.CurrentLevel,
                ReputationTitle = rep.CurrentLevelInfo.Title,
                DidLevelUp = didLevelUp,
                LevelUpBannerText = didLevelUp
                    ? string.Format(
                        CultureInfo.InvariantCulture,
                        UiStringKeys.EndOfDayLevelUpBannerFormat,
                        _dayStartRepLevel,
                        rep.CurrentLevel,
                        rep.CurrentLevelInfo.Title)
                    : string.Empty,

                SalesRepairsText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDaySalesRepairsValueFormat,
                    salesCount,
                    repairsCount),
                WalkoutsText = walkouts.ToString(CultureInfo.InvariantCulture),
                ReputationText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayReputationValueFormat,
                    rep.CurrentLevel,
                    rep.CurrentLevelInfo.Title,
                    rep.CurrentXP),
                XpEarnedText = FormatXpDelta(xpEarned),

                RivalVitality = rival.Vitality,
                RivalSummaryText = rivalSummary,
                RivalSecondaryText = string.Empty,
                ShowRivalSecondaryText = false,

                ShowLogisticsSection = true,
                LogisticsSummaryText = logisticsSummary,
                HasRivalAlert = !string.IsNullOrEmpty(rivalAlert),
                RivalAlertText = rivalAlert,

                ContinueButtonText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayContinueToMorningFormat,
                    sleepResult.NewDay)
            };

            // Prepare clean baselines for Day N+1
            ResetDayTracking(wallet.History.Count, rep.CurrentXP, rep.CurrentLevel);

            _view.Render(CurrentViewModel);
        }

        public void Dismiss()
        {
            if (!IsVisible)
                return;

            IsVisible = false;
            if (CurrentViewModel == null)
            {
                CurrentViewModel = new EndOfDaySummaryViewModel();
            }

            CurrentViewModel.IsVisible = false;
            _view.Render(CurrentViewModel);
            _onDismissed?.Invoke();
        }

        public void HideSilently()
        {
            IsVisible = false;
            if (CurrentViewModel == null)
            {
                CurrentViewModel = new EndOfDaySummaryViewModel();
            }

            CurrentViewModel.IsVisible = false;
            _view.Render(CurrentViewModel);
        }

        public bool HandleEscape()
        {
            if (!IsVisible)
                return false;

            Dismiss();
            return true;
        }

        private DailyFinancialReportRecord FindFinancialReportForDay(int day)
        {
            var history = _progressionRepository?.GetProgression()?.FinancialReportHistory;
            if (history == null || history.Count == 0)
                return null;

            for (int i = history.Count - 1; i >= 0; i--)
            {
                if (history[i] != null && history[i].Day == day)
                    return history[i];
            }

            return null;
        }

        private (int optical, int repair) ResolveRosterCounts(int snapshottedLevel)
        {
            var counts = _activeRosterCountsProvider?.Invoke();
            if (counts.HasValue)
            {
                return (Math.Max(0, counts.Value.optical), Math.Max(0, counts.Value.repair));
            }

            return EconomicBalanceModel.GetBaselineRosterCounts(snapshottedLevel);
        }

        private IntradayAggregation AggregateIntradayWallet(Wallet wallet)
        {
            int txStart = _dayStartWalletTxIndex <= wallet.History.Count ? _dayStartWalletTxIndex : 0;
            var result = new IntradayAggregation();

            for (int i = txStart; i < wallet.History.Count; i++)
            {
                var tx = wallet.History[i];
                if (tx == null)
                    continue;

                if (tx.Amount > 0m)
                {
                    if (EconomicBalanceModel.IsCoreServiceTransaction(tx.Type))
                        result.CoreRevenue += tx.Amount;
                    else
                        result.AncillaryRevenue += tx.Amount;

                    if (tx.Type == TransactionType.SaleFrame)
                        result.SalesCount++;
                    else if (tx.Type == TransactionType.RepairFee)
                        result.RepairsCount++;
                }
                else if (tx.Type == TransactionType.StockProcurement
                         || tx.Type == TransactionType.EmergencyCreditProcurement
                         || tx.Type == TransactionType.TestinaReplacement
                         || tx.Type == TransactionType.MachineUpgrade
                         || tx.Type == TransactionType.FurniturePurchase
                         || tx.Type == TransactionType.CommercialBuyoutDeed
                         || tx.Type == TransactionType.SabotageDeployment
                         || tx.Type == TransactionType.NightPatrolBribe)
                {
                    result.TotalExpenses += Math.Abs(tx.Amount);
                }
            }

            result.NetProfit = (result.CoreRevenue + result.AncillaryRevenue) - result.TotalExpenses;
            return result;
        }

        private static string BuildOvernightRivalSummary(DailyRivalResolutionResult res, RivalShop rival)
        {
            if (rival.BuyoutComplete)
                return UiStringKeys.EndOfDayRivalAcquired;

            if (rival.Vitality <= 0f)
                return UiStringKeys.EndOfDayRivalBankrupt;

            if (res.TargetMet)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayRivalTargetMetFormat,
                    res.VitalityDelta,
                    res.VitalityAfter,
                    rival.State);
            }

            if (res.RecoveryBlockedBySabotage)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayRivalBlockedFormat,
                    res.VitalityAfter,
                    rival.State);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                UiStringKeys.EndOfDayRivalRecoveredFormat,
                res.VitalityDelta,
                res.VitalityAfter,
                rival.State);
        }

        private static string BuildLogisticsSummary(SleepAndAdvanceDayResult sleepResult)
        {
            var lines = new List<string>();

            if (sleepResult.SafetyEjectionResult != null && sleepResult.SafetyEjectionResult.TotalCleared > 0)
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayLogisticsClearedFormat,
                    sleepResult.SafetyEjectionResult.ClearedFrames,
                    sleepResult.SafetyEjectionResult.ClearedLenses));
            }

            if (sleepResult.BedtimeSweepResult != null
                && (sleepResult.BedtimeSweepResult.SweptBoxCount > 0 || sleepResult.BedtimeSweepResult.SweptBoxUnits > 0))
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayLogisticsSweptFormat,
                    sleepResult.BedtimeSweepResult.SweptBoxCount,
                    sleepResult.BedtimeSweepResult.SweptBoxUnits));
            }

            if (sleepResult.MorningInventoryResult != null && sleepResult.MorningInventoryResult.DeliveredTotalUnits > 0)
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayLogisticsDeliveriesFormat,
                    sleepResult.MorningInventoryResult.DeliveredBoxCount,
                    sleepResult.MorningInventoryResult.DeliveredTotalUnits));
            }

            if (sleepResult.MorningInventoryResult != null && sleepResult.MorningInventoryResult.ImpulseUnitsRefilled > 0)
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.EndOfDayLogisticsImpulseFormat,
                    sleepResult.MorningInventoryResult.ImpulseUnitsRefilled));
            }

            return lines.Count > 0 ? string.Join("\n", lines) : UiStringKeys.EndOfDayLogisticsQuiet;
        }

        private static string BuildMorningRivalAlert(SleepAndAdvanceDayResult sleepResult)
        {
            if (sleepResult.MorningAttackResult == null)
                return string.Empty;

            if (sleepResult.MorningAttackResult.GraffitiSpawned)
                return UiStringKeys.EndOfDayAlertGraffiti;

            if (sleepResult.MorningAttackResult.PromoterSpawned)
                return UiStringKeys.EndOfDayAlertPromoter;

            return string.Empty;
        }

        private static string FormatCurrency(decimal amount)
        {
            return string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDayCurrencyFormat, amount);
        }

        private static string FormatSignedCurrency(decimal amount)
        {
            if (amount < 0m)
            {
                return string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDaySignedCurrencyNegativeFormat, Math.Abs(amount));
            }

            return string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDaySignedCurrencyPositiveFormat, amount);
        }

        private static string FormatXpDelta(int xpDelta)
        {
            if (xpDelta > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDayXpDeltaPositiveFormat, xpDelta);
            }

            return string.Format(CultureInfo.InvariantCulture, UiStringKeys.EndOfDayXpDeltaFormat, xpDelta);
        }

        private struct IntradayAggregation
        {
            public decimal CoreRevenue;
            public decimal AncillaryRevenue;
            public decimal TotalExpenses;
            public decimal NetProfit;
            public int SalesCount;
            public int RepairsCount;
        }
    }
}