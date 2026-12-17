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
    /// Transitional facade preserving Laptop Hub compatibility under Decision D26:
    /// - CommercialBuyout delegates to PurchaseBuyoutDeedUseCase.
    /// - Prank operations delegate to AuthorizeNightSabotageUseCase (no upfront cash charge or catch roll).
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
            if (sabotageType == SabotageType.CommercialBuyout)
            {
                var buyoutUseCase = new PurchaseBuyoutDeedUseCase(
                    _rivalRepository,
                    _walletRepository,
                    _reputationRepository,
                    _eventBus,
                    _audioPort);

                var buyoutResult = buyoutUseCase.Execute();
                if (buyoutResult.IsFailure)
                    return Result.Failure<SabotageExecutionResult>(buyoutResult.Error);

                return Result.Success(new SabotageExecutionResult(
                    succeeded: true,
                    caughtByPatrol: false,
                    bribePaid: 0m,
                    penaltyXPIssued: 0,
                    message: buyoutResult.Value.Message));
            }

            var authorizeUseCase = new AuthorizeNightSabotageUseCase(
                _rivalRepository,
                _reputationRepository,
                _eventBus);

            var authResult = authorizeUseCase.Execute(sabotageType);
            if (authResult.IsFailure)
                return Result.Failure<SabotageExecutionResult>(authResult.Error);

            var opDef = SabotageOperation.GetDefinition(sabotageType);
            return Result.Success(new SabotageExecutionResult(
                succeeded: true,
                caughtByPatrol: false,
                bribePaid: 0m,
                penaltyXPIssued: 0,
                message: $"Authorized '{opDef.DisplayName}' for tonight's run. Complete it across the street to apply effect and pay ${opDef.Cost:F2}."));
        }
    }
}
