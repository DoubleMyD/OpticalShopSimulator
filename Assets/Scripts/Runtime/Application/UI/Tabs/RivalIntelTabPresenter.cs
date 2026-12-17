using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UI.Tabs
{
    public class RivalIntelTabPresenter
    {
        private readonly IRivalIntelTabView _view;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly AuthorizeNightSabotageUseCase _authorizeSabotageUseCase;
        private readonly PurchaseBuyoutDeedUseCase _purchaseBuyoutUseCase;
        private readonly DismissBouncerUseCase _dismissBouncerUseCase;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly Action _onStateChanged;

        public bool IsLimitedMode => _dayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;

        public RivalIntelTabPresenter(
            IRivalIntelTabView view,
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            AuthorizeNightSabotageUseCase authorizeSabotageUseCase,
            PurchaseBuyoutDeedUseCase purchaseBuyoutUseCase,
            DismissBouncerUseCase dismissBouncerUseCase,
            IDayCycleRepository dayCycleRepository = null,
            Action onStateChanged = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _rivalRepository = rivalRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _authorizeSabotageUseCase = authorizeSabotageUseCase;
            _purchaseBuyoutUseCase = purchaseBuyoutUseCase;
            _dismissBouncerUseCase = dismissBouncerUseCase;
            _dayCycleRepository = dayCycleRepository;
            _onStateChanged = onStateChanged;
        }

        public void RefreshView()
        {
            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            bool isLimited = IsLimitedMode;

            string stateDesc;
            switch (rival.State)
            {
                case RivalVitalityState.Thriving:
                    stateDesc = UiStringKeys.RivalStateThriving;
                    break;
                case RivalVitalityState.Struggling:
                    stateDesc = UiStringKeys.RivalStateStruggling;
                    break;
                case RivalVitalityState.Failing:
                    stateDesc = UiStringKeys.RivalStateFailing;
                    break;
                case RivalVitalityState.Bankrupt:
                    stateDesc = rival.BuyoutComplete
                        ? UiStringKeys.RivalStateAcquired
                        : UiStringKeys.RivalStateBankrupt;
                    break;
                default:
                    stateDesc = string.Empty;
                    break;
            }

            var intelVm = new RivalIntelViewModel
            {
                RivalName = rival.ShopName,
                VitalityPercentage = rival.Vitality,
                VitalityStateName = rival.State.ToString(),
                StateDescription = stateDesc,
                IsAcquired = rival.BuyoutComplete,
                HasActiveBouncer = rival.Attacks.HasSidewalkPromoter,
                ShadyContactBouncerFee = IncomingAttackStatus.SHADY_CONTACT_PROMOTER_FEE,
                CanDismissBouncer = rival.Attacks.HasSidewalkPromoter && wallet.CanAfford(IncomingAttackStatus.SHADY_CONTACT_PROMOTER_FEE),
                IsLimitedMode = isLimited
            };

            AddSabotageCard(intelVm, SabotageType.SprayPaintFacade, rival, wallet, rep.CurrentLevel, isLimited);
            AddSabotageCard(intelVm, SabotageType.BlockEntrance, rival, wallet, rep.CurrentLevel, isLimited);
            AddSabotageCard(intelVm, SabotageType.SwapDisplayLenses, rival, wallet, rep.CurrentLevel, isLimited);
            AddSabotageCard(intelVm, SabotageType.CommercialBuyout, rival, wallet, rep.CurrentLevel, isLimited);

            _view.RenderIntel(intelVm);
        }

        public void HandleLaunchSabotage(SabotageType type)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            if (type == SabotageType.CommercialBuyout)
            {
                var buyoutResult = _purchaseBuyoutUseCase.Execute();
                if (buyoutResult.IsFailure)
                {
                    _view.ShowFeedback(buyoutResult.Error, isError: true);
                    return;
                }

                _view.ShowFeedback(buyoutResult.Value.Message, isError: false);
                RefreshView();
                _onStateChanged?.Invoke();
                return;
            }

            var authResult = _authorizeSabotageUseCase.Execute(type);
            if (authResult.IsFailure)
            {
                _view.ShowFeedback(authResult.Error, isError: true);
                return;
            }

            var opDef = SabotageOperation.GetDefinition(type);
            _view.ShowFeedback(string.Format(UiStringKeys.RivalSabotageAuthorizedFeedbackFormat, opDef.DisplayName), isError: false);
            RefreshView();
            _onStateChanged?.Invoke();
        }

        public void HandleDismissBouncer()
        {
            // Decision D12: Shady Contact Promoter dismissal IS permitted during Open-phase Limited Mode.
            var result = _dismissBouncerUseCase.Execute();
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            _view.ShowFeedback(UiStringKeys.RivalPromoterDismissedFeedback, isError: false);
            RefreshView();
            _onStateChanged?.Invoke();
        }

        private void AddSabotageCard(RivalIntelViewModel vm, SabotageType type, RivalShop rival, Wallet wallet, int repLevel, bool isLimitedMode)
        {
            var def = SabotageOperation.GetDefinition(type);
            bool isBuyout = type == SabotageType.CommercialBuyout;
            bool isCompleted = isBuyout ? rival.BuyoutComplete : rival.IsSabotageCompleted(type);
            bool isAuthorized = !isBuyout && rival.IsSabotageAuthorizedTonight(type);

            bool repUnlocked = UnlockMatrix.IsSabotageUnlocked(type, repLevel);
            bool conditionMet = def.IsPrankOperation
                ? !isCompleted && rival.Vitality > 0f && !rival.BuyoutComplete
                : rival.Vitality <= 0f && !rival.BuyoutComplete;
            bool unlocked = repUnlocked && conditionMet;
            bool canAfford = wallet.CanAfford(def.Cost);

            // Decision D26: Prank authorization sets transient session flag with zero upfront cash cost,
            // though UI can still show whether player can currently afford the commit cost.
            bool canExecute = !isLimitedMode && unlocked && !isCompleted && (isBuyout ? canAfford : !isAuthorized);

            string riskStr = def.CatchRatePercentage > 0f
                ? string.Format(UiStringKeys.RivalCatchRiskFormat, def.CatchRatePercentage)
                : UiStringKeys.RivalCatchRiskNone;

            string statusNote = string.Empty;
            if (isBuyout && rival.BuyoutComplete)
            {
                statusNote = UiStringKeys.RivalBuyoutCompletedTag;
            }
            else if (isBuyout && (!repUnlocked || rival.Vitality > 0f))
            {
                statusNote = UiStringKeys.RivalBuyoutRequiresLevel6;
            }
            else if (isCompleted)
            {
                statusNote = UiStringKeys.RivalSabotageCompletedButton;
            }
            else if (isAuthorized)
            {
                statusNote = UiStringKeys.RivalSabotageAuthorizedButton;
            }

            vm.AvailableOperations.Add(new SabotageCardViewModel
            {
                OperationType = type.ToString(),
                Title = def.DisplayName,
                Cost = def.Cost,
                VitalityDamage = def.VitalityDamagePercentage,
                CatchRate = def.CatchRatePercentage,
                RequiredLevel = def.RequiredRepLevel,
                IsUnlocked = unlocked,
                CanAfford = canAfford,
                IsAuthorizedTonight = isAuthorized,
                IsCompleted = isCompleted,
                IsLimitedMode = isLimitedMode,
                CanExecute = canExecute,
                IsBuyoutDeed = isBuyout,
                RiskTier = riskStr,
                StatusNote = statusNote
            });
        }
    }
}
