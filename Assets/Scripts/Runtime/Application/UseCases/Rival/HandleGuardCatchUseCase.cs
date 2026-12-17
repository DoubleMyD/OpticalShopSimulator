using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class GuardCatchResult
    {
        public bool CaughtByPatrol { get; }
        public decimal FinePaid { get; }
        public int PenaltyXPIssued { get; }
        public string Message { get; }

        public GuardCatchResult(bool caughtByPatrol, decimal finePaid, int penaltyXPIssued, string message)
        {
            CaughtByPatrol = caughtByPatrol;
            FinePaid = finePaid;
            PenaltyXPIssued = penaltyXPIssued;
            Message = message;
        }
    }

    /// <summary>
    /// Decision D26 &amp; Master GDD §8: Handles night security guard catch penalties.
    /// Charges min(wallet.Balance, clamp(0.20 * wallet.Balance, $30, $250)), or -25 XP when wallet == $0,
    /// and cancels the sabotage attempt while leaving SabotageCompleted[id] = false for retry.
    /// </summary>
    public class HandleGuardCatchUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;
        private readonly IRandomProvider _randomProvider;

        public HandleGuardCatchUseCase(
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus = null,
            IAudioPort audioPort = null,
            IRandomProvider randomProvider = null)
        {
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _eventBus = eventBus;
            _audioPort = audioPort;
            _randomProvider = randomProvider;
        }

        /// <summary>
        /// Performs the single per-attempt catch roll when the player is spotted inside the guard flashlight cone (GDD §8 &amp; §20.6).
        /// </summary>
        public Result<GuardCatchResult> EvaluateSpottedInCone(SabotageType sabotageType)
        {
            if (sabotageType == SabotageType.CommercialBuyout)
                return Result.Failure<GuardCatchResult>("Commercial Buyout cannot trigger a guard catch.");

            var opDef = SabotageOperation.GetDefinition(sabotageType);
            var rng = _randomProvider ?? new DefaultRandomProvider();
            double roll = rng.NextDouble() * 100.0;
            if (roll < opDef.CatchRatePercentage)
            {
                return Execute(sabotageType);
            }

            return Result.Success(new GuardCatchResult(
                caughtByPatrol: false,
                finePaid: 0m,
                penaltyXPIssued: 0,
                message: "Spotted in cone but escaped guard detection."));
        }

        /// <summary>
        /// Applies the guard catch penalty immediately and cancels the sabotage attempt without marking completion.
        /// </summary>
        public Result<GuardCatchResult> Execute(SabotageType sabotageType)
        {
            if (sabotageType == SabotageType.CommercialBuyout)
                return Result.Failure<GuardCatchResult>("Commercial Buyout cannot trigger a guard catch.");

            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            if (rival == null || wallet == null || rep == null)
                return Result.Failure<GuardCatchResult>("Rival, wallet, or reputation aggregate not found.");

            decimal finePaid = 0m;
            int penaltyXP = 0;
            string message;

            if (wallet.Balance <= 0m)
            {
                penaltyXP = Math.Abs(ReputationEngine.XP_PATROL_BROKE_PENALTY);
                rep.RecordPatrolBrokePenalty();
                message = $"Caught by night patrol! Wallet empty: issued -{penaltyXP} XP citation. Sabotage remains retryable.";
            }
            else
            {
                finePaid = RivalShop.CalculateGuardCatchFine(wallet.Balance);
                var debitRes = wallet.Debit(finePaid, TransactionType.NightPatrolBribe, "Night security guard municipal fine");
                if (debitRes.IsFailure)
                    return Result.Failure<GuardCatchResult>(debitRes.Error);

                message = $"Caught by night patrol! Paid ${finePaid:F2} municipal fine. Sabotage remains retryable.";
            }

            rival.AbortSabotageAttempt(sabotageType, "Caught by night security patrol");

            _audioPort?.PlayCue(SoundCueId.SecurityWhistle);

            _walletRepository.SaveWallet(wallet);
            _reputationRepository.SaveReputationEngine(rep);
            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rep.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            _eventBus?.Publish(new GuardCatchDomainEvent(sabotageType, finePaid, penaltyXP));
            _eventBus?.Publish(new SabotageExecutedDomainEvent(sabotageType, succeeded: false, caughtByPatrol: true, bribePaid: finePaid, penaltyXPIssued: penaltyXP));

            wallet.ClearDomainEvents();
            rep.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success(new GuardCatchResult(
                caughtByPatrol: true,
                finePaid: finePaid,
                penaltyXPIssued: penaltyXP,
                message: message));
        }
    }
}
