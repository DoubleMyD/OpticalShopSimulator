using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class ShopUpgradesTabViewAdapter : MonoBehaviour, IShopUpgradesTabView
    {
        private VisualElement _container;
        private ScrollView _scrollView;
        private Label _feedbackLabel;
        private ShopUpgradesTabPresenter _presenter;

        public void Bind(VisualElement tabRoot, ShopUpgradesTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _scrollView = tabRoot.Q<ScrollView>("upgrades-scroll");
            _feedbackLabel = tabRoot.Q<Label>("upgrades-feedback");
        }

        public void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades)
        {
            if (_scrollView == null || upgrades == null) return;
            _scrollView.Clear();

            foreach (var up in upgrades)
            {
                var card = new VisualElement();
                card.AddToClassList("upgrade-card");

                var title = new Label(up.Title);
                var desc = new Label(up.Description);
                var cost = new Label($"Costo: ${up.Cost:F2} | Livello Richiesto: {up.RequiredLevel}");

                var btnBuy = new Button(() => _presenter?.PurchaseUpgrade(up.UpgradeId, up.Cost))
                {
                    text = up.IsPurchased ? "Installato [V]" : "Acquista ed Installa"
                };
                btnBuy.SetEnabled(up.IsUnlocked && up.CanAfford && !up.IsPurchased);

                card.Add(title);
                card.Add(desc);
                card.Add(cost);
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
