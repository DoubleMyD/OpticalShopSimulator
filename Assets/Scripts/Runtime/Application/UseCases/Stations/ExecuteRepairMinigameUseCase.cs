using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Application.UseCases.Stations
{
    public class ExecuteRepairMinigameUseCase
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public ExecuteRepairMinigameUseCase(
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null)
        {
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result<MinigameOutcome> Execute(RepairBenchSession session, float normalizedInput)
        {
            if (session == null)
                return Result<MinigameOutcome>.Failure("Session cannot be null.");

            var outcome = session.AttemptTask(normalizedInput);

            var reputation = _reputationRepository.GetReputationEngine();
            reputation?.RecordRepairJob(outcome.IsSuccess);
            if (reputation != null) _reputationRepository.SaveReputationEngine(reputation);

            if (outcome.IsSuccess)
            {
                var wallet = _walletRepository.GetWallet();
                wallet?.Credit(outcome.FeeEarned, TransactionType.RepairFee, "Customer glasses repair fee");
                if (wallet != null) _walletRepository.SaveWallet(wallet);

                _audioPort?.PlayCue(SoundCueId.FocusPerfectTone);
            }

            return Result<MinigameOutcome>.Success(outcome);
        }
    }
}
