using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Rival;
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
        private readonly ExecuteNightSabotageUseCase _sabotageUseCase;
        private readonly DismissBouncerUseCase _dismissBouncerUseCase;

        public RivalIntelTabPresenter(
            IRivalIntelTabView view,
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            ExecuteNightSabotageUseCase sabotageUseCase,
            DismissBouncerUseCase dismissBouncerUseCase)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _rivalRepository = rivalRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _sabotageUseCase = sabotageUseCase;
            _dismissBouncerUseCase = dismissBouncerUseCase;
        }

        public void RefreshView()
        {
            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();

            string stateDesc;
            switch (rival.State)
            {
                case RivalVitalityState.FullOperations:
                    stateDesc = "Operativo al 100%. Concorrenza aggressiva e frequenti attacchi notturni.";
                    break;
                case RivalVitalityState.Distressed:
                    stateDesc = "In difficoltà economica. Attacchi ridotti, vetrine trascurate.";
                    break;
                case RivalVitalityState.Boarded:
                    stateDesc = "Vetrine sbarrate. Attacchi disabilitati. Vitalità critica.";
                    break;
                case RivalVitalityState.Condemned:
                    stateDesc = rival.IsAcquired
                        ? "ACQUISITO PERMANENTEMENTE. Locale annesso alla boutique."
                        : "Locale condannato e chiuso! Pronto per Acquisizione Commerciale ($10,000).";
                    break;
                default:
                    stateDesc = "Stato sconosciuto.";
                    break;
            }

            var intelVm = new RivalIntelViewModel
            {
                RivalName = rival.ShopName,
                VitalityPercentage = rival.Vitality,
                VitalityStateName = rival.State.ToString(),
                StateDescription = stateDesc,
                IsAcquired = rival.IsAcquired,
                HasActiveBouncer = rival.Attacks.HasRivalBouncer,
                ShadyContactBouncerFee = IncomingAttackStatus.SHADY_CONTACT_BOUNCER_FEE
            };

            // Build sabotage cards
            AddSabotageCard(intelVm, SabotageType.SprayPaintFacade, wallet, rep.CurrentLevel);
            AddSabotageCard(intelVm, SabotageType.BlockEntrance, wallet, rep.CurrentLevel);
            AddSabotageCard(intelVm, SabotageType.LabMachineTampering, wallet, rep.CurrentLevel);
            AddSabotageCard(intelVm, SabotageType.CommercialBuyout, wallet, rep.CurrentLevel, rival.Vitality <= 0f);

            _view.RenderIntel(intelVm);
        }

        public void HandleLaunchSabotage(SabotageType type)
        {
            var result = _sabotageUseCase.Execute(type);
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            var resValue = result.Value;
            _view.ShowFeedback(resValue.Message, isError: resValue.CaughtByPatrol);
            RefreshView();
        }

        public void HandleDismissBouncer()
        {
            var result = _dismissBouncerUseCase.Execute();
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            _view.ShowFeedback("Buttafuori rivale allontanato con successo!", isError: false);
            RefreshView();
        }

        private void AddSabotageCard(RivalIntelViewModel vm, SabotageType type, Wallet wallet, int repLevel, bool buyoutConditionMet = true)
        {
            var def = SabotageOperation.GetDefinition(type);
            bool unlocked = UnlockMatrix.IsSabotageUnlocked(type, repLevel) && buyoutConditionMet;
            bool canAfford = wallet.CanAfford(def.Cost);

            string riskStr = def.CatchRatePercentage > 0f ? $"{def.CatchRatePercentage:F0}% Rischio Arresto" : "Nessun Rischio (Legale)";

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
                RiskTier = riskStr
            });
        }
    }
}
