using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class ShopUpgradesTabViewAdapter : MonoBehaviour, IShopUpgradesTabView
    {
        private VisualElement _container;
        private ScrollView _scrollView;
        private Label _feedbackLabel;
        private Label _statusSummaryLabel;
        private Button _repayDebtButton;
        private ShopUpgradesTabPresenter _presenter;

        public void Bind(VisualElement tabRoot, ShopUpgradesTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _scrollView = tabRoot.Q<ScrollView>("upgrades-scroll");
            _feedbackLabel = tabRoot.Q<Label>("upgrades-feedback");

            EnsureStatusBar();
        }

        private void EnsureStatusBar()
        {
            if (_container == null)
                return;

            var existingBar = _container.Q<VisualElement>("upgrades-status-bar");
            if (existingBar != null)
                return;

            var bar = new VisualElement { name = "upgrades-status-bar" };
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.justifyContent = Justify.SpaceBetween;
            bar.style.alignItems = Align.Center;
            bar.style.marginBottom = 8;

            _statusSummaryLabel = new Label { name = "lbl-upgrades-status" };
            _statusSummaryLabel.style.color = new Color(0.84f, 0.89f, 0.96f);

            _repayDebtButton = new Button(() => _presenter?.RepayMaxAffordableCreditDebt())
            {
                name = "btn-upgrades-repay-debt",
                text = UiStringKeys.StockRepayDebtButton
            };

            bar.Add(_statusSummaryLabel);
            bar.Add(_repayDebtButton);

            int insertIdx = _feedbackLabel != null ? _container.IndexOf(_feedbackLabel) : 0;
            _container.Insert(Mathf.Max(0, insertIdx), bar);
        }

        public void SetShopStatus(
            int storeCustomerCap,
            int totalShelfUnits,
            int maxShelfUnits,
            decimal outstandingCreditDebt,
            decimal availableCash,
            bool isLimitedMode)
        {
            if (_statusSummaryLabel != null)
            {
                string capStr = string.Format(UiStringKeys.UpgradesStoreCapFormat, ShopProgressionState.BASE_STORE_CAP, storeCustomerCap);
                string shelfStr = string.Format(UiStringKeys.UpgradesShelfCountFormat, totalShelfUnits, maxShelfUnits);
                string debtStr = outstandingCreditDebt > 0m
                    ? string.Format(UiStringKeys.StockDebtStatusFormat, outstandingCreditDebt, availableCash)
                    : UiStringKeys.StockDebtZero;
                _statusSummaryLabel.text = $"{capStr} | {shelfStr} | {debtStr}";
            }

            if (_repayDebtButton != null)
            {
                _repayDebtButton.style.display = outstandingCreditDebt > 0m ? DisplayStyle.Flex : DisplayStyle.None;
                _repayDebtButton.SetEnabled(!isLimitedMode && outstandingCreditDebt > 0m && availableCash > 0m);
            }
        }

        public void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades)
        {
            if (_scrollView == null || upgrades == null)
                return;

            _scrollView.Clear();

            foreach (var up in upgrades)
            {
                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                card.style.marginBottom = 8;
                card.style.paddingBottom = 6;
                card.style.borderBottomWidth = 1;
                card.style.borderBottomColor = new Color(0.22f, 0.27f, 0.35f);

                string titleText = up.MaxPurchaseCount > 1
                    ? $"{up.Title} ({up.PurchasedCount}/{up.MaxPurchaseCount})"
                    : up.Title;
                var title = new Label(titleText);
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.style.color = Color.white;

                var desc = new Label(up.Description);
                var cost = new Label(string.Format(UiStringKeys.UpgradesCostLevelFormat, up.Cost, up.RequiredLevel));

                var btnBuy = new Button(() => _presenter?.PurchaseUpgrade(up.UpgradeId, up.Cost))
                {
                    text = up.IsPurchased ? UiStringKeys.UpgradesInstalledButton : UiStringKeys.UpgradesBuyInstallButton
                };
                btnBuy.SetEnabled(up.CanExecute);

                card.Add(title);
                card.Add(desc);
                card.Add(cost);
                if (!string.IsNullOrEmpty(up.StatusNote))
                {
                    card.Add(new Label(up.StatusNote));
                }
                card.Add(btnBuy);
                _scrollView.Add(card);
            }
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            if (_feedbackLabel != null)
            {
                _feedbackLabel.text = message;
                _feedbackLabel.style.color = isError ? Color.red : Color.green;
            }
        }
    }
}
