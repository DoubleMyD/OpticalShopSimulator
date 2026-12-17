using System;
using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    public class PriceMatrixTabViewAdapter : MonoBehaviour, IPriceMatrixTabView
    {
        private sealed class PriceRowRefs
        {
            public Label CostSuggestedLabel;
            public Label MarginLabel;
            public Label BadgeLabel;
            public Label ArchetypeLabel;
            public TextField RetailField;
            public Button BtnDecrement;
            public Button BtnIncrement;
            public Button BtnSuperDeal;
            public Button BtnSuggested;
            public Button BtnMarginPlus15;
        }

        private VisualElement _container;
        private ScrollView _scrollView;
        private Label _feedbackLabel;
        private VisualElement _presetBar;
        private Button _btnAllSuperDeal;
        private Button _btnAllSuggested;
        private Button _btnAllMarginPlus15;
        private PriceMatrixTabPresenter _presenter;

        private readonly Dictionary<string, PriceRowRefs> _rowLookup = new Dictionary<string, PriceRowRefs>(StringComparer.Ordinal);
        private bool _suppressCallbacks;

        public void Bind(VisualElement tabRoot, PriceMatrixTabPresenter presenter)
        {
            _container = tabRoot;
            _presenter = presenter;
            _scrollView = tabRoot.Q<ScrollView>("price-matrix-scroll");
            _feedbackLabel = tabRoot.Q<Label>("price-matrix-feedback");

            EnsurePresetToolbar();
        }

        private void EnsurePresetToolbar()
        {
            if (_container == null)
                return;

            _presetBar = _container.Q<VisualElement>("price-matrix-preset-bar");
            if (_presetBar != null)
                return;

            _presetBar = new VisualElement { name = "price-matrix-preset-bar" };
            _presetBar.style.flexDirection = FlexDirection.Row;
            _presetBar.style.marginBottom = 8;

            _btnAllSuperDeal = new Button(() => _presenter?.ApplyPresetToAll(PricePreset.SuperDealMinus10))
            {
                text = UiStringKeys.PricePresetSuperDeal
            };
            _btnAllSuperDeal.style.marginRight = 6;

            _btnAllSuggested = new Button(() => _presenter?.ApplyPresetToAll(PricePreset.SuggestedRetail))
            {
                text = UiStringKeys.PricePresetSuggestedRetail
            };
            _btnAllSuggested.style.marginRight = 6;

            _btnAllMarginPlus15 = new Button(() => _presenter?.ApplyPresetToAll(PricePreset.MarginPlus15))
            {
                text = UiStringKeys.PricePresetPlus15Margin
            };

            _presetBar.Add(_btnAllSuperDeal);
            _presetBar.Add(_btnAllSuggested);
            _presetBar.Add(_btnAllMarginPlus15);

            int insertIdx = _feedbackLabel != null ? _container.IndexOf(_feedbackLabel) : 0;
            _container.Insert(Math.Max(0, insertIdx), _presetBar);
        }

        public void Render(IReadOnlyList<PriceMatrixItemViewModel> items)
        {
            if (_scrollView == null || items == null)
                return;

            _scrollView.Clear();
            _rowLookup.Clear();

            bool anyEditable = false;
            foreach (var item in items)
            {
                if (item.IsLimitedMode)
                {
                    anyEditable = false;
                    break;
                }
                if (item.IsEditable)
                {
                    anyEditable = true;
                }
            }

            _btnAllSuperDeal?.SetEnabled(anyEditable);
            _btnAllSuggested?.SetEnabled(anyEditable);
            _btnAllMarginPlus15?.SetEnabled(anyEditable);

            foreach (var item in items)
            {
                var row = new VisualElement();
                row.AddToClassList("price-row");
                row.style.marginBottom = 8;
                row.style.paddingBottom = 6;
                row.style.borderBottomWidth = 1;
                row.style.borderBottomColor = new Color(0.22f, 0.27f, 0.35f);

                string lockTag = item.IsUnlocked ? UiStringKeys.StockUnlockedTag : UiStringKeys.StockLockedTag;
                var nameLbl = new Label($"{item.DisplayName} ({item.Category}) {lockTag}");
                nameLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
                nameLbl.style.color = Color.white;

                var costLbl = new Label();
                var controlsRow = new VisualElement();
                controlsRow.style.flexDirection = FlexDirection.Row;
                controlsRow.style.alignItems = Align.Center;
                controlsRow.style.marginTop = 4;

                var btnDec = new Button(() => _presenter?.AdjustPriceByStep(item.ProductId, -1)) { text = "-$1" };
                var retailField = new TextField();
                retailField.style.minWidth = 70;
                var btnInc = new Button(() => _presenter?.AdjustPriceByStep(item.ProductId, +1)) { text = "+$1" };
                var btnSuper = new Button(() => _presenter?.ApplyPreset(item.ProductId, PricePreset.SuperDealMinus10)) { text = UiStringKeys.PricePresetSuperDeal };
                var btnSug = new Button(() => _presenter?.ApplyPreset(item.ProductId, PricePreset.SuggestedRetail)) { text = UiStringKeys.PricePresetSuggestedRetail };
                var btnPlus15 = new Button(() => _presenter?.ApplyPreset(item.ProductId, PricePreset.MarginPlus15)) { text = UiStringKeys.PricePresetPlus15Margin };

                retailField.RegisterValueChangedCallback(evt =>
                {
                    if (_suppressCallbacks)
                        return;

                    if (decimal.TryParse(evt.newValue, out var parsedPrice))
                    {
                        _presenter?.HandlePriceChange(item.ProductId, parsedPrice);
                    }
                });

                controlsRow.Add(btnDec);
                controlsRow.Add(retailField);
                controlsRow.Add(btnInc);
                controlsRow.Add(btnSuper);
                controlsRow.Add(btnSug);
                controlsRow.Add(btnPlus15);

                var marginLbl = new Label();
                var badge = new Label();
                var archetypeLbl = new Label();

                row.Add(nameLbl);
                row.Add(costLbl);
                row.Add(controlsRow);
                row.Add(marginLbl);
                row.Add(badge);
                row.Add(archetypeLbl);
                _scrollView.Add(row);

                var refs = new PriceRowRefs
                {
                    CostSuggestedLabel = costLbl,
                    MarginLabel = marginLbl,
                    BadgeLabel = badge,
                    ArchetypeLabel = archetypeLbl,
                    RetailField = retailField,
                    BtnDecrement = btnDec,
                    BtnIncrement = btnInc,
                    BtnSuperDeal = btnSuper,
                    BtnSuggested = btnSug,
                    BtnMarginPlus15 = btnPlus15
                };
                _rowLookup[item.ProductId] = refs;
                ApplyRowData(refs, item);
            }
        }

        public void UpdateItemRow(PriceMatrixItemViewModel item)
        {
            if (item == null || !_rowLookup.TryGetValue(item.ProductId, out var refs))
                return;

            ApplyRowData(refs, item);
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            if (_feedbackLabel != null)
            {
                _feedbackLabel.text = message;
                _feedbackLabel.style.color = isError ? Color.red : Color.green;
            }
        }

        private void ApplyRowData(PriceRowRefs refs, PriceMatrixItemViewModel item)
        {
            if (refs == null || item == null)
                return;

            refs.CostSuggestedLabel.text = string.Format(UiStringKeys.PriceRowCostSuggestedFormat, item.BaseCost, item.SuggestedRetail);
            refs.MarginLabel.text = string.Format(UiStringKeys.PriceRowMarginFormat, item.ProfitMarginPercentage);
            refs.BadgeLabel.text = item.SensitivityFeedback;

            if (ColorUtility.TryParseHtmlString(item.SensitivityBadgeColor, out var parsedColor))
            {
                refs.BadgeLabel.style.color = parsedColor;
            }

            string yes = "OK";
            string no = "Over";
            refs.ArchetypeLabel.text = string.Format(
                UiStringKeys.PriceArchetypeAcceptanceFormat,
                item.BudgetConsciousAccepts ? yes : no,
                item.StandardAccepts ? yes : no,
                item.ProfessionalAccepts ? yes : no);

            _suppressCallbacks = true;
            refs.RetailField.SetValueWithoutNotify(item.CurrentRetail.ToString("F0"));
            _suppressCallbacks = false;

            bool editable = item.IsEditable;
            refs.RetailField.SetEnabled(editable);
            refs.BtnDecrement.SetEnabled(editable);
            refs.BtnIncrement.SetEnabled(editable);
            refs.BtnSuperDeal.SetEnabled(editable);
            refs.BtnSuggested.SetEnabled(editable);
            refs.BtnMarginPlus15.SetEnabled(editable);
        }
    }
}
