using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class FinancialReportsTabViewAdapter : MonoBehaviour, IFinancialReportsTabView
    {
        private VisualElement _container;
        private Label _lblDay;
        private Label _lblGrossRevenue;
        private Label _lblAncillaryRevenue;
        private Label _lblTargetRevenue;
        private Label _lblProcurementCosts;
        private Label _lblUpgradeCosts;
        private Label _lblSabotageCosts;
        private Label _lblDebtBalance;
        private Label _lblNetProfit;
        private Label _lblSalesRepairsXp;
        private Label _lblPendingLevelUp;
        private ScrollView _txScrollView;

        public void Bind(VisualElement tabRoot, FinancialReportsTabPresenter presenter)
        {
            _container = tabRoot;
            _lblDay = tabRoot.Q<Label>("report-day");
            _lblGrossRevenue = tabRoot.Q<Label>("report-gross-revenue");
            _lblTargetRevenue = tabRoot.Q<Label>("report-target-revenue");
            _lblProcurementCosts = tabRoot.Q<Label>("report-procurement");
            _lblSabotageCosts = tabRoot.Q<Label>("report-sabotage");
            _lblNetProfit = tabRoot.Q<Label>("report-net-profit");
            _txScrollView = tabRoot.Q<ScrollView>("report-tx-scroll");

            _lblAncillaryRevenue = EnsureSubLabel("report-ancillary-revenue", _lblGrossRevenue);
            _lblUpgradeCosts = EnsureSubLabel("report-upgrades-fixtures", _lblProcurementCosts);
            _lblDebtBalance = EnsureSubLabel("report-debt-balance", _lblSabotageCosts);
            _lblSalesRepairsXp = EnsureSubLabel("report-sales-repairs-xp", _lblNetProfit);
            _lblPendingLevelUp = EnsureSubLabel("report-pending-level-up", _lblSalesRepairsXp);
        }

        private Label EnsureSubLabel(string name, VisualElement insertAfter)
        {
            if (_container == null)
                return null;

            var existing = _container.Q<Label>(name);
            if (existing != null)
                return existing;

            var lbl = new Label { name = name };
            lbl.style.color = new Color(0.82f, 0.86f, 0.91f);
            lbl.style.marginBottom = 4;

            int idx = insertAfter != null ? _container.IndexOf(insertAfter) + 1 : 0;
            _container.Insert(Mathf.Clamp(idx, 0, _container.childCount), lbl);
            return lbl;
        }

        public void RenderReport(FinancialReportViewModel report)
        {
            if (report == null)
                return;

            if (_lblDay != null)
                _lblDay.text = string.Format(UiStringKeys.FinanceReportHeaderFormat, report.InGameDay);
            if (_lblGrossRevenue != null)
                _lblGrossRevenue.text = string.Format(UiStringKeys.FinanceCoreRevenueFormat, report.CoreServiceRevenue);
            if (_lblAncillaryRevenue != null)
                _lblAncillaryRevenue.text = string.Format(UiStringKeys.FinanceAncillaryRevenueFormat, report.AncillaryRevenue);
            if (_lblTargetRevenue != null)
                _lblTargetRevenue.text = string.Format(UiStringKeys.FinanceTargetRevenueFormat, report.TargetGrossRevenue);
            if (_lblProcurementCosts != null)
                _lblProcurementCosts.text = string.Format(UiStringKeys.FinanceStockProcurementFormat, report.ProcurementExpenses);
            if (_lblUpgradeCosts != null)
                _lblUpgradeCosts.text = string.Format(UiStringKeys.FinanceUpgradesFixturesFormat, report.UpgradeAndFixtureExpenses);
            if (_lblSabotageCosts != null)
                _lblSabotageCosts.text = string.Format(UiStringKeys.FinanceSabotageFinesFormat, report.SabotageAndBribesExpenses);
            if (_lblDebtBalance != null)
                _lblDebtBalance.text = string.Format(UiStringKeys.FinanceDebtBalanceFormat, report.OutstandingCreditDebt, report.CreditDebtRepayments);

            if (_lblNetProfit != null)
            {
                _lblNetProfit.text = string.Format(UiStringKeys.FinanceNetProfitFormat, report.NetProfit);
                _lblNetProfit.style.color = report.NetProfit >= 0m ? Color.green : Color.red;
            }

            if (_lblSalesRepairsXp != null)
            {
                _lblSalesRepairsXp.text = string.Format(
                    UiStringKeys.FinanceSalesRepairsXpFormat,
                    report.CompletedSalesCount,
                    report.CompletedRepairsCount,
                    report.CurrentReputationLevel,
                    report.CurrentXP);
            }

            if (_lblPendingLevelUp != null)
            {
                bool hasPending = report.PendingLevel > report.CurrentReputationLevel;
                _lblPendingLevelUp.style.display = hasPending ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasPending)
                {
                    _lblPendingLevelUp.text = string.Format(UiStringKeys.FinancePendingLevelUpFormat, report.PendingLevel);
                    _lblPendingLevelUp.style.color = new Color(0.95f, 0.85f, 0.45f);
                }
            }

            if (_txScrollView != null)
            {
                _txScrollView.Clear();

                if (report.HistoricalReports != null && report.HistoricalReports.Count > 0)
                {
                    var historyHeader = new Label(UiStringKeys.FinanceHistoryHeader);
                    historyHeader.style.unityFontStyleAndWeight = FontStyle.Bold;
                    historyHeader.style.color = Color.white;
                    historyHeader.style.marginBottom = 4;
                    _txScrollView.Add(historyHeader);

                    foreach (var hist in report.HistoricalReports)
                    {
                        var histRow = new Label(string.Format(
                            UiStringKeys.FinanceHistoryRowFormat,
                            hist.Day,
                            hist.CoreServiceRevenue,
                            hist.TargetGrossRevenue,
                            hist.AncillaryRevenue,
                            hist.NetProfit,
                            hist.XpEarned));
                        histRow.style.color = new Color(0.78f, 0.88f, 0.96f);
                        _txScrollView.Add(histRow);
                    }
                }

                foreach (var tx in report.RecentTransactions)
                {
                    var row = new Label($"[{tx.TimeText}] {tx.Description}: {(tx.IsIncome ? "+" : string.Empty)}${tx.Amount:F2}");
                    row.style.color = tx.IsIncome ? Color.green : Color.yellow;
                    _txScrollView.Add(row);
                }
            }
        }
    }
}
