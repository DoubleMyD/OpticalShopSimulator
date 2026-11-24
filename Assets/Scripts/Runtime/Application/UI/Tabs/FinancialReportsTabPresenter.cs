using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class FinancialReportsTabPresenter
    {
        private readonly IFinancialReportsTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IReputationRepository _reputationRepository;

        public FinancialReportsTabPresenter(
            IFinancialReportsTabView view,
            IWalletRepository walletRepository,
            IDayCycleRepository dayCycleRepository,
            IReputationRepository reputationRepository)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _dayCycleRepository = dayCycleRepository;
            _reputationRepository = reputationRepository;
        }

        public void RefreshReport()
        {
            var wallet = _walletRepository.GetWallet();
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var rep = _reputationRepository.GetReputationEngine();

            decimal targetGross = EconomicBalanceModel.CalculateTargetGrossRevenue(rep.CurrentLevel);

            decimal grossIncome = 0m;
            decimal stockCost = 0m;
            decimal sabotageCost = 0m;
            int salesCount = 0;

            var report = new FinancialReportViewModel
            {
                InGameDay = dayCycle.CurrentDay,
                TargetGrossRevenue = targetGross
            };

            foreach (var tx in wallet.History)
            {
                if (tx.Amount > 0m)
                {
                    grossIncome += tx.Amount;
                    if (tx.Type == TransactionType.SaleFrame || tx.Type == TransactionType.SaleLens || tx.Type == TransactionType.RepairFee)
                    {
                        salesCount++;
                    }
                }
                else if (tx.Type == TransactionType.StockProcurement || tx.Type == TransactionType.EmergencyCreditProcurement)
                {
                    stockCost += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.SabotageDeployment || tx.Type == TransactionType.NightPatrolBribe)
                {
                    sabotageCost += Math.Abs(tx.Amount);
                }

                report.RecentTransactions.Add(new TransactionRowViewModel
                {
                    TimeText = tx.TimestampUtc.ToString("HH:mm"),
                    Description = tx.Description,
                    Amount = tx.Amount,
                    IsIncome = tx.Amount > 0m
                });
            }

            report.GrossRevenue = grossIncome;
            report.ProcurementExpenses = stockCost;
            report.SabotageAndBribesExpenses = sabotageCost;
            report.NetProfit = grossIncome - (stockCost + sabotageCost);
            report.CompletedSalesCount = salesCount;

            _view.RenderReport(report);
        }
    }
}
