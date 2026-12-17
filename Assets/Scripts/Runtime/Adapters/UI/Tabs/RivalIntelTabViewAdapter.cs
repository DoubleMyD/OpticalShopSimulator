using System;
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

            if (_lblRivalName != null)
            {
                _lblRivalName.text = UiStringKeys.RivalNameLuxOptic;
            }

            if (_btnDismissBouncer != null)
            {
                _btnDismissBouncer.clicked += () => _presenter?.HandleDismissBouncer();
            }
        }

        public void RenderIntel(RivalIntelViewModel intel)
        {
            if (intel == null)
                return;

            if (_lblRivalName != null)
                _lblRivalName.text = intel.RivalName;

            if (_pbVitality != null)
            {
                _pbVitality.value = intel.VitalityPercentage;
                _pbVitality.title = string.Format(UiStringKeys.RivalVitalityFormat, intel.VitalityPercentage);
            }

            if (_lblStateDesc != null)
                _lblStateDesc.text = $"{intel.VitalityStateName}: {intel.StateDescription}";

            if (_btnDismissBouncer != null)
            {
                _btnDismissBouncer.style.display = intel.HasActiveBouncer ? DisplayStyle.Flex : DisplayStyle.None;
                _btnDismissBouncer.text = string.Format(UiStringKeys.RivalDismissPromoterButtonFormat, intel.ShadyContactBouncerFee);
                _btnDismissBouncer.SetEnabled(intel.CanDismissBouncer);
            }

            if (_operationsScrollView != null)
            {
                _operationsScrollView.Clear();
                foreach (var op in intel.AvailableOperations)
                {
                    var card = new VisualElement();
                    card.AddToClassList("sabotage-card");
                    card.style.marginBottom = 8;
                    card.style.paddingBottom = 6;
                    card.style.borderBottomWidth = 1;
                    card.style.borderBottomColor = new Color(0.22f, 0.27f, 0.35f);

                    var header = new Label($"{op.Title} — {string.Format(UiStringKeys.RivalOperationCostDamageFormat, op.Cost, op.VitalityDamage)}");
                    header.style.unityFontStyleAndWeight = FontStyle.Bold;
                    header.style.color = Color.white;

                    var risk = new Label(string.Format(UiStringKeys.RivalOperationUnlockFormat, op.RiskTier, op.RequiredLevel));

                    string buttonText;
                    if (op.IsBuyoutDeed)
                    {
                        buttonText = op.IsCompleted
                            ? UiStringKeys.RivalBuyoutCompletedTag
                            : UiStringKeys.RivalPurchaseBuyoutButton;
                    }
                    else if (op.IsCompleted)
                    {
                        buttonText = UiStringKeys.RivalSabotageCompletedButton;
                    }
                    else if (op.IsAuthorizedTonight)
                    {
                        buttonText = UiStringKeys.RivalSabotageAuthorizedButton;
                    }
                    else
                    {
                        buttonText = UiStringKeys.RivalAuthorizeOperationButton;
                    }

                    var btnLaunch = new Button(() =>
                    {
                        if (Enum.TryParse<SabotageType>(op.OperationType, out var type))
                        {
                            _presenter?.HandleLaunchSabotage(type);
                        }
                    })
                    {
                        text = buttonText
                    };
                    btnLaunch.SetEnabled(op.CanExecute);

                    card.Add(header);
                    card.Add(risk);
                    if (!string.IsNullOrEmpty(op.StatusNote))
                    {
                        card.Add(new Label(op.StatusNote));
                    }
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
