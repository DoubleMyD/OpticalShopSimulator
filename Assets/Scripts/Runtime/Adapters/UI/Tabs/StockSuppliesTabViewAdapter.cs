using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    /// <summary>
    /// Stock &amp; Supplies tab (OpticOS). Binds pre-authored declarative catalog card slots and the
    /// Emergency Credit (1.2x) / debt repayment card; zero procedural elements or inline styles.
    /// </summary>
    public class StockSuppliesTabViewAdapter : MonoBehaviour, IStockSuppliesTabView
    {
        private const string DebtCardActiveClass = "laptop-debt-card--active";
        private const string BrassClass = "btn--brass";
        private const string PrimaryClass = "btn--primary";

        private sealed class StockCardSlot
        {
            public VisualElement Root;
            public VisualElement Card;
            public Image IconImage;
            public Label TitleLabel;
            public Label UnitCostLabel;
            public Label LockLabel;
            public Label CreditBadge;
            public Label CountsLabel;
            public IntegerField QtyField;
            public string BoundProductId;
        }
        private ScrollView _scrollView;
        private Label _orderSummaryLabel;
        private Button _orderButton;
        private VisualElement _debtBar;
        private Label _creditTitleLabel;
        private Label _creditHintLabel;
        private Label _debtStatusLabel;
        private Button _repayDebtButton;
        private Label _feedbackLabel;
        private StockSuppliesTabPresenter _presenter;
        private UiItemIconResolver _iconResolver;

        private readonly List<StockCardSlot> _slots = new List<StockCardSlot>();
        private bool _suppressCallbacks;
        private bool _isLimitedMode;

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            _iconResolver = iconResolver;
        }

        public void Bind(VisualElement tabRoot, StockSuppliesTabPresenter presenter, UiItemIconResolver iconResolver = null)
        {
            _presenter = presenter;
            if (iconResolver != null)
            {
                _iconResolver = iconResolver;
            }
            _scrollView = tabRoot.Q<ScrollView>("stock-supplies-scroll");
            _orderSummaryLabel = tabRoot.Q<Label>("lbl-order-summary");
            _orderButton = tabRoot.Q<Button>("btn-submit-order");
            _feedbackLabel = tabRoot.Q<Label>("stock-feedback");
            _debtBar = tabRoot.Q<VisualElement>("stock-debt-bar");
            _creditTitleLabel = tabRoot.Q<Label>("lbl-stock-credit-title");
            _creditHintLabel = tabRoot.Q<Label>("lbl-stock-credit-hint");
            _debtStatusLabel = tabRoot.Q<Label>("lbl-stock-debt-status");
            _repayDebtButton = tabRoot.Q<Button>("btn-repay-debt");

            if (_orderSummaryLabel != null)
            {
                _orderSummaryLabel.text = string.Format(UiStringKeys.StockOrderTotalFormat, 0m);
            }

            if (_orderButton != null)
            {
                _orderButton.text = UiStringKeys.StockSubmitOrderButton;
                _orderButton.clicked += () => _presenter?.SubmitOrder();
            }

            if (_creditTitleLabel != null) _creditTitleLabel.text = UiStringKeys.StockEmergencyCreditCardTitle;
            if (_creditHintLabel != null) _creditHintLabel.text = UiStringKeys.StockEmergencyCreditCardHint;
            if (_debtStatusLabel != null) _debtStatusLabel.text = UiStringKeys.StockDebtZero;

            if (_repayDebtButton != null)
            {
                _repayDebtButton.text = UiStringKeys.StockRepayDebtButton;
                _repayDebtButton.clicked += () => _presenter?.RepayMaxAffordableCreditDebt();
            }

            _slots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"stock-card-{i}");
                if (root == null)
                    break;

                _slots.Add(CreateSlot(root));
            }
        }

        private StockCardSlot CreateSlot(VisualElement root)
        {
            var slot = new StockCardSlot
            {
                Root = root,
                Card = root.Q<VisualElement>("stock-card-root"),
                IconImage = root.Q<Image>("img-stock-icon"),
                TitleLabel = root.Q<Label>("lbl-stock-title"),
                UnitCostLabel = root.Q<Label>("lbl-stock-unit-cost"),
                LockLabel = root.Q<Label>("lbl-stock-lock"),
                CreditBadge = root.Q<Label>("lbl-stock-credit-badge"),
                CountsLabel = root.Q<Label>("lbl-stock-counts"),
                QtyField = root.Q<IntegerField>("field-stock-qty")
            };

            if (slot.CreditBadge != null)
                slot.CreditBadge.text = UiStringKeys.StockTier1CreditEligibleBadge;

            slot.QtyField?.RegisterValueChangedCallback(evt =>
            {
                if (_suppressCallbacks || string.IsNullOrEmpty(slot.BoundProductId))
                    return;

                _presenter?.SetItemQuantity(slot.BoundProductId, evt.newValue);
            });

            return slot;
        }

        public void RenderCatalog(IReadOnlyList<StockCatalogItemViewModel> catalogItems)
        {
            if (_scrollView == null || catalogItems == null)
                return;

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (i >= catalogItems.Count)
                {
                    slot.BoundProductId = null;
                    if (slot.IconImage != null) slot.IconImage.sprite = null;
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                    continue;
                }

                var item = catalogItems[i];
                slot.BoundProductId = item.ProductId;
                _isLimitedMode = item.IsLimitedMode;
                LaptopLockStateHelper.SetVisible(slot.Root, true);

                if (slot.IconImage != null) slot.IconImage.sprite = _iconResolver?.Resolve(item.ProductId);
                if (slot.TitleLabel != null) slot.TitleLabel.text = item.DisplayName;
                if (slot.UnitCostLabel != null) slot.UnitCostLabel.text = string.Format(UiStringKeys.StockUnitCostFormat, item.UnitCost);
                if (slot.CountsLabel != null)
                    slot.CountsLabel.text = string.Format(UiStringKeys.StockOnHandTransitFormat, item.CurrentShelfStock, item.InTransitStock);

                if (slot.LockLabel != null)
                {
                    slot.LockLabel.text = item.IsUnlocked
                        ? UiStringKeys.StockUnlockedTag
                        : (string.IsNullOrEmpty(item.LockReason) ? UiStringKeys.StockLockedTag : $"{UiStringKeys.StockLockedTag} {item.LockReason}");
                    LaptopLockStateHelper.ApplyLockState(slot.LockLabel, false, !item.IsUnlocked, false);
                    slot.LockLabel.EnableInClassList("laptop-pill--unlocked", item.IsUnlocked);
                }

                if (slot.CreditBadge != null)
                    LaptopLockStateHelper.SetVisible(slot.CreditBadge, item.IsEmergencyCreditEligible && item.IsUnlocked);

                LaptopLockStateHelper.ApplyLockState(slot.Card, false, !item.IsUnlocked, false);

                if (slot.QtyField != null)
                {
                    _suppressCallbacks = true;
                    slot.QtyField.SetValueWithoutNotify(item.OrderQuantity);
                    _suppressCallbacks = false;
                    slot.QtyField.SetEnabled(item.IsUnlocked && !item.IsLimitedMode);
                    LaptopLockStateHelper.SetVisible(slot.QtyField, item.IsUnlocked);
                    slot.QtyField.EnableInClassList(LaptopLockStateHelper.LockedLimitedClass, item.IsUnlocked && item.IsLimitedMode);
                }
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
                bool fundsLocked = orderTotal > 0m && !canAfford && !isEmergencyCredit && !_isLimitedMode;
                LaptopLockStateHelper.ApplyLockState(_orderButton, _isLimitedMode, false, fundsLocked);
                _orderButton.EnableInClassList(BrassClass, isEmergencyCredit && !_isLimitedMode);
                _orderButton.EnableInClassList(PrimaryClass, !isEmergencyCredit);
            }
        }

        public void SetCreditDebtStatus(decimal outstandingDebt, decimal availableCash, bool isLimitedMode)
        {
            _isLimitedMode = isLimitedMode;

            if (_debtStatusLabel != null)
            {
                _debtStatusLabel.text = outstandingDebt > 0m
                    ? string.Format(UiStringKeys.StockDebtStatusFormat, outstandingDebt, availableCash)
                    : UiStringKeys.StockDebtZero;
            }

            _debtBar?.EnableInClassList(DebtCardActiveClass, outstandingDebt > 0m);

            if (_repayDebtButton != null)
            {
                bool canRepay = !isLimitedMode && outstandingDebt > 0m && availableCash > 0m;
                _repayDebtButton.SetEnabled(canRepay);
                LaptopLockStateHelper.ApplyLockState(
                    _repayDebtButton,
                    isLimitedMode && outstandingDebt > 0m,
                    false,
                    !isLimitedMode && outstandingDebt > 0m && availableCash <= 0m);
            }
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            LaptopLockStateHelper.ApplyFeedback(_feedbackLabel, message, isError);
        }
    }
}
