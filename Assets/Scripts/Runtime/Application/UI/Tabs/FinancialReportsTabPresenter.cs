using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class FinancialReportsTabPresenter
    {
        private readonly IFinancialReportsTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly ICatalogProvider _catalogProvider;

        public FinancialReportsTabPresenter(
            IFinancialReportsTabView view,
            IWalletRepository walletRepository,
            IDayCycleRepository dayCycleRepository,
            IReputationRepository reputationRepository,
            IShopProgressionRepository progressionRepository = null,
            ICatalogProvider catalogProvider = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _dayCycleRepository = dayCycleRepository;
            _reputationRepository = reputationRepository;
            _progressionRepository = progressionRepository;
            _catalogProvider = catalogProvider;
        }

        public void RefreshReport()
        {
            var wallet = _walletRepository.GetWallet();
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var rep = _reputationRepository.GetReputationEngine();
            var progression = _progressionRepository?.GetProgression();

            decimal targetGross = EconomicBalanceModel.CalculateTargetGrossRevenue(rep.CurrentLevel, _catalogProvider);

            decimal coreRevenue = 0m;
            decimal ancillaryRevenue = 0m;
            decimal stockCost = 0m;
            decimal upgradeCost = 0m;
            decimal sabotageCost = 0m;
            decimal debtRepaid = 0m;
            int salesCount = 0;
            int repairsCount = 0;

            var report = new FinancialReportViewModel
            {
                InGameDay = dayCycle.CurrentDay,
                TargetGrossRevenue = targetGross,
                OutstandingCreditDebt = wallet.OutstandingCreditDebt,
                CurrentReputationLevel = rep.CurrentLevel,
                CurrentXP = rep.CurrentXP,
                PendingLevel = rep.PendingLevel
            };

            foreach (var tx in wallet.History)
            {
                if (tx.Amount > 0m)
                {
                    if (EconomicBalanceModel.IsCoreServiceTransaction(tx.Type))
                    {
                        coreRevenue += tx.Amount;
                    }
                    else
                    {
                        ancillaryRevenue += tx.Amount;
                    }

                    if (tx.Type == TransactionType.SaleFrame)
                    {
                        salesCount++;
                    }
                    else if (tx.Type == TransactionType.RepairFee)
                    {
                        repairsCount++;
                    }
                }
                else if (tx.Type == TransactionType.StockProcurement
                         || tx.Type == TransactionType.EmergencyCreditProcurement
                         || tx.Type == TransactionType.TestinaReplacement)
                {
                    stockCost += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.MachineUpgrade
                         || tx.Type == TransactionType.FurniturePurchase
                         || tx.Type == TransactionType.CommercialBuyoutDeed)
                {
                    upgradeCost += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.SabotageDeployment
                         || tx.Type == TransactionType.NightPatrolBribe)
                {
                    sabotageCost += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.CreditDebtRepayment)
                {
                    debtRepaid += Math.Abs(tx.Amount);
                }

                report.RecentTransactions.Add(new TransactionRowViewModel
                {
                    TimeText = tx.TimestampUtc.ToString("HH:mm"),
                    Description = tx.Description,
                    Amount = tx.Amount,
                    IsIncome = tx.Amount > 0m
                });
            }

            decimal grossIncome = coreRevenue + ancillaryRevenue;
            report.CoreServiceRevenue = coreRevenue;
            report.AncillaryRevenue = ancillaryRevenue;
            report.GrossRevenue = grossIncome;
            report.ProcurementExpenses = stockCost;
            report.UpgradeAndFixtureExpenses = upgradeCost;
            report.SabotageAndBribesExpenses = sabotageCost;
            report.CreditDebtRepayments = debtRepaid;
            report.NetProfit = grossIncome - (stockCost + upgradeCost + sabotageCost);
            report.CompletedSalesCount = salesCount;
            report.CompletedRepairsCount = repairsCount;

            if (progression != null && progression.FinancialReportHistory != null)
            {
                for (int i = progression.FinancialReportHistory.Count - 1; i >= 0; i--)
                {
                    var hist = progression.FinancialReportHistory[i];
                    if (hist == null)
                        continue;

                    report.HistoricalReports.Add(new HistoricalDayReportViewModel
                    {
                        Day = hist.Day,
                        CoreServiceRevenue = hist.CoreServiceRevenue,
                        AncillaryRevenue = hist.AncillaryRevenue,
                        TargetGrossRevenue = hist.TargetGrossRevenue,
                        NetProfit = hist.NetProfit,
                        CompletedSalesCount = hist.CompletedSalesCount,
                        CompletedRepairsCount = hist.CompletedRepairsCount,
                        XpEarned = hist.XpEarned
                    });
                }
            }

            _view.RenderReport(report);
        }
    }
}
