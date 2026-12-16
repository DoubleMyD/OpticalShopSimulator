using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class SabotageExecutionResult
    {
        public bool Succeeded { get; }
        public bool CaughtByPatrol { get; }
        public decimal BribePaid { get; }
        public int PenaltyXPIssued { get; }
        public string Message { get; }

        public SabotageExecutionResult(bool succeeded, bool caughtByPatrol, decimal bribePaid, int penaltyXPIssued, string message)
        {
            Succeeded = succeeded;
            CaughtByPatrol = caughtByPatrol;
            BribePaid = bribePaid;
            PenaltyXPIssued = penaltyXPIssued;
            Message = message;
        }
    }

    /// <summary>
    /// Use Case orchestrating night-phase sabotage operations against the rival shop.
    /// Manages unlock verification, wallet deduction, patrol catch probability,
    /// night patrol bribes ($0 balance -50 XP penalty rule), and vitality damage.
    /// Adheres strictly to GDD Section 8 and Section 9.
    /// </summary>
    public class ExecuteNightSabotageUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IRandomProvider _randomProvider;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public ExecuteNightSabotageUseCase(
            IRivalShopRepository rivalRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IRandomProvider randomProvider,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null)
        {
            _rivalRepository = rivalRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _randomProvider = randomProvider;
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result<SabotageExecutionResult> Execute(SabotageType sabotageType)
        {
            var rival = _rivalRepository.GetRivalShop();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var opDef = SabotageOperation.GetDefinition(sabotageType);

            // 1. Check Unlock level
            if (!UnlockMatrix.IsSabotageUnlocked(sabotageType, rep.CurrentLevel))
            {
                return Result.Failure<SabotageExecutionResult>(
                    $"Sabotage '{opDef.DisplayName}' requires Reputation Level {opDef.RequiredRepLevel} (Current: {rep.CurrentLevel}).");
            }

            // 2. Special handling for Commercial Buyout
            if (sabotageType == SabotageType.CommercialBuyout)
            {
                if (rival.Vitality > 0.0f)
                {
                    return Result.Failure<SabotageExecutionResult>(
                        $"Commercial Buyout requires Rival Vitality to be 0% (Current: {rival.Vitality:F1}%).");
                }

                if (!wallet.CanAfford(opDef.Cost))
                {
                    return Result.Failure<SabotageExecutionResult>(
                        $"Insufficient funds for Commercial Buyout. Cost: ${opDef.Cost:F2}, Wallet: ${wallet.Balance:F2}.");
                }

                var debitRes = wallet.Debit(opDef.Cost, TransactionType.CommercialBuyoutDeed, "Commercial Buyout Deed purchase");
                if (debitRes.IsFailure) return Result.Failure<SabotageExecutionResult>(debitRes.Error);

                var acquireRes = rival.AcquireShop(opDef.Cost);
                if (acquireRes.IsFailure) return Result.Failure<SabotageExecutionResult>(acquireRes.Error);

                _walletRepository.SaveWallet(wallet);
                _rivalRepository.SaveRivalShop(rival);

                _eventBus?.PublishAll(wallet.DomainEvents);
                _eventBus?.PublishAll(rival.DomainEvents);
                wallet.ClearDomainEvents();
                rival.ClearDomainEvents();

                _audioPort?.PlayCue(SoundCueId.SabotageSuccess);

                return Result.Success(new SabotageExecutionResult(
                    succeeded: true,
                    caughtByPatrol: false,
                    bribePaid: 0m,
                    penaltyXPIssued: 0,
                    message: "Commercial Buyout Deed acquired! Rival boutique permanently closed."
                ));
            }

            // 3. Check Wallet Funds for operation cost
            if (!wallet.CanAfford(opDef.Cost))
            {
                return Result.Failure<SabotageExecutionResult>(
                    $"Insufficient funds for '{opDef.DisplayName}'. Cost: ${opDef.Cost:F2}, Wallet: ${wallet.Balance:F2}.");
            }

            // 4. Debit operation cost
            var debitOpRes = wallet.Debit(opDef.Cost, TransactionType.SabotageDeployment, $"Sabotage deployment: {opDef.DisplayName}");
            if (debitOpRes.IsFailure) return Result.Failure<SabotageExecutionResult>(debitOpRes.Error);

            // 5. Roll patrol guard detection check
            float roll = (float)(_randomProvider.NextDouble() * 100.0);
            bool caught = roll < opDef.CatchRatePercentage;

            if (caught)
            {
                decimal bribePaid = 0m;
                int penaltyXP = 0;
                string caughtMessage;

                // GDD Section 8: Night Security Bribe
                // If caught by patrol guards, player must pay a bribe equal to 30% of current wallet balance (min $50).
                // If wallet is $0, police issue a -50 XP penalty without reducing cash below $0.
                if (wallet.Balance <= 0m)
                {
                    penaltyXP = 50;
                    rep.RecordPatrolBrokePenalty();
                    caughtMessage = "Caught by night patrol! Wallet empty: issued -50 XP police citation.";
                }
                else
                {
                    decimal targetBribe = Math.Max(50.00m, wallet.Balance * 0.30m);
                    bribePaid = Math.Min(wallet.Balance, targetBribe);
                    wallet.Debit(bribePaid, TransactionType.NightPatrolBribe, "Night security patrol bribe");
                    caughtMessage = $"Caught by night patrol! Paid ${bribePaid:F2} bribe to avoid arrest.";
                }

                _audioPort?.PlayCue(SoundCueId.PatrolWhistle);

                _walletRepository.SaveWallet(wallet);
                _reputationRepository.SaveReputationEngine(rep);

                _eventBus?.PublishAll(wallet.DomainEvents);
                _eventBus?.PublishAll(rep.DomainEvents);
                wallet.ClearDomainEvents();
                rep.ClearDomainEvents();

                return Result.Success(new SabotageExecutionResult(
                    succeeded: false,
                    caughtByPatrol: true,
                    bribePaid: bribePaid,
                    penaltyXPIssued: penaltyXP,
                    message: caughtMessage
                ));
            }

            // 6. Successful sabotage
            var damageRes = rival.ApplyVitalityDamage(opDef.VitalityDamagePercentage, opDef.DisplayName);
            if (damageRes.IsFailure)
            {
                return Result.Failure<SabotageExecutionResult>(damageRes.Error);
            }

            _audioPort?.PlayCue(SoundCueId.SabotageSuccess);

            _walletRepository.SaveWallet(wallet);
            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(wallet.DomainEvents);
            _eventBus?.PublishAll(rival.DomainEvents);
            wallet.ClearDomainEvents();
            rival.ClearDomainEvents();

            return Result.Success(new SabotageExecutionResult(
                succeeded: true,
                caughtByPatrol: false,
                bribePaid: 0m,
                penaltyXPIssued: 0,
                message: $"Successfully executed '{opDef.DisplayName}'! Rival vitality reduced by {opDef.VitalityDamagePercentage:F0}%."
            ));
        }
    }
}
