using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class StockSuppliesTabViewAdapter : MonoBehaviour, IStockSuppliesTabView
    {
        private VisualElement _container;
        private ScrollView _scrollView;
        private Label _orderSummaryLabel;
        private Button _orderButton;
        private Label _debtStatusLabel;
        private Button _repayDebtButton;
        private Label _feedbackLabel;
        private StockSuppliesTabPresenter _presenter;

        public void Bind(VisualElement tabRoot, StockSuppliesTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _scrollView = tabRoot.Q<ScrollView>("stock-supplies-scroll");
            _orderSummaryLabel = tabRoot.Q<Label>("lbl-order-summary");
            _orderButton = tabRoot.Q<Button>("btn-submit-order");
            _feedbackLabel = tabRoot.Q<Label>("stock-feedback");

            if (_orderSummaryLabel != null)
            {
                _orderSummaryLabel.text = string.Format(UiStringKeys.StockOrderTotalFormat, 0m);
            }

            if (_orderButton != null)
            {
                _orderButton.text = UiStringKeys.StockSubmitOrderButton;
                _orderButton.clicked += () => _presenter?.SubmitOrder();
            }

            EnsureDebtBar();
        }

        private void EnsureDebtBar()
        {
            if (_container == null)
                return;

            var existingBar = _container.Q<VisualElement>("stock-debt-bar");
            if (existingBar != null)
                return;

            var debtBar = new VisualElement { name = "stock-debt-bar" };
            debtBar.style.flexDirection = FlexDirection.Row;
            debtBar.style.justifyContent = Justify.SpaceBetween;
            debtBar.style.alignItems = Align.Center;
            debtBar.style.marginBottom = 8;

            _debtStatusLabel = new Label(UiStringKeys.StockDebtZero) { name = "lbl-stock-debt-status" };
            _debtStatusLabel.style.color = new Color(0.92f, 0.78f, 0.55f);

            _repayDebtButton = new Button(() => _presenter?.RepayMaxAffordableCreditDebt())
            {
                name = "btn-repay-debt",
                text = UiStringKeys.StockRepayDebtButton
            };

            debtBar.Add(_debtStatusLabel);
            debtBar.Add(_repayDebtButton);

            int insertIdx = _feedbackLabel != null ? _container.IndexOf(_feedbackLabel) : 0;
            _container.Insert(Mathf.Max(0, insertIdx), debtBar);
        }

        public void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems)
        {
            if (_scrollView == null || catalogItems == null)
                return;

            _scrollView.Clear();

            foreach (var item in catalogItems)
            {
                var card = new VisualElement();
                card.AddToClassList("stock-card");
                card.style.marginBottom = 8;
                card.style.paddingBottom = 6;
                card.style.borderBottomWidth = 1;
                card.style.borderBottomColor = new Color(0.22f, 0.27f, 0.35f);

                var title = new Label(string.Format(UiStringKeys.StockOrderLineFormat, item.DisplayName, item.UnitCost));
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.style.color = Color.white;

                string lockText = item.IsUnlocked
                    ? UiStringKeys.StockUnlockedTag
                    : (string.IsNullOrEmpty(item.LockReason) ? UiStringKeys.StockLockedTag : $"{UiStringKeys.StockLockedTag} {item.LockReason}");
                var lockStatus = new Label(lockText);
                var stockStatus = new Label(string.Format(UiStringKeys.StockOnHandTransitFormat, item.CurrentShelfStock, item.InTransitStock));

                var qtyField = new IntegerField(UiStringKeys.StockQuantityLabel) { value = item.OrderQuantity };
                qtyField.SetEnabled(item.IsUnlocked && !item.IsLimitedMode);
                qtyField.RegisterValueChangedCallback(evt =>
                {
                    _presenter?.SetItemQuantity(item.ProductId, evt.newValue);
                });

                card.Add(title);
                card.Add(lockStatus);
                card.Add(stockStatus);
                if (item.IsUnlocked)
                {
                    card.Add(qtyField);
                }

                _scrollView.Add(card);
            }
        }

        public void SetOrderSummary(decimal orderTotal, bool canAfford, bool isEmergencyCredit)
        {
            if (_orderSummaryLabel != null)
            {
                string totalStr = string.Format(UiStringKeys.StockOrderTotalFormat, orderTotal);
                _orderSummaryLabel.text = isEmergencyCredit
                    ? $"{totalStr} {UiStringKeys.StockEmergencyCreditTag}"
                    : totalStr;
            }

            if (_orderButton != null)
            {
                _orderButton.SetEnabled(canAfford && orderTotal > 0m);
            }
        }

        public void SetCreditDebtStatus(decimal outstandingDebt, decimal availableCash, bool isLimitedMode)
        {
            if (_debtStatusLabel != null)
            {
                _debtStatusLabel.text = outstandingDebt > 0m
                    ? string.Format(UiStringKeys.StockDebtStatusFormat, outstandingDebt, availableCash)
                    : UiStringKeys.StockDebtZero;
            }

            if (_repayDebtButton != null)
            {
                _repayDebtButton.SetEnabled(!isLimitedMode && outstandingDebt > 0m && availableCash > 0m);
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
