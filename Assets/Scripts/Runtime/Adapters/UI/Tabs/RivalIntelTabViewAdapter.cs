using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class RivalIntelTabViewAdapter : MonoBehaviour, IRivalIntelTabView
    {
        private VisualElement _container;
        private Label _lblRivalName;
        private ProgressBar _pbVitality;
        private Label _lblStateDesc;
        private ScrollView _operationsScrollView;
        private Button _btnDismissBouncer;
        private Label _feedbackLabel;
        private RivalIntelTabPresenter _presenter;

        public void Bind(VisualElement tabRoot, RivalIntelTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _lblRivalName = tabRoot.Q<Label>("rival-name");
            _pbVitality = tabRoot.Q<ProgressBar>("rival-vitality-pb");
            _lblStateDesc = tabRoot.Q<Label>("rival-state-desc");
            _operationsScrollView = tabRoot.Q<ScrollView>("rival-operations-scroll");
            _btnDismissBouncer = tabRoot.Q<Button>("btn-dismiss-bouncer");
            _feedbackLabel = tabRoot.Q<Label>("rival-feedback");

            if (_btnDismissBouncer != null)
            {
                _btnDismissBouncer.clicked += () => _presenter?.HandleDismissBouncer();
            }
        }

        public void RenderIntel(RivalIntelViewModel intel)
        {
            if (intel == null) return;

            if (_lblRivalName != null) _lblRivalName.text = intel.RivalName;
            if (_pbVitality != null)
            {
                _pbVitality.value = intel.VitalityPercentage;
                _pbVitality.title = $"{intel.VitalityPercentage:F1}% Vitalità Competitor";
            }
            if (_lblStateDesc != null) _lblStateDesc.text = $"{intel.VitalityStateName}: {intel.StateDescription}";

            if (_btnDismissBouncer != null)
            {
                _btnDismissBouncer.style.display = intel.HasActiveBouncer ? DisplayStyle.Flex : DisplayStyle.None;
                _btnDismissBouncer.text = $"Paga Contatto Losco (${intel.ShadyContactBouncerFee:F2}) per allontanare Buttafuori";
            }

            if (_operationsScrollView != null)
            {
                _operationsScrollView.Clear();
                foreach (var op in intel.AvailableOperations)
                {
                    var card = new VisualElement();
                    card.AddToClassList("sabotage-card");

                    var header = new Label($"{op.Title} - Costo: ${op.Cost:F2} | Danno: -{op.VitalityDamage:F0}%");
                    var risk = new Label($"Rischio: {op.RiskTier} (Sblocco: Livello {op.RequiredLevel})");
                    var btnLaunch = new Button(() =>
                    {
                        if (System.Enum.TryParse<SabotageType>(op.OperationType, out var type))
                        {
                            _presenter?.HandleLaunchSabotage(type);
                        }
                    })
                    {
                        text = op.OperationType == "CommercialBuyout" ? "Acquista Attività Concorrente" : "Avvia Operazione Notturna"
                    };

                    btnLaunch.SetEnabled(op.IsUnlocked && op.CanAfford);

                    card.Add(header);
                    card.Add(risk);
                    card.Add(btnLaunch);
                    _operationsScrollView.Add(card);
                }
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
