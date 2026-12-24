using System;
using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    /// <summary>
    /// Price Matrix tab (OpticOS). Binds pre-authored declarative row slots from LaptopHub.uxml;
    /// never creates VisualElements or inline styles at runtime.
    /// </summary>
    public class PriceMatrixTabViewAdapter : MonoBehaviour, IPriceMatrixTabView
    {
        private const string BadgeSuperDeal = "price-badge--super-deal";
        private const string BadgeFair = "price-badge--fair";
        private const string BadgeMarkup = "price-badge--markup";
        private const string BadgeOverBudget = "price-badge--over-budget";
        private const string BadgeFixed = "price-badge--fixed";

        private sealed class PriceRowSlot
        {
            public VisualElement Root;
            public VisualElement Card;
            public Image IconImage;
            public Label NameLabel;
            public Label CategoryLabel;
            public Label LockBadge;
            public Label BadgeLabel;
            public Label CostSuggestedLabel;
            public Label MarginLabel;
            public Label ArchetypeLabel;
            public TextField RetailField;
            public Button BtnDecrement;
            public Button BtnIncrement;
            public Button BtnSuperDeal;
            public Button BtnSuggested;
            public Button BtnMarginPlus15;
            public string BoundProductId;
        }
        private ScrollView _scrollView;
        private Label _feedbackLabel;
        private Label _presetLabel;
        private Button _btnAllSuperDeal;
        private Button _btnAllSuggested;
        private Button _btnAllMarginPlus15;
        private PriceMatrixTabPresenter _presenter;
        private UiItemIconResolver _iconResolver;

        private readonly List<PriceRowSlot> _slots = new List<PriceRowSlot>();
        private readonly Dictionary<string, PriceRowSlot> _rowLookup = new Dictionary<string, PriceRowSlot>(StringComparer.Ordinal);
        private bool _suppressCallbacks;

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            _iconResolver = iconResolver;
        }

        public void Bind(VisualElement tabRoot, PriceMatrixTabPresenter presenter, UiItemIconResolver iconResolver = null)
        {
            _presenter = presenter;
            if (iconResolver != null)
            {
                _iconResolver = iconResolver;
            }
            _scrollView = tabRoot.Q<ScrollView>("price-matrix-scroll");
            _feedbackLabel = tabRoot.Q<Label>("price-matrix-feedback");

            _presetLabel = tabRoot.Q<Label>("lbl-price-preset-label");
            if (_presetLabel != null)
                _presetLabel.text = UiStringKeys.PricePresetToolbarLabel;

            _btnAllSuperDeal = BindPresetButton(tabRoot, "btn-preset-all-superdeal", UiStringKeys.PricePresetSuperDeal, PricePreset.SuperDealMinus10);
            _btnAllSuggested = BindPresetButton(tabRoot, "btn-preset-all-suggested", UiStringKeys.PricePresetSuggestedRetail, PricePreset.SuggestedRetail);
            _btnAllMarginPlus15 = BindPresetButton(tabRoot, "btn-preset-all-margin15", UiStringKeys.PricePresetPlus15Margin, PricePreset.MarginPlus15);

            _slots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"price-row-{i}");
                if (root == null)
                    break;

                var slot = CreateSlot(root);
                _slots.Add(slot);
            }
        }

        private Button BindPresetButton(VisualElement tabRoot, string name, string text, PricePreset preset)
        {
            var btn = tabRoot.Q<Button>(name);
            if (btn == null)
                return null;

            btn.text = text;
            btn.clicked += () => _presenter?.ApplyPresetToAll(preset);
            return btn;
        }

        private PriceRowSlot CreateSlot(VisualElement root)
        {
            var slot = new PriceRowSlot
            {
                Root = root,
                Card = root.Q<VisualElement>("price-row-card"),
                IconImage = root.Q<Image>("img-price-icon"),
                NameLabel = root.Q<Label>("lbl-price-name"),
                CategoryLabel = root.Q<Label>("lbl-price-category"),
                LockBadge = root.Q<Label>("lbl-price-lock-badge"),
                BadgeLabel = root.Q<Label>("lbl-price-sensitivity"),
                CostSuggestedLabel = root.Q<Label>("lbl-price-cost-suggested"),
                MarginLabel = root.Q<Label>("lbl-price-margin"),
                ArchetypeLabel = root.Q<Label>("lbl-price-archetypes"),
                RetailField = root.Q<TextField>("field-price-retail"),
                BtnDecrement = root.Q<Button>("btn-price-dec"),
                BtnIncrement = root.Q<Button>("btn-price-inc"),
                BtnSuperDeal = root.Q<Button>("btn-price-super"),
                BtnSuggested = root.Q<Button>("btn-price-suggested"),
                BtnMarginPlus15 = root.Q<Button>("btn-price-margin15")
            };

            if (slot.BtnDecrement != null)
            {
                slot.BtnDecrement.text = UiStringKeys.PriceStepDecrement;
                slot.BtnDecrement.clicked += () => _presenter?.AdjustPriceByStep(slot.BoundProductId, -1);
            }

            if (slot.BtnIncrement != null)
            {
                slot.BtnIncrement.text = UiStringKeys.PriceStepIncrement;
                slot.BtnIncrement.clicked += () => _presenter?.AdjustPriceByStep(slot.BoundProductId, +1);
            }

            if (slot.BtnSuperDeal != null)
            {
                slot.BtnSuperDeal.text = UiStringKeys.PricePresetSuperDeal;
                slot.BtnSuperDeal.clicked += () => _presenter?.ApplyPreset(slot.BoundProductId, PricePreset.SuperDealMinus10);
            }

            if (slot.BtnSuggested != null)
            {
                slot.BtnSuggested.text = UiStringKeys.PricePresetSuggestedRetail;
                slot.BtnSuggested.clicked += () => _presenter?.ApplyPreset(slot.BoundProductId, PricePreset.SuggestedRetail);
            }

            if (slot.BtnMarginPlus15 != null)
            {
                slot.BtnMarginPlus15.text = UiStringKeys.PricePresetPlus15Margin;
                slot.BtnMarginPlus15.clicked += () => _presenter?.ApplyPreset(slot.BoundProductId, PricePreset.MarginPlus15);
            }

            slot.RetailField?.RegisterValueChangedCallback(evt =>
            {
                if (_suppressCallbacks || string.IsNullOrEmpty(slot.BoundProductId))
                    return;

                if (decimal.TryParse(evt.newValue, out var parsedPrice))
                {
                    _presenter?.HandlePriceChange(slot.BoundProductId, parsedPrice);
                }
            });

            return slot;
        }

        public void Render(IReadOnlyList<PriceMatrixItemViewModel> items)
        {
            if (_scrollView == null || items == null)
                return;

            _rowLookup.Clear();

            bool anyEditable = false;
            bool isLimited = false;
            foreach (var item in items)
            {
                if (item.IsLimitedMode)
                {
                    isLimited = true;
                    anyEditable = false;
                    break;
                }

                if (item.IsEditable)
                {
                    anyEditable = true;
                }
            }

            foreach (var btn in new[] { _btnAllSuperDeal, _btnAllSuggested, _btnAllMarginPlus15 })
            {
                if (btn == null)
                    continue;

                btn.SetEnabled(anyEditable);
                LaptopLockStateHelper.ApplyLockState(btn, isLimited, false, false);
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (i < items.Count)
                {
                    var item = items[i];
                    slot.BoundProductId = item.ProductId;
                    _rowLookup[item.ProductId] = slot;
                    LaptopLockStateHelper.SetVisible(slot.Root, true);
                    ApplyRowData(slot, item);
                }
                else
                {
                    slot.BoundProductId = null;
                    if (slot.IconImage != null) slot.IconImage.sprite = null;
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                }
            }
        }

        public void UpdateItemRow(PriceMatrixItemViewModel item)
        {
            if (item == null || !_rowLookup.TryGetValue(item.ProductId, out var slot))
                return;

            ApplyRowData(slot, item);
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            LaptopLockStateHelper.ApplyFeedback(_feedbackLabel, message, isError);
        }

        private static void ApplyBadgeClass(Label badge, PriceMatrixItemViewModel item)
        {
            badge.RemoveFromClassList(BadgeSuperDeal);
            badge.RemoveFromClassList(BadgeFair);
            badge.RemoveFromClassList(BadgeMarkup);
            badge.RemoveFromClassList(BadgeOverBudget);
            badge.RemoveFromClassList(BadgeFixed);

            string cls;
            if (item.IsImpulseAccessory) cls = BadgeFixed;
            else if (item.SensitivityFeedback == UiStringKeys.PriceSensitivitySuperDeal) cls = BadgeSuperDeal;
            else if (item.SensitivityFeedback == UiStringKeys.PriceSensitivityAcceptedMarkup) cls = BadgeMarkup;
            else if (item.SensitivityFeedback == UiStringKeys.PriceSensitivityOverBudget) cls = BadgeOverBudget;
            else cls = BadgeFair;

            badge.AddToClassList(cls);
        }

        private void ApplyRowData(PriceRowSlot slot, PriceMatrixItemViewModel item)
        {
            if (slot == null || item == null)
                return;

            if (slot.IconImage != null) slot.IconImage.sprite = _iconResolver?.Resolve(item.ProductId);
            if (slot.NameLabel != null) slot.NameLabel.text = item.DisplayName;
            if (slot.CategoryLabel != null) slot.CategoryLabel.text = item.Category;
            if (slot.CostSuggestedLabel != null)
                slot.CostSuggestedLabel.text = string.Format(UiStringKeys.PriceRowCostSuggestedFormat, item.BaseCost, item.SuggestedRetail);
            if (slot.MarginLabel != null)
                slot.MarginLabel.text = string.Format(UiStringKeys.PriceRowMarginFormat, item.ProfitMarginPercentage);

            if (slot.BadgeLabel != null)
            {
                slot.BadgeLabel.text = item.SensitivityFeedback;
                ApplyBadgeClass(slot.BadgeLabel, item);
            }

            if (slot.ArchetypeLabel != null)
            {
                slot.ArchetypeLabel.text = string.Format(
                    UiStringKeys.PriceArchetypeAcceptanceFormat,
                    item.BudgetConsciousAccepts ? UiStringKeys.PriceArchetypeAccepts : UiStringKeys.PriceArchetypeRejects,
                    item.StandardAccepts ? UiStringKeys.PriceArchetypeAccepts : UiStringKeys.PriceArchetypeRejects,
                    item.ProfessionalAccepts ? UiStringKeys.PriceArchetypeAccepts : UiStringKeys.PriceArchetypeRejects);
            }

            if (slot.RetailField != null)
            {
                _suppressCallbacks = true;
                slot.RetailField.SetValueWithoutNotify(item.CurrentRetail.ToString("F0"));
                _suppressCallbacks = false;
            }

            bool editable = item.IsEditable;
            slot.RetailField?.SetEnabled(editable);

            var controls = new[] { slot.BtnDecrement, slot.BtnIncrement, slot.BtnSuperDeal, slot.BtnSuggested, slot.BtnMarginPlus15 };
            foreach (var btn in controls)
            {
                if (btn == null)
                    continue;

                btn.SetEnabled(editable);
                LaptopLockStateHelper.ApplyLockState(btn, item.IsLimitedMode && !item.IsImpulseAccessory, !item.IsUnlocked, false);
                if (item.IsImpulseAccessory)
                {
                    btn.AddToClassList(LaptopLockStateHelper.DisabledClass);
                }
            }

            if (slot.LockBadge != null)
            {
                bool showLock = !item.IsUnlocked;
                LaptopLockStateHelper.SetVisible(slot.LockBadge, showLock);
                slot.LockBadge.text = UiStringKeys.StockLockedTag;
                slot.LockBadge.EnableInClassList(LaptopLockStateHelper.LockedProgressionClass, showLock);
            }

            LaptopLockStateHelper.ApplyLockState(slot.Card, false, !item.IsUnlocked, false);
        }
    }
}
