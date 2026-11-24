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

            if (_orderButton != null)
            {
                _orderButton.clicked += () => _presenter?.SubmitOrder();
            }
        }

        public void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems)
        {
            if (_scrollView == null || catalogItems == null) return;
            _scrollView.Clear();

            foreach (var item in catalogItems)
            {
                var card = new VisualElement();
                card.AddToClassList("stock-card");

                var title = new Label($"{item.DisplayName} - ${item.UnitCost:F2}/pz");
                var lockStatus = new Label(item.IsUnlocked ? "[Sbloccato]" : "[Bloccato]");

                var qtyField = new IntegerField("Quantità") { value = item.OrderQuantity };
                qtyField.RegisterValueChangedCallback(evt =>
                {
                    _presenter?.SetItemQuantity(item.ProductId, evt.newValue);
                });

                card.Add(title);
                card.Add(lockStatus);
                if (item.IsUnlocked) card.Add(qtyField);

                _scrollView.Add(card);
            }
        }

        public void SetOrderSummary(decimal orderTotal, bool canAfford, bool isEmergencyCredit)
        {
            if (_orderSummaryLabel != null)
            {
                string mode = isEmergencyCredit ? "(Acquisto d'emergenza a credito +20%)" : "";
                _orderSummaryLabel.text = $"Totale Ordine: ${orderTotal:F2} {mode}";
            }

            if (_orderButton != null)
            {
                _orderButton.SetEnabled(canAfford && orderTotal > 0m);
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
