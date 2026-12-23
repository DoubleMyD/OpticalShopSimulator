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
    /// Rival Intel tab (OpticOS): LuxOptic dossier, active threat card, Day 1 quiet-storefront empty state,
    /// night operation cards and the flagship Buyout Deed double-brass frame.
    /// Binds pre-authored declarative slots only (zero procedural elements, zero inline styles).
    /// </summary>
    public class RivalIntelTabViewAdapter : MonoBehaviour, IRivalIntelTabView
    {
        private const string BuyoutFrameClass = "laptop-buyout-deed-frame";
        private const string BuyoutInnerClass = "laptop-buyout-deed-inner";
        private const string OwnedPillClass = "laptop-pill--owned";
        private const string AuthorizedPillClass = "laptop-pill--authorized";

        private sealed class OpCardSlot
        {
            public VisualElement Root;
            public VisualElement Outer;
            public VisualElement Inner;
            public Label TitleLabel;
            public Label BadgeLabel;
            public Label CostDamageLabel;
            public Label RiskLabel;
            public Label NoteLabel;
            public Label LockLabel;
            public Button ActionButton;
            public string BoundOperationType;
        }

        private Label _lblRivalName;
        private Label _lblStateBadge;
        private ProgressBar _pbVitality;
        private Label _lblStateDesc;
        private VisualElement _threatCard;
        private Label _lblThreatTitle;
        private Button _btnDismissBouncer;
        private VisualElement _quietEmptyState;
        private Label _feedbackLabel;
        private RivalIntelTabPresenter _presenter;

        private readonly List<OpCardSlot> _slots = new List<OpCardSlot>();

        public void Bind(VisualElement tabRoot, RivalIntelTabPresenter presenter)
        {
            _presenter = presenter;
            _lblRivalName = tabRoot.Q<Label>("rival-name");
            _lblStateBadge = tabRoot.Q<Label>("lbl-rival-state-badge");
            _pbVitality = tabRoot.Q<ProgressBar>("rival-vitality-pb");
            _lblStateDesc = tabRoot.Q<Label>("rival-state-desc");
            _threatCard = tabRoot.Q<VisualElement>("rival-promoter-alert-card");
            _lblThreatTitle = tabRoot.Q<Label>("lbl-rival-threat-title");
            _btnDismissBouncer = tabRoot.Q<Button>("btn-dismiss-bouncer");
            _quietEmptyState = tabRoot.Q<VisualElement>("rival-quiet-empty-state");
            _feedbackLabel = tabRoot.Q<Label>("rival-feedback");

            if (_lblRivalName != null)
            {
                _lblRivalName.text = UiStringKeys.RivalNameLuxOptic;
            }

            if (_lblThreatTitle != null)
            {
                _lblThreatTitle.text = UiStringKeys.RivalActiveThreatTitle;
            }

            var quietTitle = tabRoot.Q<Label>("lbl-rival-quiet-title");
            var quietBody = tabRoot.Q<Label>("lbl-rival-quiet-body");
            if (quietTitle != null) quietTitle.text = UiStringKeys.RivalNoActiveThreatsTitle;
            if (quietBody != null) quietBody.text = UiStringKeys.RivalNoActiveThreatsBody;

            if (_btnDismissBouncer != null)
            {
                _btnDismissBouncer.clicked += () => _presenter?.HandleDismissBouncer();
            }

            _slots.Clear();
            for (int i = 0; ; i++)
            {
                var root = tabRoot.Q<VisualElement>($"rival-op-card-{i}");
                if (root == null)
                    break;

                _slots.Add(CreateSlot(root));
            }
        }

        private OpCardSlot CreateSlot(VisualElement root)
        {
            var slot = new OpCardSlot
            {
                Root = root,
                Outer = root.Q<VisualElement>("rival-op-outer"),
                Inner = root.Q<VisualElement>("rival-op-inner"),
                TitleLabel = root.Q<Label>("lbl-rival-op-title"),
                BadgeLabel = root.Q<Label>("lbl-rival-op-badge"),
                CostDamageLabel = root.Q<Label>("lbl-rival-op-cost-damage"),
                RiskLabel = root.Q<Label>("lbl-rival-op-risk"),
                NoteLabel = root.Q<Label>("lbl-rival-op-note"),
                LockLabel = root.Q<Label>("lbl-rival-op-lock"),
                ActionButton = root.Q<Button>("btn-rival-op-action")
            };

            if (slot.ActionButton != null)
            {
                slot.ActionButton.clicked += () =>
                {
                    if (!string.IsNullOrEmpty(slot.BoundOperationType)
                        && Enum.TryParse<SabotageType>(slot.BoundOperationType, out var type))
                    {
                        _presenter?.HandleLaunchSabotage(type);
                    }
                };
            }

            return slot;
        }

        private static string BadgeClassForState(string vitalityStateName, bool isAcquired)
        {
            if (isAcquired) return "rival-badge--acquired";
            switch (vitalityStateName)
            {
                case "Struggling": return "rival-badge--struggling";
                case "Failing": return "rival-badge--failing";
                case "Bankrupt": return "rival-badge--bankrupt";
                default: return "rival-badge--thriving";
            }
        }

        public void RenderIntel(RivalIntelViewModel intel)
        {
            if (intel == null)
                return;

            if (_lblRivalName != null)
                _lblRivalName.text = intel.RivalName;

            if (_lblStateBadge != null)
            {
                _lblStateBadge.text = intel.IsAcquired ? UiStringKeys.RivalBuyoutCompletedTag : intel.VitalityStateName;
                _lblStateBadge.RemoveFromClassList("rival-badge--thriving");
                _lblStateBadge.RemoveFromClassList("rival-badge--struggling");
                _lblStateBadge.RemoveFromClassList("rival-badge--failing");
                _lblStateBadge.RemoveFromClassList("rival-badge--bankrupt");
                _lblStateBadge.RemoveFromClassList("rival-badge--acquired");
                _lblStateBadge.AddToClassList(BadgeClassForState(intel.VitalityStateName, intel.IsAcquired));
            }

            if (_pbVitality != null)
            {
                _pbVitality.value = intel.VitalityPercentage;
                _pbVitality.title = string.Format(UiStringKeys.RivalVitalityFormat, intel.VitalityPercentage);
            }

            if (_lblStateDesc != null)
                _lblStateDesc.text = $"{intel.VitalityStateName}: {intel.StateDescription}";

            LaptopLockStateHelper.SetVisible(_threatCard, intel.HasActiveBouncer);
            LaptopLockStateHelper.SetVisible(_quietEmptyState, !intel.HasActiveBouncer && !intel.IsAcquired);

            if (_btnDismissBouncer != null)
            {
                LaptopLockStateHelper.SetVisible(_btnDismissBouncer, intel.HasActiveBouncer);
                _btnDismissBouncer.text = string.Format(UiStringKeys.RivalDismissPromoterButtonFormat, intel.ShadyContactBouncerFee);
                _btnDismissBouncer.SetEnabled(intel.CanDismissBouncer);
                // Decision D12: Shady Contact stays available in Limited Mode; only funds can lock it.
                LaptopLockStateHelper.ApplyLockState(_btnDismissBouncer, false, false, intel.HasActiveBouncer && !intel.CanDismissBouncer);
            }

            var ops = intel.AvailableOperations;
            int opCount = ops != null ? ops.Count : 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (i >= opCount)
                {
                    slot.BoundOperationType = null;
                    LaptopLockStateHelper.SetVisible(slot.Root, false);
                    continue;
                }

                LaptopLockStateHelper.SetVisible(slot.Root, true);
                ApplyOperation(slot, ops[i]);
            }
        }

        private static void ClearPillVariants(Label pill)
        {
            if (pill == null)
                return;

            pill.RemoveFromClassList(OwnedPillClass);
            pill.RemoveFromClassList(AuthorizedPillClass);
            LaptopLockStateHelper.ClearLockClasses(pill);
        }

        private static void ApplyOperation(OpCardSlot slot, SabotageCardViewModel op)
        {
            slot.BoundOperationType = op.OperationType;

            if (slot.TitleLabel != null) slot.TitleLabel.text = op.Title;
            if (slot.CostDamageLabel != null)
                slot.CostDamageLabel.text = string.Format(UiStringKeys.RivalOperationCostDamageFormat, op.Cost, op.VitalityDamage);
            if (slot.RiskLabel != null)
                slot.RiskLabel.text = string.Format(UiStringKeys.RivalOperationUnlockFormat, op.RiskTier, op.RequiredLevel);

            // Flagship Buyout Deed: double-brass frame
            slot.Outer?.EnableInClassList(BuyoutFrameClass, op.IsBuyoutDeed);
            slot.Inner?.EnableInClassList(BuyoutInnerClass, op.IsBuyoutDeed);

            string buttonText;
            if (op.IsBuyoutDeed)
            {
                buttonText = op.IsCompleted ? UiStringKeys.RivalBuyoutCompletedTag : UiStringKeys.RivalPurchaseBuyoutButton;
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

            var btn = slot.ActionButton;
            if (btn != null)
            {
                btn.text = buttonText;
                btn.SetEnabled(op.CanExecute);
                LaptopLockStateHelper.ClearLockClasses(btn);
                btn.RemoveFromClassList("btn--brass");
                btn.RemoveFromClassList("btn--danger");
            }

            LaptopLockStateHelper.ClearLockClasses(slot.Outer);
            ClearPillVariants(slot.BadgeLabel);
            ClearPillVariants(slot.LockLabel);

            bool showBadge = false;
            string badgeText = string.Empty;
            bool showLock = false;
            string lockText = string.Empty;

            if (op.IsCompleted)
            {
                slot.Outer?.AddToClassList(LaptopLockStateHelper.DoneClass);
                showBadge = true;
                badgeText = buttonText;
                slot.BadgeLabel?.AddToClassList(OwnedPillClass);
                btn?.AddToClassList(LaptopLockStateHelper.DoneClass);
            }
            else if (op.IsAuthorizedTonight)
            {
                slot.Outer?.AddToClassList(LaptopLockStateHelper.ActiveClass);
                showBadge = true;
                badgeText = UiStringKeys.RivalSabotageAuthorizedButton;
                slot.BadgeLabel?.AddToClassList(AuthorizedPillClass);
                btn?.AddToClassList(LaptopLockStateHelper.ActiveClass);
            }
            else if (op.IsLimitedMode)
            {
                showLock = true;
                lockText = UiStringKeys.LaptopLockLimitedBadge;
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedLimitedClass);
                btn?.AddToClassList(LaptopLockStateHelper.LockedLimitedClass);
            }
            else if (!op.IsUnlocked)
            {
                showLock = true;
                lockText = string.Format(UiStringKeys.LaptopLockProgressionBadgeFormat, op.RequiredLevel);
                slot.Outer?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
                btn?.AddToClassList(LaptopLockStateHelper.LockedProgressionClass);
            }
            else if (op.IsBuyoutDeed && !op.CanAfford)
            {
                showLock = true;
                lockText = UiStringKeys.LaptopLockFundsBadge;
                slot.LockLabel?.AddToClassList(LaptopLockStateHelper.LockedFundsClass);
                btn?.AddToClassList(LaptopLockStateHelper.LockedFundsClass);
            }
            else
            {
                btn?.AddToClassList(op.IsBuyoutDeed ? "btn--brass" : "btn--danger");
            }

            // Flagship deed ribbon (unless a completed/authorized badge already occupies the slot)
            if (op.IsBuyoutDeed && !showBadge)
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
                bool showNote = !string.IsNullOrEmpty(op.StatusNote) && !op.IsCompleted && !op.IsAuthorizedTonight;
                slot.NoteLabel.text = showNote ? op.StatusNote : string.Empty;
                LaptopLockStateHelper.SetVisible(slot.NoteLabel, showNote);
            }
        }

        public void ShowFeedback(string message, bool isError = false)
        {
            LaptopLockStateHelper.ApplyFeedback(_feedbackLabel, message, isError);
        }
    }
}
