using System;
using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class PriceMatrixTabViewAdapter : MonoBehaviour, IPriceMatrixTabView
    {
        private VisualElement _container;
        private ScrollView _scrollView;
        private Label _feedbackLabel;
        private PriceMatrixTabPresenter _presenter;

        public void Bind(VisualElement tabRoot, PriceMatrixTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _scrollView = tabRoot.Q<ScrollView>("price-matrix-scroll");
            _feedbackLabel = tabRoot.Q<Label>("price-matrix-feedback");
        }

        public void Render(IReadOnlyList<PriceMatrixItemViewModel> items)
        {
            if (_scrollView == null || items == null) return;
            _scrollView.Clear();

            foreach (var item in items)
            {
                var row = new VisualElement();
                row.AddToClassList("price-row");

                var nameLbl = new Label($"{item.DisplayName} ({item.Category})");
                var costLbl = new Label($"Costo: ${item.BaseCost:F2} | Suggerito: ${item.SuggestedRetail:F2}");
                var retailField = new TextField { value = item.CurrentRetail.ToString("F2") };
                var marginLbl = new Label($"Margine: {item.ProfitMarginPercentage:F1}%");
                var badge = new Label(item.SensitivityFeedback);

                retailField.RegisterValueChangedCallback(evt =>
                {
                    if (decimal.TryParse(evt.newValue, out var parsedPrice))
                    {
                        _presenter?.HandlePriceChange(item.ProductId, parsedPrice);
                    }
                });

                row.Add(nameLbl);
                row.Add(costLbl);
                row.Add(retailField);
                row.Add(marginLbl);
                row.Add(badge);
                _scrollView.Add(row);
            }
        }

        public void UpdateItemRow(PriceMatrixItemViewModel item)
        {
            // Triggered on single item price update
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
