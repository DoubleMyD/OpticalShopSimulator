using System;
using System.Collections.Generic;
using System.Globalization;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter orchestrating the 11 one-time, non-blocking progressive onboarding popups
    /// and Pause &gt; Help catalog entries per Master GDD §20.12 (UI-006).
    /// Zero UnityEngine references.
    /// </summary>
    public class OnboardingTipsPresenter
    {
        public const float DEFAULT_DISPLAY_DURATION_SECONDS = 8.0f;

        private readonly IOnboardingTipsView _view;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly float _displayDurationSeconds;
        private readonly Queue<OnboardingTipDefinition> _queue = new Queue<OnboardingTipDefinition>();

        private OnboardingTipDefinition _activeTip;
        private int _burstIndex;
        private int _burstTotal;

        public OnboardingTipToastViewModel CurrentViewModel { get; private set; }
        public bool IsVisible => _activeTip != null;
        public string ActiveTipId => _activeTip?.Id ?? string.Empty;
        public int PendingQueueCount => _queue.Count;
        public float RemainingDisplaySeconds { get; private set; }

        public OnboardingTipsPresenter(
            IOnboardingTipsView view,
            IShopProgressionRepository progressionRepository,
            float displayDurationSeconds = DEFAULT_DISPLAY_DURATION_SECONDS)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _progressionRepository = progressionRepository ?? throw new ArgumentNullException(nameof(progressionRepository));
            _displayDurationSeconds = displayDurationSeconds > 0.1f
                ? displayDurationSeconds
                : DEFAULT_DISPLAY_DURATION_SECONDS;

            PushViewModel();
        }

        public bool TryTriggerTip(string tipId)
        {
            if (!OnboardingTipCatalog.TryGetTip(tipId, out var definition))
                return false;

            var progression = _progressionRepository.GetProgression();
            if (progression == null)
                return false;

            if (progression.SkipGuidedPrompts)
                return false;

            if (progression.HasSeenOnboardingTip(definition.Id))
                return false;

            progression.MarkOnboardingTipSeen(definition.Id);
            _progressionRepository.SaveProgression(progression);

            if (_activeTip == null)
            {
                _activeTip = definition;
                _burstIndex = 1;
                _burstTotal = 1;
                RemainingDisplaySeconds = _displayDurationSeconds;
            }
            else
            {
                _queue.Enqueue(definition);
                _burstTotal++;
            }

            PushViewModel();
            return true;
        }

        public void HandleReputationChanged(ReputationChangedDomainEvent evt)
        {
            if (evt == null || !evt.LeveledUp)
                return;

            if (evt.PreviousLevel < 2 && evt.NewLevel >= 2)
            {
                TryTriggerTip(OnboardingTipIds.ReachRep2);
                TryTriggerTip(OnboardingTipIds.FirstSabotageUnlocked);
            }

            if (evt.PreviousLevel < 3 && evt.NewLevel >= 3)
            {
                TryTriggerTip(OnboardingTipIds.ReachRep3);
            }

            if (evt.PreviousLevel < 4 && evt.NewLevel >= 4)
            {
                TryTriggerTip(OnboardingTipIds.ReachRep4);
            }
        }

        public void HandleLensCutStarted(LensCutStartedDomainEvent evt)
        {
            if (evt == null)
                return;

            if (evt.MaterialTier >= 2 || evt.HasStressBar)
            {
                TryTriggerTip(OnboardingTipIds.FirstTier2Cut);
            }
        }

        public void HandleIncomingAttackTriggered(IncomingAttackTriggeredDomainEvent evt)
        {
            if (evt == null)
                return;

            switch (evt.AttackType)
            {
                case IncomingAttackType.Graffiti:
                    TryTriggerTip(OnboardingTipIds.FirstGraffiti);
                    break;
                case IncomingAttackType.SidewalkPromoter:
                    TryTriggerTip(OnboardingTipIds.FirstSidewalkPromoter);
                    break;
            }
        }

        public void HandleCustomerExited(CustomerExitedDomainEvent evt)
        {
            if (evt == null)
                return;

            if (evt.ExitState == CustomerStateId.ExitWalkout)
            {
                TryTriggerTip(OnboardingTipIds.FirstWalkout);
            }
            else if (evt.ExitState == CustomerStateId.ExitNeutral)
            {
                TryTriggerTip(OnboardingTipIds.FirstOutOfStock);
            }
        }

        public void HandleCustomerPatienceDepleted(CustomerPatienceDepletedDomainEvent evt)
        {
            if (evt == null)
                return;

            TryTriggerTip(OnboardingTipIds.FirstWalkout);
        }

        public void HandleItemOrdered(ItemOrderedDomainEvent evt)
        {
            if (evt == null || !evt.IsOnCredit)
                return;

            TryTriggerTip(OnboardingTipIds.FirstCreditPurchase);
        }

        public void HandleCustomerPriceEvaluated(CustomerPriceEvaluatedDomainEvent evt)
        {
            if (evt == null || evt.Sensitivity != PriceSensitivityCategory.AcceptedMarkup)
                return;

            TryTriggerTip(OnboardingTipIds.FirstAcceptedMarkup);
        }

        public void HandleSabotageAuthorized(SabotageAuthorizedDomainEvent evt)
        {
            if (evt == null)
                return;

            TryTriggerTip(OnboardingTipIds.FirstSabotageUnlocked);
        }

        public void HandleGuidedPromptsToggled(bool skipGuidedPrompts)
        {
            if (skipGuidedPrompts)
            {
                ClearActiveAndQueue();
            }
        }

        public void HandleGameLoaded()
        {
            ClearActiveAndQueue();
        }

        public void Tick(float deltaTime)
        {
            if (_activeTip == null || deltaTime <= 0f)
                return;

            var progression = _progressionRepository.GetProgression();
            if (progression != null && progression.SkipGuidedPrompts)
            {
                ClearActiveAndQueue();
                return;
            }

            RemainingDisplaySeconds = Math.Max(0f, RemainingDisplaySeconds - deltaTime);
            if (RemainingDisplaySeconds <= 0f)
            {
                AdvanceQueue();
            }
        }

        public void DismissCurrentTip()
        {
            if (_activeTip == null)
                return;

            AdvanceQueue();
        }

        public IReadOnlyList<HelpTipEntryViewModel> BuildHelpCatalog()
        {
            return OnboardingTipCatalog.BuildHelpEntries(_progressionRepository.GetProgression());
        }

        private void AdvanceQueue()
        {
            if (_queue.Count > 0)
            {
                _activeTip = _queue.Dequeue();
                _burstIndex++;
                RemainingDisplaySeconds = _displayDurationSeconds;
            }
            else
            {
                _activeTip = null;
                _burstIndex = 0;
                _burstTotal = 0;
                RemainingDisplaySeconds = 0f;
            }

            PushViewModel();
        }

        private void ClearActiveAndQueue()
        {
            _activeTip = null;
            _queue.Clear();
            _burstIndex = 0;
            _burstTotal = 0;
            RemainingDisplaySeconds = 0f;
            PushViewModel();
        }

        private void PushViewModel()
        {
            bool visible = _activeTip != null;
            string queueText = visible && _burstTotal > 1
                ? string.Format(CultureInfo.InvariantCulture, UiStringKeys.OnboardingTipQueueFormat, _burstIndex, _burstTotal)
                : string.Empty;

            CurrentViewModel = new OnboardingTipToastViewModel
            {
                IsVisible = visible,
                TipId = visible ? _activeTip.Id : string.Empty,
                BadgeText = UiStringKeys.OnboardingTipBadge,
                QueueBadgeText = queueText,
                TitleText = visible ? _activeTip.TitleText : string.Empty,
                BodyText = visible ? _activeTip.BodyText : string.Empty,
                FooterHintText = UiStringKeys.OnboardingTipFooterHint,
                RemainingSeconds = RemainingDisplaySeconds,
                QueuedCount = _queue.Count
            };

            _view.Render(CurrentViewModel);
        }
    }
}
