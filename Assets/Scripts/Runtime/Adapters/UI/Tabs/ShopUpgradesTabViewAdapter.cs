using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Application.UI.Tabs;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    /// <summary>
    /// Shop Upgrades tab (OpticOS): declarative upgrade card grid with the 3 semantic lock classes
    /// and the flagship Buyout Deed double-brass frame. Zero procedural elements or inline styles.
    /// </summary>
    public class ShopUpgradesTabViewAdapter : MonoBehaviour, IShopUpgradesTabView
    {
        private const string BuyoutFrameClass = "laptop-buyout-deed-frame";
        private const string BuyoutInnerClass = "laptop-buyout-deed-inner";
        private const string FullWidthSlotClass = "laptop-upgrade-slot--full";
        private const string OwnedPillClass = "laptop-pill--owned";
        private const string AuthorizedPillClass = "laptop-pill--authorized";
        private const string ThumbMdClass = "item-thumb-frame--md";
        private const string ThumbLgClass = "item-thumb-frame--lg";
        private const string ThumbFlagshipClass = "item-thumb-frame--flagship";

        private sealed class UpgradeCardSlot
        {
            public VisualElement Root;
            public VisualElement Outer;
            public VisualElement Inner;
            public VisualElement ThumbFrame;
            public Image IconImage;
            public Label TitleLabel;
            public Label BadgeLabel;
            public Label DescLabel;
            public Label CostLabel;
            public Label NoteLabel;
            public Label LockLabel;
            public Button BuyButton;
            public string BoundUpgradeId;
            public decimal BoundCost;
        }

        private Label _feedbackLabel;
        private Label _statusSummaryLabel;
        private Button _repayDebtButton;
        private ShopUpgradesTabPresenter _presenter;
        private UiItemIconResolver _iconResolver;

        private readonly List<UpgradeCardSlot> _slots = new List<UpgradeCardSlot>();

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            _iconResolver = iconResolver;
        }

        public void Bind(VisualElement tabRoot, ShopUpgradesTabPresenter presenter, UiItemIconResolver iconResolver = null)
        {
            _presenter = presenter;
            if (iconResolver != null)
            {
                _iconResolver = iconResolver;
            }
            _feedbackLabel = tabRoot.Q<Label>("upgrades-feedback");
            _statusSummaryLabel = tabRoot.Q<Label>("lbl-upgrades-status");
            _repayDebtButton = tabRoot.Q<Button>("btn-upgrades-repay-debt");

            if (_repayDebtButton != null)
            {
                _repayDebtButton.text = UiStringKeys.StockRepayDebtButton;
                _repayDebtButton.clicked += () => _presenter?.RepayMaxAffordableCreditDebt();
            }

            _slots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"upgrade-card-{i}");
                if (root == null)
                    break;

                _slots.Add(CreateSlot(root));
            }
        }

        private UpgradeCardSlot CreateSlot(VisualElement root)
        {
            var slot = new UpgradeCardSlot
            {
                Root = root,
                Outer = root.Q<VisualElement>("upgrade-card-outer"),
                Inner = root.Q<VisualElement>("upgrade-card-inner"),
                ThumbFrame = root.Q<VisualElement>("upgrade-card-thumb-frame"),
                IconImage = root.Q<Image>("img-upgrade-icon"),
                TitleLabel = root.Q<Label>("lbl-upgrade-title"),
                BadgeLabel = root.Q<Label>("lbl-upgrade-badge"),
                DescLabel = root.Q<Label>("lbl-upgrade-desc"),
                CostLabel = root.Q<Label>("lbl-upgrade-cost"),
                NoteLabel = root.Q<Label>("lbl-upgrade-note"),
                LockLabel = root.Q<Label>("lbl-upgrade-lock"),
                BuyButton = root.Q<Button>("btn-upgrade-buy")
            };

            if (slot.BuyButton != null)
            {
                slot.BuyButton.clicked += () =>
                {
                    if (!string.IsNullOrEmpty(slot.BoundUpgradeId))
                    {
                        _presenter?.PurchaseUpgrade(slot.BoundUpgradeId, slot.BoundCost);
                    }
                };
            }

            return slot;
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
                _statusSummaryLabel.text = string.Format(UiStringKeys.UpgradesStatusSummaryFormat, capStr, shelfStr, debtStr);
            }

            if (_repayDebtButton != null)
            {
                bool hasDebt = outstandingCreditDebt > 0m;
                LaptopLockStateHelper.SetVisible(_repayDebtButton, hasDebt);
                _repayDebtButton.SetEnabled(!isLimitedMode && hasDebt && availableCash > 0m);
                LaptopLockStateHelper.ApplyLockState(
                    _repayDebtButton,
                    isLimitedMode && hasDebt,
                    false,
                    !isLimitedMode && hasDebt && availableCash <= 0m);
            }
        }

        public void RenderUpgrades(IReadOnlyList<ShopUpgradeCardViewModel> upgrades)
        {
            if (upgrades == null)
                return;

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (i >= upgrades.Count)
                {
                    slot.BoundUpgradeId = null;
                    if (slot.IconImage != null) slot.IconImage.sprite = null;
                    if (slot.ThumbFrame != null)
                    {
                        slot.ThumbFrame.EnableInClassList(ThumbMdClass, true);
                        slot.ThumbFrame.EnableInClassList(ThumbLgClass, false);
                        slot.ThumbFrame.EnableInClassList(ThumbFlagshipClass, false);
                    }
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                    continue;
                }

                LaptopLockStateHelper.SetVisible(slot.Root, true);
                ApplyUpgrade(slot, upgrades[i]);
            }
        }

        private static void ClearPill(Label pill)
        {
            if (pill == null)
                return;

            pill.RemoveFromClassList(OwnedPillClass);
            pill.RemoveFromClassList(AuthorizedPillClass);
            LaptopLockStateHelper.ClearLockClasses(pill);
        }

        private void ApplyUpgrade(UpgradeCardSlot slot, ShopUpgradeCardViewModel up)
        {
            slot.BoundUpgradeId = up.UpgradeId;
            slot.BoundCost = up.Cost;

            bool isBuyout = string.Equals(up.UpgradeId, ShopUpgradeCatalog.CommercialBuyoutDeedId, System.StringComparison.Ordinal);
            slot.Root.EnableInClassList(FullWidthSlotClass, isBuyout);
            slot.Outer?.EnableInClassList(BuyoutFrameClass, isBuyout);
            slot.Inner?.EnableInClassList(BuyoutInnerClass, isBuyout);

            if (slot.ThumbFrame != null)
            {
                slot.ThumbFrame.EnableInClassList(ThumbMdClass, !isBuyout);
                slot.ThumbFrame.EnableInClassList(ThumbLgClass, isBuyout);
                slot.ThumbFrame.EnableInClassList(ThumbFlagshipClass, isBuyout);
            }

            if (slot.IconImage != null)
            {
                slot.IconImage.sprite = _iconResolver?.Resolve(up.UpgradeId);
            }

            if (slot.TitleLabel != null)
            {
                slot.TitleLabel.text = up.MaxPurchaseCount > 1
                    ? string.Format(UiStringKeys.UpgradesTitleCountFormat, up.Title, up.PurchasedCount, up.MaxPurchaseCount)
                    : up.Title;
            }

            if (slot.DescLabel != null) slot.DescLabel.text = up.Description;
            if (slot.CostLabel != null)
                slot.CostLabel.text = string.Format(UiStringKeys.UpgradesCostLevelFormat, up.Cost, up.RequiredLevel);

            var btn = slot.BuyButton;
            if (btn != null)
            {
                btn.text = up.IsPurchased ? UiStringKeys.UpgradesInstalledButton : UiStringKeys.UpgradesBuyInstallButton;
                btn.SetEnabled(up.CanExecute);
                LaptopLockStateHelper.ClearLockClasses(btn);
                btn.RemoveFromClassList("btn--brass");
            }

            LaptopLockStateHelper.ClearLockClasses(slot.Outer);
            ClearPill(slot.BadgeLabel);
            ClearPill(slot.LockLabel);

            bool showBadge = false;
            string badgeText = string.Empty;
            bool showLock = false;
            string lockText = string.Empty;

            if (up.IsPurchased)
            {
                slot.Outer?.AddToClassList(LaptopLockStateHelper.DoneClass);
                btn?.AddToClassList(LaptopLockStateHelper.DoneClass);
                showBadge = true;
                badgeText = UiStringKeys.UpgradesOwnedBadge;
                slot.BadgeLabel?.AddToClassList(OwnedPillClass);
            }
            else if (up.IsLimitedMode)
            {
                btn?.AddToClassList(LaptopLockStateHelper.LockedLimitedClass);
                showLock = true;
                lockText = UiStringKeys.LaptopLockLimitedBadge;
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedLimitedClass);
            }
            else if (!up.IsUnlocked)
            {
                slot.Outer?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
                btn?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
                showLock = true;
                lockText = string.IsNullOrEmpty(up.StatusNote)
                    ? string.Format(UiStringKeys.LaptopLockProgressionBadgeFormat, up.RequiredLevel)
                    : up.StatusNote;
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
            }
            else if (!up.CanAfford)
            {
                btn?.AddToClassList(LaptopLockStateHelper.LockedFundsClass);
                showLock = true;
                lockText = UiStringKeys.LaptopLockFundsBadge;
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedFundsClass);
            }
            else
            {
                btn?.AddToClassList("btn--brass");
            }

            if (isBuyout && !showBadge)
            {
                showBadge = true;
                badgeText = UiStringKeys.RivalBuyoutDeedBadge;
                slot.BadgeLabel?.AddToClassList(AuthorizedPillClass);
            }

            if (slot.BadgeLabel != null)
            {
                slot.BadgeLabel.text = badgeText;
                LaptopLockStateHelper.SetVisible(slot.BadgeLabel, showBadge);
            }

            if (slot.LockLabel != null)
            {
                slot.LockLabel.text = lockText;
                LaptopLockStateHelper.SetVisible(slot.LockLabel, showLock);
            }

            if (slot.NoteLabel != null)
            {
                bool showNote = !string.IsNullOrEmpty(up.StatusNote) && !up.IsPurchased && up.IsUnlocked && !up.IsLimitedMode;
                slot.NoteLabel.text = showNote ? up.StatusNote : string.Empty;
                LaptopLockStateHelper.SetVisible(slot.NoteLabel, showNote);
            }
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            LaptopLockStateHelper.ApplyFeedback(_feedbackLabel, message, isError);
        }
    }
}
