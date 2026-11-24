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
        private Label _lblTargetRevenue;
        private Label _lblProcurementCosts;
        private Label _lblSabotageCosts;
        private Label _lblNetProfit;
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
        }

        public void RenderReport(FinancialReportViewModel report)
        {
            if (report == null) return;

            if (_lblDay != null) _lblDay.text = $"Rendiconto Finanziario - Giorno {report.InGameDay}";
            if (_lblGrossRevenue != null) _lblGrossRevenue.text = $"Ricavi Lordi: ${report.GrossRevenue:F2}";
            if (_lblTargetRevenue != null) _lblTargetRevenue.text = $"Target Giornaliero: ${report.TargetGrossRevenue:F2}";
            if (_lblProcurementCosts != null) _lblProcurementCosts.text = $"Spese Forniture: -${report.ProcurementExpenses:F2}";
            if (_lblSabotageCosts != null) _lblSabotageCosts.text = $"Spese Sabotaggi/Multe: -${report.SabotageAndBribesExpenses:F2}";
            if (_lblNetProfit != null)
            {
                _lblNetProfit.text = $"Utile Netto: ${report.NetProfit:F2}";
                _lblNetProfit.style.color = report.NetProfit >= 0m ? Color.green : Color.red;
            }

            if (_txScrollView != null)
            {
                _txScrollView.Clear();
                foreach (var tx in report.RecentTransactions)
                {
                    var row = new Label($"[{tx.TimeText}] {tx.Description}: {(tx.IsIncome ? "+" : "")}${tx.Amount:F2}");
                    row.style.color = tx.IsIncome ? Color.green : Color.yellow;
                    _txScrollView.Add(row);
                }
            }
        }
    }
}
