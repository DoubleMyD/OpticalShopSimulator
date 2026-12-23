using System;
using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    /// <summary>
    /// Financial Reports tab (OpticOS): 2-column KPI + ledger layout with Day 1 empty states.
    /// Binds pre-authored declarative slots only (zero procedural elements, zero inline styles).
    /// </summary>
    public class FinancialReportsTabViewAdapter : MonoBehaviour, IFinancialReportsTabView
    {
        private const string PositiveClass = "laptop-value--positive";
        private const string NegativeClass = "laptop-value--negative";
        private const string WarningClass = "laptop-value--warning";
        private const string ExpenseClass = "laptop-value--expense";

        private sealed class HistoryRowSlot
        {
            public VisualElement Root;
            public Label TextLabel;
        }

        private sealed class TxRowSlot
        {
            public VisualElement Root;
            public Label TimeLabel;
            public Label DescLabel;
            public Label AmountLabel;
        }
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
        private Label _lblSummaryTitle;
        private Label _lblHistoryHeader;
        private Label _lblTxHeader;
        private VisualElement _historyEmpty;
        private VisualElement _txEmpty;

        private readonly List<HistoryRowSlot> _historySlots = new List<HistoryRowSlot>();
        private readonly List<TxRowSlot> _txSlots = new List<TxRowSlot>();

        public void Bind(VisualElement tabRoot, FinancialReportsTabPresenter presenter)
        {
            _lblDay = tabRoot.Q<Label>("report-day");
            _lblPendingLevelUp = tabRoot.Q<Label>("report-pending-level-up");
            _lblSummaryTitle = tabRoot.Q<Label>("lbl-finance-summary-title");
            _lblGrossRevenue = tabRoot.Q<Label>("report-gross-revenue");
            _lblAncillaryRevenue = tabRoot.Q<Label>("report-ancillary-revenue");
            _lblTargetRevenue = tabRoot.Q<Label>("report-target-revenue");
            _lblProcurementCosts = tabRoot.Q<Label>("report-procurement");
            _lblUpgradeCosts = tabRoot.Q<Label>("report-upgrades-fixtures");
            _lblSabotageCosts = tabRoot.Q<Label>("report-sabotage");
            _lblDebtBalance = tabRoot.Q<Label>("report-debt-balance");
            _lblNetProfit = tabRoot.Q<Label>("report-net-profit");
            _lblSalesRepairsXp = tabRoot.Q<Label>("report-sales-repairs-xp");

            _lblHistoryHeader = tabRoot.Q<Label>("lbl-finance-history-header");
            _lblTxHeader = tabRoot.Q<Label>("lbl-finance-tx-header");
            _historyEmpty = tabRoot.Q<VisualElement>("finance-history-empty");
            _txEmpty = tabRoot.Q<VisualElement>("finance-tx-empty");

            if (_lblSummaryTitle != null) _lblSummaryTitle.text = UiStringKeys.FinanceSectionSummary;
            if (_lblHistoryHeader != null) _lblHistoryHeader.text = UiStringKeys.FinanceHistoryHeader;
            if (_lblTxHeader != null) _lblTxHeader.text = UiStringKeys.FinanceTransactionsHeader;

            var historyEmptyTitle = tabRoot.Q<Label>("lbl-finance-history-empty-title");
            var historyEmptyBody = tabRoot.Q<Label>("lbl-finance-history-empty-body");
            var txEmptyBody = tabRoot.Q<Label>("lbl-finance-tx-empty-body");
            if (historyEmptyTitle != null) historyEmptyTitle.text = UiStringKeys.FinanceHistoryEmptyTitle;
            if (historyEmptyBody != null) historyEmptyBody.text = UiStringKeys.FinanceHistoryEmptyBody;
            if (txEmptyBody != null) txEmptyBody.text = UiStringKeys.FinanceTransactionsEmptyBody;

            _historySlots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"finance-history-row-{i}");
                if (root == null)
                    break;

                _historySlots.Add(new HistoryRowSlot { Root = root, TextLabel = root.Q<Label>("lbl-history-text") });
            }

            _txSlots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"finance-tx-row-{i}");
                if (root == null)
                    break;

                _txSlots.Add(new TxRowSlot
                {
                    Root = root,
                    TimeLabel = root.Q<Label>("lbl-tx-time"),
                    DescLabel = root.Q<Label>("lbl-tx-desc"),
                    AmountLabel = root.Q<Label>("lbl-tx-amount")
                });
            }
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
            {
                _lblDebtBalance.text = string.Format(UiStringKeys.FinanceDebtBalanceFormat, report.OutstandingCreditDebt, report.CreditDebtRepayments);
                _lblDebtBalance.EnableInClassList(WarningClass, report.OutstandingCreditDebt > 0m);
            }

            if (_lblNetProfit != null)
            {
                _lblNetProfit.text = string.Format(UiStringKeys.FinanceNetProfitFormat, report.NetProfit);
                _lblNetProfit.EnableInClassList(PositiveClass, report.NetProfit >= 0m);
                _lblNetProfit.EnableInClassList(NegativeClass, report.NetProfit < 0m);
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
                LaptopLockStateHelper.SetVisible(_lblPendingLevelUp, hasPending);
                if (hasPending)
                {
                    _lblPendingLevelUp.text = string.Format(UiStringKeys.FinancePendingLevelUpFormat, report.PendingLevel);
                }
            }

            RenderHistory(report);
            RenderTransactions(report);
        }

        private void RenderHistory(FinancialReportViewModel report)
        {
            int historyCount = report.HistoricalReports != null ? report.HistoricalReports.Count : 0;
            LaptopLockStateHelper.SetVisible(_historyEmpty, historyCount == 0);

            for (int i = 0; i < _historySlots.Count; i++)
            {
                var slot = _historySlots[i];
                if (i < historyCount)
                {
                    var hist = report.HistoricalReports[i];
                    LaptopLockStateHelper.SetVisible(slot.Root, true);
                    if (slot.TextLabel != null)
                    {
                        slot.TextLabel.text = string.Format(
                            UiStringKeys.FinanceHistoryRowFormat,
                            hist.Day,
                            hist.CoreServiceRevenue,
                            hist.TargetGrossRevenue,
                            hist.AncillaryRevenue,
                            hist.NetProfit,
                            hist.XpEarned);
                    }
                }
                else
                {
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                }
            }
        }

        private void RenderTransactions(FinancialReportViewModel report)
        {
            var transactions = report.RecentTransactions;
            int txCount = transactions != null ? transactions.Count : 0;
            LaptopLockStateHelper.SetVisible(_txEmpty, txCount == 0);

            for (int i = 0; i < _txSlots.Count; i++)
            {
                var slot = _txSlots[i];
                // Newest first: slot 0 = most recent wallet transaction.
                int sourceIndex = txCount - 1 - i;
                if (sourceIndex < 0)
                {
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                    continue;
                }

                var tx = transactions[sourceIndex];
                LaptopLockStateHelper.SetVisible(slot.Root, true);
                if (slot.TimeLabel != null) slot.TimeLabel.text = tx.TimeText;
                if (slot.DescLabel != null) slot.DescLabel.text = tx.Description;
                if (slot.AmountLabel != null)
                {
                    decimal abs = Math.Abs(tx.Amount);
                    slot.AmountLabel.text = string.Format(
                        tx.IsIncome ? UiStringKeys.EndOfDaySignedCurrencyPositiveFormat : UiStringKeys.EndOfDaySignedCurrencyNegativeFormat,
                        abs);
                    slot.AmountLabel.EnableInClassList(PositiveClass, tx.IsIncome);
                    slot.AmountLabel.EnableInClassList(ExpenseClass, !tx.IsIncome);
                }
            }
        }
    }
}
