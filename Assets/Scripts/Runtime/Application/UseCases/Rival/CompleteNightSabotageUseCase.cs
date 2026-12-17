using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class SabotageCompletionResult
    {
        public SabotageType OperationType { get; }
        public decimal CostPaid { get; }
        public float VitalityDamage { get; }
        public float RemainingVitality { get; }
        public string Message { get; }

        public SabotageCompletionResult(
            SabotageType operationType,
            decimal costPaid,
            float vitalityDamage,
            float remainingVitality,
            string message)
        {
            OperationType = operationType;
            CostPaid = costPaid;
            VitalityDamage = vitalityDamage;
            RemainingVitality = remainingVitality;
            Message = message;
        }
    }

    /// <summary>
    /// Decision D26: Commits an authorized night sabotage prank when the 3D execution finishes.
    /// Verifies authorization and wallet funds at commit time before debiting cash, setting
    /// SabotageCompleted[id] = true, setting SabotageCompletedToday = true, and applying Vitality damage.
    /// </summary>
    public class CompleteNightSabotageUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public CompleteNightSabotageUseCase(
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IDomainEventBus eventBus = null,
            IAudioPort audioPort = null)
        {
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result<SabotageCompletionResult> Execute(SabotageType sabotageType)
        {
            if (sabotageType == SabotageType.CommercialBuyout)
                return Result.Failure<SabotageCompletionResult>("Use PurchaseBuyoutDeedUseCase for Commercial Buyout.");

            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            if (rival == null || wallet == null)
                return Result.Failure<SabotageCompletionResult>("Rival shop or wallet aggregate not found.");

            var canCommit = rival.CanCommitSabotage(sabotageType);
            if (canCommit.IsFailure)
                return Result.Failure<SabotageCompletionResult>(canCommit.Error);

            var opDef = SabotageOperation.GetDefinition(sabotageType);
            if (!wallet.CanAfford(opDef.Cost))
            {
                return Result.Failure<SabotageCompletionResult>(
                    $"Insufficient funds at commit time for '{opDef.DisplayName}'. Cost: ${opDef.Cost:F2}, Wallet: ${wallet.Balance:F2}.");
            }

            var debitRes = wallet.Debit(opDef.Cost, TransactionType.SabotageDeployment, $"Sabotage completed: {opDef.DisplayName}");
            if (debitRes.IsFailure)
                return Result.Failure<SabotageCompletionResult>(debitRes.Error);

            var commitRes = rival.CompleteAuthorizedSabotage(sabotageType);
            if (commitRes.IsFailure)
                return Result.Failure<SabotageCompletionResult>(commitRes.Error);

            _audioPort?.PlayCue(ResolveSabotageCue(sabotageType));

            _walletRepository.SaveWallet(wallet);
            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            _eventBus?.Publish(new SabotageExecutedDomainEvent(sabotageType, succeeded: true, caughtByPatrol: false, bribePaid: 0m, penaltyXPIssued: 0));
            wallet.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success(new SabotageCompletionResult(
                sabotageType,
                opDef.Cost,
                opDef.VitalityDamagePercentage,
                rival.Vitality,
                $"Successfully executed '{opDef.DisplayName}'! LuxOptic Corp vitality reduced by {opDef.VitalityDamagePercentage:F0}%."));
        }

        private static SoundCueId ResolveSabotageCue(SabotageType sabotageType)
        {
            switch (sabotageType)
            {
                case SabotageType.SprayPaintFacade:
                    return SoundCueId.SabotageSpray;
                case SabotageType.BlockEntrance:
                    return SoundCueId.SabotageGlue;
                case SabotageType.SwapDisplayLenses:
                    return SoundCueId.SabotageLabelSwap;
                default:
                    return SoundCueId.SabotageSpray;
            }
        }
    }
}
